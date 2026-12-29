using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;

namespace Visionright
{
    internal static class LiveTests
    {
        internal static void Run()
        {
            TelemetryDashboard.CheckLive();
        }
    }

    internal sealed partial class TelemetryDashboard
    {
        private static void Need(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Live data: " + message);
        }

        // Scripted network: answers from the fixtures, counts requests, and lets a test break one source at a time.
        private sealed class Script
        {
            internal readonly List<string> Urls = new List<string>();
            internal Func<LiveRequest, LiveResponse> Override;
            internal LiveResponse Answer(LiveRequest request)
            {
                Urls.Add(request.Url.AbsoluteUri);
                LiveResponse custom = Override == null ? null : Override(request);
                return custom ?? LiveFixtures.Respond(request);
            }
            internal int Count(string part)
            {
                int n = 0;
                foreach (string url in Urls) if (url.Contains(part)) n++;
                return n;
            }
        }

        internal static void CheckLive()
        {
            CheckLiveParsers();
            CheckLiveService();
            CheckLiveSettings();
            CheckLiveBlocks();
            CheckLiveDesigns();
        }

        // ---- Parsers ----

        private static void CheckLiveParsers()
        {
            double lat, lon;
            string label;
            Need(Nws.TryCoordinates("40.7128,-74.0060", out lat, out lon) && lat == 40.7128 && lon == -74.006 &&
                Nws.TryCoordinates("  40.7 -74.0 ", out lat, out lon) && !Nws.TryCoordinates("91,0", out lat, out lon) &&
                !Nws.TryCoordinates("40.7,-181", out lat, out lon) && !Nws.TryCoordinates("Seattle", out lat, out lon) && !Nws.TryCoordinates("", out lat, out lon),
                "coordinates are accepted only when they are real latitude and longitude");
            Need(Nws.TryLocation("https://forecast.weather.gov/MapClick.php?CityName=Beverly+Hills&state=CA&site=LOX&lat=34.0995&lon=-118.414", out lat, out lon, out label) &&
                lat == 34.0995 && lon == -118.414 && label == "Beverly Hills, CA" &&
                Nws.TryLocation("/MapClick.php?CityName=Seattle&state=WA&textField1=47.6218&textField2=-122.35&e=1", out lat, out lon, out label) && lon == -122.35 && label == "Seattle, WA" &&
                !Nws.TryLocation("https://example.org/MapClick.php?lat=1&lon=2", out lat, out lon, out label) &&
                !Nws.TryLocation("https://forecast.weather.gov/MapClick.php?site=LOX", out lat, out lon, out label) && !Nws.TryLocation(null, out lat, out lon, out label),
                "a weather.gov redirect carries the place; other hosts and missing coordinates are refused");

            WxPlace place = Nws.ParsePoint(Encoding.UTF8.GetBytes(LiveFixtures.Points), 40.7198, -73.993);
            Need(place.Label == "New York, NY" && place.RadarStation == "KDIX" && place.Office == "OKX" && Nws.IsNwsUrl(place.ForecastUrl), "grid point parsed");
            ExpectFormat(delegate { Nws.ParsePoint(Encoding.UTF8.GetBytes(LiveFixtures.Points.Replace("api.weather.gov/gridpoints/OKX/34,42/forecast\"", "evil.example/forecast\"")), 1, 2); },
                "forecast addresses outside api.weather.gov are rejected");
            ExpectFormat(delegate { Nws.ParsePoint(Encoding.UTF8.GetBytes("<html>down for maintenance</html>"), 1, 2); }, "an HTML error page is not a point");
            string[] stations = Nws.ParseStations(Encoding.UTF8.GetBytes(LiveFixtures.Stations));
            Need(stations.Length == 2 && stations[0] == "KNYC" && stations[1] == "KLGA", "station ids are validated");

            WxObservation o = Nws.ParseObservation(Encoding.UTF8.GetBytes(LiveFixtures.Observation));
            Need(o.TempC == 8.9 && o.FeelsC == 6.4 && Math.Abs(o.WindKph - 16.56) < 1e-9 && Math.Abs(o.GustKph - 46.44) < 1e-9 && o.Humidity > 73 && o.PressurePa == 99870 &&
                o.TimeUtc == new DateTime(2026, 11, 27, 19, 18, 0) && o.Station == "KNYC" && o.Text == "Cloudy", "observation parsed");
            WxObservation fahrenheit = Nws.ParseObservation(Encoding.UTF8.GetBytes("{\"properties\":{\"temperature\":{\"unitCode\":\"wmoUnit:degF\",\"value\":50},\"windSpeed\":{\"unitCode\":\"wmoUnit:m_s-1\",\"value\":10}}}"));
            Need(Math.Abs(fahrenheit.TempC - 10) < 1e-9 && Math.Abs(fahrenheit.WindKph - 36) < 1e-9 && Double.IsNaN(fahrenheit.GustKph) && Double.IsNaN(fahrenheit.FeelsC),
                "units convert and a missing value is NaN, never zero");

            WxPeriod[] week = Nws.ParsePeriods(Encoding.UTF8.GetBytes(LiveFixtures.Forecast()), 14);
            Need(week.Length == 14 && week[0].TempF == 55 && week[0].Pop == 74 && Double.IsNaN(week[2].Pop) && week[0].WindMph == 15 &&
                week[0].Day && !week[1].Day && week[0].Start.Offset == TimeSpan.FromHours(-5), "daily periods parsed");
            Need(Nws.WindMph("5 to 15 mph") == 15 && Nws.WindMph("10 mph") == 10 && Math.Abs(Nws.WindMph("16 km/h") - 9.94) < .01 && Double.IsNaN(Nws.WindMph("")), "wind text parsed");
            WxDay[] days = Nws.Days(week);
            Need(days.Length == 7 && days[0].Label == "TODAY" && days[0].HighF == 55 && days[0].LowF == 43 && days[1].Label == "SAT" && days[1].Date == new DateTime(2026, 11, 28),
                "day and night periods fold into one entry per date");
            Need(days[1].Pop == 5 && Double.IsNaN(days[2].Pop) && days[3].Pop == 5,
                "one missing half-day must not erase the other rain chance or turn two missing readings into zero");
            Need(Nws.Days(null).Length == 0, "no forecast, no days");
            WxPeriod[] night = Nws.ParsePeriods(Encoding.UTF8.GetBytes("{\"properties\":{\"periods\":[{\"startTime\":\"2026-11-28T02:00:00-05:00\",\"endTime\":\"2026-11-28T06:00:00-05:00\",\"isDaytime\":false,\"temperature\":30,\"temperatureUnit\":\"F\"}," +
                "{\"startTime\":\"2026-11-28T06:00:00-05:00\",\"endTime\":\"2026-11-28T18:00:00-05:00\",\"isDaytime\":true,\"temperature\":44,\"temperatureUnit\":\"F\"}]}}"), 14);
            WxDay[] early = Nws.Days(night);
            Need(early.Length == 1 && early[0].HighF == 44 && early[0].LowF == 30, "an overnight period opening the forecast joins the same date");
            ExpectFormat(delegate { Nws.ParsePeriods(Encoding.UTF8.GetBytes("{\"properties\":{\"periods\":[]}}"), 14); }, "an empty forecast is a failure, not a blank week");

            WxAlert[] alerts = Nws.ParseAlerts(Encoding.UTF8.GetBytes(LiveFixtures.Alerts));
            Need(alerts.Length == 2 && alerts[0].Event == "Flood Watch" && alerts[0].Rank == 3 && alerts[1].Event == "Wind Advisory" && alerts[0].Ends.HasValue,
                "alerts are sorted by severity and test messages are dropped");
            Need(Nws.ParseAlerts(Encoding.UTF8.GetBytes(LiveFixtures.NoAlerts)).Length == 0, "no alerts is a valid answer");

            Quote q = Yahoo.ParseChart(Encoding.UTF8.GetBytes(LiveFixtures.ChartFor("AAPL")), "AAPL");
            Need(q.Symbol == "AAPL" && q.Name == "Apple Inc." && q.Price == 358.54 && q.PreviousClose == 355.58 && Math.Abs(q.Percent - 0.8324) < .001 && q.Series.Length > 50 &&
                q.Series.Length == q.Times.Length && q.Session(LiveFixtures.Now) == "OPEN" && q.Session(LiveFixtures.Now.AddHours(8)) != "OPEN" && !q.Crypto, "equity chart parsed");
            for (int i = 1; i < q.Times.Length; i++) Need(q.Times[i] > q.Times[i - 1], "chart times increase");
            Quote coin = Yahoo.ParseChart(Encoding.UTF8.GetBytes(LiveFixtures.ChartFor("BTC-USD")), "BTC-USD");
            Need(coin.Crypto && coin.Session(LiveFixtures.Now) == "OPEN" && coin.Session(LiveFixtures.Now.AddHours(30)) == "CLOSED", "crypto trades around the clock");
            try { Yahoo.ParseChart(Encoding.UTF8.GetBytes(LiveFixtures.MissingSymbol), "NOPE"); Need(false, "an unknown symbol fails"); }
            catch (QuoteMissing error) { Need(error.Message.Contains("No data found"), "Yahoo's reason is kept"); }
            ExpectFormat(delegate { Yahoo.ParseChart(Encoding.UTF8.GetBytes("{\"chart\":{\"result\":[{\"meta\":{}}]}}"), "X"); }, "a chart without a price is rejected");
            ExpectFormat(delegate { Yahoo.ParseChart(Encoding.UTF8.GetBytes("Too Many Requests"), "X"); }, "a plain-text answer is rejected");
            Quote sparse = Yahoo.ParseChart(Encoding.UTF8.GetBytes("{\"chart\":{\"result\":[{\"meta\":{\"regularMarketPrice\":10.5},\"timestamp\":[100,200],\"indicators\":{\"quote\":[{\"close\":[null,10.4]}]}}]}}"), "X");
            Need(sparse.Series.Length == 1 && sparse.PreviousClose == 10.4 && sparse.Session(LiveFixtures.Now) == "", "a sparse chart still yields a quote");
            Need(Yahoo.ChartUrl("^GSPC").Contains("%5EGSPC") && Yahoo.ChartUrl("EURUSD=X").Contains("EURUSD%3DX"), "symbols are escaped in the request");

            byte[] gif = LiveFixtures.RadarGif(5);
            RadarLoop loop = Nws.DecodeRadar(gif, "KDIX", LiveFixtures.Now);
            Need(loop.Frames.Length == 5 && loop.Width == 600 && loop.Height == 550 - Nws.RadarTrimTop - Nws.RadarTrimBottom && loop.Frames[0].Length == loop.Width * loop.Height &&
                loop.Coverage[0] > 3 && loop.Coverage[0] < 80, "a RIDGE style GIF decodes to cropped frames with a coverage figure (" + loop.Frames.Length + " frames, " + loop.Width + "x" + loop.Height + ", " + loop.Coverage[0].ToString("0.0", Inv) + "%)");
            Need(Nws.IsEcho(unchecked((int)0xFF00C800)) && Nws.IsEcho(unchecked((int)0xFFFFE600)) && Nws.IsEcho(unchecked((int)0xFF6478C8)) && !Nws.IsEcho(unchecked((int)0xFFFFFFFF)) &&
                !Nws.IsEcho(unchecked((int)0xFF000000)) && !Nws.IsEcho(unchecked((int)0xFFC4E8F2)) && !Nws.IsEcho(unchecked((int)0xFF961414)), "weather returns are told from the map");
            Need(Noir(unchecked((int)0xFF00C800)) == unchecked((int)0xFF00C800) && (Noir(unchecked((int)0xFFFFFFFF)) & 255) < 40 && ((Noir(unchecked((int)0xFF000000)) >> 8) & 255) > 120,
                "the dark map keeps weather colors and inverts the base");
            ExpectFormat(delegate { Nws.DecodeRadar(new byte[] { 1, 2, 3, 4 }, "KDIX", LiveFixtures.Now); }, "garbage is not a radar image");
            Need(Nws.RadarUrl("kokx") == "https://radar.weather.gov/ridge/standard/KOKX_loop.gif" && Nws.RadarUrl("../x") == null && Nws.RadarUrl("") == null, "radar addresses are built from validated names");

            var info = new FeedInfo(LiveFixtures.Now, null, 60);
            Need(info.StateAt(LiveFixtures.Now.AddSeconds(200)) == LiveState.Live && info.StateAt(LiveFixtures.Now.AddSeconds(300)) == LiveState.Stale &&
                FeedInfo.None.StateAt(LiveFixtures.Now) == LiveState.Waiting && FeedInfo.None.Bad("x").StateAt(LiveFixtures.Now) == LiveState.Offline &&
                info.Age(LiveFixtures.Now.AddMinutes(12)) == "12 MIN", "a source goes stale after three missed refreshes");
        }

