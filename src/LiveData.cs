using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading;

namespace Visionright
{
    // Polls the National Weather Service, NOAA's RIDGE radar and Yahoo Finance on one background thread.
    // Demand driven: nothing is requested until a frame asks for a source, and polling stops shortly after it stops asking.
    // Rendering only ever reads the latest immutable snapshot, so a slow or failing network can never stall a frame.
    internal sealed class LiveData : IDisposable
    {
        private const double WantWindow = 20;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private readonly object gate = new object();
        private readonly LiveTransport transport;
        private readonly Func<double> clock;
        private readonly Func<DateTime> utc;
        private readonly bool background;
        private readonly int politeMs;
        private readonly AutoResetEvent wake = new AutoResetEvent(false);
        private readonly Schedule place = new Schedule(), points = new Schedule(), observation = new Schedule(),
            forecast = new Schedule(), hourly = new Schedule(), alerts = new Schedule(), radar = new Schedule();
        private readonly Dictionary<string, Schedule> quotes = new Dictionary<string, Schedule>();
        private Thread thread;
        private volatile LiveSnapshot snapshot = LiveSnapshot.Empty;
        private LiveSettings settings = LiveSettings.Default;
        private double wantWeather = Double.NegativeInfinity, wantRadar = Double.NegativeInfinity, wantMarkets = Double.NegativeInfinity;
        private bool closing, resolved;
        private double lat, lon;
        private string resolvedLabel = "", radarETag;
        private DateTime? radarModified;
        private string[] stations;
        private int stationAt;

        private sealed class Schedule
        {
            internal double Due;
            internal int Failures;
            internal void Reset() { Due = 0; Failures = 0; }
            internal void Ok(double now, double interval) { Failures = 0; Due = now + interval; }
            // Backs off with a floor, so a failing source is never hammered: 15 s doubling to 5 minutes, never below the job's own minimum.
            internal void Fail(double now, bool throttled, double floor)
            {
                Failures++;
                double wait = Math.Min(300, 15 * Math.Pow(2, Math.Min(Failures, 6) - 1));
                Due = now + Math.Max(floor, Math.Max(throttled ? 120 : 0, wait));
            }
        }

        internal LiveData()
        {
            transport = LiveHttp.Get;
            clock = Seconds;
            utc = delegate { return DateTime.UtcNow; };
            background = true;
            politeMs = 150;
        }

        // Tests drive Pump themselves with a scripted transport and clock.
        internal LiveData(LiveTransport transport, Func<double> clock, Func<DateTime> utc)
        {
            this.transport = transport; this.clock = clock; this.utc = utc;
        }

        private static double Seconds() { return Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency; }

        internal LiveSnapshot Current { get { return snapshot; } }

        internal void Configure(LiveSettings next)
        {
            if (next == null) throw new ArgumentNullException("next");
            lock (gate)
            {
                if (closing || next.Same(settings)) return;
                LiveSettings old = settings;
                settings = next;
                LiveSnapshot s = snapshot.Copy();
                s.Settings = next;
                bool placeChanged = old.Place != next.Place;
                if (placeChanged)
                {
                    resolved = false; stations = null; stationAt = 0;
                    place.Reset(); points.Reset(); observation.Reset(); forecast.Reset(); hourly.Reset(); alerts.Reset();
                    s.Place = null; s.PlaceInfo = FeedInfo.None;
                    s.Observation = null; s.ObservationInfo = FeedInfo.None;
                    s.Forecast = null; s.ForecastInfo = FeedInfo.None;
                    s.Hourly = null; s.HourlyInfo = FeedInfo.None;
                    s.Alerts = null; s.AlertsInfo = FeedInfo.None;
                }
                if (placeChanged || old.Radar != next.Radar)
                {
                    radar.Reset(); radarETag = null; radarModified = null;
                    s.Radar = null; s.RadarInfo = FeedInfo.None;
                }
                var slots = new QuoteSlot[next.Symbols];
                var timers = new Dictionary<string, Schedule>();
                for (int i = 0; i < slots.Length; i++)
                {
                    string symbol = next.Symbol(i);
                    slots[i] = new QuoteSlot { Symbol = symbol };
                    foreach (QuoteSlot before in snapshot.Quotes) if (before.Symbol == symbol) slots[i] = before;
                    Schedule timer;
                    timers[symbol] = quotes.TryGetValue(symbol, out timer) ? timer : new Schedule();
                }
                quotes.Clear();
                foreach (KeyValuePair<string, Schedule> pair in timers) quotes[pair.Key] = pair.Value;
                s.Quotes = slots;
                snapshot = s;
            }
            wake.Set();
        }

