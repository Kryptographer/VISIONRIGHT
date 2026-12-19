using System;
using System.Drawing;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static void VaultChamber(Scene sc, RectangleF view)
        {
            using (var p = new PixelStage(sc.G, view, 3))
            {
                int w = p.W, h = p.H, bridge = h * 74 / 100, doorScale = Math.Max(2, Math.Min(4, h / 29));
                p.Tile(0, 0, w, h, Hex(0x171627));
                for (int y = 0; y < bridge; y += 7)
                    for (int x = -14; x < w; x += 14)
                    {
                        int xx = x + (y / 7 % 2) * 7;
                        float lit = .12f + .18f * Hash(x, y, 55) + .43f * (float)y / bridge;
                        p.Tile(xx, y, 13, 6, Mix(Hex(0x1F2034), Hex(0x69556D), lit));
                    }
                int doorX = w - 16 * doorScale - 13;
                for (int i = 0; i < 3; i++)
                {
                    int x = (i * w + w / 3) / 4, span = Math.Max(7, w / 18), y = bridge - h / 2;
                    for (int k = 0; k < span; k++)
                    {
                        int arch = Math.Max(0, h / 7 - Math.Abs(k * 2 - span));
                        p.Tile(x + k, y - arch / 2, 1, h / 4 + arch / 2, Hex(0x201B32));
                        if (k % 4 == 2) p.Tile(x + k, y + 2 - arch / 2, 1, h / 4 + arch / 2, Hex(0x49384E));
                    }
                    p.Tile(x - 2, y + h / 4, span + 4, 2, Hex(0x75576A));
                }
                for (int i = 0; i < 4; i++)
                {
                    int x = i * w / 4 + 4;
                    p.Tile(x, 4, 9, bridge - 4, Hex(0x29263F)); p.Tile(x + 1, 5, 2, bridge - 7, Hex(0x50425B));
                    p.Tile(x - 2, 2, 13, 4, Hex(0x70617A)); p.Tile(x - 2, bridge - 3, 14, 3, Hex(0x4B3F51));
                }
                p.Stamp(Sprite.Door, doorX, bridge - 16 * doorScale, doorScale);
                int torchY = bridge - Math.Min(42, bridge / 2);
                int glow = 8 + (int)(3 * Pulse(sc.Phase, 5, .2f));
                p.Disc(23, torchY + 5, glow, glow, Hex(0xFFAD62, 28));
                p.Disc(doorX - 10, torchY - 3, glow, glow, Hex(0xFFAD62, 28));
                p.Stamp(Sprite.Torch, 15, torchY, 1);
                p.Stamp(Sprite.Torch, doorX - 17, torchY - 8, 1);
                int golem = PixelLerp(w / 5, Math.Max(w / 5 + 2, doorX - 36), Pulse(sc.Phase, 1, .75f));
                int gs = Math.Max(2, Math.Min(4, w / 85));
                p.Stamp(Sprite.Golem, golem, bridge - gs * 16 - (int)(2 * Pulse(sc.Phase, 6, 0)), gs);
                for (int x = 0; x < w; x += 11)
                {
                    p.Tile(x, bridge, 10, 2, Hex(0xC89783)); p.Tile(x, bridge + 2, 10, 4, Hex(0x655267));
                    if (x / 11 % 4 == 0) p.Tile(x, bridge + 6, 8, h - bridge, Hex(0x393348));
                }
                Meter lead = sc.M[0];
                int lava = lead.Ready ? PixelLerp(h - 4, bridge + 8, lead.Level) : h;
                if (lead.Ready)
                    for (int x = 0; x < w; x += 4)
                    {
                        int y = lava + (int)(3 * Pulse(sc.Phase, 2, x * .013f));
                        p.Tile(x, y, 4, h - y, Hex(0xA03B4D)); p.Tile(x, y, 4, 2, Hex(0xFFAB54));
                        if (x % 12 == 0) p.Tile(x + 1, y + 4 + (int)(4 * Pulse(sc.Phase, 1, x * .04f)), 3, 1, Hex(0xD25A55));
                    }
                int embers = lead.Ready ? 6 + (int)(32 * lead.Level) : 0;
                for (int i = 0; i < embers; i++)
                {
                    float t = Loop(sc.Phase, 1 + i % 2, Hash(i, 1, 43));
                    int x = (int)(w * Hash(i, 2, 43) + 4 * Pulse(t, 1, i * .1f)), y = lava - (int)(t * 50);
                    p.Tile(x, y, 1, 2, Mix(Hex(0xFFC77C), Hex(0x4D3548), t));
                }
            }
        }

        private static readonly Sprite[] VaultRelics = { Sprite.Shield, Sprite.Potion, Sprite.Shard, Sprite.Crystal, Sprite.Brazier, Sprite.Torch };
        private static void EmberVault(Scene sc)
        {
            Graphics g = sc.G; Skin s = sc.S; float w = sc.W, h = sc.H, left = sc.Tall ? w : 708, bottom = sc.Tall ? 540 : h;
            Fill(g, new RectangleF(0, 0, left, bottom), s.Panel);
            FittedLabel(g, "DUNGEON LOG   /   DEPTH 01", new RectangleF(18, 7, left - 36, 22), 16, s.Primary, "Consolas", FontStyle.Bold);
            FittedLabel(g, sc.Title, new RectangleF(14, 31, left - 28, 68), 62, s.Ink, "Georgia", FontStyle.Bold);
            VaultChamber(sc, RectangleF.FromLTRB(10, 103, left - 10, bottom - 92));
            Meter lead = sc.M[0];
            FittedLabel(g, "LAVA LEVEL  /  " + lead.Short, new RectangleF(18, bottom - 80, left * .55f, 52), 19, s.Label, "Consolas", FontStyle.Bold);
            Readout(g, lead, new RectangleF(left * .56f, bottom - 85, left * .44f - 17, 62), 63, s.Primary, s.Ink, Numeral, StringAlignment.Far);
            float x = sc.Tall ? 15 : left + 15, y = sc.Tall ? bottom + 15 : 14;
            FittedLabel(g, "RELIC INVENTORY", new RectangleF(x, y, w - x - 20, 40), 30, s.Ink, Condensed, FontStyle.Bold);
            var slots = Cells(RectangleF.FromLTRB(x, y + 50, w - 14, h - 14), sc.Count, (sc.Count > 6) ? 2 : 1, 4);
            for (int i = 0; i < slots.Length; i++)
            {
                RectangleF r = slots[i]; Meter m = sc.M[i]; float icon = Math.Min(54, r.Height - 4);
                Fill(g, r, s.Panel); Fill(g, new RectangleF(r.X, r.Y, 3, r.Height), i % 2 == 0 ? s.Primary : s.Secondary);
                var box = new RectangleF(r.X + 7, r.Y + (r.Height - icon) / 2, icon, icon);
                int scale = Math.Max(1, (int)(icon / 16));
                using (var p = new PixelStage(g, box, 1)) p.Stamp(VaultRelics[i % 6], (p.W - scale * 16) / 2, (p.H - scale * 16) / 2, scale);
                float nameX = box.Right + 7, width = r.Right - 10 - nameX;
                Color magic = m.High ? s.Primary : s.Secondary;
                FittedLabel(g, m.Short, new RectangleF(nameX, r.Y, width * .4f, r.Height - 14), 23, s.Ink, "Consolas", FontStyle.Bold);
                Readout(g, m, new RectangleF(nameX + width * .41f, r.Y + 2, width * .59f, r.Height - 17), 51,
                    m.Ready ? s.Ink : s.Label, magic, Numeral, StringAlignment.Far);
                float step = width / 20;
                for (int j = 0; j < 20; j++)
                {
                    bool on = m.Ready && j + .5f <= m.Level * 20;
                    float xx = nameX + j * step;
                    Fill(g, new RectangleF(xx, r.Bottom - 12, step - 3, 8), on ? magic : s.Rule);
                    if (on) Fill(g, new RectangleF(xx, r.Bottom - 12, step - 3, 2), s.Ink);
                }
            }
        }
    }
}