        private static void ExpectFormat(Action action, string message)
        {
            try { action(); }
            catch (FormatException) { return; }
            throw new InvalidOperationException("Live data: " + message);
        }

        // ---- The polling service ----

        private static void CheckLiveService()
        {
            var script = new Script();
            double now = 1000;
            var data = new LiveData(script.Answer, delegate { return now; }, delegate { return LiveFixtures.Now.AddSeconds(now - 1000); });
            LiveSettings settings = LiveFixtures.Settings();
            data.Configure(settings);
            data.Pump();
            Need(script.Urls.Count == 0 && data.Current.Observation == null, "nothing is requested until a frame asks for it");
            data.Want(LiveNeed.Weather | LiveNeed.Radar | LiveNeed.Markets);
            data.Pump();
            LiveSnapshot s = data.Current;
            Need(s.Place != null && s.Place.Label == "New York, NY" && s.Observation != null && s.Observation.Station == "KNYC" && s.Forecast.Length == 14 && s.Hourly.Length == 48 &&
                s.Alerts.Length == 2 && s.Radar != null && s.Radar.Station == "KDIX" && s.Quotes.Length == 6 && s.Quotes[0].Data != null && s.Quotes[5].Data != null &&
                s.Quotes[0].Data.Price == 7297.49, "one pump fills weather, radar and markets");
            Need(script.Count("zipcity.php") == 1 && script.Count("/points/") == 1 && script.Count("_loop.gif") == 1 && script.Count("finance.yahoo.com") == 6, "each source is asked once");
            int requests = script.Urls.Count;
            now += 10; data.Want(LiveNeed.Weather | LiveNeed.Radar | LiveNeed.Markets); data.Pump();
            Need(script.Urls.Count == requests, "a source is not asked again before it is due");
            now += 25; data.Want(LiveNeed.Weather | LiveNeed.Radar | LiveNeed.Markets); data.Pump();
            Need(script.Count("finance.yahoo.com") == 12 && script.Count("/alerts/") == 1 && script.Count("/34,42/forecast") == 2, "markets refresh every thirty seconds while trading; forecasts wait");
            now += 100; data.Want(LiveNeed.Weather | LiveNeed.Radar | LiveNeed.Markets); data.Pump();
            Need(script.Count("/alerts/") == 2, "alerts refresh every two minutes");
            now += 200; data.Want(LiveNeed.Weather | LiveNeed.Radar | LiveNeed.Markets); data.Pump();
            Need(script.Count("/observations/latest") >= 2 && script.Count("_loop.gif") == 2, "observations and radar refresh every five minutes");

            // A conditional request that finds nothing new keeps the picture and still counts as fresh.
            RadarLoop before = data.Current.Radar;
            script.Override = delegate(LiveRequest r) { return r.Url.AbsoluteUri.EndsWith("_loop.gif", StringComparison.Ordinal) ? new LiveResponse { Status = 304 } : null; };
            now += 310; data.Want(LiveNeed.Radar); data.Pump();
            Need(ReferenceEquals(data.Current.Radar, before) && data.Current.RadarInfo.StateAt(LiveFixtures.Now.AddSeconds(now - 1000)) == LiveState.Live, "304 keeps the loop");
            script.Override = null;

            // Demand driven: with nothing asking, nothing is fetched.
            now += 600;
            int idle = script.Urls.Count;
            data.Pump();
            Need(script.Urls.Count == idle, "polling stops when no frame wants the data");

            // A failing source keeps its last good value, backs off, and is called stale, not blank.
            Quote kept = data.Current.Quotes[4].Data;
            script.Override = delegate(LiveRequest r) { if (r.Url.AbsoluteUri.Contains("finance.yahoo.com")) throw new LiveException("No connection."); return null; };
            data.Want(LiveNeed.Markets); data.Pump();
            int failed = script.Count("finance.yahoo.com");
            Need(ReferenceEquals(data.Current.Quotes[4].Data, kept) && data.Current.Quotes[4].Info.Problem == "No connection.", "the last quote survives a failed refresh");
            data.Pump();
            Need(script.Count("finance.yahoo.com") == failed, "a failed source is not hammered");
            now += 16; data.Want(LiveNeed.Markets); data.Pump();
            Need(script.Count("finance.yahoo.com") == failed, "a failed quote waits at least thirty seconds");
            now += 16; data.Want(LiveNeed.Markets); data.Pump();
            int second = script.Count("finance.yahoo.com");
            Need(second > failed, "it is retried after the first back-off");
            now += 20; data.Want(LiveNeed.Markets); data.Pump();
            Need(script.Count("finance.yahoo.com") == second, "and keeps backing off while it keeps failing");
            now += 200; data.Want(LiveNeed.Markets); data.Pump();
            Need(data.Current.Quotes[4].Info.StateAt(LiveFixtures.Now.AddSeconds(now - 1000)) == LiveState.Stale, "old data is marked stale");

            // Rate limiting waits at least two minutes.
            script.Override = delegate(LiveRequest r) { if (r.Url.AbsoluteUri.Contains("finance.yahoo.com")) throw new LiveException("Rate limited.", true); return null; };
            now += 400; data.Want(LiveNeed.Markets); data.Pump();
            int limited = script.Count("finance.yahoo.com");
            now += 100; data.Want(LiveNeed.Markets); data.Pump();
            Need(script.Count("finance.yahoo.com") == limited, "a throttled source waits two minutes");
            script.Override = null;

            // Settings changes: same settings change nothing; a new place starts over without touching the quotes.
            now += 1000; data.Want(LiveNeed.Weather | LiveNeed.Radar | LiveNeed.Markets); data.Pump();
            Quote quote = data.Current.Quotes[0].Data;
            data.Configure(LiveFixtures.Settings());
            Need(ReferenceEquals(data.Current.Quotes[0].Data, quote) && data.Current.Observation != null, "identical settings are not a change");
            data.Configure(new LiveSettings("40.7,-74.0", "KOKX", true, settings.Watchlist));
            Need(data.Current.Place == null && data.Current.Observation == null && data.Current.Radar == null && ReferenceEquals(data.Current.Quotes[0].Data, quote) &&
                data.Current.Settings.Metric, "a new place clears the weather and keeps the market data");
            int zip = script.Count("zipcity.php");
            data.Want(LiveNeed.Weather | LiveNeed.Radar); data.Pump();
            Need(script.Count("zipcity.php") == zip && data.Current.Place != null && data.Current.Radar != null && data.Current.Radar.Station == "KOKX",
                "coordinates need no lookup and a chosen radar site overrides the automatic one");

            // Symbols: a missing one is reported, not retried every cycle.
            data.Configure(new LiveSettings("40.7,-74.0", "KOKX", true, new[] { "AAPL", "ZZZZ" }));
            Need(data.Current.Quotes.Length == 2 && data.Current.Quotes[0].Data != null, "existing symbols keep their data when the list changes");
            now += 1000; data.Want(LiveNeed.Markets); data.Pump();
            Need(data.Current.Quotes[1].Data == null && data.Current.Quotes[1].Info.Problem.Contains("No data found") && data.Current.Quotes[1].Info.StateAt(LiveFixtures.Now.AddSeconds(now - 1000)) == LiveState.Offline,
                "an unknown symbol is reported as offline with Yahoo's reason");

            // Places that cannot be resolved say so.
            var lost = new LiveData(delegate(LiveRequest r) { return new LiveResponse { Status = 200, Body = Encoding.UTF8.GetBytes("<html>choose a city</html>") }; },
                delegate { return now; }, delegate { return LiveFixtures.Now; });
            lost.Configure(new LiveSettings("Springfield", "", false, new string[0]));
            lost.Want(LiveNeed.Weather); lost.Pump();
            Need(lost.Current.Place == null && lost.Current.PlaceInfo.Problem.StartsWith("Place not found", StringComparison.Ordinal) &&
                LiveData.Describe(lost.Current, LiveNeed.Weather).Contains("Place not found"), "an unknown place is reported");
            Need(LiveData.Describe(LiveSnapshot.Empty, LiveNeed.None).Contains("only while") && LiveData.Describe(LiveSnapshot.Empty, LiveNeed.Weather).Contains("enter a place"), "the studio note explains idle and unconfigured states");
            lost.Dispose();
            data.Dispose();
            // Offline from the start: nothing is invented.
            var dead = new LiveData(delegate(LiveRequest r) { throw new LiveException("No connection."); }, delegate { return now; }, delegate { return LiveFixtures.Now; });
            dead.Configure(LiveFixtures.Settings());
            dead.Want(LiveNeed.Weather | LiveNeed.Markets); dead.Pump();
            Need(dead.Current.Observation == null && dead.Current.Quotes[0].Data == null && dead.Current.PlaceInfo.Problem == "No connection." &&
                dead.Current.Quotes[0].Info.StateAt(LiveFixtures.Now) == LiveState.Offline, "with no network every source reports offline");
            dead.Dispose();

            // Nearby stations that report no temperature are skipped in turn, not retried forever.
            var rotate = new Script();
            rotate.Override = delegate(LiveRequest r)
            {
                string address = r.Url.AbsoluteUri;
                if (address.EndsWith("/stations", StringComparison.Ordinal))
                    return new LiveResponse { Status = 200, Body = Encoding.UTF8.GetBytes("{\"features\":[" +
                        "{\"properties\":{\"stationIdentifier\":\"KAAA\"}},{\"properties\":{\"stationIdentifier\":\"KBBB\"}},{\"properties\":{\"stationIdentifier\":\"KCCC\"}}," +
                        "{\"properties\":{\"stationIdentifier\":\"KDDD\"}},{\"properties\":{\"stationIdentifier\":\"KEEE\"}}]}") };
                if (address.EndsWith("/observations/latest", StringComparison.Ordinal))
                    return new LiveResponse { Status = 200, Body = Encoding.UTF8.GetBytes(address.Contains("/KDDD/") ? LiveFixtures.Observation :
                        "{\"properties\":{\"stationId\":\"X\",\"timestamp\":\"2026-11-27T19:00:00+00:00\"}}") };
                return null;
            };
            double later = 1000;
            var rotating = new LiveData(rotate.Answer, delegate { return later; }, delegate { return LiveFixtures.Now.AddSeconds(later - 1000); });
            rotating.Configure(new LiveSettings("40.7,-74.0", "", false, new string[0]));
            rotating.Want(LiveNeed.Weather); rotating.Pump();
            Need(rotating.Current.Observation == null && rotating.Current.ObservationInfo.Problem != null && rotate.Count("/observations/latest") == 3, "three silent stations leave the observation unavailable");
            later += 61; rotating.Want(LiveNeed.Weather); rotating.Pump();
            Need(rotating.Current.Observation != null && rotate.Count("/observations/latest") == 4, "the next attempt moves on to the stations not yet tried");
            rotating.Dispose();
        }

