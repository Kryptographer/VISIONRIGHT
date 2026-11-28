using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Visionright
{
    // Small helpers for walking the dictionaries and arrays JavaScriptSerializer produces.
    internal static class LiveJson
    {
        internal static object Parse(byte[] body)
        {
            try
            {
                string text = Encoding.UTF8.GetString(body).TrimStart('\uFEFF');
                return new JavaScriptSerializer { MaxJsonLength = 4 * 1024 * 1024, RecursionLimit = 24 }.DeserializeObject(text);
            }
            catch (ArgumentException) { throw new FormatException("Unexpected data format."); }
            catch (InvalidOperationException) { throw new FormatException("Unexpected data format."); }
        }

        internal static object Get(object node, string key)
        {
            var map = node as IDictionary<string, object>;
            object value;
            return map != null && map.TryGetValue(key, out value) ? value : null;
        }

        internal static object Dig(object node, params string[] path)
        {
            foreach (string key in path) node = Get(node, key);
            return node;
        }

        internal static object[] Items(object node)
        {
            if (node is string || node is IDictionary<string, object>) return new object[0];
            var list = node as System.Collections.IEnumerable;
            if (list == null) return new object[0];
            var items = new List<object>();
            foreach (object item in list) items.Add(item);
            return items.ToArray();
        }

        internal static string Text(object node)
        {
            return node as string;
        }

        internal static double Number(object node)
        {
            if (node == null || node is bool) return Double.NaN;
            string text = node as string;
            if (text != null)
            {
                double parsed;
                return Double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) && !Double.IsInfinity(parsed) ? parsed : Double.NaN;
            }
            if (!(node is IConvertible) || node is DateTime) return Double.NaN;
            try
            {
                double value = Convert.ToDouble(node, CultureInfo.InvariantCulture);
                return Double.IsInfinity(value) ? Double.NaN : value;
            }
            catch (FormatException) { return Double.NaN; }
            catch (InvalidCastException) { return Double.NaN; }
            catch (OverflowException) { return Double.NaN; }
        }
    }

    // Parsers for the National Weather Service API (api.weather.gov) and the RIDGE radar images.
    internal static class Nws
    {
        internal const string Host = "api.weather.gov";
        private const int MaxFrames = 14;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly Regex Coordinates = new Regex(@"^\s*(-?\d{1,2}(?:\.\d+)?)\s*(?:,|;|\s)\s*(-?\d{1,3}(?:\.\d+)?)\s*$", RegexOptions.CultureInvariant);

        internal static bool IsNwsUrl(string address)
        {
            Uri url;
            return Uri.TryCreate(address, UriKind.Absolute, out url) && url.Scheme == Uri.UriSchemeHttps &&
                String.Equals(url.Host, Host, StringComparison.OrdinalIgnoreCase) && url.UserInfo.Length == 0;
        }

        internal static bool TryCoordinates(string text, out double lat, out double lon)
        {
            lat = lon = 0;
            Match m = Coordinates.Match(text ?? "");
            return m.Success && Double.TryParse(m.Groups[1].Value, NumberStyles.Float, Inv, out lat) &&
                Double.TryParse(m.Groups[2].Value, NumberStyles.Float, Inv, out lon) &&
                lat >= -90 && lat <= 90 && lon >= -180 && lon <= 180;
        }

        // weather.gov answers a ZIP code or "City, ST" with a redirect whose query carries the coordinates.
        internal static bool TryLocation(string redirect, out double lat, out double lon, out string label)
        {
            lat = lon = 0; label = "";
            Uri url;
            if (String.IsNullOrEmpty(redirect) || !Uri.TryCreate(new Uri("https://forecast.weather.gov/"), redirect, out url) ||
                !url.Host.EndsWith("weather.gov", StringComparison.OrdinalIgnoreCase)) return false;
            var query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string pair in url.Query.TrimStart('?').Split('&'))
            {
                int eq = pair.IndexOf('=');
                if (eq > 0) query[pair.Substring(0, eq)] = Uri.UnescapeDataString(pair.Substring(eq + 1).Replace('+', ' '));
            }
            string a, b, city, state;
            if (!(query.TryGetValue("lat", out a) && query.TryGetValue("lon", out b)) &&
                !(query.TryGetValue("textField1", out a) && query.TryGetValue("textField2", out b))) return false;
            if (!Double.TryParse(a, NumberStyles.Float, Inv, out lat) || !Double.TryParse(b, NumberStyles.Float, Inv, out lon) ||
                lat < -90 || lat > 90 || lon < -180 || lon > 180) return false;
            query.TryGetValue("CityName", out city); query.TryGetValue("state", out state);
            label = String.IsNullOrEmpty(city) ? "" : String.IsNullOrEmpty(state) ? city : city + ", " + state;
            return true;
        }

        internal static WxPlace ParsePoint(byte[] json, double lat, double lon)
        {
            object props = LiveJson.Dig(LiveJson.Parse(json), "properties");
            var place = new WxPlace { Lat = lat, Lon = lon };
            place.ForecastUrl = LiveJson.Text(LiveJson.Get(props, "forecast"));
            place.HourlyUrl = LiveJson.Text(LiveJson.Get(props, "forecastHourly"));
            place.StationsUrl = LiveJson.Text(LiveJson.Get(props, "observationStations"));
            if (!IsNwsUrl(place.ForecastUrl) || !IsNwsUrl(place.HourlyUrl) || !IsNwsUrl(place.StationsUrl))
                throw new FormatException("The weather service did not return a forecast for this place.");
            place.Office = LiveJson.Text(LiveJson.Get(props, "gridId")) ?? "";
            place.RadarStation = LiveSettings.CleanRadar(LiveJson.Text(LiveJson.Get(props, "radarStation")));
            object where = LiveJson.Dig(props, "relativeLocation", "properties");
            string city = LiveJson.Text(LiveJson.Get(where, "city")), state = LiveJson.Text(LiveJson.Get(where, "state"));
            place.Label = String.IsNullOrEmpty(city) ? "" : String.IsNullOrEmpty(state) ? city : city + ", " + state;
            return place;
        }

        internal static string[] ParseStations(byte[] json)
        {
            var ids = new List<string>();
            foreach (object feature in LiveJson.Items(LiveJson.Get(LiveJson.Parse(json), "features")))
            {
                string id = LiveJson.Text(LiveJson.Dig(feature, "properties", "stationIdentifier"));
                if (id != null && Regex.IsMatch(id, "^[A-Za-z0-9]{3,8}$") && ids.Count < 6) ids.Add(id);
            }
            return ids.ToArray();
        }

        internal static WxObservation ParseObservation(byte[] json)
        {
            object props = LiveJson.Dig(LiveJson.Parse(json), "properties");
            if (props == null) throw new FormatException("No observation.");
            var obs = new WxObservation { Text = LiveJson.Text(LiveJson.Get(props, "textDescription")) ?? "",
                Station = LiveJson.Text(LiveJson.Get(props, "stationId")) ?? "" };
            DateTimeOffset when;
            if (DateTimeOffset.TryParse(LiveJson.Text(LiveJson.Get(props, "timestamp")) ?? "", Inv, DateTimeStyles.None, out when)) obs.TimeUtc = when.UtcDateTime;
            obs.TempC = Celsius(LiveJson.Get(props, "temperature"));
            obs.DewC = Celsius(LiveJson.Get(props, "dewpoint"));
            double chill = Celsius(LiveJson.Get(props, "windChill")), heat = Celsius(LiveJson.Get(props, "heatIndex"));
            obs.FeelsC = !Double.IsNaN(chill) ? chill : heat;
            obs.Humidity = LiveJson.Number(LiveJson.Dig(props, "relativeHumidity", "value"));
            obs.WindKph = Kph(LiveJson.Get(props, "windSpeed"));
            obs.GustKph = Kph(LiveJson.Get(props, "windGust"));
            obs.WindDeg = LiveJson.Number(LiveJson.Dig(props, "windDirection", "value"));
            obs.PressurePa = LiveJson.Number(LiveJson.Dig(props, "barometricPressure", "value"));
            obs.VisibilityM = LiveJson.Number(LiveJson.Dig(props, "visibility", "value"));
            return obs;
        }

        private static double Celsius(object quantity)
        {
            double value = LiveJson.Number(LiveJson.Get(quantity, "value"));
            string unit = LiveJson.Text(LiveJson.Get(quantity, "unitCode")) ?? "";
            if (unit.EndsWith("degF", StringComparison.Ordinal)) return (value - 32) * 5 / 9;
            return unit.EndsWith("K", StringComparison.Ordinal) ? value - 273.15 : value;
        }

        private static double Kph(object quantity)
        {
            double value = LiveJson.Number(LiveJson.Get(quantity, "value"));
            string unit = LiveJson.Text(LiveJson.Get(quantity, "unitCode")) ?? "";
            if (unit.Contains("m_s")) return value * 3.6;
            if (unit.Contains("mi_h")) return value * 1.609344;
            return unit.EndsWith("kn", StringComparison.Ordinal) || unit.Contains("kt") ? value * 1.852 : value;
        }

        internal static WxPeriod[] ParsePeriods(byte[] json, int limit)
        {
            object[] items = LiveJson.Items(LiveJson.Dig(LiveJson.Parse(json), "properties", "periods"));
            var periods = new List<WxPeriod>();
            foreach (object item in items)
            {
                if (periods.Count >= limit) break;
                DateTimeOffset start, end;
                if (!DateTimeOffset.TryParse(LiveJson.Text(LiveJson.Get(item, "startTime")) ?? "", Inv, DateTimeStyles.None, out start)) continue;
                if (!DateTimeOffset.TryParse(LiveJson.Text(LiveJson.Get(item, "endTime")) ?? "", Inv, DateTimeStyles.None, out end)) end = start.AddHours(1);
                var p = new WxPeriod { Start = start, End = end, Name = LiveJson.Text(LiveJson.Get(item, "name")) ?? "",
                    Short = LiveJson.Text(LiveJson.Get(item, "shortForecast")) ?? "", WindDir = LiveJson.Text(LiveJson.Get(item, "windDirection")) ?? "" };
                object day = LiveJson.Get(item, "isDaytime");
                p.Day = day is bool ? (bool)day : start.Hour >= 6 && start.Hour < 18;
                double temp = LiveJson.Number(LiveJson.Get(item, "temperature"));
                p.TempF = String.Equals(LiveJson.Text(LiveJson.Get(item, "temperatureUnit")), "C", StringComparison.OrdinalIgnoreCase) ? temp * 9 / 5 + 32 : temp;
                p.Pop = LiveJson.Number(LiveJson.Dig(item, "probabilityOfPrecipitation", "value"));
                p.Humidity = LiveJson.Number(LiveJson.Dig(item, "relativeHumidity", "value"));
                p.WindMph = WindMph(LiveJson.Text(LiveJson.Get(item, "windSpeed")));
                periods.Add(p);
            }
            if (periods.Count == 0) throw new FormatException("No forecast periods.");
            return periods.ToArray();
        }

        // "10 mph" or "5 to 15 mph": the larger figure. Metric text is converted.
        internal static double WindMph(string text)
        {
            if (String.IsNullOrEmpty(text)) return Double.NaN;
            double max = Double.NaN;
            foreach (Match m in Regex.Matches(text, @"\d+(?:\.\d+)?"))
            {
                double v;
                if (Double.TryParse(m.Value, NumberStyles.Float, Inv, out v) && (Double.IsNaN(max) || v > max)) max = v;
            }
            return text.IndexOf("km", StringComparison.OrdinalIgnoreCase) >= 0 ? max / 1.609344 : max;
        }

        internal static WxAlert[] ParseAlerts(byte[] json)
        {
            var alerts = new List<WxAlert>();
            foreach (object feature in LiveJson.Items(LiveJson.Get(LiveJson.Parse(json), "features")))
            {
                object p = LiveJson.Get(feature, "properties");
                string status = LiveJson.Text(LiveJson.Get(p, "status")), kind = LiveJson.Text(LiveJson.Get(p, "messageType")), name = LiveJson.Text(LiveJson.Get(p, "event"));
                if (String.IsNullOrEmpty(name) || status == "Test" || status == "Exercise" || kind == "Cancel") continue;
                var alert = new WxAlert { Event = name, Headline = LiveJson.Text(LiveJson.Get(p, "headline")) ?? name,
                    Severity = LiveJson.Text(LiveJson.Get(p, "severity")) ?? "" };
                switch (alert.Severity)
                {
                    case "Extreme": alert.Rank = 4; break;
                    case "Severe": alert.Rank = 3; break;
                    case "Moderate": alert.Rank = 2; break;
                    case "Minor": alert.Rank = 1; break;
                }
                DateTimeOffset ends;
                string stop = LiveJson.Text(LiveJson.Get(p, "ends")) ?? LiveJson.Text(LiveJson.Get(p, "expires"));
                if (stop != null && DateTimeOffset.TryParse(stop, Inv, DateTimeStyles.None, out ends)) alert.Ends = ends;
                alerts.Add(alert);
            }
            alerts.Sort(delegate(WxAlert a, WxAlert b)
            {
                int by = b.Rank.CompareTo(a.Rank);
                return by != 0 ? by : (a.Ends ?? DateTimeOffset.MaxValue).CompareTo(b.Ends ?? DateTimeOffset.MaxValue);
            });
            if (alerts.Count > 8) alerts.RemoveRange(8, alerts.Count - 8);
            return alerts.ToArray();
        }

        // One entry per calendar day at the place: the day period gives the high, the night period the low.
        internal static WxDay[] Days(WxPeriod[] periods)
        {
            var days = new List<WxDay>();
            if (periods == null) return days.ToArray();
            for (int i = 0; i < periods.Length; i++)
            {
                WxPeriod p = periods[i];
                DateTime date = p.Day || i == 0 || p.Start.Hour >= 6 ? p.Start.Date : p.Start.Date.AddDays(-1);
                WxDay day = days.Count > 0 && days[days.Count - 1].Date == date ? days[days.Count - 1] : null;
                if (day == null)
                {
                    day = new WxDay { Date = date, Label = days.Count == 0 ? "TODAY" : date.ToString("ddd", Inv).ToUpperInvariant() };
                    days.Add(day);
                }
                if (p.Day)
                {
                    day.HighF = p.TempF; day.Short = p.Short;
                    day.Pop = Double.IsNaN(day.Pop) ? p.Pop : Math.Max(day.Pop, p.Pop);
                }
                else
                {
                    day.LowF = p.TempF;
                    if (day.Short.Length == 0) day.Short = p.Short;
                    day.Pop = Double.IsNaN(day.Pop) ? p.Pop : Math.Max(day.Pop, p.Pop);
                }
            }
            return days.ToArray();
        }

        // ---- Radar ----

        // The NWS banner above and the color scale below every RIDGE image are replaced by the dashboard's own labels.
        internal const int RadarTrimTop = 24, RadarTrimBottom = 25;

        internal static string RadarUrl(string station)
        {
            string clean = LiveSettings.CleanRadar(station);
            return clean.Length == 0 ? null : "https://radar.weather.gov/ridge/standard/" + clean + "_loop.gif";
        }

        internal static RadarLoop DecodeRadar(byte[] gif, string station, DateTime updated)
        {
            try
            {
                using (var stream = new MemoryStream(gif))
                using (Image image = Image.FromStream(stream))
                {
                    int w = image.Width, h = image.Height;
                    if (w < 200 || w > 1400 || h < 200 || h > 1400) throw new FormatException("Unexpected radar image size.");
                    int count = Array.IndexOf(image.FrameDimensionsList, FrameDimension.Time.Guid) < 0 ? 1 :
                        Math.Max(1, Math.Min(MaxFrames, image.GetFrameCount(FrameDimension.Time)));
                    int cropH = h - RadarTrimTop - RadarTrimBottom;
                    var loop = new RadarLoop { Station = station ?? "", Updated = updated, Width = w, Height = cropH,
                        Frames = new int[count][], Coverage = new double[count] };
                    for (int i = 0; i < count; i++)
                    {
                        if (count > 1) image.SelectActiveFrame(FrameDimension.Time, i);
                        using (var frame = new Bitmap(w, h, PixelFormat.Format32bppArgb))
                        {
                            using (Graphics g = Graphics.FromImage(frame))
                            {
                                g.Clear(Color.White);
                                g.DrawImage(image, new Rectangle(0, 0, w, h), 0, 0, w, h, GraphicsUnit.Pixel);
                            }
                            BitmapData data = frame.LockBits(new Rectangle(0, RadarTrimTop, w, cropH), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                            try
                            {
                                var pixels = new int[w * cropH];
                                for (int y = 0; y < cropH; y++) Marshal.Copy(data.Scan0 + y * data.Stride, pixels, y * w, w);
                                loop.Frames[i] = pixels;
                            }
                            finally { frame.UnlockBits(data); }
                        }
                        loop.Coverage[i] = Echo(loop.Frames[i], w, cropH);
                    }
                    return loop;
                }
            }
            catch (ArgumentException) { throw new FormatException("Unexpected radar image."); }
            catch (ExternalException) { throw new FormatException("Unexpected radar image."); }
            catch (InvalidOperationException) { throw new FormatException("Unexpected radar image."); }
            catch (OutOfMemoryException) { throw new FormatException("Unexpected radar image."); }
        }

        // Saturated, bright colors are weather returns; the map is white, pale blue, black, gray and dark red.
        internal static bool IsEcho(int argb)
        {
            int r = (argb >> 16) & 255, g = (argb >> 8) & 255, b = argb & 255;
            int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            if (max - min < 70 || max < 150) return false;
            return !(r > g * 3 && r > b * 3 && r < 215);
        }

        // Share of the central disc covered by weather returns, 0-100.
        internal static double Echo(int[] pixels, int w, int h)
        {
            double cx = w / 2.0, cy = h / 2.0, radius = Math.Min(w, h) * .42, r2 = radius * radius;
            int inside = 0, echo = 0;
            for (int y = 0; y < h; y += 2)
                for (int x = 0; x < w; x += 2)
                {
                    double dx = x - cx, dy = y - cy;
                    if (dx * dx + dy * dy > r2) continue;
                    inside++;
                    if (IsEcho(pixels[y * w + x])) echo++;
                }
            return inside == 0 ? 0 : 100.0 * echo / inside;
        }
    }
}
