using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;

namespace Visionright
{
    internal sealed class LinkDeck
    {
        private const int Columns = 5, Rows = 2;
        internal const int Count = Columns * Rows, LabelLimit = 32, UrlLimit = 2048;
        internal static readonly LinkDeck Empty = new LinkDeck(new Tile[Count]);
        internal static readonly Color DefaultColor = Color.FromArgb(183, 25, 46);
        internal sealed class Tile
        {
            internal readonly string Label;
            internal readonly Uri Url;
            internal readonly Color Fill;
            internal readonly int MetricIndex;
            internal bool IsStat { get { return MetricIndex >= 0; } }
            internal Tile(string label, Uri url, Color fill, int metricIndex)
            {
                Label = label; Url = url; Fill = fill; MetricIndex = metricIndex;
            }
        }

        private readonly Tile[] tiles;
        internal readonly bool HasStats;
        private LinkDeck(Tile[] tiles) { this.tiles = tiles; HasStats = Array.Exists(tiles, t => t != null && t.IsStat); }
        internal Tile this[int index] { get { return tiles[index]; } }
        internal LinkDeck Clear(int index) { return Replace(index, null); }

        internal static string Hex(Color color) { return "#" + (color.ToArgb() & 0xffffff).ToString("X6", CultureInfo.InvariantCulture); }

        internal static bool TryColor(string value, out Color color)
        {
            int rgb;
            if (value != null && value.Length == 7 && value[0] == '#' &&
                Int32.TryParse(value.Substring(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out rgb))
            {
                color = Color.FromArgb(rgb >> 16, (rgb >> 8) & 255, rgb & 255);
                return true;
            }
            color = Color.Empty;
            return false;
        }

        private static double Linear(byte channel)
        {
            double c = channel / 255.0;
            return c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);
        }

        internal static Color Ink(Color fill)
        {
            double luminance = .2126 * Linear(fill.R) + .7152 * Linear(fill.G) + .0722 * Linear(fill.B);
            return (luminance + .05) / .05 > 1.05 / (luminance + .05) ? Color.Black : Color.White;
        }

        internal LinkDeck Set(int index, string label, string address, Color fill)
        {
            address = (address ?? "").Trim();
            Uri url;
            if (address.Length > UrlLimit || address.IndexOfAny(new[] { '\\', '"' }) >= 0 ||
                Array.Exists(address.ToCharArray(), c => Char.IsControl(c) || Char.IsWhiteSpace(c)) ||
                !Uri.TryCreate(address, UriKind.Absolute, out url) || !url.IsWellFormedOriginalString() ||
                (url.Scheme != Uri.UriSchemeHttps && url.Scheme != Uri.UriSchemeHttp) ||
                url.Host.Length == 0 || url.UserInfo.Length != 0 || url.AbsoluteUri.Length > UrlLimit)
                throw new FormatException("Enter a full http:// or https:// web address without spaces or sign-in details.");
            return SetTile(index, label, url, fill, -1);
        }

        internal LinkDeck SetStat(int index, string label, string metricId, Color fill)
        {
            int metric = Array.IndexOf(TelemetryDashboard.StatIds, metricId);
            if (metric < 0) throw new FormatException("Choose a supported live statistic.");
            return SetTile(index, label, null, fill, metric);
        }

        private LinkDeck SetTile(int index, string label, Uri url, Color fill, int metric)
        {
            label = (label ?? "").Trim();
            if (label.Length > LabelLimit || Array.Exists(label.ToCharArray(), Char.IsControl))
                throw new FormatException("Use a tile label of up to 32 characters on one line.");
            if (url != null && label.Length == 0) throw new FormatException("Give this link a label.");
            if (fill.A != 255) throw new FormatException("Choose an opaque tile color.");
            return Replace(index, new Tile(label, url, fill, metric));
        }

        private LinkDeck Replace(int index, Tile tile)
        {
            var copy = (Tile[])tiles.Clone();
            copy[index] = tile;
            return new LinkDeck(copy);
        }

