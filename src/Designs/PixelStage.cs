using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private enum Sprite
        {
            Door, Golem, Torch, Brazier, Shield, Potion, Shard, Crystal,
            Oak, Juniper, Frog, Lily, Bee, Grass, Corn, Bluebird,
            Ramen, Miso, Udon, Dumpling, Tea, Tempura, Curry, Cat
        }

        // Each stage uses a low-resolution integer grid; text is painted at panel resolution outside the stage.
        private sealed class PixelStage : IDisposable
        {
            private static readonly Bitmap Atlas = LoadAtlas();
            private readonly Graphics g;
            private readonly GraphicsState state;
            internal readonly int W, H;

            private static Bitmap LoadAtlas()
            {
                using (var input = typeof(PixelStage).Assembly.GetManifestResourceStream("Visionright.PixelCartridges.png"))
                {
                    if (input == null) throw new InvalidDataException("The embedded pixel-art atlas is missing.");
                    using (var png = new Bitmap(input))
                    {
                        if (png.Width != 128 || png.Height != 48) throw new InvalidDataException("Unexpected pixel-art atlas dimensions.");
                        return new Bitmap(png);
                    }
                }
            }

            internal PixelStage(Graphics graphics, RectangleF bounds, int pitch)
            {
                g = graphics;
                state = g.Save();
                g.SetClip(bounds, CombineMode.Intersect);
                g.TranslateTransform(bounds.X, bounds.Y);
                g.ScaleTransform(pitch, pitch);
                g.SmoothingMode = SmoothingMode.None;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                W = (int)Math.Ceiling(bounds.Width / pitch);
                H = (int)Math.Ceiling(bounds.Height / pitch);
            }

            internal void Tile(int x, int y, int w, int h, Color color)
            {
                if (w <= 0 || h <= 0) return;
                using (var brush = new SolidBrush(color)) g.FillRectangle(brush, x, y, w, h);
            }

            internal void Disc(int cx, int cy, int rx, int ry, Color color)
            {
                using (var brush = new SolidBrush(color))
                    for (int y = -ry; y <= ry; y++)
                    {
                        int span = (int)(rx * Math.Sqrt(Math.Max(0, 1 - (double)y * y / (ry * ry))));
                        g.FillRectangle(brush, cx - span, cy + y, 2 * span + 1, 1);
                    }
            }

            internal void Stamp(Sprite sprite, int x, int y, int scale)
            {
                int id = (int)sprite;
                // Preview and USB rendering may draw from the same GDI+ image on different threads.
                lock (Atlas)
                    g.DrawImage(Atlas, new Rectangle(x, y, 16 * scale, 16 * scale),
                        id % 8 * 16, id / 8 * 16, 16, 16, GraphicsUnit.Pixel);
            }
            public void Dispose() { g.Restore(state); }
        }

        private static int PixelLerp(int start, int end, float t) { return start + (int)Math.Round((end - start) * t); }
    }
}
