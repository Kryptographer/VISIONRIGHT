using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace Visionright
{
    // Weather, radar and market widgets share the block list with the PC sensors. A block code below LiveBase is a Channel;
    // from LiveBase up it indexes LiveIds. Every design can show any block: designs written for sensors receive a live block as a
    // Meter (value, detail and trace), and the live designs draw the full widget.
    internal sealed partial class TelemetryDashboard
    {
        internal const int LiveBase = 100;
        internal static readonly string[] LiveIds = { "wx-now", "wx-hourly", "wx-forecast", "wx-radar", "wx-alerts", "wx-wind",
            "mk-1", "mk-2", "mk-3", "mk-4", "mk-5", "mk-6", "mk-board" };
        internal static readonly string[] LiveNames = { "Weather now", "Hourly outlook", "7-day forecast", "Live radar", "Weather alerts",
            "Wind and air", "Quote 1", "Quote 2", "Quote 3", "Quote 4", "Quote 5", "Quote 6", "Watchlist board" };
        internal static readonly string[] LiveDescriptions = {
            "Temperature, conditions and feels-like from the nearest National Weather Service station",
            "Next 24 hours of temperature and chance of rain from the National Weather Service",
            "Day and night outlook from the National Weather Service",
            "Looping NOAA radar for the site the National Weather Service assigns to your place, or the one you choose",
            "Active National Weather Service warnings, watches and advisories for your place",
            "Wind, gusts, humidity, pressure and visibility from the nearest weather station",
            "Yahoo Finance price and today's chart for the first watchlist symbol",
            "Yahoo Finance price and today's chart for the second watchlist symbol",
            "Yahoo Finance price and today's chart for the third watchlist symbol",
            "Yahoo Finance price and today's chart for the fourth watchlist symbol",
            "Yahoo Finance price and today's chart for the fifth watchlist symbol",
            "Yahoo Finance price and today's chart for the sixth watchlist symbol",
            "Every watchlist symbol with its price, change and today's trace" };
        internal static readonly string[] LiveGroups = { "Weather", "Weather", "Weather", "Weather", "Weather", "Weather",
            "Market", "Market", "Market", "Market", "Market", "Market", "Market" };
        internal const int MaxBlocks = 6;

        internal static string StatPickerName(int index)
        {
            if (index < MetricIds.Length) return MetricNames[index];
            int live = index - MetricIds.Length;
            return (live < DeckWeatherStats ? "Weather  /  " : "Market  /  ") + DeckLiveNames[live];
        }

        // Designs that arrange their own live panels rather than flowing the layout's blocks.
        internal static bool OwnsLayout(int design) { return design >= 58 && design <= 62; }
        private static bool LiveDesign(int design) { return OwnsLayout(design) || (design >= 63 && design <= 65); }

        // Deck tiles can also show one live reading. The PC metrics come first so saved tiles keep their meaning.
        // The first DeckWeatherStats entries are weather (the last of them the radar picture); the rest are quotes.
        internal const int DeckWeatherStats = 7, DeckRadarStat = 6;
        internal static readonly string[] DeckLiveIds = { "wx-temp", "wx-cond", "wx-wind", "wx-hilo", "wx-rain", "wx-alert", "wx-radar",
            "mk-1", "mk-2", "mk-3", "mk-4", "mk-5", "mk-6" };
        internal static readonly string[] DeckLiveNames = { "Temperature", "Conditions", "Wind", "Today's high and low", "Rain chance",
            "Weather alert", "Live radar", "Quote 1", "Quote 2", "Quote 3", "Quote 4", "Quote 5", "Quote 6" };
        private static readonly string[] DeckLiveDescriptions = {
            "Current temperature from the nearest National Weather Service station", "Current sky conditions from the National Weather Service",
            "Current wind speed and direction", "Today's forecast high and low", "Highest chance of rain over the next 12 hours",
            "Most severe active National Weather Service alert, or None",
            "A looping NOAA radar picture for your place, one frame a second",
            "Yahoo Finance price and change for the first watchlist symbol", "Yahoo Finance price and change for the second watchlist symbol",
            "Yahoo Finance price and change for the third watchlist symbol", "Yahoo Finance price and change for the fourth watchlist symbol",
            "Yahoo Finance price and change for the fifth watchlist symbol", "Yahoo Finance price and change for the sixth watchlist symbol" };

        // Built on first use: static initializers in different files of a partial class have no defined order.
        private static string[] statIds, statNames, statDescriptions;
        internal static string[] StatIds { get { return statIds ?? (statIds = Join(MetricIds, DeckLiveIds)); } }
        internal static string[] StatNames { get { return statNames ?? (statNames = Join(MetricNames, DeckLiveNames)); } }
        internal static string[] StatDescriptions { get { return statDescriptions ?? (statDescriptions = Join(MetricDescriptions, DeckLiveDescriptions)); } }

        private static string[] Join(string[] first, string[] second)
        {
            var all = new string[first.Length + second.Length];
            first.CopyTo(all, 0); second.CopyTo(all, first.Length);
            return all;
        }

        internal static bool IsLive(int code) { return code >= LiveBase; }
        internal static int BlockCount { get { return MetricIds.Length + LiveIds.Length; } }

        // Every block id the layout string accepts, PC first.
        internal static string[] BlockIds { get { return Join(MetricIds, LiveIds); } }

        internal static int BlockCode(string id)
        {
            int k = Array.IndexOf(MetricIds, id);
            if (k >= 0) return k;
            k = Array.IndexOf(LiveIds, id);
            return k < 0 ? -1 : LiveBase + k;
        }
        internal static string BlockId(int code) { return code < LiveBase ? MetricIds[code] : LiveIds[code - LiveBase]; }

        internal static string BlockName(int code, LiveSettings live)
        {
            if (code < LiveBase) return MetricNames[code];
            int k = code - LiveBase;
            if (live != null && k >= 6 && k < 12)
            {
                string symbol = live.Symbol(k - 6);
                return symbol == null ? LiveNames[k] + " (empty)" : LiveNames[k] + " (" + symbol + ")";
            }
            return LiveNames[k];
        }
        internal static string BlockGroup(int code) { return code < LiveBase ? "PC" : LiveGroups[code - LiveBase]; }
        internal static string BlockDescription(int code) { return code < LiveBase ? MetricDescriptions[code] : LiveDescriptions[code - LiveBase]; }

        // Which network sources a layout and design draw on.
        internal static LiveNeed NeedsOf(int[] blocks, int design)
        {
            LiveNeed need = DesignNeeds(design);
            foreach (int code in blocks)
            {
                if (code < LiveBase) continue;
                switch (code - LiveBase)
                {
                    case 3: need |= LiveNeed.Radar | LiveNeed.Weather; break;
                    case 0: case 1: case 2: case 4: case 5: need |= LiveNeed.Weather; break;
                    default: need |= LiveNeed.Markets; break;
                }
            }
            return need;
        }

        internal static LiveNeed NeedsOf(string layout, int design)
        {
            return NeedsOf(Parse(layout) ?? Parse(DefaultLayout), design);
        }

        internal static LiveNeed DeckNeeds(LinkDeck deck)
        {
            LiveNeed need = LiveNeed.None;
            for (int i = 0; i < LinkDeck.Count; i++)
            {
                LinkDeck.Tile tile = deck[i];
                if (tile == null || !tile.IsStat || tile.MetricIndex < MetricIds.Length) continue;
                int live = tile.MetricIndex - MetricIds.Length;
                need |= live < DeckWeatherStats ? LiveNeed.Weather : LiveNeed.Markets;
                if (live == DeckRadarStat) need |= LiveNeed.Radar;
            }
            return need;
        }

        // ---- Unit and number text ----

        private static double Fahrenheit(double c) { return c * 9 / 5 + 32; }
        private static string Degrees(double c, bool metric)
        {
            return Double.IsNaN(c) ? "--" : Math.Round(metric ? c : Fahrenheit(c)).ToString("0", Inv);
        }
        private static string DegreesF(double f, bool metric)
        {
            return Double.IsNaN(f) ? "--" : Math.Round(metric ? (f - 32) * 5 / 9 : f).ToString("0", Inv);
        }
        private static string Speed(double kph, bool metric)
        {
            return Double.IsNaN(kph) ? "--" : Math.Round(metric ? kph : kph / 1.609344).ToString("0", Inv);
        }
        private static string SpeedUnit(bool metric) { return metric ? "km/h" : "mph"; }
        // "WSW 10 mph", or "3 mph" when the station reports no direction (calm or variable wind).
        internal static string WindText(WxObservation o, bool metric)
        {
            if (Double.IsNaN(o.WindKph)) return "--";
            return (Bearing(o.WindDeg) + " " + Speed(o.WindKph, metric) + " " + SpeedUnit(metric)).Trim();
        }
        private static string TempUnit(bool metric) { return metric ? "\u00B0C" : "\u00B0F"; }
        private static readonly string[] Compass = { "N", "NNE", "NE", "ENE", "E", "ESE", "SE", "SSE", "S", "SSW", "SW", "WSW", "W", "WNW", "NW", "NNW" };
        private static string Bearing(double degrees)
        {
            if (Double.IsNaN(degrees)) return "";
            return Compass[(int)Math.Round(((degrees % 360 + 360) % 360) / 22.5) % 16];
        }
        private static string Price(double v)
        {
            if (Double.IsNaN(v)) return "--";
            return Math.Abs(v) >= 1000 ? v.ToString("#,##0.00", Inv) : Math.Abs(v) >= 10 ? v.ToString("0.00", Inv) : v.ToString("0.0000", Inv);
        }
        // A true minus sign keeps "-0.50%" in one piece when a tile wraps and reads better in display type.
        private static string Signed(double v, string format)
        {
            return Double.IsNaN(v) ? "--" : (v >= 0 ? "+" : "\u2212") + Math.Abs(v).ToString(format, Inv);
        }
        private static string Percent2(double v) { return Double.IsNaN(v) ? "--" : Signed(v, "0.00") + "%"; }
        private static string Large(double v)
        {
            if (Double.IsNaN(v)) return "--";
            if (v >= 1e9) return (v / 1e9).ToString("0.0", Inv) + "B";
            if (v >= 1e6) return (v / 1e6).ToString("0.0", Inv) + "M";
            if (v >= 1e3) return (v / 1e3).ToString("0.0", Inv) + "K";
            return v.ToString("0", Inv);
        }

        // ---- Live block as a Meter for designs written around sensors ----

        private static WxObservation Now(LiveSnapshot live) { return live == null ? null : live.Observation; }

        private static Meter LiveMeter(int code, int ordinal, LiveSnapshot live)
        {
            int k = code - LiveBase;
            live = live ?? LiveSnapshot.Empty;
            bool metric = live.Settings.Metric;
            var m = new Meter { C = k < 6 ? Channel.Down : Channel.Disk, Ordinal = ordinal, Name = LiveNames[k], Runs = new List<PointF[]>(), Unit = "",
                Value = "--", Detail = "", Scale = "", Ceiling = 1 };
            m.Short = k < 6 ? new[] { "TEMP", "RAIN", "OUTLOOK", "RADAR", "ALERTS", "WIND" }[k] : k < 12 ? (live.Settings.Symbol(k - 6) ?? "QUOTE") : "BOARD";
            DateTime now = live.Clock;
            switch (k)
            {
                case 0: NowMeter(m, live, metric, now); break;
                case 1: HourlyMeter(m, live, metric, now); break;
                case 2: OutlookMeter(m, live, metric, now); break;
                case 3: RadarMeter(m, live, now); break;
                case 4: AlertMeter(m, live, now); break;
                case 5: WindMeter(m, live, metric, now); break;
                case 12: BoardMeter(m, live, now); break;
                default: QuoteMeter(m, live, k - 6, now); break;
            }
            m.Stale = m.Ready && CellState(live, k) == LiveState.Stale;
            return m;
        }

        // Shared wording for a source that has no value yet.
        private static void Missing(Meter m, string waiting, FeedInfo info, DateTime now, bool needsPlace)
        {
            m.Ready = false;
            if (needsPlace) { m.Notice = "SET PLACE"; m.Detail = "Set a place"; return; }
            LiveState state = info.StateAt(now);
            m.Warming = state == LiveState.Waiting;
            if (m.Warming) m.Notice = "LOADING";
            m.Detail = state == LiveState.Offline ? "Offline" : waiting;
        }

        private static void NoMeasurement(Meter m, string reason)
        {
            m.Notice = "NO DATA";
            m.Detail = reason;
        }

        private static float Unit01(double v, double min, double max)
        {
            return Double.IsNaN(v) || max <= min ? .5f : (float)Math.Max(0, Math.Min(1, (v - min) / (max - min)));
        }

        // A single run of points spread evenly across the trace window.
        private static void Trace(Meter m, IList<double> values, double min, double max)
        {
            var run = new List<PointF>();
            for (int i = 0; i < values.Count; i++)
            {
                if (Double.IsNaN(values[i])) { Flush(m.Runs, run); continue; }
                float y = Unit01(values[i], min, max);
                run.Add(new PointF(values.Count == 1 ? 1 : i / (float)(values.Count - 1), y));
                m.Peak = Math.Max(m.Peak, y);
            }
            Flush(m.Runs, run);
        }

        private static void NowMeter(Meter m, LiveSnapshot live, bool metric, DateTime now)
        {
            WxObservation o = live.Observation;
            if (!live.HasPlace || o == null) { Missing(m, "Loading", live.ObservationInfo.Problem != null ? live.ObservationInfo : live.PlaceInfo, now, !live.HasPlace); return; }
            if (Double.IsNaN(o.TempC)) { NoMeasurement(m, "Temperature unavailable"); return; }
            m.Ready = true;
            m.Value = Degrees(o.TempC, metric); m.Unit = TempUnit(metric);
            m.Detail = o.Text.Length > 0 ? o.Text : "Observed";
            if (!Double.IsNaN(o.FeelsC) && Math.Abs(o.FeelsC - o.TempC) >= 1) m.Detail += "  /  Feels " + Degrees(o.FeelsC, metric) + "\u00B0";
            m.Level = Unit01(o.TempC, -30, 50);
            double[] series = HourlySeries(live, delegate(WxPeriod p) { return p.TempF; });
            double min = Double.MaxValue, max = Double.MinValue;
            foreach (double v in series) if (!Double.IsNaN(v)) { min = Math.Min(min, v); max = Math.Max(max, v); }
            if (min <= max)
            {
                Trace(m, series, min - 2, max + 2);
                m.Scale = DegreesF(max, metric) + " " + TempUnit(metric);
                double lo = min - 2, hi = max + 2;
                m.Scaler = delegate(float f) { return DegreesF(lo + f * (hi - lo), metric) + " " + TempUnit(metric); };
            }
            m.High = !Double.IsNaN(o.TempC) && (o.TempC >= 35 || o.TempC <= -18);
        }

        private static double[] HourlySeries(LiveSnapshot live, Func<WxPeriod, double> pick)
        {
            var values = new List<double>();
            if (live.Hourly != null)
                for (int i = 0; i < Math.Min(24, live.Hourly.Length); i++) values.Add(pick(live.Hourly[i]));
            return values.ToArray();
        }

        private static void HourlyMeter(Meter m, LiveSnapshot live, bool metric, DateTime now)
        {
            if (!live.HasPlace || live.Hourly == null) { Missing(m, "Loading", live.HourlyInfo.Problem != null ? live.HourlyInfo : live.PlaceInfo, now, !live.HasPlace); return; }
            double[] pop = HourlySeries(live, delegate(WxPeriod p) { return p.Pop; });
            double peak = -1; int at = 0;
            for (int i = 0; i < pop.Length; i++) if (pop[i] > peak) { peak = pop[i]; at = i; }
            if (peak < 0) { NoMeasurement(m, "Rain chance unavailable"); return; }
            m.Ready = true;
            m.Name = "Rain chance";
            m.Value = Math.Round(peak).ToString("0", Inv); m.Unit = "%";
            WxPeriod when = live.Hourly[at];
            m.Detail = peak < 10 ? "Dry for the next 24 hours" : "Peak around " + when.Start.ToString("h tt", Inv) + "  /  " + when.Short;
            m.Level = (float)(peak / 100);
            m.Ceiling = 100; m.Scale = "100 %";
            m.Scaler = delegate(float f) { return Math.Round(f * 100).ToString("0", Inv) + " %"; };
            Trace(m, pop, 0, 100);
            m.High = peak >= 70;
        }

        private static void OutlookMeter(Meter m, LiveSnapshot live, bool metric, DateTime now)
        {
            WxDay[] days = live.Days();
            if (!live.HasPlace || days.Length == 0) { Missing(m, "Loading", live.ForecastInfo.Problem != null ? live.ForecastInfo : live.PlaceInfo, now, !live.HasPlace); return; }
            WxDay first = days[0];
            if (Double.IsNaN(first.HighF) && Double.IsNaN(first.LowF)) { NoMeasurement(m, "Temperature unavailable"); return; }
            m.Ready = true;
            m.Name = Double.IsNaN(first.HighF) ? "Forecast low" : "Forecast high";
            m.Value = DegreesF(Double.IsNaN(first.HighF) ? first.LowF : first.HighF, metric); m.Unit = TempUnit(metric);
            m.Detail = first.Short + (Double.IsNaN(first.HighF) || Double.IsNaN(first.LowF) ? "" : "  /  Low " + DegreesF(first.LowF, metric) + "\u00B0");
            var highs = new List<double>();
            double min = Double.MaxValue, max = Double.MinValue;
            foreach (WxDay d in days)
            {
                double v = Double.IsNaN(d.HighF) ? d.LowF : d.HighF;
                highs.Add(v);
                if (!Double.IsNaN(v)) { min = Math.Min(min, v); max = Math.Max(max, v); }
            }
            double lo = min - 3, hi = max + 3;
            m.Level = Unit01(Double.IsNaN(first.HighF) ? first.LowF : first.HighF, -20, 110);
            if (min > max) return;
            Trace(m, highs, lo, hi);
            m.Scale = DegreesF(max, metric) + " " + TempUnit(metric);
            m.Scaler = delegate(float f) { return DegreesF(lo + f * (hi - lo), metric) + " " + TempUnit(metric); };
        }

        private static void RadarMeter(Meter m, LiveSnapshot live, DateTime now)
        {
            RadarLoop r = live.Radar;
            if (!live.HasPlace || r == null || r.Coverage.Length == 0) { Missing(m, "Loading", live.RadarInfo.Problem != null ? live.RadarInfo : live.PlaceInfo, now, !live.HasPlace); return; }
            double cover = r.Coverage[r.Coverage.Length - 1];
            m.Ready = true;
            m.Name = "Radar echoes";
            m.Value = Math.Round(cover).ToString("0", Inv); m.Unit = "%";
            m.Detail = "Echo coverage  /  " + r.Station;
            m.Level = (float)Math.Min(1, cover / 100);
            m.Ceiling = 100; m.Scale = "100 %";
            m.Scaler = delegate(float f) { return Math.Round(f * 100).ToString("0", Inv) + " %"; };
            Trace(m, r.Coverage, 0, 100);
            m.High = cover >= 60;
        }

        private static void AlertMeter(Meter m, LiveSnapshot live, DateTime now)
        {
            if (!live.HasPlace || live.Alerts == null) { Missing(m, "Loading", live.AlertsInfo.Problem != null ? live.AlertsInfo : live.PlaceInfo, now, !live.HasPlace); return; }
            m.Ready = true;
            int count = live.Alerts.Length;
            m.Value = count.ToString("0", Inv);
            m.Detail = count == 0 ? "No active alerts" : live.Alerts[0].Event;
            m.Level = count == 0 ? 0 : live.Alerts[0].Rank / 4f;
            m.Ceiling = 4; m.Scale = "4 LEVELS";
            m.Scaler = delegate(float f) { return Math.Round(f * 4).ToString("0", Inv); };
            Trace(m, new double[] { m.Level * 4, m.Level * 4 }, 0, 4);
            m.High = count > 0 && live.Alerts[0].Rank >= 3;
        }

        private static void WindMeter(Meter m, LiveSnapshot live, bool metric, DateTime now)
        {
            WxObservation o = live.Observation;
            if (!live.HasPlace || o == null) { Missing(m, "Loading", live.ObservationInfo.Problem != null ? live.ObservationInfo : live.PlaceInfo, now, !live.HasPlace); return; }
            if (Double.IsNaN(o.WindKph)) { NoMeasurement(m, "Wind speed unavailable"); return; }
            m.Ready = true;
            m.Name = "Wind";
            m.Value = Speed(o.WindKph, metric); m.Unit = SpeedUnit(metric);
            m.Detail = (Bearing(o.WindDeg) + "  " + (Double.IsNaN(o.GustKph) ? "" : "Gust " + Speed(o.GustKph, metric) + " " + m.Unit)).Trim();
            if (!Double.IsNaN(o.Humidity))
                m.Detail += (m.Detail.Length == 0 ? "" : "  /  ") + "Humidity " + Math.Round(o.Humidity).ToString("0", Inv) + "%";
            double mph = o.WindKph / 1.609344, top = Math.Max(30, Math.Ceiling(mph / 10) * 10);
            m.Level = Unit01(mph, 0, top);
            double[] series = HourlySeries(live, delegate(WxPeriod p) { return p.WindMph; });
            Trace(m, series, 0, top);
            m.Ceiling = top;
            m.Scale = Speed(top * 1.609344, metric) + " " + SpeedUnit(metric);
            m.Scaler = delegate(float f) { return Speed(f * top * 1.609344, metric) + " " + SpeedUnit(metric); };
            m.High = mph >= 30;
        }

        private static void QuoteMeter(Meter m, LiveSnapshot live, int slotIndex, DateTime now)
        {
            QuoteSlot slot = live.Slot(slotIndex);
            if (slot == null) { m.Notice = "ADD SYMBOL"; m.Detail = "Add a symbol"; return; }
            Quote q = slot.Data;
            if (q == null) { Missing(m, "Loading", slot.Info, now, false); return; }
            m.Ready = true;
            m.Name = q.Name.Length > 0 ? q.Name : q.Symbol;
            m.Value = Price(q.Price);
            m.Unit = "";
            string session = q.Session(now);
            m.Detail = Percent2(q.Percent) + "  " + Signed(q.Change, Math.Abs(q.Price) >= 10 ? "0.00" : "0.0000") + (session.Length > 0 ? "  /  " + session : "");
            double min = Double.MaxValue, max = Double.MinValue;
            foreach (double v in q.Series) { min = Math.Min(min, v); max = Math.Max(max, v); }
            if (!Double.IsNaN(q.PreviousClose)) { min = Math.Min(min, q.PreviousClose); max = Math.Max(max, q.PreviousClose); }
            if (min > max) { min = q.Price * .99; max = q.Price * 1.01; }
            double pad = Math.Max((max - min) * .06, Math.Abs(q.Price) * 1e-4), lo = min - pad, hi = max + pad;
            m.Level = Unit01(q.Price, lo, hi);
            Trace(m, q.Series, lo, hi);
            m.Scale = Price(max);
            m.Scaler = delegate(float f) { return Price(lo + f * (hi - lo)); };
            m.High = !Double.IsNaN(q.Percent) && Math.Abs(q.Percent) >= 2;
        }

        private static void BoardMeter(Meter m, LiveSnapshot live, DateTime now)
        {
            int up = 0, down = 0, reported = 0;
            var line = new System.Text.StringBuilder();
            foreach (QuoteSlot slot in live.Quotes)
            {
                if (slot.Data == null) continue;
                double pct = slot.Data.Percent;
                if (!Double.IsNaN(pct)) reported++;
                if (pct > 0) up++; else if (pct < 0) down++;
                if (line.Length < 60) line.Append(slot.Symbol).Append(' ').Append(Percent2(pct)).Append("  ");
            }
            if (live.Quotes.Length == 0) { m.Notice = "ADD SYMBOL"; m.Detail = "Add a symbol"; return; }
            if (reported == 0)
            {
                if (Array.Exists(live.Quotes, q => q.Data != null)) NoMeasurement(m, "No previous close");
                else Missing(m, "Loading", live.Quotes[0].Info, now, false);
                return;
            }
            m.Ready = true;
            m.Value = up + " / " + reported; m.Unit = "UP";
            m.Detail = line.ToString().Trim();
            m.Level = up / (float)reported;
            m.Ceiling = reported; m.Scale = reported + " SYMBOLS";
            m.Scaler = delegate(float f) { return Math.Round(f * reported).ToString("0", Inv); };
            Trace(m, new double[] { up, up }, 0, reported);
            m.High = down > up;
        }

        // ---- Deck stat readings ----

        internal static string DeckLiveReading(int liveIndex, LiveSnapshot live)
        {
            live = live ?? LiveSnapshot.Empty;
            bool metric = live.Settings.Metric;
            DateTime now = live.Clock;
            if (liveIndex >= DeckWeatherStats)
            {
                QuoteSlot slot = live.Slot(liveIndex - DeckWeatherStats);
                if (slot == null) return "Add a symbol";
                if (slot.Data == null) return slot.Info.StateAt(now) == LiveState.Offline ? "Offline" : "Loading";
                return Price(slot.Data.Price) + "  " + Percent2(slot.Data.Percent);
            }
            if (!live.HasPlace) return "Set a place";
            WxObservation o = live.Observation;
            switch (liveIndex)
            {
                case 0:
                    return o == null ? Pending(live.ObservationInfo, now) : Degrees(o.TempC, metric) + " " + TempUnit(metric);
                case 1:
                    return o == null ? Pending(live.ObservationInfo, now) : o.Text.Length > 0 ? o.Text : "Observed";
                case 2:
                    return o == null || Double.IsNaN(o.WindKph) ? Pending(live.ObservationInfo, now) :
                        (Bearing(o.WindDeg) + " " + Speed(o.WindKph, metric) + " " + SpeedUnit(metric)).Trim();
                case 3:
                {
                    WxDay[] days = live.Days();
                    if (days.Length == 0) return Pending(live.ForecastInfo, now);
                    return "H " + DegreesF(days[0].HighF, metric) + "\u00B0  L " + DegreesF(days[0].LowF, metric) + "\u00B0";
                }
                case 4:
                {
                    if (live.Hourly == null) return Pending(live.HourlyInfo, now);
                    double peak = 0;
                    for (int i = 0; i < Math.Min(12, live.Hourly.Length); i++) if (!Double.IsNaN(live.Hourly[i].Pop)) peak = Math.Max(peak, live.Hourly[i].Pop);
                    return Math.Round(peak).ToString("0", Inv) + "%";
                }
                case 5:
                    return live.Alerts == null ? Pending(live.AlertsInfo, now) : live.Alerts.Length == 0 ? "None" : live.Alerts[0].Event;
                default:
                    return live.Radar == null ? Pending(live.RadarInfo, now) : live.Radar.Station + "  " + Math.Round(live.Radar.Coverage[live.Radar.Coverage.Length - 1]).ToString("0", Inv) + "% echo";
            }
        }

        private static string Pending(FeedInfo info, DateTime now) { return info.StateAt(now) == LiveState.Offline ? "Offline" : "Loading"; }

        // Names for deck tiles whose caption depends on the settings (a quote shows its symbol).
        internal static string DeckLiveCaption(int liveIndex, LiveSnapshot live)
        {
            if (liveIndex >= DeckWeatherStats && live != null) return live.Settings.Symbol(liveIndex - DeckWeatherStats) ?? DeckLiveNames[liveIndex];
            return DeckLiveNames[liveIndex];
        }
    }
}
