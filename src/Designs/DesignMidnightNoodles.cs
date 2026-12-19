using System;
using System.Drawing;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static readonly Sprite[] SupperMenu = { Sprite.Ramen, Sprite.Udon, Sprite.Dumpling, Sprite.Tea, Sprite.Tempura, Sprite.Curry, Sprite.Miso };
        private static void KitchenWindow(Scene sc, RectangleF rect)
        {
            using (var p = new PixelStage(sc.G, rect, 3))
            {
                int w = p.W, h = p.H, counter = h * 80 / 100;
                p.Tile(0, 0, w, h, Hex(0x292238));
                for (int layer = 0; layer < 2; layer++)
                    for (int i = 0; i <= w / 19; i++)
                    {
                        int x = 20 * i + layer * 7 - 5, ht = PixelLerp(counter / 4, counter * (8 - layer * 2) / 9, Hash(i, layer, 24));
                        p.Tile(x, counter - ht, 18, ht, layer == 0 ? Hex(0x49405C) : Hex(0x352A45));
                        for (int j = 3; j < ht - 2; j += 6)
                            for (int k = 0; k < 3; k++)
                                if (Hash(i * 3 + k, j, layer) > .55f) p.Tile(x + k * 5 + 2, counter - ht + j, 2, 2, Hex(layer == 0 ? 0xA87B77 : 0x9E6279));
                    }
                for (int i = 0; i < 14; i++)
                {
                    int x = (int)(Hash(i, 1, 17) * w), y = (int)(Loop(sc.Phase, 3, Hash(i, 2, 57)) * (counter + 8)) - 5;
                    p.Tile(x, y, 1, 3, Hex(0x817384));
                }
                p.Tile(0, counter, w, 4, Hex(0xFED294)); p.Tile(0, counter + 4, w, 4, Hex(0x9F5750));
                p.Tile(0, counter + 8, w, h - counter, Hex(0x52313C));
                for (int i = 0; i * 14 < w; i++) p.Tile(i * 14, counter + 9, 2, h - counter - 9, Hex(0x71404A));
                for (int i = 0; i * 19 < w; i++)
                {
                    int x = i * 19, len = i % 3 == 0 ? 15 : 12;
                    p.Tile(x, 0, 18, len, i % 2 == 0 ? Hex(0xCE615C) : Hex(0xBD5457)); p.Tile(x + 3, len - 3, 12, 1, Hex(0xF29778));
                }
                for (int i = 0; i < 2; i++)
                {
                    int x = i == 0 ? 13 : w - 17, y = 20 + i * 4 + (int)(2 * Pulse(sc.Phase, 1, i * .5f));
                    p.Tile(x, 0, 1, y, Hex(0x463041)); p.Tile(x - 5, y, 11, 2, Hex(0x57363F));
                    Meter channel = sc.M[i % sc.Count];
                    if (channel.Ready) p.Disc(x, y + 9, 10, 11, Hex(0xFFAB54, 35 + (int)(80 * channel.Level)));
                    p.Disc(x, y + 9, 7, 8, channel.High ? Hex(0xFFD05F) : Hex(0xED765E)); p.Tile(x - 5, y + 4, 11, 1, Hex(0xFAC08B));
                    p.Tile(x - 6, y + 10, 13, 1, Hex(0xB34D50)); p.Tile(x - 4, y + 17, 9, 2, Hex(0x49303C)); p.Tile(x, y + 19, 1, 4, Hex(0xFFBC7D));
                }
                int dish = Math.Min(4, Math.Max(2, (counter - 14) / 20)), bowlX = w / 2 - 8 * dish;
                p.Stamp(Sprite.Ramen, bowlX, counter - 14 * dish, dish);
                p.Stamp(Sprite.Cat, Math.Max(1, bowlX - 36), counter - 30 - (int)Pulse(sc.Phase, 3, 0), 2);
                p.Stamp(Sprite.Tea, Math.Min(w - 17, bowlX + 18 * dish), counter - 15, 1);
                Meter lead = sc.M[0]; int count = lead.Ready ? 2 + (int)Math.Round(lead.Level * 6) : 0;
                for (int i = 0; i < count; i++)
                {
                    float t = Loop(sc.Phase, 2, i * .173f);
                    int x = bowlX + 4 * dish + i * dish + (int)(3 * Math.Sin((i + t * 2) * Math.PI));
                    int y = counter - 8 * dish - (int)(t * Math.Max(8, counter / 3));
                    p.Tile(x, y, 2, 3, Mix(Hex(0xFFF3CC), Hex(0x7C6274), t));
                    p.Tile(x + 1, y - 2, 2, 2, Mix(Hex(0xFFF3CC), Hex(0x7C6274), t));
                }
            }
        }
        private static void MidnightNoodles(Scene sc)
        {
            Graphics g = sc.G; Skin s = sc.S; float w = sc.W, h = sc.H, left = sc.Tall ? w : 514, deck = sc.Tall ? 449 : h;
            Fill(g, new RectangleF(0, 0, left, deck), s.Panel);
            FittedLabel(g, "S U P P E R    S E R V I C E", new RectangleF(14, 10, left - 28, 24), 16, s.Secondary, "Consolas", FontStyle.Bold, StringAlignment.Center);
            FittedLabel(g, sc.Title, new RectangleF(12, 38, left - 24, 66), 58, s.Ink, Condensed, FontStyle.Bold, StringAlignment.Center);
            KitchenWindow(sc, RectangleF.FromLTRB(9, 112, left - 9, deck - 57));
            FittedLabel(g, "STEAM   /   " + sc.M[0].Short, new RectangleF(13, deck - 50, left * .52f, 42), 18, s.Secondary, "Consolas", FontStyle.Bold);
            Readout(g, sc.M[0], new RectangleF(left * .54f, deck - 50, left * .46f - 14, 42),
                42, s.Ink, s.Secondary, Numeral, StringAlignment.Far);
            float x = sc.Tall ? 14 : left + 17, y = sc.Tall ? deck + 12 : 12;
            FittedLabel(g, "ORDER RAIL", new RectangleF(x, y, w - x - 18, 38), 30, s.Ink, Condensed, FontStyle.Bold);
            Line(g, s.Secondary, 3, x, y + 45, w - 13, y + 45);
            var tickets = Cells(RectangleF.FromLTRB(x, y + 53, w - 13, h - 14), sc.Count, sc.Tall ? 2 : Math.Min(3, sc.Count), 8);
            for (int i = 0; i < tickets.Length; i++)
            {
                RectangleF r = tickets[i]; Meter m = sc.M[i];
                Color paper = i % 2 == 0 ? Hex(0xFBEACB) : Hex(0xEBDCAD), ink = Hex(0x35293C);
                Fill(g, r, paper);
                Fill(g, new RectangleF(r.X + r.Width / 2 - 7, r.Y, 14, 5), s.Rule);
                float icon = Math.Min(64, Math.Min(r.Width * .36f, r.Height * .4f)), pad = 8;
                var dish = new RectangleF(r.X + pad, r.Y + 8, icon, icon);
                int scale = Math.Max(1, (int)(icon / 16));
                using (var p = new PixelStage(g, dish, 1)) p.Stamp(SupperMenu[(int)m.C % SupperMenu.Length], 0, 0, scale);
                Color stamp = Hex(0x943C35);
                var ticket = RectangleF.FromLTRB(dish.Right + 8, r.Y + 11, r.Right - pad, dish.Bottom - 5);
                if (ticket.Height > 12)
                {
                    StrokeRound(g, ticket, 3, stamp, 2);
                    FittedLabel(g, m.High ? "HOT" : "#" + m.Tag, ticket, 26, stamp, "Consolas", FontStyle.Bold, StringAlignment.Center);
                }
                float yy = dish.Bottom + 3, available = r.Bottom - yy - 5;
                FittedLabel(g, m.Short, new RectangleF(r.X + pad, yy, r.Width - pad * 2, available * .27f), 22, ink, "Consolas", FontStyle.Bold);
                Readout(g, m, new RectangleF(r.X + pad, yy + available * .27f, r.Width - pad * 2, available * .52f),
                    67, ink, stamp, Numeral);
                if (available >= 46)
                {
                    var bars = Buckets(m, 28);
                    float bw = (r.Width - pad * 2) / bars.Length;
                    for (int k = 0; k < bars.Length; k++)
                        if (bars[k] >= 0)
                        {
                            float height = 2 + Math.Min(13, available * .14f) * bars[k];
                            Fill(g, new RectangleF(r.X + pad + k * bw, r.Bottom - height - 5, Math.Max(1, bw - 2), height), Hex(0x986952));
                        }
                }
                for (int k = 0; k * 10 < r.Width; k++) Fill(g, new RectangleF(r.X + k * 10, r.Bottom - 2, 4, 2), s.Background);
            }
        }
    }
}
