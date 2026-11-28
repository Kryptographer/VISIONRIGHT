using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Visionright
{
    [Flags]
    internal enum LiveNeed { None = 0, Weather = 1, Radar = 2, Markets = 4 }

    // What the live widgets look up. A blank place means no weather request is ever made.
    internal sealed class LiveSettings
    {
        internal const int PlaceLimit = 64, RadarLimit = 16, WatchLimit = 6;
        internal static readonly string[] DefaultWatchlist = { "^GSPC", "^IXIC", "^DJI", "BTC-USD", "AAPL", "NVDA" };
        internal static readonly LiveSettings Default = new LiveSettings("", "", false, DefaultWatchlist);
        internal readonly string Place, Radar;
        internal readonly bool Metric;
        private readonly string[] watchlist;

        internal LiveSettings(string place, string radar, bool metric, string[] symbols)
        {
            Place = CleanPlace(place); Radar = CleanRadar(radar); Metric = metric;
            var list = new List<string>();
            foreach (string symbol in symbols ?? new string[0])
            {
                string clean = CleanSymbol(symbol);
                if (clean != null && !list.Contains(clean) && list.Count < WatchLimit) list.Add(clean);
            }
            watchlist = list.ToArray();
        }

        internal string[] Watchlist { get { return (string[])watchlist.Clone(); } }
        internal int Symbols { get { return watchlist.Length; } }
        internal string Symbol(int slot) { return slot >= 0 && slot < watchlist.Length ? watchlist[slot] : null; }
        internal string WatchlistText { get { return String.Join(", ", watchlist); } }

        internal bool Same(LiveSettings other)
        {
            return other != null && Place == other.Place && Radar == other.Radar && Metric == other.Metric &&
                String.Join(",", watchlist) == String.Join(",", other.watchlist);
        }

        internal static string CleanPlace(string text)
        {
            if (String.IsNullOrEmpty(text)) return "";
            var clean = new StringBuilder(text.Length);
            foreach (char ch in text) if (!Char.IsControl(ch)) clean.Append(ch);
            string place = System.Text.RegularExpressions.Regex.Replace(clean.ToString().Trim(), @"\s+", " ");
            if (place.Length > PlaceLimit) place = place.Substring(0, PlaceLimit).TrimEnd();
            return place;
        }

        // A RIDGE site such as KOKX or a region such as CONUS or NORTHEAST. Blank (or "auto") means the site the National Weather Service assigns to the place.
        internal static string CleanRadar(string text)
        {
            string station = (text ?? "").Trim().ToUpperInvariant();
            if (station.Length < 3 || station.Length > RadarLimit || station == "AUTO") return "";
            foreach (char ch in station) if (!(ch >= 'A' && ch <= 'Z') && !(ch >= '0' && ch <= '9') && ch != '-' && ch != '_') return "";
            return station;
        }

        // Yahoo tickers: letters and digits plus . - = ^ (BRK-B, ^GSPC, EURUSD=X, BTC-USD).
        internal static string CleanSymbol(string text)
        {
            string symbol = (text ?? "").Trim().ToUpperInvariant();
            if (symbol.Length == 0 || symbol.Length > 15) return null;
            for (int i = 0; i < symbol.Length; i++)
            {
                char ch = symbol[i];
                bool word = (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9');
                if (!word && !(i > 0 && (ch == '.' || ch == '-' || ch == '=')) && !(i == 0 && ch == '^')) return null;
            }
            return symbol;
        }

        internal static string[] SplitSymbols(string text)
        {
            return (text ?? "").Split(new[] { ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        }
    }

    internal enum LiveState { Waiting, Live, Stale, Offline }

    // Bookkeeping for one source. Stale means older than three refresh intervals; Offline means it never worked.
    internal sealed class FeedInfo
    {
        internal static readonly FeedInfo None = new FeedInfo(DateTime.MinValue, null, 60);
        internal readonly DateTime Updated;
        internal readonly string Problem;
        internal readonly int Interval;

        internal FeedInfo(DateTime updated, string problem, int interval) { Updated = updated; Problem = problem; Interval = interval; }
        internal bool Ever { get { return Updated != DateTime.MinValue; } }
        internal FeedInfo Good(DateTime now, int interval) { return new FeedInfo(now, null, interval); }
        internal FeedInfo Bad(string problem) { return new FeedInfo(Updated, problem, Interval); }

        internal LiveState StateAt(DateTime now)
        {
            if (!Ever) return Problem == null ? LiveState.Waiting : LiveState.Offline;
            return (now - Updated).TotalSeconds > 3 * Interval + 30 ? LiveState.Stale : LiveState.Live;
        }

        internal string Age(DateTime now)
        {
            double seconds = Math.Max(0, (now - Updated).TotalSeconds);
            if (!Ever) return "--";
            if (seconds < 90) return Math.Round(seconds).ToString("0", CultureInfo.InvariantCulture) + " S";
            if (seconds < 5400) return Math.Round(seconds / 60).ToString("0", CultureInfo.InvariantCulture) + " MIN";
            return Math.Round(seconds / 3600).ToString("0", CultureInfo.InvariantCulture) + " H";
        }
    }

    internal sealed class WxPlace
    {
        internal string Label = "", Office = "", RadarStation = "", ForecastUrl, HourlyUrl, StationsUrl;
        internal double Lat, Lon;
    }

    // Missing values are NaN. Temperatures are Celsius, wind km/h, pressure Pa, visibility meters.
    internal sealed class WxObservation
    {
        internal DateTime TimeUtc;
        internal string Station = "", Text = "";
        internal double TempC = Double.NaN, FeelsC = Double.NaN, DewC = Double.NaN, Humidity = Double.NaN, WindKph = Double.NaN,
            GustKph = Double.NaN, WindDeg = Double.NaN, PressurePa = Double.NaN, VisibilityM = Double.NaN;
    }

    internal sealed class WxPeriod
    {
        internal string Name = "", Short = "", WindDir = "";
        internal DateTimeOffset Start, End;
        internal bool Day;
        internal double TempF = Double.NaN, Pop = Double.NaN, WindMph = Double.NaN, Humidity = Double.NaN;
    }

    internal sealed class WxDay
    {
        internal string Label = "", Short = "";
        internal DateTime Date;
        internal double HighF = Double.NaN, LowF = Double.NaN, Pop = Double.NaN;
    }

    internal sealed class WxAlert
    {
        internal string Event = "", Headline = "", Severity = "";
        internal DateTimeOffset? Ends;
        // 4 extreme, 3 severe, 2 moderate, 1 minor, 0 unknown.
        internal int Rank;
    }

    // Radar frames are plain pixels so the render thread owns every GDI+ object it draws with.
    internal sealed class RadarLoop
    {
        internal string Station = "";
        internal DateTime Updated;
        internal int Width, Height;
        internal int[][] Frames = new int[0][];
        internal double[] Coverage = new double[0];
    }

    internal sealed class Quote
    {
        internal string Symbol = "", Name = "", Currency = "", Exchange = "", Kind = "";
        internal double Price = Double.NaN, PreviousClose = Double.NaN, DayHigh = Double.NaN, DayLow = Double.NaN, Volume = Double.NaN,
            High52 = Double.NaN, Low52 = Double.NaN;
        internal long MarketTime, SessionStart, SessionEnd, PreStart, PostEnd;
        internal double[] Series = new double[0];
        internal long[] Times = new long[0];
        internal double Change { get { return Price - PreviousClose; } }
        internal double Percent { get { return PreviousClose > 0 ? (Price - PreviousClose) / PreviousClose * 100 : Double.NaN; } }
        internal bool Crypto { get { return Kind == "CRYPTOCURRENCY"; } }

        // OPEN, PRE-MARKET, AFTER HOURS or CLOSED at the given UTC time.
        internal string Session(DateTime utc)
        {
            long now = (long)(utc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
            if (SessionEnd <= SessionStart) return "";
            if (now >= SessionStart && now < SessionEnd) return "OPEN";
            if (PreStart > 0 && now >= PreStart && now < SessionStart) return "PRE-MARKET";
            if (PostEnd > 0 && now >= SessionEnd && now < PostEnd) return "AFTER HOURS";
            return "CLOSED";
        }
    }

    internal sealed class QuoteSlot
    {
        internal string Symbol = "";
        internal Quote Data;
        internal FeedInfo Info = FeedInfo.None;
    }

    // Immutable by convention: the service copies, edits the copy, then publishes it. Render threads only read.
    internal sealed class LiveSnapshot
    {
        internal static readonly LiveSnapshot Empty = new LiveSnapshot();
        internal LiveSettings Settings = LiveSettings.Default;
        internal WxPlace Place;
        internal FeedInfo PlaceInfo = FeedInfo.None, ObservationInfo = FeedInfo.None, ForecastInfo = FeedInfo.None, HourlyInfo = FeedInfo.None,
            AlertsInfo = FeedInfo.None, RadarInfo = FeedInfo.None;
        internal WxObservation Observation;
        internal WxPeriod[] Forecast, Hourly;
        internal WxAlert[] Alerts;
        internal RadarLoop Radar;
        internal QuoteSlot[] Quotes = new QuoteSlot[0];
        // Tests freeze time; production leaves this empty and reads the clock.
        internal DateTime? Frozen;
        internal DateTime Clock { get { return Frozen ?? DateTime.UtcNow; } }

        internal LiveSnapshot Copy() { return (LiveSnapshot)MemberwiseClone(); }
        internal bool HasPlace { get { return Settings.Place.Length > 0; } }

        internal QuoteSlot Slot(int index)
        {
            return index >= 0 && index < Quotes.Length ? Quotes[index] : null;
        }

        internal WxDay[] Days()
        {
            return Nws.Days(Forecast);
        }
    }
}
