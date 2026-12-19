using System;
using System.Drawing;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static void LilyPond(Scene sc, RectangleF frame)
        {
            using (var p = new PixelStage(sc.G, frame, 3))
            {
                int w = p.W, h = p.H, shore = h * 54 / 100;
                p.Tile(0, 0, w, h, Hex(0xA9E6DF));
                p.Tile(0, h / 4, w, h / 4, Hex(0xC6E9D0));
                p.Disc(w * 72 / 100, h / 3, 12, 12, Hex(0xFFF2AB));
                for (int i = 0; i < 6; i++)
                {
                    int x = (int)(Loop(sc.Phase, 1, i / 6f) * (w + 42)) - 30, y = 4 + (i % 3) * 3;
                    p.Tile(x, y + 2, 19, 3, Hex(0xFFF5D9)); p.Tile(x + 4, y, 7, 2, Hex(0xFFF5D9));
                }
                for (int band = 0; band < 2; band++)
                    for (int x = 0; x < w; x += 3)
                    {
                        int ridge = shore - 4 + band * 5 - (int)((.5 + .5 * Math.Cos(x * .036 + band * 3.2)) * (h * .19)) -
                            (int)(3 * Math.Sin(x * .13 + band));
                        p.Tile(x, ridge, 3, h - ridge, band == 0 ? Hex(0x89B6A1) : Hex(0x6EAD79));
                    }
                p.Tile(0, shore, w, h - shore, Hex(0xACD077));
                p.Tile(0, shore + 2, w, 2, Hex(0xE7E5A1));
                int ry = Math.Max(8, (h - shore) * 34 / 100), rx = w * 36 / 100, cx = w * 54 / 100, cy = shore + ry + 4;
                p.Disc(cx, cy, rx + 3, ry + 3, Hex(0x73975E)); p.Disc(cx, cy, rx, ry, Hex(0x6DC3B2));
                p.Disc(cx + 1, cy + 1, rx * 84 / 100, Math.Max(2, ry - 3), Hex(0x4EAEAA));
                for (int j = 0; j < 18; j++)
                {
                    float u = Hash(j, 3, 72) * 1.5f - .75f, v = Hash(j, 2, 82) * 1.2f - .6f;
                    int xx = cx + (int)(rx * u) + (int)(3 * Pulse(sc.Phase, 2, .17f * j));
                    p.Tile(xx, cy + (int)(ry * v), 2 + j % 5, 1, Hex(0xA6E0C1));
                }
                for (int j = 0; j < 3; j++)
                    p.Stamp(Sprite.Lily, cx + (j - 1) * rx / 2 - 7, cy + j % 2 * 3 - 7, 1);
                float hop = Loop(sc.Phase, 2, 0);
                float flight = Math.Min(1, hop * 1.6f);
                float side = Loop(sc.Phase, 1, 0) < .5f ? flight : 1 - flight;
                int frogX = cx - rx / 2 - 8 + (int)(side * rx);
                int jump = sc.M[0].Ready ? PixelLerp(6, 24, sc.M[0].Level) : 6;
                p.Stamp(Sprite.Frog, frogX, cy - 18 - (int)(Math.Sin(flight * Math.PI) * jump), 1);
                p.Stamp(Sprite.Oak, -6, shore - 41, 3); p.Stamp(Sprite.Juniper, w - 30, shore - 26, 2);
                p.Stamp(Sprite.Bluebird, 21, shore - 32 - (int)(2 * Pulse(sc.Phase, 2, 0)), 1);
                p.Stamp(Sprite.Bee, (int)(w * .19f) + (int)(8 * Pulse(sc.Phase, 2, 0)), shore + (int)(3 * Pulse(sc.Phase, 3, .2f)), 1);
                for (int j = 0; j < w / 18; j++)
                    if (Math.Abs(19 * j - cx) > rx * .68f)
                        p.Stamp(Sprite.Grass, 19 * j + (int)(4 * Hash(j, 0, 11)), h - 13 + j % 3, 1);
            }
        }
        private static void FrogwaterFarm(Scene sc)
        {
            Graphics g = sc.G; Skin s = sc.S; float w = sc.W, h = sc.H, top = sc.Tall ? 145 : 83, end = sc.Tall ? 520 : 274;
            Fill(g, new RectangleF(0, 0, w, top), s.Panel);
            FittedLabel(g, "FIELD NOTES   /   LOCAL HARVEST", new RectangleF(19, 5, w * .73f, 23), 15, s.Secondary, "Consolas", FontStyle.Bold);
            FittedLabel(g, sc.Title, new RectangleF(15, 26, sc.Tall ? w - 30 : w * .73f, top - 31), 59, s.Ink, "Georgia", FontStyle.Bold);
            if (!sc.Tall) FittedLabel(g, sc.Clock, new RectangleF(w * .74f, 20, w * .26f - 20, 50), 27, s.Ink, "Consolas", FontStyle.Bold, StringAlignment.Far);
            LilyPond(sc, new RectangleF(0, top, w, end - top));
            Fill(g, new RectangleF(0, end, w, 4), s.Ink);
            var beds = Cells(RectangleF.FromLTRB(10, end + 10, w - 10, h - 9), sc.Count, sc.Tall ? 2 : Math.Min(6, sc.Count), 5);
            for (int i = 0; i < beds.Length; i++)
            {
                RectangleF r = beds[i]; Meter m = sc.M[i];
                Fill(g, r, s.Panel);
                var sign = new RectangleF(r.X, r.Y, r.Width, Math.Min(42, r.Height * .22f));
                Fill(g, sign, m.High ? Hex(0x963E23) : s.Ink);
                FittedLabel(g, m.Tag + "  " + m.Short, RectangleF.Inflate(sign, -7, 0), 22, s.Panel, "Consolas", FontStyle.Bold);
                var bed = RectangleF.FromLTRB(r.X + 4, r.Y + r.Height * .65f, r.Right - 4, r.Bottom - 3);
                Readout(g, m, RectangleF.FromLTRB(r.X + 8, sign.Bottom + 3, r.Right - 8, bed.Top - 4),
                    72, s.Ink, s.Secondary, "Georgia", StringAlignment.Center);
                int pitch = bed.Height >= 37 ? 2 : 1;
                using (var p = new PixelStage(g, bed, pitch))
                {
                    int soil = p.H - 4, seeds = Math.Max(2, Math.Min(8, (p.W - 4) / 16)), span = (p.W - 4) / seeds;
                    p.Tile(0, soil, p.W, 4, s.Rule);
                    for (int k = 0; k < seeds; k++)
                    {
                        int sx = 2 + k * span + span / 2 - 8;
                        if (m.Ready && (k + .5f) / seeds <= m.Level)
                            p.Stamp((i % 2 == 0) ? Sprite.Corn : Sprite.Grass, sx, soil - 14, 1);
                        else p.Tile(sx + 6, soil - 1, 4, 2, m.Ready ? s.Secondary : s.Rule);
                    }
                }
            }
        }
    }
}