        // Called every frame by whatever is drawing; cheap and non-blocking.
        internal void Want(LiveNeed need)
        {
            if (need == LiveNeed.None) return;
            bool fresh = false;
            lock (gate)
            {
                if (closing) return;
                double now = clock();
                if ((need & LiveNeed.Weather) != 0) { fresh |= now - wantWeather > WantWindow; wantWeather = now; }
                if ((need & LiveNeed.Radar) != 0) { fresh |= now - wantRadar > WantWindow; wantRadar = now; }
                if ((need & LiveNeed.Markets) != 0) { fresh |= now - wantMarkets > WantWindow; wantMarkets = now; }
                if (background && thread == null)
                {
                    thread = new Thread(Run) { IsBackground = true, Name = "Visionright live data" };
                    thread.Start();
                }
            }
            if (fresh) wake.Set();
        }

        private void Run()
        {
            while (true)
            {
                lock (gate) { if (closing) return; }
                try { Pump(); }
                catch (Exception) { /* A source must never take the thread down; each job records its own failure. */ }
                wake.WaitOne(1000);
            }
        }

        // Runs every source that is wanted and due, one request at a time.
        internal void Pump()
        {
            LiveSettings s;
            bool weather, radarWanted, markets;
            lock (gate)
            {
                if (closing) return;
                double now = clock();
                s = settings;
                weather = now - wantWeather <= WantWindow;
                radarWanted = now - wantRadar <= WantWindow;
                markets = now - wantMarkets <= WantWindow;
            }
            if ((weather || radarWanted) && s.Place.Length > 0) PumpWeather(s, weather, radarWanted);
            if (markets && s.Symbols > 0) PumpMarkets(s);
        }

        private bool Due(Schedule timer)
        {
            lock (gate) { return !closing && timer.Due <= clock(); }
        }

        // Applies a finished job only if the settings it was fetched for are still current: timer, state and snapshot together.
        private void Finish(LiveSettings basis, Action schedule, Action<LiveSnapshot> edit)
        {
            lock (gate)
            {
                if (closing || !ReferenceEquals(settings, basis)) return;
                if (schedule != null) schedule();
                if (edit == null) return;
                LiveSnapshot s = snapshot.Copy();
                edit(s);
                snapshot = s;
            }
        }

        private LiveResponse Fetch(string address, string accept, int maxBytes, bool redirects = true, string agent = null)
        {
            var request = new LiveRequest { Url = new Uri(address), Accept = accept, MaxBytes = maxBytes, Redirects = redirects };
            if (agent != null) request.Agent = agent;
            return transport(request);
        }

        private static string Problem(LiveResponse response, string source)
        {
            return response.Status == 404 ? source + " has nothing for this request." : source + " answered HTTP " + response.Status.ToString(Inv) + ".";
        }

        // ---- Weather ----

        private void PumpWeather(LiveSettings s, bool weather, bool radarWanted)
        {
            bool known;
            lock (gate) { known = resolved; }
            if (!known)
            {
                if (Due(place)) Safely(place, delegate { ResolvePlace(s); });
                lock (gate) { known = resolved; }
                if (!known) return;
            }
            if (Due(points)) Safely(points, delegate { FetchPoints(s); });
            WxPlace p = snapshot.Place;
            if (p == null) return;
            if (weather)
            {
                if (Due(observation)) Safely(observation, delegate { FetchObservation(s, p); });
                if (Due(forecast)) Safely(forecast, delegate { FetchPeriods(s, p, true); });
                if (Due(hourly)) Safely(hourly, delegate { FetchPeriods(s, p, false); });
                if (Due(alerts)) Safely(alerts, delegate { FetchAlerts(s, p); });
            }
            if (radarWanted && Due(radar)) Safely(radar, delegate { FetchRadar(s, p); });
        }