        private static Rectangle Cell(int index)
        {
            int width = FrameCodec.Width / Columns, height = FrameCodec.Height / Rows;
            return new Rectangle(index % Columns * width + 6, index / Columns * height + 6, width - 12, height - 12);
        }

        internal static int Hit(Rectangle screen, Point cursor)
        {
            if (!screen.Contains(cursor)) return -1;
            Point native = new Point((cursor.X - screen.X) * FrameCodec.Width / screen.Width,
                (cursor.Y - screen.Y) * FrameCodec.Height / screen.Height);
            for (int i = 0; i < Count; i++) if (Cell(i).Contains(native)) return i;
            return -1;
        }

        // `captions` are names that depend on settings (a quote tile's symbol); a blank entry falls back to the statistic's name.
        // A live radar tile draws its picture from `live` once the radar has arrived; until then it shows its reading as text.
        internal Bitmap Render(string[] readings = null, string[] captions = null, LiveSnapshot live = null)
        {
            var frame = new Bitmap(FrameCodec.Width, FrameCodec.Height, PixelFormat.Format24bppRgb);
            try
            {
                using (var g = Graphics.FromImage(frame))
                using (var label = new Font(ConsoleStyle.Display, 34, GraphicsUnit.Pixel))
                using (var small = new Font(ConsoleStyle.Mono, 23, GraphicsUnit.Pixel))
                using (var surface = new SolidBrush(Color.Black))
                using (var plate = new SolidBrush(Color.FromArgb(200, 0, 0, 0)))
                using (var border = new Pen(Color.FromArgb(85, 85, 85), 2))
                using (var text = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center,
                    Trimming = StringTrimming.EllipsisCharacter })
                {
                    g.Clear(Color.Black); g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    for (int i = 0; i < Count; i++)
                    {
                        Rectangle cell = Cell(i);
                        Tile tile = tiles[i];
                        surface.Color = tile == null ? Color.FromArgb(29, 29, 29) : tile.Fill;
                        Brush ink = tile == null ? Brushes.Gray : Ink(tile.Fill) == Color.White ? Brushes.White : Brushes.Black;
                        g.FillRectangle(surface, cell); g.DrawRectangle(border, cell);
                        bool stat = tile != null && tile.IsStat;
                        bool picture = stat && live != null && live.Radar != null && tile.MetricIndex == TelemetryDashboard.MetricIds.Length + TelemetryDashboard.DeckRadarStat;
                        string tag = (i + 1).ToString("00", CultureInfo.InvariantCulture) + (stat ? " / STAT" : "");
                        if (picture)
                        {
                            TelemetryDashboard.DeckRadar(g, cell, live);
                            SizeF tagSize = g.MeasureString(tag, small);
                            g.FillRectangle(plate, cell.X + 8, cell.Y + 8, tagSize.Width + 12, tagSize.Height + 8);
                            g.DrawString(tag, small, Brushes.White, cell.X + 14, cell.Y + 12);
                            continue;
                        }
                        g.DrawString(tag, small, ink, cell.X + 14, cell.Y + 14);
                        Rectangle body = Rectangle.Inflate(cell, -16, -50);
                        if (stat)
                        {
                            string named = captions != null && tile.MetricIndex < captions.Length ? captions[tile.MetricIndex] : null;
                            string caption = tile.Label.Length != 0 ? tile.Label : !String.IsNullOrEmpty(named) ? named : TelemetryDashboard.StatNames[tile.MetricIndex];
                            string value = readings == null || tile.MetricIndex >= readings.Length ? "Warming up" : readings[tile.MetricIndex];
                            g.DrawString(caption, small, ink, new Rectangle(body.X, body.Y, body.Width, 76), text);
                            g.DrawString(value, label, ink, new Rectangle(body.X, body.Y + 84, body.Width, 80), text);
                        }
                        else g.DrawString(tile == null ? "+" : tile.Label, label, ink, body, text);
                    }
                }
                return frame;
            }
            catch { frame.Dispose(); throw; }
        }
    }
}