        // ---- Settings, editor and deck ----

        private static void CheckLiveSettings()
        {
            var live = new LiveSettings("  Beverly   Hills, CA ", "kokx", true, new[] { "aapl", "^gspc", "bad sym", "AAPL", "brk-b", "eurusd=x", "btc-usd", "nvda", "extra" });
            Need(live.Place == "Beverly Hills, CA" && live.Radar == "KOKX" && live.Metric && live.WatchlistText == "AAPL, ^GSPC, BRK-B, EURUSD=X, BTC-USD, NVDA",
                "place, radar site and symbols are cleaned, de-duplicated and limited to six");
            Need(LiveSettings.CleanRadar("xx") == "" && LiveSettings.CleanRadar("bad station!") == "" && LiveSettings.CleanRadar(" conus ") == "CONUS" && LiveSettings.CleanRadar("Auto") == "" &&
                LiveSettings.CleanSymbol("^GSPC") == "^GSPC" && LiveSettings.CleanSymbol("A^B") == null && LiveSettings.CleanSymbol("-X") == null && LiveSettings.CleanSymbol(new string('A', 16)) == null,
                "radar sites and symbols accept only safe characters");
            Need(LiveSettings.CleanPlace(new string('x', 200)).Length == LiveSettings.PlaceLimit && LiveSettings.CleanPlace("a\r\nb") == "ab", "a place is one short line");

            var saved = new CaptureOptions { Live = live };
            CaptureOptions loaded = SettingsStore.Parse(SettingsStore.Format(saved), new CaptureOptions());
            Need(loaded.Live.Same(live), "live data settings round-trip");
            Need(Array.Exists(SettingsStore.Format(new CaptureOptions { Live = new LiveSettings("a\r\nMode=1", "", false, null) }), line => line == "LivePlace=aMode=1"),
                "a saved place cannot inject extra settings lines");
            CaptureOptions untouched = SettingsStore.Parse(new[] { "LivePlace=" + new string('x', 80), "LiveRadar=bad radar!", "LiveUnits=martian", "LiveWatchlist=" }, new CaptureOptions());
            Need(untouched.Live.Place == "" && untouched.Live.Radar == "" && !untouched.Live.Metric && untouched.Live.Symbols == 0, "bad values keep the defaults and an empty watchlist stays empty");
            Need(SettingsStore.Parse(new string[0], new CaptureOptions()).Live.Same(LiveSettings.Default) && LiveSettings.Default.Symbols == 6, "older settings files get the default watchlist and no place");

            Need(ValidLayout("wx-now,wx-radar,mk-1,mk-board,cpu,gpu") && ValidLayout("mk-6") && !ValidLayout("wx-now,wx-radar,mk-1,mk-board,cpu,gpu,ram") &&
                !ValidLayout("wx-now,wx-now") && !ValidLayout("wx-nope") && ValidLayout(DefaultLayout), "layouts mix PC and live blocks up to six");
            Need(BlockId(BlockCode("mk-3")) == "mk-3" && IsLive(BlockCode("wx-radar")) && !IsLive(BlockCode("cpu")) && BlockName(BlockCode("mk-2"), live) == "Quote 2 (^GSPC)" &&
                BlockName(BlockCode("mk-6"), live) == "Quote 6 (NVDA)" && BlockName(BlockCode("mk-6"), new LiveSettings("", "", false, new[] { "X" })) == "Quote 6 (empty)", "block names follow the watchlist");
            Need(NeedsOf("cpu,gpu", 10) == LiveNeed.None && NeedsOf("wx-radar,cpu", 10) == (LiveNeed.Radar | LiveNeed.Weather) && NeedsOf("mk-1", 10) == LiveNeed.Markets &&
                NeedsOf("cpu", 58) == (LiveNeed.Weather | LiveNeed.Radar) && NeedsOf("cpu", 61) == LiveNeed.Markets && NeedsOf("wx-now", 63) == LiveNeed.Weather, "the layout and design decide which sources are polled");
            foreach (int design in new[] { 66, 67, 68 })
                Need(!LiveDesign(design) && NeedsOf(DefaultLayout, design) == LiveNeed.None &&
                    NeedsOf("wx-wind,mk-1", design) == (LiveNeed.Weather | LiveNeed.Markets),
                    "a bold layout only polls for the blocks the user added");

            using (var editor = new DashboardEditor())
            {
                int changes = 0;
                editor.Changed += delegate { changes++; };
                editor.LiveValue = live;
                Need(editor.LiveValue.Same(live) && changes == 0, "loading live settings applies them without a change event");
                editor.LoadLayout("wx-now,mk-2,cpu");
                Need(editor.LayoutValue == "wx-now,mk-2,cpu", "live blocks load into the panel list");
                foreach (int id in new[] { 65, 66, 67, 68 })
                {
                    var savedDesign = new CaptureOptions { DashboardTheme = id, DashboardLayout = editor.LayoutValue };
                    var restored = SettingsStore.Parse(SettingsStore.Format(savedDesign), new CaptureOptions());
                    editor.Theme = restored.DashboardTheme;
                    Need(editor.Theme == id && restored.DashboardLayout == editor.LayoutValue,
                        "the last live design and each new design reopen in Studio without changing block order");
                }
            }

            // Deck tiles can show a live reading, restored by id like any other statistic.
            var deck = LinkDeck.Empty.SetStat(0, "", "wx-temp", Color.Navy).SetStat(1, "", "mk-2", Color.Teal).SetStat(2, "CPU", "cpu", Color.Maroon);
            CaptureOptions again = SettingsStore.Parse(SettingsStore.Format(new CaptureOptions { Deck = deck }), new CaptureOptions());
            Need(again.Deck[0].IsStat && StatIds[again.Deck[0].MetricIndex] == "wx-temp" && StatIds[again.Deck[1].MetricIndex] == "mk-2" && MetricIds[again.Deck[2].MetricIndex] == "cpu" &&
                DeckNeeds(again.Deck) == (LiveNeed.Weather | LiveNeed.Markets) && DeckNeeds(LinkDeck.Empty.SetStat(0, "", "gpu", Color.Navy)) == LiveNeed.None, "deck tiles keep live statistics and only poll what they use");
            ExpectFormat(delegate { LinkDeck.Empty.SetStat(0, "", "wx-nope", Color.Navy); }, "an unknown deck statistic is refused");
            using (var editor = new DeckEditor())
            {
                editor.SetDeck(again.Deck);
                Need(editor.Deck[1].MetricIndex == MetricIds.Length + DeckWeatherStats + 1 && StatPickerName(editor.Deck[0].MetricIndex) == "Weather  /  Temperature" && StatPickerName(editor.Deck[1].MetricIndex).StartsWith("Market  /  ", StringComparison.Ordinal) &&
                    StatPickerName(MetricIds.Length + DeckRadarStat) == "Weather  /  Live radar",
                    "the deck picker groups weather and market statistics");
            }
        }