        // A job that fails in a way nobody foresaw must still back off, or it would be retried on every pass of the loop.
        private void Safely(Schedule timer, Action job)
        {
            try { job(); }
            catch (Exception) { lock (gate) { timer.Fail(clock(), false, 60); } }
        }

        private void ResolvePlace(LiveSettings s)
        {
            string problem = null, label = "";
            double la = 0, lo = 0;
            bool throttled = false;
            try
            {
                if (!Nws.TryCoordinates(s.Place, out la, out lo))
                {
                    LiveResponse reply = Fetch("https://forecast.weather.gov/zipcity.php?inputstring=" + Uri.EscapeDataString(s.Place), "text/html", 262144, false);
                    bool moved = reply.Status >= 300 && reply.Status < 400;
                    if (!moved || !Nws.TryLocation(reply.Location, out la, out lo, out label))
                        problem = "Place not found. Use a ZIP code, City, ST or latitude,longitude.";
                }
            }
            catch (LiveException error) { problem = error.Message; throttled = error.Throttled; }
            double now = clock();
            DateTime stamp = utc();
            if (problem == null)
                Finish(s, delegate { place.Ok(now, 0); lat = la; lon = lo; resolvedLabel = label; resolved = true; },
                    delegate(LiveSnapshot n) { n.PlaceInfo = n.PlaceInfo.Good(stamp, 86400); });
            else
                Finish(s, delegate { place.Fail(now, throttled, 30); },
                    delegate(LiveSnapshot n) { n.PlaceInfo = n.PlaceInfo.Bad(problem); });
        }

        private void FetchPoints(LiveSettings s)
        {
            string problem = null, fallback;
            bool throttled = false;
            double la, lo;
            lock (gate) { la = lat; lo = lon; fallback = resolvedLabel; }
            WxPlace found = null;
            try
            {
                LiveResponse reply = Fetch("https://" + Nws.Host + "/points/" + la.ToString("0.0000", Inv) + "," + lo.ToString("0.0000", Inv),
                    "application/geo+json", 262144);
                if (reply.Status == 200)
                {
                    found = Nws.ParsePoint(reply.Body, la, lo);
                    if (found.Label.Length == 0) found.Label = fallback.Length > 0 ? fallback : la.ToString("0.00", Inv) + ", " + lo.ToString("0.00", Inv);
                }
                else problem = reply.Status == 404 ? "The National Weather Service covers US places only." : Problem(reply, "The weather service");
            }
            catch (LiveException error) { problem = error.Message; throttled = error.Throttled; }
            catch (FormatException error) { problem = error.Message; }
            double now = clock();
            DateTime stamp = utc();
            if (found != null)
                Finish(s, delegate
                {
                    points.Ok(now, 86400);
                    if (snapshot.Place == null || snapshot.Place.StationsUrl != found.StationsUrl) { stations = null; stationAt = 0; }
                }, delegate(LiveSnapshot n) { n.Place = found; n.PlaceInfo = n.PlaceInfo.Good(stamp, 86400); });
            else
                Finish(s, delegate { points.Fail(now, throttled, 30); },
                    delegate(LiveSnapshot n) { n.PlaceInfo = n.PlaceInfo.Bad(problem); });
        }

