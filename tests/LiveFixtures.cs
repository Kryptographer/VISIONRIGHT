using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Visionright
{
    // Frozen copies of the response shapes the National Weather Service and Yahoo Finance send, built in code so the
    // offline self-test never touches the network.
    internal static class LiveFixtures
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        // Friday 27 November 2026, 2:30 PM in New York: the market is open and the observation is a few minutes old.
        internal static readonly DateTime Now = new DateTime(2026, 11, 27, 19, 30, 0, DateTimeKind.Utc);
        internal const string Points = "{\"properties\":{\"gridId\":\"OKX\",\"forecast\":\"https://api.weather.gov/gridpoints/OKX/34,42/forecast\"," +
            "\"forecastHourly\":\"https://api.weather.gov/gridpoints/OKX/34,42/forecast/hourly\"," +
            "\"observationStations\":\"https://api.weather.gov/gridpoints/OKX/34,42/stations\",\"radarStation\":\"KDIX\"," +
            "\"relativeLocation\":{\"properties\":{\"city\":\"New York\",\"state\":\"NY\"}}}}";
        internal const string Stations = "{\"features\":[{\"properties\":{\"stationIdentifier\":\"KNYC\"}},{\"properties\":{\"stationIdentifier\":\"KLGA\"}}," +
            "{\"properties\":{\"stationIdentifier\":\"bad station\"}}]}";
        internal const string Observation = "{\"properties\":{\"stationId\":\"KNYC\",\"timestamp\":\"2026-11-27T19:18:00+00:00\",\"textDescription\":\"Cloudy\"," +
            "\"temperature\":{\"unitCode\":\"wmoUnit:degC\",\"value\":8.9},\"dewpoint\":{\"unitCode\":\"wmoUnit:degC\",\"value\":4.4}," +
            "\"windDirection\":{\"unitCode\":\"wmoUnit:degree_(angle)\",\"value\":240},\"windSpeed\":{\"unitCode\":\"wmoUnit:km_h-1\",\"value\":16.56}," +
            "\"windGust\":{\"unitCode\":\"wmoUnit:km_h-1\",\"value\":46.44},\"barometricPressure\":{\"unitCode\":\"wmoUnit:Pa\",\"value\":99870}," +
            "\"visibility\":{\"unitCode\":\"wmoUnit:m\",\"value\":16090},\"relativeHumidity\":{\"unitCode\":\"wmoUnit:percent\",\"value\":73.4}," +
            "\"windChill\":{\"unitCode\":\"wmoUnit:degC\",\"value\":6.4},\"heatIndex\":{\"unitCode\":\"wmoUnit:degC\",\"value\":null}}}";
        internal const string Alerts = "{\"features\":[" +
            "{\"properties\":{\"event\":\"Wind Advisory\",\"headline\":\"Wind Advisory until 9 PM\",\"severity\":\"Minor\",\"status\":\"Actual\",\"messageType\":\"Alert\",\"ends\":\"2026-11-27T21:00:00-05:00\"}}," +
            "{\"properties\":{\"event\":\"Flood Watch\",\"headline\":\"Flood Watch through tonight\",\"severity\":\"Severe\",\"status\":\"Actual\",\"messageType\":\"Alert\",\"ends\":\"2026-11-28T06:00:00-05:00\"}}," +
            "{\"properties\":{\"event\":\"Test Message\",\"severity\":\"Minor\",\"status\":\"Test\",\"messageType\":\"Alert\"}}]}";
        internal const string NoAlerts = "{\"features\":[]}";

        private static readonly string[] Names = { "This Afternoon", "Tonight", "Saturday", "Saturday Night", "Sunday", "Sunday Night", "Monday",
            "Monday Night", "Tuesday", "Tuesday Night", "Wednesday", "Wednesday Night", "Thursday", "Thursday Night" };
        private static readonly string[] Skies = { "Chance Rain Showers", "Mostly Cloudy", "Partly Sunny", "Clear", "Sunny", "Mostly Clear", "Chance Rain",
            "Rain Likely", "Mostly Sunny", "Slight Chance Snow", "Cloudy", "Mostly Cloudy", "Sunny", "Clear" };

        // The daily forecast: day and night periods starting this afternoon at 2 PM (UTC-5).
        internal static string Forecast()
        {
            var sb = new StringBuilder("{\"properties\":{\"periods\":[");
            DateTimeOffset start = new DateTimeOffset(2026, 11, 27, 14, 0, 0, TimeSpan.FromHours(-5));
            for (int i = 0; i < Names.Length; i++)
            {
                bool day = i % 2 == 0;
                DateTimeOffset from = i == 0 ? start : i == 1 ? new DateTimeOffset(2026, 11, 27, 18, 0, 0, TimeSpan.FromHours(-5)) :
                    new DateTimeOffset(2026, 11, 28, 6, 0, 0, TimeSpan.FromHours(-5)).AddDays((i - 2) / 2).AddHours(day ? 0 : 12);
                int temp = day ? 55 - (i % 6) * 2 + (i / 5) : 44 - (i % 5);
                sb.Append(i > 0 ? "," : "").Append("{\"name\":\"").Append(Names[i]).Append("\",\"startTime\":\"").Append(from.ToString("yyyy-MM-ddTHH:mm:sszzz", Inv))
                    .Append("\",\"endTime\":\"").Append(from.AddHours(12).ToString("yyyy-MM-ddTHH:mm:sszzz", Inv)).Append("\",\"isDaytime\":").Append(day ? "true" : "false")
                    .Append(",\"temperature\":").Append(temp).Append(",\"temperatureUnit\":\"F\",\"probabilityOfPrecipitation\":{\"value\":")
                    .Append(i == 0 ? "74" : i == 1 ? "20" : i % 3 == 0 ? "5" : "null").Append("},\"windSpeed\":\"").Append(10 + i).Append(" to ").Append(15 + i)
                    .Append(" mph\",\"windDirection\":\"SW\",\"shortForecast\":\"").Append(Skies[i]).Append("\"}");
            }
            return sb.Append("]}}").ToString();
        }

        // 48 hourly periods starting at 2 PM, temperature swinging between the low 40s and mid 50s.
        internal static string Hourly()
        {
            var sb = new StringBuilder("{\"properties\":{\"periods\":[");
            DateTimeOffset start = new DateTimeOffset(2026, 11, 27, 14, 0, 0, TimeSpan.FromHours(-5));
            for (int i = 0; i < 48; i++)
            {
                DateTimeOffset from = start.AddHours(i);
                int temp = (int)Math.Round(49 + 6 * Math.Sin((i - 2) / 24.0 * 2 * Math.PI));
                int pop = i < 6 ? 74 - i * 12 : i > 14 && i < 20 ? 30 + (i - 14) * 6 : 5;
                sb.Append(i > 0 ? "," : "").Append("{\"startTime\":\"").Append(from.ToString("yyyy-MM-ddTHH:mm:sszzz", Inv)).Append("\",\"endTime\":\"")
                    .Append(from.AddHours(1).ToString("yyyy-MM-ddTHH:mm:sszzz", Inv)).Append("\",\"isDaytime\":").Append(from.Hour >= 7 && from.Hour < 17 ? "true" : "false")
                    .Append(",\"temperature\":").Append(temp).Append(",\"temperatureUnit\":\"F\",\"probabilityOfPrecipitation\":{\"value\":").Append(Math.Max(0, pop))
                    .Append("},\"relativeHumidity\":{\"value\":70},\"windSpeed\":\"").Append(8 + i % 9).Append(" mph\",\"windDirection\":\"SW\",\"shortForecast\":\"Cloudy\"}");
            }
            return sb.Append("]}}").ToString();
        }

        // A one-day, five-minute Yahoo chart. `crypto` trades around the clock; otherwise the session is 9:30-16:00 in New York.
        internal static string Chart(string symbol, string name, string kind, double previous, double price, int seed, bool crypto)
        {
            long open = 1795789800, close = open + 23400;
            long start = crypto ? 1795737600 : open, end = crypto ? 1795824000 : close;
            long nowSeconds = (long)(Now - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
            var stamps = new List<long>();
            for (long t = crypto ? nowSeconds - 86400 + 300 : open; t <= nowSeconds; t += 300) stamps.Add(t);
            var sb = new StringBuilder();
            sb.Append("{\"chart\":{\"result\":[{\"meta\":{\"currency\":\"USD\",\"symbol\":\"").Append(symbol).Append("\",\"exchangeName\":\"NMS\",\"instrumentType\":\"").Append(kind)
                .Append("\",\"regularMarketTime\":").Append(nowSeconds).Append(",\"regularMarketPrice\":").Append(price.ToString("R", Inv))
                .Append(",\"regularMarketDayHigh\":").Append((Math.Max(price, previous) * 1.004).ToString("R", Inv)).Append(",\"regularMarketDayLow\":")
                .Append((Math.Min(price, previous) * .996).ToString("R", Inv)).Append(",\"regularMarketVolume\":22683910,\"fiftyTwoWeekHigh\":").Append((price * 1.1).ToString("R", Inv))
                .Append(",\"fiftyTwoWeekLow\":").Append((price * .7).ToString("R", Inv)).Append(",\"longName\":\"").Append(name).Append("\",\"previousClose\":")
                .Append(previous.ToString("R", Inv)).Append(",\"chartPreviousClose\":").Append(previous.ToString("R", Inv))
                .Append(",\"currentTradingPeriod\":{\"pre\":{\"end\":").Append(open).Append(",\"start\":").Append(open - 19800).Append("},\"regular\":{\"end\":").Append(end)
                .Append(",\"start\":").Append(start).Append("},\"post\":{\"end\":").Append(close + 25200).Append(",\"start\":").Append(close).Append("}}},\"timestamp\":[");
            for (int i = 0; i < stamps.Count; i++) sb.Append(i > 0 ? "," : "").Append(stamps[i]);
            sb.Append("],\"indicators\":{\"quote\":[{\"close\":[");
            for (int i = 0; i < stamps.Count; i++)
            {
                double progress = stamps.Count < 2 ? 1 : i / (double)(stamps.Count - 1);
                double wobble = (Noise(i, seed) - .5) * Math.Abs(price - previous) * .6 + Math.Sin(i * .21 + seed) * Math.Abs(price - previous) * .25;
                double v = i == stamps.Count - 1 ? price : previous + (price - previous) * progress + wobble;
                sb.Append(i > 0 ? "," : "").Append(i == 7 ? "null" : v.ToString("R", Inv));
            }
            return sb.Append("]}]}}],\"error\":null}}").ToString();
        }

        private static double Noise(int i, int seed)
        {
            unchecked
            {
                uint h = (uint)(i * 374761393 + seed * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777216.0;
            }
        }

        internal const string MissingSymbol = "{\"chart\":{\"result\":null,\"error\":{\"code\":\"Not Found\",\"description\":\"No data found, symbol may be delisted\"}}}";

        internal static string ChartFor(string symbol)
        {
            switch (symbol)
            {
                case "^GSPC": return Chart(symbol, "S&P 500", "INDEX", 7182.78, 7297.49, 1, false);
                case "^IXIC": return Chart(symbol, "NASDAQ Composite", "INDEX", 24310.5, 24188.2, 2, false);
                case "^DJI": return Chart(symbol, "Dow Jones Industrial Average", "INDEX", 47990.1, 48404.9, 3, false);
                case "BTC-USD": return Chart(symbol, "Bitcoin USD", "CRYPTOCURRENCY", 60495.95, 59766.14, 4, true);
                case "AAPL": return Chart(symbol, "Apple Inc.", "EQUITY", 355.58, 358.54, 5, false);
                case "NVDA": return Chart(symbol, "NVIDIA Corporation", "EQUITY", 211.9, 204.35, 6, false);
                default: return MissingSymbol;
            }
        }

        // A multi-frame GIF shaped like a RIDGE image: banner, white map with a pale sea, legend strip, and a storm that drifts east.
        // Written by hand (palette indexes, literal LZW codes) so the frames are exact and independent of the platform's GIF encoder.
        internal static byte[] RadarGif(int frames)
        {
            const int w = 600, h = 550;
            int[] palette = { 0xFFFFFF, 0x283C6E, 0x32323C, 0xC4E8F2, 0x961414, 0x000000, 0xC8C8C8, 0x6478C8, 0x00C800, 0xFFE600, 0xFF8C00, 0xE60000 };
            using (var stream = new MemoryStream())
            using (var gif = new BinaryWriter(stream))
            {
                gif.Write(Encoding.ASCII.GetBytes("GIF89a"));
                gif.Write((short)w); gif.Write((short)h); gif.Write((byte)0xF7); gif.Write((byte)0); gif.Write((byte)0);
                for (int i = 0; i < 256; i++)
                {
                    int rgb = i < palette.Length ? palette[i] : 0;
                    gif.Write((byte)(rgb >> 16)); gif.Write((byte)(rgb >> 8)); gif.Write((byte)rgb);
                }
                for (int f = 0; f < frames; f++)
                {
                    gif.Write(new byte[] { 0x21, 0xF9, 4, 0, 20, 0, 0, 0 });
                    gif.Write((byte)0x2C); gif.Write((short)0); gif.Write((short)0); gif.Write((short)w); gif.Write((short)h); gif.Write((byte)0);
                    gif.Write((byte)8);
                    WriteLzw(gif, RadarPixels(f, frames, w, h));
                }
                gif.Write((byte)0x3B);
                gif.Flush();
                return stream.ToArray();
            }
        }

        // Every pixel as a literal code, with a clear code often enough that the code size never grows past nine bits.
        private static void WriteLzw(BinaryWriter gif, byte[] pixels)
        {
            var bits = new List<byte>();
            int buffer = 0, count = 0;
            Action<int> put = delegate(int code)
            {
                buffer |= code << count; count += 9;
                while (count >= 8) { bits.Add((byte)buffer); buffer >>= 8; count -= 8; }
            };
            put(256);
            for (int i = 0; i < pixels.Length; i++)
            {
                put(pixels[i]);
                if (i % 250 == 249) put(256);
            }
            put(257);
            if (count > 0) bits.Add((byte)buffer);
            for (int at = 0; at < bits.Count; at += 255)
            {
                int n = Math.Min(255, bits.Count - at);
                gif.Write((byte)n);
                gif.Write(bits.GetRange(at, n).ToArray());
            }
            gif.Write((byte)0);
        }

        private static byte[] RadarPixels(int f, int frames, int w, int h)
        {
            var px = new byte[w * h];
            Action<int, int, byte> plot = delegate(int x, int y, byte c) { if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = c; };
            Action<int, int, int, int, byte, int> line = delegate(int x1, int y1, int x2, int y2, byte c, int thick)
            {
                int steps = Math.Max(Math.Abs(x2 - x1), Math.Abs(y2 - y1));
                for (int s = 0; s <= steps; s++)
                {
                    int x = x1 + (x2 - x1) * s / Math.Max(1, steps), y = y1 + (y2 - y1) * s / Math.Max(1, steps);
                    for (int t = 0; t < thick; t++) plot(x + t, y, c);
                }
            };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = (byte)(y < 24 ? 1 : y >= 525 ? 2 : x >= 300 && y >= 380 ? 3 : 0);
            for (int i = 0; i < 14; i++) line(i * 46, 24, i * 46 + 60, 524, 6, 1);
            for (int i = 0; i < 6; i++) line(20 + i * 90, 40, 140 + i * 70, 520, 4, 2);
            line(200, 24, 230, 330, 5, 1); line(230, 330, 520, 340, 5, 1);
            double cx = 130 + 300.0 * f / Math.Max(1, frames - 1), cy = 230 + 30 * Math.Sin(f * .6);
            for (int b = 0; b < 5; b++)
            {
                double rad = 120 - b * 22;
                for (int y = (int)(cy - rad); y <= cy + rad; y++)
                    for (int x = (int)(cx - rad); x <= cx + rad; x++)
                    {
                        double dx = (x - cx) / rad, dy = (y - cy) / (rad * .7);
                        if (dx * dx + dy * dy <= 1 && y >= 24 && y < 525) plot(x, y, (byte)(7 + b));
                    }
            }
            return px;
        }

        // Every response a place and watchlist need, keyed by what the real services are asked.
        internal static LiveResponse Respond(LiveRequest request)
        {
            string url = request.Url.AbsoluteUri;
            var ok = new LiveResponse { Status = 200 };
            if (url.StartsWith("https://forecast.weather.gov/zipcity.php", StringComparison.Ordinal))
                return new LiveResponse { Status = 302, Location = "https://forecast.weather.gov/MapClick.php?CityName=New+York&state=NY&site=OKX&lat=40.7198&lon=-73.993" };
            if (url.StartsWith("https://api.weather.gov/points/", StringComparison.Ordinal)) ok.Body = Encoding.UTF8.GetBytes(Points);
            else if (url.EndsWith("/stations", StringComparison.Ordinal)) ok.Body = Encoding.UTF8.GetBytes(Stations);
            else if (url.EndsWith("/observations/latest", StringComparison.Ordinal)) ok.Body = Encoding.UTF8.GetBytes(Observation);
            else if (url.EndsWith("/forecast", StringComparison.Ordinal)) ok.Body = Encoding.UTF8.GetBytes(Forecast());
            else if (url.EndsWith("/forecast/hourly", StringComparison.Ordinal)) ok.Body = Encoding.UTF8.GetBytes(Hourly());
            else if (url.Contains("/alerts/active")) ok.Body = Encoding.UTF8.GetBytes(Alerts);
            else if (url.EndsWith("_loop.gif", StringComparison.Ordinal)) { ok.Body = RadarGif(6); ok.ETag = "\"r1\""; ok.Modified = Now.AddMinutes(-3); }
            else if (url.StartsWith("https://query1.finance.yahoo.com/v8/finance/chart/", StringComparison.Ordinal))
            {
                string symbol = Uri.UnescapeDataString(url.Substring(url.LastIndexOf('/') + 1).Split('?')[0]);
                string json = ChartFor(symbol);
                ok.Status = json == MissingSymbol ? 404 : 200;
                ok.Body = Encoding.UTF8.GetBytes(json);
            }
            else ok.Status = 404;
            return ok;
        }

        // The settings the fixture was built for.
        internal static LiveSettings Settings(bool metric = false)
        {
            return new LiveSettings("10001", "", metric, new[] { "^GSPC", "^IXIC", "^DJI", "BTC-USD", "AAPL", "NVDA" });
        }

        // A fully loaded snapshot produced by the real parsers and service from the fixture responses.
        private static LiveSnapshot loadedUs, loadedMetric;
        internal static LiveSnapshot Loaded(bool metric = false)
        {
            if (metric ? loadedMetric != null : loadedUs != null) return metric ? loadedMetric : loadedUs;
            double clock = 1000;
            var data = new LiveData(Respond, delegate { return clock; }, delegate { return Now; });
            data.Configure(Settings(metric));
            data.Want(LiveNeed.Weather | LiveNeed.Radar | LiveNeed.Markets);
            data.Pump();
            LiveSnapshot snap = data.Current.Copy();
            snap.Frozen = Now;
            data.Dispose();
            if (metric) loadedMetric = snap; else loadedUs = snap;
            return snap;
        }

        // What every widget sees when nothing can be reached.
        internal static LiveSnapshot Offline()
        {
            double clock = 1000;
            var data = new LiveData(delegate(LiveRequest r) { throw new LiveException("No connection."); }, delegate { return clock; }, delegate { return Now; });
            data.Configure(Settings());
            data.Want(LiveNeed.Weather | LiveNeed.Radar | LiveNeed.Markets);
            data.Pump();
            LiveSnapshot snap = data.Current.Copy();
            snap.Frozen = Now;
            data.Dispose();
            return snap;
        }
    }
}
