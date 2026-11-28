using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        internal static readonly string[] ThemeNames = { "Signal desk", "Neon drift", "Orbital", "Pixel cabinet",
            "Vector command", "Pit wall", "Tape deck", "Logic analyzer", "Atlas blueprint", "Voxel forge",
            "One", "Mission control", "Digital camo", "Hyperlane", "Ember", "Redline", "Hive", "Departures",
            "Aurora", "Reactor", "Mainframe", "Equalizer", "Radar", "Bento", "Metro", "Newsprint",
            "Digital clock", "Analog clock", "Flip clock", "Word clock", "Binary clock", "Minimal clock",
            "Cipherfall", "Night Watch", "Cobalt Circuit", "Bathyscope", "Groove Cut", "Apex Sectors",
            "Glasshouse", "Foldform", "Photon Loom", "Ember Vault", "Frogwater Farm", "Midnight Noodles",
            "Gyro Dock", "Berth Shift", "Island Relay", "Vernier clock", "Minute Glass", "Meridian Almanac",
            "Gait Bench", "Range Ridges", "Counterweight", "Strip Recorder",
            "Index Drum", "Diode Rail", "Shutter Code", "Epoch Tile",
            "Locomotive Sky", "Radar Room", "Forecast Ledger", "Locomotive Tape", "Ledger Board",
            "Locomotive Index", "Locomotive Noir", "Locomotive Scroll" };
        // The studio groups designs into sections so one is quick to find; every design is in exactly one section.
        internal static readonly string[] SectionNames = { "Gaming and racing", "Sci-fi and space", "Retro and terminal",
            "Modern and light", "Tactical and organic", "Clocks", "After hours", "Kinetic gallery", "Pixel cartridges",
            "Animated dioramas", "Field instruments", "Weather and radar (NWS)", "Markets (Yahoo)", "Mix and match (live)" };
        internal static readonly int[][] SectionDesigns = {
            new[] { 10, 5, 15, 21, 1, 9 },
            new[] { 2, 4, 8, 11, 13, 19, 22 },
            new[] { 3, 6, 7, 20, 17 },
            new[] { 0, 18, 23, 24, 25 },
            new[] { 12, 14, 16 },
            new[] { 26, 27, 28, 29, 30, 31, 47, 48, 49, 54, 55, 56, 57 },
            new[] { 37, 32, 33, 34, 35, 36 },
            new[] { 38, 39, 40 },
            new[] { 41, 42, 43 },
            new[] { 44, 45, 46 },
            new[] { 50, 51, 52, 53 },
            new[] { 58, 59, 60 },
            new[] { 61, 62 },
            new[] { 63, 64, 65 } };
        internal static int SectionOf(int design)
        {
            for (int i = 0; i < SectionDesigns.Length; i++)
                if (Array.IndexOf(SectionDesigns[i], design) >= 0) return i;
            return 0;
        }
        // Browsing order: section by section, so the arrows walk each section before moving to the next.
        internal static int[] BrowseOrder()
        {
            var order = new List<int>();
            foreach (int[] section in SectionDesigns) order.AddRange(section);
            return order.ToArray();
        }
        // Designs from here on own the whole frame: their own layout, widget kinds and type sizes.
        private const int FirstComposition = 10;

        private struct Skin
        {
            internal readonly int Id;
            internal readonly Color Background, Panel, Ink, Label, Rule, Primary, Secondary;
            internal Skin(int id, int bg, int panel, int ink, int label, int rule, int a, int b)
            {
                Id = id; Background = Rgb(bg); Panel = Rgb(panel); Ink = Rgb(ink); Label = Rgb(label);
                Rule = Rgb(rule); Primary = Rgb(a); Secondary = Rgb(b);
            }
            private static Color Rgb(int i) { return Color.FromArgb(i >> 16, (i >> 8) & 255, i & 255); }
        }
        private static readonly Skin[] Skins = {
            new Skin(0, 0x070D14, 0x0F1923, 0xF0F6FB, 0xA1B4C5, 0x304351, 0x67DEF9, 0x76E7B7),
            new Skin(1, 0x10091F, 0x211334, 0xFFF5FF, 0xC7B2DF, 0x503663, 0xFB89DD, 0x69E4F5),
            new Skin(2, 0x090E1A, 0x141D30, 0xF5F5FF, 0xB2BBD7, 0x384863, 0xA6C6FF, 0xEBCB82),
            new Skin(3, 0x101710, 0x1D2A1D, 0xF0FFD8, 0xBCD0A9, 0x42553B, 0xBCF378, 0xF4D678),
            new Skin(4, 0x11160F, 0x1C241B, 0xF0F2DB, 0xB4C1AC, 0x45533B, 0xC5D694, 0xFFB06D),
            new Skin(5, 0x101114, 0x202126, 0xFAF9F4, 0xC8C4BE, 0x46464D, 0xFF926B, 0xFFD17B),
            new Skin(6, 0x1A1216, 0x2C2025, 0xFFF1DA, 0xCEB8AC, 0x57434A, 0xFFBE7A, 0xEAA0AE),
            new Skin(7, 0x071711, 0x10251D, 0xE1FFF1, 0xA6CBB9, 0x335746, 0x64E4AA, 0x97DCD8),
            new Skin(8, 0x101E32, 0x192C44, 0xE8F3FF, 0xB7CDDF, 0x405C79, 0x91D6FF, 0xE3D493),
            new Skin(9, 0x181121, 0x292032, 0xFFF1F9, 0xCFBACF, 0x53405E, 0xD9A2FC, 0xFFBC78),
            new Skin(10, 0x282C20, 0xF4F4ED, 0x111112, 0x535450, 0xC8CBBD, 0xD2FF00, 0xFF6B00),
            new Skin(11, 0x070B14, 0x0F1829, 0xF2F5FA, 0x93A6C2, 0x22324D, 0xFC3D21, 0x5AA0FF),
            new Skin(12, 0xEEF1F3, 0xFFFFFF, 0x1C2329, 0x4A5661, 0xAEB8C1, 0xF05A1A, 0x2A5B8C),
            new Skin(13, 0x05060F, 0x0D1026, 0xEAF6FF, 0x8F96CC, 0x252C5A, 0x7DF9FF, 0xB98CFF),
            new Skin(14, 0x140806, 0x24110B, 0xFFF1E6, 0xCFA593, 0x4A2318, 0xFF7A1A, 0xFFC53D),
            new Skin(15, 0x09090B, 0x151518, 0xF5F5F5, 0x9C9CA6, 0x2C2C33, 0xFF2E2E, 0xFFB020),
            new Skin(16, 0x0F0E08, 0x1D1B10, 0xFFF8E1, 0xBFB38A, 0x3D3A22, 0xFFC400, 0x9BE15D),
            new Skin(17, 0x0C0C0C, 0x1A1A1A, 0xF7F7F2, 0x9E9E98, 0x2F2F2F, 0xFFD100, 0x3DDC84),
            new Skin(18, 0x050B1A, 0x0C1830, 0xEFFBFF, 0x9BB7D1, 0x1F3A58, 0x39F5A8, 0xB06CFF),
            new Skin(19, 0x02070C, 0x08141C, 0xE6FBFF, 0x7FB5C4, 0x15404D, 0x18E0FF, 0xFF9A1F),
            new Skin(20, 0x020A03, 0x061A08, 0xB8FFC0, 0x4FA85C, 0x14401A, 0x39FF5A, 0xFFB000),
            new Skin(21, 0x0B0B12, 0x15151F, 0xFFFFFF, 0xA0A0B8, 0x2A2A3C, 0xFF2D95, 0x2DE2FF),
            new Skin(22, 0x0A1208, 0x111E0E, 0xE4F5D8, 0x86A874, 0x24401C, 0x9BFF3C, 0xFF4D4D),
            new Skin(23, 0xF3EFE8, 0xFFFFFF, 0x1A1A1A, 0x6B665C, 0xDDD6C8, 0x3B5BFF, 0xFF5A36),
            new Skin(24, 0x14181F, 0x1E242E, 0xFFFFFF, 0x9AA5B5, 0x333B49, 0xFFD400, 0x2EA8FF),
            new Skin(25, 0xE9E1CF, 0xF4EEDF, 0x1B1812, 0x5C5443, 0x9C927A, 0xB3261E, 0x1F3C88),
            new Skin(26, 0x05070A, 0x10151C, 0xF2F6FA, 0x8896A6, 0x232B35, 0x35E0FF, 0xFF4D6D),
            new Skin(27, 0xF2F0EA, 0xFFFFFF, 0x16181D, 0x6A6F78, 0xCBC8BF, 0xE63946, 0x1D3557),
            new Skin(28, 0x1A1A1D, 0x2B2B30, 0xF5F2E8, 0x9A9890, 0x0E0E10, 0xFF8A00, 0xE9E4D4),
            new Skin(29, 0x0B0B10, 0x14141C, 0xFFFFFF, 0x3A3A4A, 0x22222E, 0xFFD166, 0xEF476F),
            new Skin(30, 0x020A0A, 0x0A1A1A, 0xD9FFF8, 0x5E8F89, 0x143634, 0x00FFC6, 0xFF3D7F),
            new Skin(31, 0x101010, 0x1B1B1B, 0xFAFAFA, 0x8C8C8C, 0x2E2E2E, 0xFFFFFF, 0xFF5A1F),
            new Skin(32, 0x020B09, 0x071F19, 0xDAFFEA, 0x93C7AC, 0x1C4938, 0x45FA8D, 0xF0CF74),
            new Skin(33, 0x101623, 0x202C40, 0xFFF2D6, 0xB5BFCE, 0x47546A, 0xFFC857, 0x8DB9E6),
            new Skin(34, 0x0B1548, 0x123C9A, 0xFAFEFF, 0xB2DFFF, 0x456CCD, 0x36E0FF, 0xFFE34F),
            new Skin(35, 0x021421, 0x092E42, 0xE3FFFF, 0x91C9CF, 0x1D5362, 0x69F6D3, 0xFF9265),
            new Skin(36, 0xF6E6C8, 0xFDF4E5, 0x251D2B, 0x654B47, 0xB58F77, 0xC94733, 0x16776F),
            new Skin(37, 0x11131E, 0x202333, 0xFCFAED, 0xB3B7C9, 0x393E54, 0xFF543E, 0xBCFF56),
            new Skin(38, 0x081B29, 0x112F40, 0xE8FAFF, 0xABCCD7, 0x36586B, 0x86E8FA, 0xC0B8FF),
            new Skin(39, 0xF4EFE4, 0xE8DFCD, 0x27291F, 0x5A5C50, 0xB4AE99, 0xA53D26, 0x657467),
            new Skin(40, 0x0B071D, 0x191035, 0xF8F2FF, 0xBFB4DA, 0x45365F, 0xFF6A9D, 0x59ECFF),
            new Skin(41, 0x151420, 0x302638, 0xFFF0D7, 0xC8B7C9, 0x6E5368, 0xFFAE65, 0xAAC4FF),
            new Skin(42, 0xABC68A, 0xFFF3D4, 0x213F37, 0x44604C, 0xA88A62, 0xD57A48, 0x456C4A),
            new Skin(43, 0x222033, 0x3D2B40, 0xFFF1D3, 0xE5BEB0, 0xA17F70, 0xEF8068, 0xFFBF80),
            new Skin(44, 0x090F24, 0x16243D, 0xF4F6FF, 0xACBDDF, 0x394A6B, 0xFFC568, 0x72E8F2),
            new Skin(45, 0x102A31, 0x163C41, 0xF2F5E5, 0xB5C9B9, 0x426263, 0xFF9C59, 0x7EE1C9),
            new Skin(46, 0xF4E8CB, 0xFFF6DF, 0x1E4942, 0x4E6659, 0xB5BDA3, 0xA54229, 0x16716D),
            new Skin(47, 0xDFE4DD, 0x283135, 0x182427, 0x41504D, 0x95A49B, 0xAC3511, 0x283B39),
            new Skin(48, 0x102D37, 0x173F49, 0xECFFF4, 0xB6D1C8, 0x406772, 0xFF8AA3, 0xB7E2D7),
            new Skin(49, 0xF9E8B5, 0xF3DA97, 0x24214F, 0x564B5C, 0xC6AB92, 0xBF3D23, 0x3A365B),
            new Skin(50, 0x151716, 0x242725, 0xF1F1E8, 0xB4BBB3, 0x3C423D, 0xFF853B, 0xA6BFC0),
            new Skin(51, 0x15241C, 0x20372A, 0xEFF5D8, 0xACC6AE, 0x46654F, 0xFFAB54, 0xA8D8B1),
            new Skin(52, 0x251E1A, 0x3B322D, 0xFFF2D6, 0xCCC3B5, 0x695A4F, 0xFF9456, 0xE2C79F),
            new Skin(53, 0x262925, 0xF7EFDA, 0x252A26, 0xC9CABC, 0xB5AC91, 0xF47D3C, 0x396454),
            new Skin(54, 0x151919, 0x282D2C, 0xE9E8DA, 0xADB6AC, 0x4D5956, 0xFF7435, 0xB6CCC2),
            new Skin(55, 0x090D0E, 0x192123, 0xE7EDE5, 0xA7B4AF, 0x374649, 0xFF7135, 0xFFC487),
            new Skin(56, 0x181816, 0x272925, 0xF5EFE1, 0xBABAB0, 0x50534C, 0xFF6D24, 0xC4CCB4),
            new Skin(57, 0x2C3838, 0xE5DDC5, 0x202B2C, 0x4C5A55, 0xA8A891, 0xB33F1E, 0x355D5D),
            new Skin(58, 0x0A0A0B, 0x161617, 0xF3F0E8, 0x8D8A82, 0x2B2B2C, 0xFF5B2E, 0x9FD8FF),
            new Skin(59, 0x070908, 0x101310, 0xEDF2E8, 0x7F8A7A, 0x243024, 0xC6FF2E, 0xFFFFFF),
            new Skin(60, 0xEBE8E1, 0xF7F5F0, 0x0B0B0B, 0x6F6B62, 0xBDB8AB, 0xFF4A1C, 0x1F3DFF),
            new Skin(61, 0x0C0C0D, 0x18181A, 0xF5F3EE, 0x8A8780, 0x2C2C2E, 0xFFD60A, 0xFF5B2E),
            new Skin(62, 0xF0EEE8, 0xFFFFFF, 0x0D0D0D, 0x6A665E, 0xC9C4B8, 0x1F3DFF, 0xFF4A1C),
            new Skin(63, 0xE9E6DF, 0xF6F4EF, 0x0D0D0D, 0x66625A, 0xB9B4A7, 0xFF4A1C, 0x2B3CFF),
            new Skin(64, 0x0B0B0C, 0x171718, 0xF4F2EC, 0x8B8880, 0x2D2D2F, 0xD8FF3E, 0xFF5B2E),
            new Skin(65, 0x0D0F16, 0x181B27, 0xF3F0E8, 0x8C90A0, 0x2A2E40, 0x5A78FF, 0xF3F0E8)
        };
        private static float Wave(float phase) { return (float)(.5 - .5 * Math.Cos(phase * Math.PI * 2)); }
        private static PointF Polar(float cx, float cy, float radius, float angle)
        {
            double rad = angle * Math.PI / 180;
            return new PointF(cx + radius * (float)Math.Cos(rad), cy + radius * (float)Math.Sin(rad));
        }
        private static void Box(Graphics g, Pen p, RectangleF r)
        {
            g.DrawRectangle(p, r.X, r.Y, r.Width, r.Height);
        }
        private static void Cross(Graphics g, Pen p, float x, float y, float s)
        {
            g.DrawLine(p, x - s, y, x + s, y);
            g.DrawLine(p, x, y - s, x, y + s);
        }
        private static void Emblem(Graphics g, Skin s, float phase)
        {
            float w = Wave(phase);
            using (var edge = new Pen(s.Primary, 2))
            using (var alt = new Pen(s.Secondary, 1.6f))
            using (var solid = new SolidBrush(s.Primary))
            {
                switch (s.Id)
                {
                    case 0:
                        g.DrawLines(edge, new[] { new PointF(18, 37), new PointF(26, 37), new PointF(31, 24),
                            new PointF(37, 48), new PointF(43, 32), new PointF(47, 37), new PointF(55, 37) });
                        g.FillEllipse(solid, 18 + w * 35, 52, 3, 3); break;
                    case 1:
                        g.DrawArc(edge, 24, 21, 26, 26, 180, 180);
                        for (int i = 0; i < 4; i++)
                        {
                            float y = 35 + i * 4;
                            g.DrawLine(alt, 20 + i, y, 54 - i, y);
                        }
                        g.DrawLine(edge, 18, 54, 28 + w * 12, 38); g.DrawLine(edge, 55, 54, 43 + w * 5, 38);
                        break;
                    case 2:
                        g.DrawEllipse(edge, 26, 26, 20, 20); g.DrawEllipse(alt, 17, 29, 38, 14);
                        PointF sat = Polar(36, 36, 18, phase * 360);
                        g.FillEllipse(solid, sat.X - 2, sat.Y - 2, 4, 4); break;
                    case 3:
                        for (int row = 0; row < 4; row++)
                            for (int col = 0; col < 5; col++)
                                if (("01110111111010101110")[row * 5 + col] == '1')
                                    g.FillRectangle(solid, 21 + col * 6, 23 + row * 6, 5, 5);
                        g.DrawLine(alt, 21 + w * 12, 51, 39 + w * 12, 51); break;
                    case 4:
                        g.DrawRectangle(edge, 22, 22, 29, 29); Cross(g, alt, 36, 36, 20);
                        g.DrawEllipse(alt, 28 + w * 5, 29, 11, 11); break;
                    case 5:
                        for (int i = 0; i < 3; i++)
                            g.FillPolygon(solid, new[] { new PointF(19 + i * 11, 48), new PointF(25 + i * 11, 48),
                                new PointF(34 + i * 11, 25), new PointF(28 + i * 11, 25) });
                        g.DrawLine(alt, 19, 53, 28 + w * 20, 53); break;
                    case 6:
                        g.DrawRectangle(edge, 17, 23, 39, 26);
                        for (int i = 0; i < 2; i++)
                        {
                            float cx = 27 + i * 18;
                            g.DrawEllipse(alt, cx - 6, 27, 12, 12);
                            g.DrawLine(alt, Polar(cx, 33, 5, phase * 360), Polar(cx, 33, 5, 180 + phase * 360));
                        }
                        g.DrawLine(alt, 25, 43, 48, 43); break;
                    case 7:
                        for (int i = 0; i < 3; i++)
                        {
                            float y = 22 + 11 * i;
                            g.DrawLines(i == 1 ? alt : edge, new[] { new PointF(18, y + 7), new PointF(26 + 3 * i, y + 7),
                                new PointF(26 + 3 * i, y), new PointF(46 - 2 * i, y), new PointF(46 - 2 * i, y + 7), new PointF(55, y + 7) });
                        }
                        g.FillEllipse(solid, 18 + 34 * w, 55, 3, 3); break;
                    case 8:
                        g.DrawPolygon(edge, new[] { new PointF(21, 48), new PointF(46, 21), new PointF(46, 48) });
                        g.DrawLine(alt, 17, 53, 51, 53); g.DrawLine(alt, 51, 48, 51, 19);
                        Cross(g, alt, 21 + w * 25, 48 - w * 27, 3); break;
                    case 9:
                        g.DrawPolygon(edge, new[] { new PointF(20, 27), new PointF(36, 19), new PointF(52, 27),
                            new PointF(52, 44), new PointF(36, 53), new PointF(20, 44) });
                        g.DrawLines(alt, new[] { new PointF(20, 27), new PointF(36, 35), new PointF(52, 27) });
                        g.DrawLine(alt, 36, 35, 36, 53); g.DrawLine(alt, 21, 30 + w * 10, 34, 37 + w * 10); break;
                }
            }
        }
        private static void Housing(Graphics g, RectangleF bounds, Skin s, Color accent, float phase)
        {
            RectangleF r = RectangleF.Inflate(bounds, -1, -1);
            float x = r.Left, y = r.Top, right = r.Right, b = r.Bottom;
            using (var panel = new SolidBrush(s.Panel))
            using (var ink = new SolidBrush(accent))
            using (var dim = new SolidBrush(s.Rule))
            using (var pen = new Pen(s.Rule))
            using (var key = new Pen(accent, 1.5f))
            {
                if (s.Id == 1 || s.Id == 4 || s.Id == 9)
                {
                    float cut = s.Id == 4 ? 11 : 17, notch = s.Id == 9 ? 6 : 0;
                    if (s.Id == 9)
                    {
                        g.FillPolygon(dim, new[] { new PointF(x + 5, b - 7), new PointF(right - cut, b - 7),
                            new PointF(right - notch, b - cut), new PointF(right, y + 6), new PointF(right, b - 10),
                            new PointF(right - 12, b), new PointF(x + 10, b) });
                        right -= 5; b -= 5;
                    }
                    PointF[] shell = { new PointF(x + cut, y), new PointF(right, y), new PointF(right, b - cut),
                        new PointF(right - cut, b), new PointF(x, b), new PointF(x, y + cut) };
                    g.FillPolygon(panel, shell); g.DrawPolygon(pen, shell);
                }
                else { g.FillRectangle(panel, r); Box(g, pen, r); }
                switch (s.Id)
                {
                    case 0: g.FillRectangle(ink, x, y, 38, 3); break;
                    case 1:
                        g.DrawLines(key, new[] { new PointF(x, y + 24), new PointF(x, y + 16), new PointF(x + 16, y), new PointF(x + 62, y) });
                        g.DrawLine(key, right - 38, b - 4, right - 18, b - 4); break;
                    case 2:
                        g.DrawArc(pen, right - 107, y - 62, 136, 115, 43, 115);
                        g.DrawArc(pen, right - 90, y - 48, 111, 88, 43, 94);
                        g.FillEllipse(ink, x + 11, b - 5, 3, 3); break;
                    case 3:
                        g.FillRectangle(dim, x + 3, y + 3, r.Width - 6, 2); g.FillRectangle(dim, x + 3, y + 3, 2, r.Height - 6);
                        for (int i = 0; i < 4; i++) g.FillRectangle(ink, right - 15 - i * 6, b - 6, 4, 2);
                        break;
                    case 4:
                        g.DrawLine(key, x + 12, y + 2, x + 37, y + 2); g.DrawLine(key, x + 2, y + 13, x + 2, y + 29);
                        g.DrawLine(key, right - 2, b - 29, right - 2, b - 13);
                        for (int i = 0; i < 5; i++) g.DrawLine(pen, right - 52 - 5 * i, y + 2, right - 54 - 5 * i, y + 6);
                        break;
                    case 5:
                        g.FillRectangle(ink, x, y, 5, r.Height);
                        for (int i = 0; i < 7; i++)
                            g.FillPolygon(i % 2 == 0 ? dim : ink, new[] { new PointF(right - 13 - 7 * i, y),
                                new PointF(right - 8 - 7 * i, y), new PointF(right - 12 - 7 * i, y + 6), new PointF(right - 17 - 7 * i, y + 6) });
                        break;
                    case 6:
                        for (int i = 0; i < 4; i++)
                        {
                            float cx = i % 2 == 0 ? x + 5 : right - 5, cy = i < 2 ? y + 5 : b - 5;
                            g.FillEllipse(dim, cx - 2, cy - 2, 4, 4); g.DrawLine(pen, cx - 2, cy + 2, cx + 2, cy - 2);
                        }
                        g.DrawLine(pen, x + 12, b - 5, right - 12, b - 5); break;
                    case 7:
                        for (int i = 0; i < 3; i++)
                        {
                            float px = right - 46 - i * 11;
                            g.DrawLines(pen, new[] { new PointF(px, y), new PointF(px - 5, y + 5), new PointF(px - 17, y + 5) });
                            g.DrawEllipse(pen, px - 19, y + 3, 4, 4);
                        }
                        g.DrawLine(key, x, y + 10, x, y + 23 + Wave(phase) * 9); break;
                    case 8:
                        g.DrawLine(pen, x + 5, y + 4, right - 5, y + 4);
                        for (int i = 0; i < 4; i++)
                            Cross(g, key, i % 2 == 0 ? x + 3 : right - 3, i < 2 ? y + 4 : b - 4, 4);
                        break;
                    case 9:
                        g.DrawLines(key, new[] { new PointF(x, y + 16), new PointF(x + 16, y), new PointF(x + 44, y) });
                        g.DrawLine(key, right - 18, b - 1, right - 1, b - 18); break;
                }
            }
        }

        private static void Grid(Graphics g, RectangleF r, Pen pen, int cols, int rows)
        {
            if (cols > 0) for (int i = 0; i <= cols; i++)
            {
                float x = r.Left + r.Width * i / cols;
                g.DrawLine(pen, x, r.Top, x, r.Bottom);
            }
            if (rows > 0) for (int i = 0; i <= rows; i++)
            {
                float y = r.Top + r.Height * i / rows;
                g.DrawLine(pen, r.Left, y, r.Right, y);
            }
        }

        private static RectangleF PlotBed(Graphics g, RectangleF r, Skin s, Color accent, double level,
            float phase, string topLabel)
        {
            float w = r.Width, h = r.Height, left = r.Left, right = r.Right, top = r.Top, bottom = r.Bottom;
            float wave = Wave(phase);
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(r, CombineMode.Intersect);
                using (var grid = new Pen(s.Rule))
                using (var light = new Pen(Color.FromArgb(100, accent)))
                using (var bar = new SolidBrush(accent))
                using (var off = new SolidBrush(s.Rule))
                {
                    switch (s.Id)
                    {
                        case 0:
                            Grid(g, r, grid, 4, 2);
                            g.DrawLine(light, left + wave * w, bottom - 6, left + wave * w, bottom);
                            break;
                        case 1:
                            for (int i = -4; i < 9; i++)
                                g.DrawLine(grid, left + w * (.5f + i * .045f), top, left + w * (.5f + i * .22f), bottom);
                            for (int i = 0; i < 6; i++)
                            {
                                float v = (i + phase) / 6;
                                g.DrawLine(grid, left, top + v * v * h, right, top + v * v * h);
                            }
                            break;
                        case 2:
                        case 6:
                            if (h >= 26 && w >= 170)
                            {
                                float size = Math.Min(h - 2, Math.Min(w * .33f, 184)), rad = size * .40f;
                                float cx = left + size / 2, cy = top + h / 2;
                                if (s.Id == 2)
                                {
                                    using (var track = new Pen(s.Rule, Math.Max(2, rad / 9)))
                                    using (var active = new Pen(accent, track.Width))
                                    {
                                        g.DrawArc(track, cx - rad, cy - rad, rad * 2, rad * 2, 135, 270);
                                        float sweep = Double.IsNaN(level) ? 0 : (float)level * 270;
                                        // GDI+ throws OutOfMemoryException for wide-pen arcs shorter than about 0.2 px.
                                        if (sweep * Math.PI / 180 * rad >= .5)
                                            g.DrawArc(active, cx - rad, cy - rad, rad * 2, rad * 2, 135, sweep);
                                    }
                                    PointF satellite = Polar(cx, cy, rad * 1.18f, phase * 360);
                                    g.FillEllipse(bar, satellite.X - 1.5f, satellite.Y - 1.5f, 3, 3);
                                    Cross(g, grid, cx, cy, rad / 3);
                                }
                                else
                                {
                                    cy += rad * .50f; rad *= 1.12f;
                                    for (int i = 0; i <= 12; i++)
                                    {
                                        float a = 205 + i * (130 / 12f);
                                        g.DrawLine(i >= 10 ? light : grid, Polar(cx, cy, rad * (i % 3 == 0 ? .72f : .84f), a),
                                            Polar(cx, cy, rad, a));
                                    }
                                    g.DrawArc(grid, cx - rad, cy - rad, rad * 2, rad * 2, 205, 130);
                                    if (!Double.IsNaN(level))
                                        g.DrawLine(light, new PointF(cx, cy), Polar(cx, cy, rad * .91f, 205 + (float)level * 130));
                                    g.FillEllipse(bar, cx - 2, cy - 2, 4, 4);
                                }
                                r = RectangleF.FromLTRB(left + size + 7, top, right, bottom);
                            }
                            Grid(g, r, grid, s.Id == 2 ? 0 : 8, 2);
                            if (s.Id == 6)
                                for (float x = r.Left + phase * 26; x < r.Right; x += 26)
                                    g.DrawLine(light, x, bottom - 2, x + 5, bottom - 2);
                            break;
                        case 3:
                            grid.DashPattern = new float[] { 2, 6 };
                            Grid(g, r, grid, 0, Math.Max(2, (int)h / 8));
                            g.FillRectangle(off, left + (w - 12) * wave, top + 1, 12, 3); break;
                        case 4:
                            grid.DashStyle = DashStyle.Dash;
                            Grid(g, r, grid, 4, 2);
                            float sight = left + w * (.18f + wave * .64f), my = top + h / 2, sr = Math.Min(13, h * .20f);
                            g.DrawEllipse(light, sight - sr, my - sr, 2 * sr, 2 * sr);
                            Cross(g, light, sight, my, sr + 4); break;
                        case 5:
                            float bh = Math.Max(4, Math.Min(24, h * .26f)), step = w / 26;
                            for (int i = 0; i < 26; i++)
                            {
                                float x = left + i * step;
                                g.FillPolygon(!Double.IsNaN(level) && i < level * 26 ? bar : off,
                                    new[] { new PointF(x, top + bh), new PointF(x + step * .63f, top + bh),
                                        new PointF(x + step, top), new PointF(x + step * .37f, top) });
                            }
                            if (h >= 24) r = RectangleF.FromLTRB(left, top + bh + 4, right, bottom);
                            Grid(g, r, grid, 0, 2);
                            for (float x = r.Left + phase * 39; x < r.Right; x += 39)
                                g.DrawLine(light, x - 3, bottom - 1, x, bottom - 4);
                            break;
                        case 7:
                            Grid(g, r, grid, 8, 0);
                            grid.DashPattern = new float[] { 2, 5 }; Grid(g, r, grid, 0, 4);
                            g.DrawLine(light, left + wave * w, top, left + wave * w, top + Math.Min(8, h)); break;
                        case 8:
                            using (var minor = new Pen(Color.FromArgb(105, s.Rule)))
                                Grid(g, r, minor, 16, 6);
                            Grid(g, r, grid, 4, 2);
                            for (int i = 0; i < 5; i++)
                                g.DrawLine(light, left + w * i / 4 - 3, bottom + 2, left + w * i / 4 + 3, bottom - 4);
                            float carriage = left + 5 + (w - 10) * wave;
                            g.DrawLine(light, carriage - 4, top, carriage, top + 4);
                            g.DrawLine(light, carriage + 4, top, carriage, top + 4);
                            break;
                        case 9:
                            Grid(g, r, grid, 0, 3);
                            for (int i = -2; i <= 8; i++)
                                g.DrawLine(grid, left + (i + phase) * w / 7, bottom, left + (i + phase) * w / 7 + h * .6f, top);
                            break;
                    }
                    if (r.Height >= 76)
                        RightText(g, topLabel, r.Right - 3, r.Top + 1, 11, s.Label);
                }
            }
            finally { g.Restore(state); }
            return r;
        }

        private static void Trace(Graphics g, RectangleF r, List<PointF> pts, Pen pen, Brush fill, Brush dot, Skin s)
        {
            if (pts.Count == 0) return;
            if (s.Id == 0 || s.Id == 1 || s.Id == 5)
            {
                if (s.Id == 1 && pts.Count >= 2)
                    using (var glow = new Pen(Color.FromArgb(60, pen.Color), 6)) g.DrawLines(glow, pts.ToArray());
                Segment(g, r.Bottom, pts, pen, fill, dot); return;
            }
            float cell = Math.Max(1.5f, Math.Min(18, r.Width / 65)), floor = r.Bottom - 1;
            if (s.Id == 3)
            {
                for (int i = 0; i < pts.Count; i++)
                {
                    float height = Math.Max(2, (float)Math.Round((floor - pts[i].Y) / 4) * 4);
                    g.FillRectangle(dot, pts[i].X - cell * .7f, floor - height, Math.Max(1, cell * .75f), height);
                }
                using (var scan = new Pen(s.Panel)) for (float y = floor - 4; y > r.Top; y -= 4)
                    g.DrawLine(scan, r.Left, y, r.Right, y);
            }
            else if (s.Id == 9)
            {
                using (var front = new SolidBrush(Color.FromArgb(145, pen.Color)))
                using (var side = new SolidBrush(Color.FromArgb(75, pen.Color)))
                    foreach (PointF pt in pts)
                    {
                        float x = pt.X - cell, y = pt.Y, wide = cell * .68f, lip = cell * .28f;
                        g.FillRectangle(front, x, y, wide, Math.Max(1, floor - y));
                        g.FillPolygon(side, new[] { new PointF(x + wide, y), new PointF(x + wide + lip, y - lip),
                            new PointF(x + wide + lip, floor - lip), new PointF(x + wide, floor) });
                        g.FillPolygon(dot, new[] { new PointF(x, y), new PointF(x + lip, y - lip),
                            new PointF(x + wide + lip, y - lip), new PointF(x + wide, y) });
                    }
            }
            else
            {
                PointF last = pts[pts.Count - 1];
                if (s.Id == 7)
                {
                    var steps = new List<PointF>(2 * pts.Count);
                    steps.Add(pts[0]);
                    for (int i = 1; i < pts.Count; i++)
                    {
                        steps.Add(new PointF(pts[i].X, pts[i - 1].Y)); steps.Add(pts[i]);
                    }
                    if (steps.Count >= 2) g.DrawLines(pen, steps.ToArray());
                }
                else
                {
                    if (s.Id == 8) { pen.Width = 1; pen.DashStyle = DashStyle.Dash; }
                    if (pts.Count >= 2) g.DrawLines(pen, pts.ToArray());
                    using (var faint = new Pen(Color.FromArgb(110, pen.Color)))
                        for (int i = 0; i < pts.Count; i += 5)
                        {
                            PointF pt = pts[i];
                            if (s.Id == 4) { g.DrawLine(faint, pt.X, pt.Y, pt.X, floor); g.DrawRectangle(pen, pt.X - 2, pt.Y - 2, 4, 4); }
                            else if (s.Id == 8) Cross(g, pen, pt.X, pt.Y, 3);
                        }
                }
                if (s.Id == 2 || s.Id == 6) g.DrawEllipse(pen, last.X - 3, last.Y - 3, 6, 6);
                else g.FillRectangle(dot, last.X - 2, last.Y - 2, 4, 4);
            }
            pts.Clear();
        }
    }
}