        private void FetchObservation(LiveSettings s, WxPlace p)
        {
            string problem = null;
            bool throttled = false;
            string[] list;
            int start;
            lock (gate) { list = stations; start = stationAt; }
            WxObservation found = null;
            int foundAt = start;
            try
            {
                if (list == null)
                {
                    LiveResponse reply = Fetch(p.StationsUrl, "application/geo+json", 1024 * 1024);
                    if (reply.Status != 200) problem = Problem(reply, "The weather service");
                    else
                    {
                        list = Nws.ParseStations(reply.Body);
                        start = 0; foundAt = 0;
                        if (list.Length == 0) { list = null; problem = "No weather stations near this place."; }
                    }
                }
                for (int attempt = 0; list != null && attempt < Math.Min(3, list.Length) && found == null && !closing; attempt++)
                {
                    int at = (start + attempt) % list.Length;
                    LiveResponse reply = Fetch("https://" + Nws.Host + "/stations/" + list[at] + "/observations/latest", "application/geo+json", 262144);
                    if (reply.Status != 200) { problem = Problem(reply, "The weather service"); continue; }
                    WxObservation obs = Nws.ParseObservation(reply.Body);
                    if (Double.IsNaN(obs.TempC) || (utc() - obs.TimeUtc).TotalHours > 3) { problem = "No recent observation from nearby stations."; continue; }
                    if (obs.Station.Length == 0) obs.Station = list[at];
                    found = obs; foundAt = at; problem = null;
                }
            }
            catch (LiveException error) { problem = error.Message; throttled = error.Throttled; }
            catch (FormatException error) { problem = error.Message; }
            double now = clock();
            DateTime stamp = utc();
            if (found != null)
                Finish(s, delegate { observation.Ok(now, 300); stations = list; stationAt = foundAt; },
                    delegate(LiveSnapshot n) { n.Observation = found; n.ObservationInfo = n.ObservationInfo.Good(stamp, 300); });
            else
            {
                string why = problem ?? "No observation.";
                Finish(s, delegate
                {
                    observation.Fail(now, throttled, 60);
                    stations = list;
                    // Rotate so the next attempt tries the stations that were not reached this time.
                    if (list != null && list.Length > 0) stationAt = (start + Math.Min(3, list.Length)) % list.Length;
                }, delegate(LiveSnapshot n) { n.ObservationInfo = n.ObservationInfo.Bad(why); });
            }
        }

        private void FetchPeriods(LiveSettings s, WxPlace p, bool daily)
        {
            Schedule timer = daily ? forecast : hourly;
            string problem = null;
            bool throttled = false;
            WxPeriod[] found = null;
            try
            {
                LiveResponse reply = Fetch(daily ? p.ForecastUrl : p.HourlyUrl, "application/geo+json", 1024 * 1024);
                if (reply.Status == 200) found = Nws.ParsePeriods(reply.Body, daily ? 14 : 48);
                else problem = Problem(reply, "The weather service");
            }
            catch (LiveException error) { problem = error.Message; throttled = error.Throttled; }
            catch (FormatException error) { problem = error.Message; }
            double now = clock();
            DateTime stamp = utc();
            if (found != null)
                Finish(s, delegate { timer.Ok(now, 1800); }, delegate(LiveSnapshot n)
                {
                    if (daily) { n.Forecast = found; n.ForecastInfo = n.ForecastInfo.Good(stamp, 1800); }
                    else { n.Hourly = found; n.HourlyInfo = n.HourlyInfo.Good(stamp, 1800); }
                });
            else
                Finish(s, delegate { timer.Fail(now, throttled, 60); }, delegate(LiveSnapshot n)
                {
                    if (daily) n.ForecastInfo = n.ForecastInfo.Bad(problem); else n.HourlyInfo = n.HourlyInfo.Bad(problem);
                });
        }

        private void FetchAlerts(LiveSettings s, WxPlace p)
        {
            string problem = null;
            bool throttled = false;
            WxAlert[] found = null;
            try
            {
                LiveResponse reply = Fetch("https://" + Nws.Host + "/alerts/active?point=" + p.Lat.ToString("0.0000", Inv) + "," + p.Lon.ToString("0.0000", Inv),
                    "application/geo+json", 2 * 1024 * 1024);
                if (reply.Status == 200) found = Nws.ParseAlerts(reply.Body);
                else problem = Problem(reply, "The weather service");
            }
            catch (LiveException error) { problem = error.Message; throttled = error.Throttled; }
            catch (FormatException error) { problem = error.Message; }
            double now = clock();
            DateTime stamp = utc();
            if (found != null)
                Finish(s, delegate { alerts.Ok(now, 120); },
                    delegate(LiveSnapshot n) { n.Alerts = found; n.AlertsInfo = n.AlertsInfo.Good(stamp, 120); });
            else
                Finish(s, delegate { alerts.Fail(now, throttled, 30); },
                    delegate(LiveSnapshot n) { n.AlertsInfo = n.AlertsInfo.Bad(problem); });
        }