        // ---- Blocks as meters and deck readings ----

        private static void CheckLiveBlocks()
        {
            LiveSnapshot live = LiveFixtures.Loaded();
            Meter now = LiveMeter(LiveBase + 0, 1, live);
            Need(now.Ready && now.Value == "48" && now.Unit == "\u00B0F" && now.Detail.StartsWith("Cloudy", StringComparison.Ordinal) && now.Runs.Count == 1 && now.Peak > 0, "weather now becomes a temperature meter with a trace");
            Meter rain = LiveMeter(LiveBase + 1, 2, live);
            Need(rain.Ready && rain.Value == "74" && rain.Unit == "%" && rain.Level > .7f && rain.High, "the hourly block reports the best chance of rain");
            Meter outlook = LiveMeter(LiveBase + 2, 3, live);
            Need(outlook.Ready && outlook.Value == "55" && outlook.Runs.Count == 1 && outlook.Detail.Contains("Low 43"), "the forecast block reports today's high");
            Meter radar = LiveMeter(LiveBase + 3, 4, live);
            Need(radar.Ready && radar.Unit == "%" && radar.Runs.Count == 1 && radar.Detail.Contains("KDIX"), "radar becomes an echo coverage meter");
            Meter alert = LiveMeter(LiveBase + 4, 5, live);
            Need(alert.Ready && alert.Value == "2" && alert.Detail == "Flood Watch" && alert.High, "alerts become a count with the worst one named");
            Meter wind = LiveMeter(LiveBase + 5, 6, live);
            Need(wind.Ready && wind.Value == "10" && wind.Unit == "mph" && wind.Detail.StartsWith("WSW", StringComparison.Ordinal), "wind is converted to miles per hour");
            Meter metric = LiveMeter(LiveBase + 5, 6, LiveFixtures.Loaded(true));
            Need(metric.Value == "17" && metric.Unit == "km/h" && LiveMeter(LiveBase + 0, 1, LiveFixtures.Loaded(true)).Value == "9", "metric units convert everywhere");
            WxObservation calm = new WxObservation { WindKph = 5.4 };
            Need(WindText(live.Observation, false) == "WSW 10 mph" && WindText(live.Observation, true) == "WSW 17 km/h" && WindText(calm, false) == "3 mph" &&
                WindText(new WxObservation(), false) == "--", "the wind fact always carries its unit, with or without a direction");
            Meter quote = LiveMeter(LiveBase + 10, 7, live);
            Need(quote.Ready && quote.Value == "358.54" && quote.Short == "AAPL" && quote.Name == "Apple Inc." && quote.Detail.StartsWith("+0.83%", StringComparison.Ordinal) && quote.Runs.Count >= 1 && !quote.High,
                "a quote block shows price, change and trace");
            Need(LiveMeter(LiveBase + 6, 8, live).Value == "7,297.49" && LiveMeter(LiveBase + 11, 8, live).High, "large prices keep their separators and big moves are flagged");
            Meter board = LiveMeter(LiveBase + 12, 9, live);
            Need(board.Ready && board.Value == "3 / 6" && board.Detail.Contains("^GSPC"), "the board counts advancers");
            for (int k = 0; k < LiveIds.Length; k++)
            {
                Meter lone = LiveMeter(LiveBase + k, 1, LiveSnapshot.Empty);
                Need(!lone.Ready && lone.Value == "--" && lone.Detail.Length > 0 && lone.Name.Length > 0, "an unconfigured live block says what is missing: " + LiveIds[k]);
            }
            Need(LiveMeter(LiveBase, 1, LiveSnapshot.Empty).Detail == "Set a place" && LiveMeter(LiveBase + 6, 1, LiveSnapshot.Empty).Detail == "Add a symbol", "waiting states name the missing setting");
            Meter late = LiveMeter(LiveBase + 10, 1, WithClock(live, LiveFixtures.Now.AddHours(6)));
            Need(!quote.Stale && late.Ready && late.Stale && late.Value == "358.54", "stale quotes are flagged but still show their last price");
            LiveSnapshot sparse = Awkward(live);
            Need(!LiveMeter(LiveBase + 1, 1, sparse).Ready && !LiveMeter(LiveBase + 2, 1, sparse).Ready &&
                !LiveMeter(LiveBase + 5, 1, sparse).Ready, "missing rain, forecast and wind data do not light a meter");
            Meter flat = LiveMeter(LiveBase + 12, 1, sparse);
            Need(flat.Ready && flat.Value == "0 / 2", "flat quotes are valid, and symbols without a percentage are not counted");
            sparse.Hourly[3].Pop = 0;
            Meter dry = LiveMeter(LiveBase + 1, 1, sparse);
            Need(dry.Ready && dry.Value == "0" && dry.Runs.Count == 1 && dry.Runs[0].Length == 1,
                "the known zero is kept and absent rain samples leave gaps");

            string[] readings, waiting;
            using (var dash = new TelemetryDashboard())
            {
                readings = dash.DeckReadings(live);
                waiting = dash.DeckReadings(LiveSnapshot.Empty);
            }
            Need(readings.Length == StatIds.Length && readings[MetricIds.Length] == "48 \u00B0F" && readings[MetricIds.Length + 1] == "Cloudy" && readings[MetricIds.Length + 2] == "WSW 10 mph" &&
                readings[MetricIds.Length + 3] == "H 55\u00B0  L 43\u00B0" && readings[MetricIds.Length + 4] == "74%" && readings[MetricIds.Length + 5] == "Flood Watch" &&
                readings[MetricIds.Length + DeckRadarStat].StartsWith("KDIX  ", StringComparison.Ordinal) && readings[MetricIds.Length + DeckRadarStat].EndsWith("% echo", StringComparison.Ordinal) &&
                readings[MetricIds.Length + DeckWeatherStats].StartsWith("7,297.49  +1.60%", StringComparison.Ordinal), "deck readings carry weather and market values");
            Need(waiting[MetricIds.Length] == "Set a place" && waiting[MetricIds.Length + DeckWeatherStats + 1] == "Add a symbol" && DeckCaptions(live)[MetricIds.Length + DeckWeatherStats + 1] == "^IXIC" &&
                DeckCaptions(null)[MetricIds.Length + DeckWeatherStats] == "Quote 1" && DeckCaptions(live)[MetricIds.Length + DeckRadarStat] == "Live radar",
                "deck tiles say what is missing and quotes caption themselves with the symbol");
            using (Bitmap frame = LinkDeck.Empty.SetStat(0, "", "mk-1", Color.Navy).Render(readings, DeckCaptions(live)))
            using (Bitmap other = LinkDeck.Empty.SetStat(0, "", "mk-1", Color.Navy).Render(waiting, DeckCaptions(LiveSnapshot.Empty)))
                Need(Fingerprint(frame, new Rectangle(0, 0, 256, 240)) != Fingerprint(other, new Rectangle(0, 0, 256, 240)), "a live deck tile redraws when its quote arrives");
            LinkDeck radarDeck = LinkDeck.Empty.SetStat(0, "", "wx-radar", Color.Navy);
            using (Bitmap withRadar = radarDeck.Render(readings, DeckCaptions(live), live))
            using (Bitmap withoutRadar = radarDeck.Render(readings, DeckCaptions(live), LiveSnapshot.Empty))
            using (Bitmap nextSecond = radarDeck.Render(readings, DeckCaptions(live), WithClock(live, LiveFixtures.Now.AddSeconds(3))))
            {
                var tile = new Rectangle(0, 0, 256, 240);
                Need(Fingerprint(withRadar, tile) != Fingerprint(withoutRadar, tile), "a radar tile draws the picture once the radar has arrived");
                Need(Fingerprint(withRadar, tile) != Fingerprint(nextSecond, tile), "the deck radar loop advances with the clock");
                Need(DeckNeeds(radarDeck) == (LiveNeed.Weather | LiveNeed.Radar), "a radar tile asks for weather and radar");
            }
        }