        private void FetchRadar(LiveSettings s, WxPlace p)
        {
            string station = s.Radar.Length > 0 ? s.Radar : p.RadarStation;
            string address = Nws.RadarUrl(station);
            if (address == null)
            {
                double soon = clock();
                Finish(s, delegate { radar.Fail(soon, false, 600); },
                    delegate(LiveSnapshot n) { n.RadarInfo = n.RadarInfo.Bad("No radar station is known for this place."); });
                return;
            }
            string problem = null, etag;
            bool throttled = false, unchanged = false;
            DateTime? since;
            lock (gate) { etag = radarETag; since = radarModified; }
            RadarLoop found = null;
            LiveResponse reply = null;
            try
            {
                var request = new LiveRequest { Url = new Uri(address), Accept = "image/gif", MaxBytes = 6 * 1024 * 1024 };
                if (snapshot.Radar != null && snapshot.Radar.Station == station) { request.ETag = etag; request.Since = since; }
                reply = transport(request);
                if (reply.Status == 304) unchanged = true;
                else if (reply.Status == 200) found = Nws.DecodeRadar(reply.Body, station, reply.Modified ?? utc());
                else problem = reply.Status == 404 ? "Radar " + station + " was not found." : Problem(reply, "The radar service");
            }
            catch (LiveException error) { problem = error.Message; throttled = error.Throttled; }
            catch (FormatException error) { problem = error.Message; }
            double now = clock();
            DateTime stamp = utc();
            if (found != null || unchanged)
                Finish(s, delegate
                {
                    radar.Ok(now, 300);
                    if (found != null) { radarETag = reply.ETag; radarModified = reply.Modified; }
                }, delegate(LiveSnapshot n)
                {
                    if (found != null) n.Radar = found;
                    n.RadarInfo = n.RadarInfo.Good(stamp, 300);
                });
            else
            {
                bool gone = reply != null && reply.Status == 404;
                Finish(s, delegate { radar.Fail(now, throttled, gone ? 900 : 60); },
                    delegate(LiveSnapshot n) { n.RadarInfo = n.RadarInfo.Bad(problem); });
            }
        }

        // ---- Markets ----

        private void PumpMarkets(LiveSettings s)
        {
            for (int i = 0; i < s.Symbols && !closing; i++)
            {
                string symbol = s.Symbol(i);
                Schedule timer;
                lock (gate) { if (!quotes.TryGetValue(symbol, out timer)) continue; }
                if (!Due(timer)) continue;
                Safely(timer, delegate { FetchQuote(s, symbol, timer); });
                if (politeMs > 0) Thread.Sleep(politeMs);
            }
        }

        private void FetchQuote(LiveSettings s, string symbol, Schedule timer)
        {
            string problem = null;
            bool throttled = false, missing = false;
            Quote found = null;
            try
            {
                LiveResponse reply = Fetch(Yahoo.ChartUrl(symbol), "application/json", 2 * 1024 * 1024, true, LiveHttp.BrowserAgent);
                if (reply.Status == 200 || reply.Status == 404) found = Yahoo.ParseChart(reply.Body, symbol);
                else problem = Problem(reply, "Yahoo Finance");
            }
            catch (QuoteMissing error) { problem = error.Message; missing = true; }
            catch (LiveException error) { problem = error.Message; throttled = error.Throttled; }
            catch (FormatException error) { problem = error.Message; }
            double now = clock();
            DateTime stamp = utc();
            if (found != null)
            {
                int interval = found.Session(stamp) == "OPEN" || found.Crypto ? 30 : 180;
                Finish(s, delegate { timer.Ok(now, interval); }, delegate(LiveSnapshot n)
                {
                    int at = Array.FindIndex(n.Quotes, delegate(QuoteSlot slot) { return slot.Symbol == symbol; });
                    if (at < 0) return;
                    n.Quotes = (QuoteSlot[])n.Quotes.Clone();
                    n.Quotes[at] = new QuoteSlot { Symbol = symbol, Data = found, Info = n.Quotes[at].Info.Good(stamp, interval) };
                });
            }
            else
                Finish(s, delegate { timer.Fail(now, throttled, missing ? 900 : 30); }, delegate(LiveSnapshot n)
                {
                    int at = Array.FindIndex(n.Quotes, delegate(QuoteSlot slot) { return slot.Symbol == symbol; });
                    if (at < 0) return;
                    n.Quotes = (QuoteSlot[])n.Quotes.Clone();
                    n.Quotes[at] = new QuoteSlot { Symbol = symbol, Data = missing ? null : n.Quotes[at].Data, Info = n.Quotes[at].Info.Bad(problem) };
                });
        }

        // One readable summary for the studio.
        internal string Status()
        {
            LiveNeed wanted = LiveNeed.None;
            lock (gate)
            {
                double now = clock();
                if (now - wantWeather <= WantWindow) wanted |= LiveNeed.Weather;
                if (now - wantRadar <= WantWindow) wanted |= LiveNeed.Radar;
                if (now - wantMarkets <= WantWindow) wanted |= LiveNeed.Markets;
            }
            return Describe(snapshot, wanted);
        }

        internal static string Describe(LiveSnapshot s, LiveNeed wanted)
        {
            if (wanted == LiveNeed.None) return "Live data is requested only while a weather or market widget or design is on the panel.";
            var text = new StringBuilder();
            DateTime now = s.Clock;
            if ((wanted & (LiveNeed.Weather | LiveNeed.Radar)) != 0)
            {
                if (!s.HasPlace) text.Append("Weather: enter a place (ZIP, City, ST or latitude,longitude). ");
                else if (s.Place == null) text.Append(s.PlaceInfo.Problem != null ? "Weather offline: " + s.PlaceInfo.Problem + " " : "Weather: finding " + s.Settings.Place + "... ");
                else
                {
                    text.Append("Weather: ").Append(s.Place.Label);
                    if (s.Observation != null) text.Append(" (").Append(s.Observation.Station).Append(")");
                    text.Append(" ").Append(StateWord(s.ObservationInfo.StateAt(now), s.ObservationInfo)).Append(". ");
                }
                if ((wanted & LiveNeed.Radar) != 0 && s.HasPlace)
                    text.Append("Radar").Append(s.Radar != null ? " " + s.Radar.Station : "").Append(" ").Append(StateWord(s.RadarInfo.StateAt(now), s.RadarInfo)).Append(". ");
            }
            if ((wanted & LiveNeed.Markets) != 0)
            {
                if (s.Settings.Symbols == 0) text.Append("Markets: add at least one symbol. ");
                else
                {
                    int live = 0;
                    string why = null;
                    foreach (QuoteSlot slot in s.Quotes)
                    {
                        LiveState state = slot.Info.StateAt(now);
                        if (state == LiveState.Live) live++;
                        if (state == LiveState.Offline) why = slot.Info.Problem;
                    }
                    text.Append("Markets: ").Append(live).Append(" of ").Append(s.Quotes.Length).Append(" symbols live");
                    if (why != null) text.Append(" (").Append(why.TrimEnd('.')).Append(")");
                    text.Append(". ");
                }
            }
            return text.ToString().Trim();
        }

        private static string StateWord(LiveState state, FeedInfo info)
        {
            switch (state)
            {
                case LiveState.Live: return "live";
                case LiveState.Stale: return "stale" + (info.Problem != null ? " (" + info.Problem.TrimEnd('.') + ")" : "");
                case LiveState.Offline: return "offline (" + (info.Problem ?? "no data").TrimEnd('.') + ")";
                default: return "loading";
            }
        }

        public void Dispose()
        {
            lock (gate) { closing = true; }
            wake.Set();
            if (background) LiveHttp.Cancel();
            if (thread != null) thread.Join(3000);
            wake.Dispose();
        }
    }
}