        private static LiveSnapshot WithClock(LiveSnapshot source, DateTime utc)
        {
            LiveSnapshot copy = source.Copy();
            copy.Frozen = utc;
            return copy;
        }

        // ---- Designs ----

        // Data the services could plausibly send that a tidy fixture never does: missing numbers, flat traces, enormous names.
        private static LiveSnapshot Awkward(LiveSnapshot source)
        {
            LiveSnapshot s = source.Copy();
            var week = new WxPeriod[source.Forecast.Length];
            for (int i = 0; i < week.Length; i++)
                week[i] = new WxPeriod { Start = source.Forecast[i].Start, End = source.Forecast[i].End, Day = i % 2 == 0 };
            var hours = new WxPeriod[source.Hourly.Length];
            for (int i = 0; i < hours.Length; i++) hours[i] = new WxPeriod { Start = source.Hourly[i].Start, End = source.Hourly[i].End, Day = true };
            s.Forecast = week; s.Hourly = hours;
            s.Observation = new WxObservation { TimeUtc = LiveFixtures.Now, Station = "KXXX", TempC = -40 };
            s.Alerts = new[] { new WxAlert { Event = new string('W', 300), Severity = "Extreme", Rank = 4 }, new WxAlert { Event = "Dense Fog Advisory", Rank = 1 } };
            s.Radar = new RadarLoop { Station = "KXXX", Updated = LiveFixtures.Now, Width = 600, Height = 501, Frames = new[] { new int[600 * 501] }, Coverage = new[] { 0.0 } };
            var flat = new Quote { Symbol = "FLAT", Name = new string('N', 200), Price = 1, PreviousClose = 1, Series = new[] { 1.0, 1.0, 1.0 }, Times = new long[] { 1, 2, 3 } };
            var bare = new Quote { Symbol = "BARE", Name = "No history", Price = 0, PreviousClose = 0 };
            var zero = new Quote { Symbol = "ZERO", Name = "Worthless", Price = 0, PreviousClose = 0, Series = new[] { 0.0, 0.0, 0.0 }, Times = new long[] { 1, 2, 3 } };
            Quote[] odd = { flat, bare, zero };
            var slots = new QuoteSlot[6];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = new QuoteSlot { Symbol = odd[i % 3].Symbol, Data = odd[i % 3], Info = source.Quotes[i].Info };
            s.Quotes = slots;
            return s;
        }

        // A long place name shrinks to leave the station and time on the right alone, however narrow the cell.
        private static void CheckCellHeader()
        {
            const int width = 250;
            using (var bmp = new Bitmap(width, 40))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                Skin skin = Skins[63];
                var scene = new Scene { G = g, S = skin, W = width, H = 40, M = new Meter[0], Codes = new int[0], Animated = false };
                g.Clear(skin.Background);
                const string right = "KNYC  09:51";
                CellHead(scene, PaletteOf(skin), new RectangleF(0, 0, width, 40), 2, "Now  /  New York, NY", LiveState.Live, right);
                float start = width - 14 - Span(g, right, 11, LocoMono, FontStyle.Regular);
                int clear = skin.Background.ToArgb(), crowded = 0;
                for (int x = (int)start - 24; x < (int)start - 2; x++)
                    for (int y = 4; y < 24; y++)
                        if (bmp.GetPixel(x, y).ToArgb() != clear) crowded++;
                Need(crowded == 0, "a long header label stays clear of the label on the right");
            }
        }

        private static void CheckLiveDesigns()
        {
            CheckCellHeader();
            LiveSnapshot loaded = LiveFixtures.Loaded();
            LiveSnapshot stale = WithClock(loaded, LiveFixtures.Now.AddHours(9));
            LiveSnapshot offline = LiveFixtures.Offline();
            LiveSnapshot awkward = Awkward(loaded);
            Sample[] frames = Fixture();
            Sample last = frames[frames.Length - 1];
            foreach (QuoteSlot slot in awkward.Quotes) Need(slot.Data != null, "the awkward snapshot keeps its quotes");
            foreach (string blocks in new[] { "mk-1,mk-2,mk-3,mk-4,mk-5,mk-6", "mk-3,mk-board" })
                foreach (Skin skin in Skins)
                    using (var frame = new Bitmap(1280, 480))
                    using (var g = Graphics.FromImage(frame))
                        Paint(g, frame.Size, Parse(blocks), frames, skin, last.At, .4f, "TEST-RIG", awkward, true);
            int[] all = Parse("wx-now,wx-hourly,wx-forecast,wx-radar,wx-alerts,mk-1");
            var seen = new HashSet<int>();
            foreach (Size size in new[] { new Size(1280, 480), new Size(480, 1280) })
            using (var frame = new Bitmap(size.Width, size.Height))
            using (var g = Graphics.FromImage(frame))
            {
                foreach (Skin skin in Skins)
                {
                    // Every design, including the ones written for sensors, copes with live blocks in every state.
                    foreach (LiveSnapshot snap in new[] { loaded, stale, offline, awkward, LiveSnapshot.Empty, LiveFixtures.Loaded(true) })
                        Paint(g, size, all, frames, skin, last.At, .4f, "TEST-RIG", snap, true);
                    Paint(g, size, Parse("mk-board,wx-wind"), frames, skin, last.At, .4f, "TEST-RIG", awkward, false);
                    Paint(g, size, Parse("mk-board,wx-wind"), frames, skin, last.At, .4f, "TEST-RIG", loaded, false);
                    Paint(g, size, Parse("wx-radar"), frames, skin, last.At, .4f, "TEST-RIG", loaded, true);
                    if (skin.Id >= 69 && skin.Id <= 72)
                    {
                        int[] mixed = Parse("wx-now,cpu,mk-1,wx-alerts,gpu,wx-wind");
                        Paint(g, size, mixed, frames, skin, last.At, .21f, "TEST-RIG", loaded, false);
                        int paused = Fingerprint(frame);
                        Paint(g, size, mixed, frames, skin, last.At, .72f, "TEST-RIG", loaded, false);
                        Need(Fingerprint(frame) == paused, "editorial decoration stays still with motion off: " + ThemeNames[skin.Id]);
                        Paint(g, size, mixed, frames, skin, last.At, .72f, "TEST-RIG", offline, false);
                        Need(Fingerprint(frame) != paused, "editorial readings reflect offline sources: " + ThemeNames[skin.Id]);
                    }
                    if (!LiveDesign(skin.Id)) continue;
                    int[] layoutBlocks = OwnsLayout(skin.Id) ? Parse(DefaultLayout) : all;
                    Paint(g, size, layoutBlocks, frames, skin, last.At, .25f, "TEST-RIG", loaded, true);
                    int still = Fingerprint(frame);
                    Paint(g, size, layoutBlocks, frames, skin, last.At, .25f, "TEST-RIG", loaded, true);
                    Need(Fingerprint(frame) == still && seen.Add(still * 31 + size.Width), "a live design draws the same frame twice and differs from its neighbours: " + ThemeNames[skin.Id]);
                    Paint(g, size, layoutBlocks, frames, skin, last.At, .7f, "TEST-RIG", loaded, true);
                    Need(Fingerprint(frame) != still, "a live design moves: " + ThemeNames[skin.Id]);
                    Paint(g, size, layoutBlocks, frames, skin, last.At, .25f, "OTHER-RIG", loaded, true);
                    Need(Fingerprint(frame) != still, "a live design shows the dashboard title: " + ThemeNames[skin.Id]);
                    Paint(g, size, layoutBlocks, frames, skin, last.At, .25f, "TEST-RIG", LiveSnapshot.Empty, true);
                    Need(Fingerprint(frame) != still, "a live design shows the unconfigured state instead of data: " + ThemeNames[skin.Id]);
                    // Twelve blocks and a maximum-length title must still fit.
                    var twelve = new int[MetricIds.Length];
                    for (int i = 0; i < twelve.Length; i++) twelve[i] = i;
                    Paint(g, size, twelve, frames, skin, last.At, .5f, new string('W', TitleLimit), loaded, true);
                    foreach (string layout in new[] { "wx-radar", "wx-now", "mk-board", "wx-forecast,wx-hourly", "mk-1,mk-2,mk-3,mk-4,mk-5,mk-6", "cpu,wx-radar,mk-1", "wx-alerts,wx-wind,cpu,gpu" })
                        Paint(g, size, Parse(layout), frames, skin, last.At, .5f, "TEST-RIG", loaded, true);
                }
            }

            // The radar actually appears, loops while animated, and holds the newest frame when animation is off.
            using (var frame = new Bitmap(1280, 480))
            using (var g = Graphics.FromImage(frame))
            {
                Skin room = Skins[59];
                int[] blocks = Parse(DefaultLayout);
                var window = new Rectangle(40, 130, 560, 300);
                LiveSnapshot noRadar = loaded.Copy();
                noRadar.Radar = null;
                Paint(g, frame.Size, blocks, frames, room, last.At, .25f, "T", loaded, true);
                int withRadar = Fingerprint(frame, window);
                Paint(g, frame.Size, blocks, frames, room, last.At, .25f, "T", noRadar, true);
                Need(Fingerprint(frame, window) != withRadar, "the radar picture is drawn");
                Paint(g, frame.Size, blocks, frames, room, last.At, .05f, "T", loaded, true);
                int early = Fingerprint(frame, window);
                Paint(g, frame.Size, blocks, frames, room, last.At, .30f, "T", loaded, true);
                Need(Fingerprint(frame, window) != early, "the radar loops while the dashboard is animated");
                Paint(g, frame.Size, blocks, frames, room, last.At, .05f, "T", loaded, false);
                int paused = Fingerprint(frame, window);
                Paint(g, frame.Size, blocks, frames, room, last.At, .30f, "T", loaded, false);
                Need(Fingerprint(frame, window) == paused, "the radar holds still when animation is off");
                Skin ledger = Skins[62];
                Paint(g, frame.Size, blocks, frames, ledger, last.At, .25f, "T", loaded, true);
                int quotes = Fingerprint(frame);
                LiveSnapshot closed = WithClock(loaded, LiveFixtures.Now.AddHours(8));
                Paint(g, frame.Size, blocks, frames, ledger, last.At, .25f, "T", closed, true);
                Need(Fingerprint(frame) != quotes, "market state follows the clock");
            }

            // The public entry point draws a live design from a snapshot, and from none.
            using (var dash = new TelemetryDashboard())
            using (var frame = new Bitmap(1280, 480))
            using (var g = Graphics.FromImage(frame))
            {
                dash.Draw(g, frame.Size, "wx-now,mk-1", 63, true, "TEST", loaded);
                int withData = Fingerprint(frame);
                dash.Draw(g, frame.Size, "wx-now,mk-1", 63, true, "TEST");
                Need(Fingerprint(frame) != withData, "Draw takes the live snapshot");
            }
        }

#if TELEMETRY_TEST
        // A 2 x 2 contact sheet of live designs for the documentation, drawn from the fixture snapshot and (optionally) a real radar loop.
        internal static void RenderContact(string path, string radarGif)
        {
            LiveSnapshot live = LiveFixtures.Loaded();
            if (radarGif != null)
            {
                live = live.Copy();
                live.Radar = Nws.DecodeRadar(File.ReadAllBytes(radarGif), "KOKX", LiveFixtures.Now.AddMinutes(-3));
            }
            Sample[] frames = Fixture();
            Sample last = frames[frames.Length - 1];
            int[] designs = { 58, 59, 61, 63 };
            string[] layouts = { DefaultLayout, DefaultLayout, DefaultLayout, "wx-now,wx-radar,wx-forecast,mk-1,wx-alerts,mk-board" };
            const int w = 960, h = 360;
            using (var sheet = new Bitmap(w * 2 + 12, h * 2 + 12))
            using (var g = Graphics.FromImage(sheet))
            {
                g.Clear(Color.FromArgb(14, 14, 14));
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                for (int i = 0; i < designs.Length; i++)
                using (var frame = new Bitmap(1280, 480))
                using (var fg = Graphics.FromImage(frame))
                {
                    Paint(fg, frame.Size, Parse(layouts[i]), frames, Skins[designs[i]], last.At, .3f, "NIMBUS", live, true);
                    g.DrawImage(frame, new Rectangle(i % 2 * (w + 12), i / 2 * (h + 12), w, h));
                }
                ImageCodecInfo jpeg = Array.Find(ImageCodecInfo.GetImageEncoders(), codec => codec.MimeType == "image/jpeg");
                using (var options = new EncoderParameters(1))
                {
                    options.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 86L);
                    sheet.Save(path, jpeg, options);
                }
            }
        }

        // Opens the real studio on its Telemetry screen with a live design, waits for the network, and saves a screenshot.
        // A manual check of the whole path: editor, feed, background polling and preview. Needs the network.
        internal static void RenderStudio(string path, string layout, int design, string place, int seconds, string radar)
        {
            using (var form = new MainForm(false, true, true))
            {
                form.Size = new Size(1500, 1240);
                form.StartPosition = System.Windows.Forms.FormStartPosition.Manual;
                form.Location = new Point(20, 20);
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var editor = (DashboardEditor)typeof(MainForm).GetField("dashboardEditor", flags).GetValue(form);
                form.Show();
                editor.LiveValue = new LiveSettings(place, radar ?? "", false, LiveSettings.DefaultWatchlist);
                editor.LoadLayout(layout);
                editor.TitleValue = "Visionright";
                editor.Theme = design;
                DateTime until = DateTime.UtcNow.AddSeconds(seconds);
                while (DateTime.UtcNow < until) { System.Windows.Forms.Application.DoEvents(); System.Threading.Thread.Sleep(50); }
                using (var shot = new Bitmap(form.Width, form.Height))
                {
                    form.DrawToBitmap(shot, new Rectangle(0, 0, form.Width, form.Height));
                    shot.Save(path, ImageFormat.Png);
                }
                Console.WriteLine(editor.LiveValue.Place + " | " + editor.LayoutValue);
                var note = (Note)typeof(DashboardEditor).GetField("liveStatus", flags).GetValue(editor);
                Console.WriteLine("status note: " + note.Text + " | bounds " + note.Bounds);
            }
        }

        // Runs the real service against the real National Weather Service, NOAA and Yahoo for up to a minute, then renders
        // the live designs from whatever arrived. A manual check only: it needs the network.
        internal static void RenderRealSheet(string folder, string place, string symbols)
        {
            using (var data = new LiveData())
            {
                data.Configure(new LiveSettings(place, "", false, LiveSettings.SplitSymbols(symbols)));
                LiveSnapshot snap = Gather(data);
                Console.WriteLine(data.Status());
                Console.WriteLine("place={0} obs={1} forecast={2} hourly={3} alerts={4} radar={5} quotes={6}", snap.Place != null ? snap.Place.Label : "-",
                    snap.Observation != null ? snap.Observation.Station : "-", snap.Forecast != null ? snap.Forecast.Length : 0, snap.Hourly != null ? snap.Hourly.Length : 0,
                    snap.Alerts != null ? snap.Alerts.Length : -1, snap.Radar != null ? snap.Radar.Frames.Length + "f " + snap.Radar.Station : "-", snap.Quotes.Length);
                Sample[] frames = Fixture();
                Sample last = frames[frames.Length - 1];
                Directory.CreateDirectory(folder);
                foreach (Skin skin in Skins)
                {
                    if (!LiveDesign(skin.Id)) continue;
                    int[] channels = Parse(OwnsLayout(skin.Id) ? DefaultLayout : "wx-now,wx-radar,wx-forecast,mk-1,wx-alerts,mk-board");
                    foreach (Size size in new[] { new Size(1280, 480), new Size(480, 1280) })
                    using (var frame = new Bitmap(size.Width, size.Height))
                    using (var g = Graphics.FromImage(frame))
                    {
                        Paint(g, size, channels, frames, skin, last.At, .25f, "NIMBUS", snap, true);
                        frame.Save(Path.Combine(folder, skin.Id.ToString("00", Inv) + "-" + ThemeNames[skin.Id].Replace(' ', '-').ToLowerInvariant() +
                            (size.Width > size.Height ? "-landscape" : "-portrait") + ".png"), ImageFormat.Png);
                    }
                }
            }
        }

        // Polls until every source has answered (or failed), or about 75 seconds pass.
        private static LiveSnapshot Gather(LiveData data)
        {
            DateTime deadline = DateTime.UtcNow.AddSeconds(75);
            LiveSnapshot snap = data.Current;
            while (DateTime.UtcNow < deadline)
            {
                data.Want(LiveNeed.Weather | LiveNeed.Radar | LiveNeed.Markets);
                System.Threading.Thread.Sleep(500);
                snap = data.Current;
                bool quotes = snap.Quotes.Length > 0;
                foreach (QuoteSlot slot in snap.Quotes) quotes &= slot.Data != null || slot.Info.Problem != null;
                if (snap.Observation != null && snap.Forecast != null && snap.Hourly != null && snap.Alerts != null && snap.Radar != null && quotes) break;
            }
            return snap;
        }

        // Writes the README screenshots from real, current data: one still per design, the Deck, and the radar loop as
        // numbered frames (assembled into a GIF outside the app). Needs the network.
        internal static void RenderDocs(string folder, string place, string radar, string symbols)
        {
            using (var data = new LiveData())
            {
                data.Configure(new LiveSettings(place, radar, false, LiveSettings.SplitSymbols(symbols)));
                LiveSnapshot live = Gather(data);
                Console.WriteLine(data.Status());
                if (live.Observation == null || live.Forecast == null || live.Radar == null || live.Quotes.Length == 0) throw new InvalidOperationException("The live sources did not all answer.");
                Directory.CreateDirectory(folder);
                Sample[] frames = Fixture();
                Sample last = frames[frames.Length - 1];
                const string mix = "wx-now,wx-radar,wx-forecast,mk-1,wx-alerts,mk-board";
                var stills = new[] { new { Id = 58, Name = "sky", Layout = DefaultLayout }, new { Id = 59, Name = "radar", Layout = DefaultLayout },
                    new { Id = 60, Name = "forecast", Layout = DefaultLayout }, new { Id = 61, Name = "tape", Layout = DefaultLayout },
                    new { Id = 62, Name = "board", Layout = DefaultLayout }, new { Id = 63, Name = "index", Layout = mix },
                    new { Id = 64, Name = "noir", Layout = mix }, new { Id = 65, Name = "scroll", Layout = mix } };
                foreach (var still in stills)
                using (var frame = new Bitmap(1280, 480))
                using (var g = Graphics.FromImage(frame))
                {
                    Paint(g, frame.Size, Parse(still.Layout), frames, Skins[still.Id], last.At, .3f, "VISIONRIGHT", live, true);
                    frame.Save(Path.Combine(folder, "live-" + still.Name + ".png"), ImageFormat.Png);
                }
                string loopFolder = Path.Combine(folder, "loop");
                Directory.CreateDirectory(loopFolder);
                int count = live.Radar.Frames.Length + 1;
                for (int i = 0; i < count; i++)
                using (var frame = new Bitmap(1280, 480))
                using (var g = Graphics.FromImage(frame))
                {
                    Paint(g, frame.Size, Parse(DefaultLayout), frames, Skins[59], last.At, i / (2f * count) + .001f, "VISIONRIGHT", live, true);
                    frame.Save(Path.Combine(loopFolder, "radar-" + i.ToString("00", Inv) + ".png"), ImageFormat.Png);
                }
                LinkDeck deck = LinkDeck.Empty
                    .SetStat(0, "", "wx-temp", Color.FromArgb(24, 52, 112)).SetStat(1, "", "wx-cond", Color.FromArgb(32, 64, 120))
                    .SetStat(2, "", "wx-wind", Color.FromArgb(44, 76, 124)).SetStat(3, "", "wx-hilo", Color.FromArgb(58, 84, 120))
                    .SetStat(4, "", "wx-radar", Color.FromArgb(20, 20, 20)).SetStat(5, "", "mk-1", Color.FromArgb(196, 255, 46))
                    .SetStat(6, "", "mk-2", Color.FromArgb(228, 236, 220)).SetStat(7, "", "mk-4", Color.FromArgb(255, 120, 64))
                    .Set(8, "NWS New York", "https://www.weather.gov/okx/", Color.FromArgb(24, 120, 96)).Set(9, "Yahoo Finance", "https://finance.yahoo.com/", Color.FromArgb(104, 52, 156));
                using (var board = deck.Render(new TelemetryDashboard().DeckReadings(live), DeckCaptions(live), live))
                    board.Save(Path.Combine(folder, "live-deck.png"), ImageFormat.Png);
                Console.WriteLine("station {0} radar {1} frames, newest {2:u}", live.Observation.Station, live.Radar.Frames.Length, live.Radar.Updated);
            }
        }

        // Writes the live designs, at both orientations, from the fixture snapshot (or a real RIDGE GIF) to PNG files.
        // `state` picks loaded, stale, offline or empty; `layout` overrides the blocks; `only` limits it to one design id.
        internal static void RenderLiveSheet(string folder, string radarGif, string layout, string only, string state)
        {
            LiveSnapshot live = LiveFixtures.Loaded(state == "metric");
            if (radarGif != null)
            {
                live = live.Copy();
                live.Radar = Nws.DecodeRadar(File.ReadAllBytes(radarGif), "KOKX", LiveFixtures.Now.AddMinutes(-3));
            }
            if (state == "stale") live = WithClock(live, LiveFixtures.Now.AddHours(9));
            else if (state == "offline") live = LiveFixtures.Offline();
            else if (state == "empty") live = LiveSnapshot.Empty;
            Sample[] frames = Fixture();
            Sample last = frames[frames.Length - 1];
            Directory.CreateDirectory(folder);
            LinkDeck deck = LinkDeck.Empty;
            for (int i = 0; i < DeckLiveIds.Length && i < LinkDeck.Count; i++) deck = deck.SetStat(i, "", DeckLiveIds[i], Color.FromArgb(40 + i * 15, 60 + i * 8, 120 - i * 6));
            using (var board = deck.Render(new TelemetryDashboard().DeckReadings(live), DeckCaptions(live), live))
                board.Save(Path.Combine(folder, "deck.png"), ImageFormat.Png);
            foreach (Skin timed in Skins)
            {
                if (!LiveDesign(timed.Id)) continue;
                int[] blocks = Parse(OwnsLayout(timed.Id) ? DefaultLayout : "wx-now,wx-radar,wx-forecast,mk-1,wx-alerts,mk-board");
                using (var frame = new Bitmap(1280, 480))
                using (var g = Graphics.FromImage(frame))
                {
                    Paint(g, frame.Size, blocks, frames, timed, last.At, .1f, "NIMBUS", live, true);
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    for (int i = 0; i < 20; i++) Paint(g, frame.Size, blocks, frames, timed, last.At, .1f + i * .04f, "NIMBUS", live, true);
                    Console.WriteLine("{0,-18} {1:0.0} ms per frame", ThemeNames[timed.Id], clock.Elapsed.TotalMilliseconds / 20);
                }
            }
            foreach (Skin skin in Skins)
            {
                if (!LiveDesign(skin.Id) && only == null) continue;
                if (only != null && only != skin.Id.ToString(CultureInfo.InvariantCulture)) continue;
                int[] channels = Parse(layout ?? (LiveDesign(skin.Id) && !OwnsLayout(skin.Id) ? "wx-now,wx-radar,wx-forecast,mk-1,cpu,mk-board" : DefaultLayout));
                foreach (Size size in new[] { new Size(1280, 480), new Size(480, 1280) })
                foreach (float phase in new[] { .25f, .7f, .15f })
                using (var frame = new Bitmap(size.Width, size.Height))
                using (var g = Graphics.FromImage(frame))
                {
                    Paint(g, size, channels, frames, skin, last.At, phase, "NIMBUS", live, true);
                    frame.Save(Path.Combine(folder, skin.Id.ToString("00", Inv) + "-" + ThemeNames[skin.Id].Replace(' ', '-').ToLowerInvariant() +
                        (size.Width > size.Height ? "-landscape" : "-portrait") + (phase < .2f ? "-c" : phase < .5f ? "-a" : "-b") + ".png"), ImageFormat.Png);
                }
            }
        }
#endif
    }
}
