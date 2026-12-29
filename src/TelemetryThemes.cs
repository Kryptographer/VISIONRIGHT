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
            "Locomotive Index", "Locomotive Noir", "Locomotive Scroll",
            "Color Press", "Front Row", "Beacon", "Lime Sector", "Cut Slate", "Night Etching", "Signal Register",
            "Paper Current", "Ink Current", "Paper Stairloop", "Ink Stairloop",
            "Orbital Relay", "Black Archive", "Deep Signal" };
        // The studio groups designs into sections so one is quick to find; every design is in exactly one section.
        internal static readonly string[] SectionNames = { "Gaming and racing", "Sci-fi and space", "Retro and terminal",
            "Modern and light", "Tactical and organic", "Clocks", "After hours", "Kinetic gallery", "Pixel cartridges",
            "Animated dioramas", "Field instruments", "Weather and radar (NWS)", "Markets (Yahoo)", "Mix and match (live)",
            "Bold and clear", "Editorial instruments", "Paper and ink", "Mission intelligence" };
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
            new[] { 63, 64, 65 },
            new[] { 66, 67, 68 },
            new[] { 69, 70, 71, 72 },
            new[] { 73, 74, 75, 76 },
            new[] { 77, 78, 79 } };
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
            new Skin(58, 0x0A0A0B, 0x161617, 0xF8F6EF, 0xCFCBC0, 0x434344, 0xFF7953, 0x9FD8FF),
            new Skin(59, 0x070908, 0x101310, 0xEDF2E8, 0xBFD1BB, 0x374739, 0xC6FF2E, 0xFFFFFF),
            new Skin(60, 0xF0EEE7, 0xFFFFFF, 0x0B0B0B, 0x494740, 0xC2BCAF, 0xB83509, 0x173FC1),
            new Skin(61, 0x0C0C0D, 0x18181A, 0xF5F3EE, 0xD6D2C9, 0x434346, 0xFFD60A, 0xFF7653),
            new Skin(62, 0xF0EEE8, 0xFFFFFF, 0x0D0D0D, 0x4C4941, 0xC9C4B8, 0x1F3DCA, 0xB73912),
            new Skin(63, 0xF0EEE8, 0xFFFFFF, 0x0D0D0D, 0x47443D, 0xB9B4A7, 0xBB390F, 0x193AC8),
            new Skin(64, 0x0B0B0C, 0x171718, 0xFAF9F3, 0xD4D2CB, 0x404043, 0xD8FF3E, 0xFF8261),
            new Skin(65, 0x0D0F16, 0x181B27, 0xF3F0E8, 0xC6CCE2, 0x414967, 0x89A5FF, 0xF3F0E8),
            new Skin(66, 0x101014, 0xFF6842, 0xFFFFF6, 0xD7D7DD, 0x3D3C46, 0xDAFF38, 0xFFC1DB),
            new Skin(67, 0x070B11, 0x132033, 0xF6FAFF, 0xBCD0E1, 0x32425A, 0x8BFBCB, 0xFFB74F),
            new Skin(68, 0xF7F5ED, 0xFFFFFF, 0x0B1930, 0x374965, 0xCFD8DD, 0x124DDA, 0xC33812),
            new Skin(69, 0x22261B, 0x303527, 0xF4F4ED, 0xC4C8B6, 0x68705B, 0xD2FF00, 0xFF9656),
            new Skin(70, 0x27201D, 0x3D2D25, 0xFCF2BD, 0xD5C599, 0x70604B, 0xFF693D, 0xFF9979),
            new Skin(71, 0x1D1D1D, 0xF5EEE6, 0x211B19, 0x625047, 0xA69080, 0xA62620, 0xFF7568),
            new Skin(72, 0x050505, 0x151515, 0xDDDDDD, 0xB0B0B0, 0x424242, 0xFF601B, 0xFF9867),
            new Skin(73, 0xFFFFFF, 0xFFFFFF, 0x000000, 0x3C3C3C, 0xB8B8B8, 0x000000, 0x000000),
            new Skin(74, 0x000000, 0x000000, 0xFFFFFF, 0xC4C4C4, 0x474747, 0xFFFFFF, 0xFFFFFF),
            new Skin(75, 0xFFFFFF, 0xFFFFFF, 0x000000, 0x3C3C3C, 0xB8B8B8, 0x000000, 0x000000),
            new Skin(76, 0x000000, 0x000000, 0xFFFFFF, 0xC4C4C4, 0x474747, 0xFFFFFF, 0xFFFFFF),
            new Skin(77, 0x080F18, 0x101C2B, 0xF1F6FA, 0xB0C7D5, 0x344D63, 0x79E9FF, 0xFFC36A),
            new Skin(78, 0x22241F, 0xF1ECD8, 0x27251F, 0x625843, 0xA5997E, 0x972F20, 0xFFAE8C),
            new Skin(79, 0x071412, 0x0D211D, 0xEDF9F0, 0xABCBBB, 0x326854, 0xB5FF90, 0xFFD08A)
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
        private static void SkinBoard(Graphics g, float w, float h, Skin s, float phase, string title,
            Sample last, int[] codes, Meter[] meters)
        {
            bool tall = h > w, mixed = Array.Exists(codes, IsLive);
            bool lanes = s.Id == 5 || s.Id == 7;
            bool feature = s.Id == 1 && meters.Length > 1;
            Emblem(g, s, phase);
            FittedLabel(g, title, new RectangleF(61, 6, w - 230, 56), 36, s.Ink,
                s.Id == 3 || s.Id == 7 ? "Consolas" : s.Id == 5 ? Condensed : Semibold, FontStyle.Bold);
            string clock = last == null ? "ACQUIRING" : last.Clock.ToString("HH:mm:ss", Inv);
            FittedLabel(g, clock, new RectangleF(w - 166, 6, 151, 56), 29, s.Ink, "Consolas", FontStyle.Bold, StringAlignment.Far);
            Line(g, s.Rule, 2, 18, 64, w - 18, 64);
            int ready = 0;
            foreach (Meter m in meters) if (m.Ready) ready++;
            FittedLabel(g, ready + " / " + meters.Length + " READY", new RectangleF(16, h - 30, 146, 28), 16,
                ready == meters.Length ? s.Primary : s.Secondary, "Consolas", FontStyle.Bold);
            FittedLabel(g, mixed ? "BLOCK HISTORY" : "60 s  /  HISTORY", new RectangleF(w - 238, h - 30, 222, 28),
                15, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Far);

            var area = RectangleF.FromLTRB(18, 73, w - 18, h - 32);
            if (feature)
            {
                var lead = area;
                if (tall) { lead.Height *= .32f; area = RectangleF.FromLTRB(area.X, lead.Bottom + 10, area.Right, area.Bottom); }
                else { lead.Width *= .41f; area = RectangleF.FromLTRB(lead.Right + 10, area.Y, area.Right, area.Bottom); }
                SkinTile(g, lead, s, meters[0], IsLive(codes[0]), phase);
            }
            int first = feature ? 1 : 0, n = meters.Length - first;
            int columns = tall ? 1 : n == 4 ? 2 : 3;
            if (s.Id == 3) columns = tall ? 2 : Math.Min(n, 6);
            else if (s.Id == 4 || s.Id == 8) columns = tall ? 1 : n > 6 ? 3 : 2;
            else if (s.Id == 9 && tall) columns = 2;
            else if (lanes || feature) columns = !tall && n > 6 ? 2 : 1;
            RectangleF[] cells = Cells(area, n, columns, lanes || feature ? 6 : 10);
            for (int i = 0; i < n; i++)
                SkinTile(g, cells[i], s, meters[first + i], IsLive(codes[first + i]), phase);
        }

        private static void SkinTile(Graphics g, RectangleF r, Skin s, Meter m, bool live, float phase)
        {
            var clip = g.Save();
            try
            {
                g.SetClip(r, CombineMode.Intersect);
                Color accent = s.Id == 0 ? Accent(m.C) : m.Ordinal % 2 == 1 ? s.Primary : s.Secondary;
                Color tone = m.Stale || m.High ? Hex(0xFFB95A) : accent;
                Color ink = m.Ready ? s.Ink : s.Label;
                string face = s.Id == 3 || s.Id == 4 || s.Id == 7 ? "Consolas" : s.Id == 5 ? Condensed : Numeral;
                Housing(g, r, s, accent, phase);
                RectangleF b = RectangleF.Inflate(r, -16, -12);
                string note = !m.Ready ? "CH " + m.Tag : m.Stale || m.High ? m.State : live ? "FEED " + m.Tag : "PEAK " + ScaleLabel(m, m.Peak);
                RectangleF plot;
                if ((s.Id == 4 || s.Id == 8) && b.Width > 340 && b.Height >= 88)
                {
                    float split = b.X + b.Width * (s.Id == 4 ? .43f : .48f);
                    float head = Math.Min(40, b.Height * .29f);
                    string title = s.Id == 4 ? "[" + m.Tag + "] " + m.Short : m.Name;
                    FittedLabel(g, title, new RectangleF(b.X, b.Y, split - b.X - 6, head), 24, accent, face, FontStyle.Bold);
                    Readout(g, m, RectangleF.FromLTRB(b.X, b.Y + head, split - 12, b.Bottom - 4), 130, ink, tone, face);
                    plot = RectangleF.FromLTRB(split + 4, b.Y + head, b.Right - 2, b.Bottom - 3);
                    FittedLabel(g, note, new RectangleF(plot.X, b.Y, plot.Width, head), 17,
                        tone, "Consolas", FontStyle.Bold, StringAlignment.Far);
                    if (s.Id == 8 && m.Ready)
                    {
                        float level = plot.Bottom - m.Level * plot.Height;
                        Line(g, accent, 2, plot.X - 5, level, plot.X - 5, plot.Bottom);
                        Line(g, accent, 2, plot.X - 10, level, plot.X, level);
                        Line(g, accent, 2, plot.X - 10, plot.Bottom, plot.X, plot.Bottom);
                    }
                }
                else if (r.Width > 550 && r.Height < 190)
                {
                    float label = b.Width * .22f, value = b.Width * .23f;
                    var name = new RectangleF(b.X, b.Y, label, b.Height);
                    if (s.Id == 5)
                    {
                        Shape(g, tone, new PointF(b.X + 9, b.Y), new PointF(b.X + 64, b.Y),
                            new PointF(b.X + 55, b.Bottom), new PointF(b.X, b.Bottom));
                        FittedLabel(g, m.Tag, new RectangleF(b.X, b.Y, 64, b.Height), 24, s.Background, face,
                            FontStyle.Bold | FontStyle.Italic, StringAlignment.Center);
                        name.X += 70; name.Width -= 70;
                    }
                    FittedLabel(g, m.Short, name, s.Id == 5 ? 34 : 26, accent, face, FontStyle.Bold);
                    var number = new RectangleF(b.Right - value, b.Y, value, b.Height);
                    if (s.Id == 7)
                    {
                        Fill(g, RectangleF.Inflate(number, 6, 4), m.Ready ? tone : s.Label);
                        ink = tone = s.Background;
                    }
                    Readout(g, m, number, 62, ink, tone, face, StringAlignment.Far);
                    plot = RectangleF.FromLTRB(b.X + label, b.Y, b.Right - value - 15, b.Bottom);
                    if (b.Width > 840)
                    {
                        FittedLabel(g, note, new RectangleF(plot.Right - 165, b.Y, 160, b.Height), 19, s.Id == 7 ? accent : tone, "Consolas",
                            FontStyle.Bold, StringAlignment.Center);
                        plot.Width -= 174;
                    }
                }
                else
                {
                    bool tower = b.Width < 245 && b.Height > 220;
                    bool dial = (s.Id == 0 || s.Id == 2 || s.Id == 6 || s.Id == 9) && !tower && b.Height > 120;
                    bool wide = b.Width > 840 && b.Height > 210;
                    float w = wide ? b.Width * .44f : b.Width;
                    float heading = Math.Min(b.Height * .20f, b.Height > 220 ? 45 : 29);
                    float tag = Math.Min(102, w * .29f);
                    if (tower) tag = 0;
                    FittedLabel(g, tower || w < 270 ? m.Short : m.Name, new RectangleF(b.X, b.Y - 4, w - tag, heading),
                        b.Height > 220 ? 31 : 22, accent, face, FontStyle.Bold, tower ? StringAlignment.Center : StringAlignment.Near);
                    if (tag > 0)
                        FittedLabel(g, note, new RectangleF(b.X + w - tag, b.Y - 4, tag, heading), 16, tone, "Consolas", FontStyle.Bold, StringAlignment.Far);
                    float valueH = Math.Min(b.Height * (wide ? .53f : tower ? .28f : .39f), 175);
                    float dialW = dial ? Math.Min(w * .32f, valueH + 24) : 0;
                    Readout(g, m, new RectangleF(b.X, b.Y + heading, w - dialW, valueH), 192, ink, accent, face,
                        tower ? StringAlignment.Center : StringAlignment.Near);
                    if (dial) SkinDial(g, new RectangleF(b.X + w - dialW, b.Y + heading - 6, dialW, valueH + 16), s, m, tone, phase);
                    float y = b.Y + heading + valueH + 1;
                    if (b.Height >= 112)
                    {
                        float textH = Math.Min(32, b.Height * .15f);
                        FittedLabel(g, tower ? note : m.Detail, new RectangleF(b.X, y, w - dialW, textH),
                            tower || b.Height > 210 ? 20 : 16, tower ? tone : s.Label, Semibold, FontStyle.Bold,
                            tower ? StringAlignment.Center : StringAlignment.Near);
                        y += textH + 5;
                    }
                    plot = wide ? RectangleF.FromLTRB(b.X + w + 22, b.Y + 18, b.Right, b.Bottom - 10)
                        : RectangleF.FromLTRB(b.X, y, b.Right, b.Bottom);
                }
                if (plot.Width < 20 || plot.Height < 10) return;
                plot = PlotBed(g, plot, s, accent, m.Ready ? m.Level : Double.NaN, phase);
                Color signal = m.Ready ? accent : s.Label;
                using (var pen = new Pen(signal, 2.7f) { LineJoin = LineJoin.Round })
                using (var fill = new SolidBrush(Fade(signal, 53)))
                using (var dot = new SolidBrush(signal))
                {
                    var inset = RectangleF.Inflate(plot, -3, -3);
                    var points = new List<PointF>();
                    foreach (PointF[] run in m.Runs)
                    {
                        foreach (PointF pt in run) points.Add(Place(pt, inset));
                        Trace(g, plot, points, pen, fill, dot, s);
                    }
                }
            }
            finally { g.Restore(clip); }
        }

        private static void SkinDial(Graphics g, RectangleF r, Skin s, Meter m, Color accent, float phase)
        {
            float radius = Math.Min(r.Width, r.Height) * .41f, cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
            if (s.Id == 0)
            {
                float pitch = r.Width / 10;
                for (int i = 0; i < 10; i++)
                {
                    float height = radius * (.45f + i * .11f);
                    var bar = new RectangleF(r.X + i * pitch, cy + radius * .72f - height, pitch * .66f, height);
                    FillRound(g, bar, 2, m.Ready && i < m.Level * 10 ? accent : s.Rule);
                }
                return;
            }
            if (s.Id == 9)
            {
                float x = cx - radius * .63f, y = cy - radius * .17f;
                for (int i = 0; i < 3; i++)
                {
                    Color block = m.Ready && i < m.Level * 3 ? accent : s.Rule;
                    float rise = radius * (.48f + i * .33f);
                    IsoCell(g, x + i * radius * .63f, y - i * radius * .2f, radius * .36f, rise,
                        Mix(block, s.Ink, .3f), block, Mix(block, s.Panel, .5f));
                }
                return;
            }
            if (s.Id == 2)
            {
                using (var track = new Pen(s.Rule, radius * .16f))
                using (var active = new Pen(accent, track.Width))
                {
                    g.DrawArc(track, cx - radius, cy - radius, radius * 2, radius * 2, 135, 270);
                    if (m.Ready && m.Level * radius > .2f)
                        g.DrawArc(active, cx - radius, cy - radius, radius * 2, radius * 2, 135, m.Level * 270);
                }
                PointF moon = Polar(cx, cy, radius * 1.18f, phase * 360);
                Dot(g, s.Ink, moon.X, moon.Y, 3);
                Dot(g, Fade(accent, 70), cx, cy, radius * .55f);
                Dot(g, accent, cx, cy, radius * .29f);
                Line(g, s.Ink, 2, cx - radius * .6f, cy + 4, cx + radius * .6f, cy - 4);
                return;
            }
            radius *= 1.2f; cy += radius * .48f;
            using (var scale = new Pen(s.Label, 1.5f))
            {
                for (int i = 0; i <= 16; i++)
                {
                    float angle = 205 + i * (130 / 16f);
                    scale.Color = i >= 13 ? Hex(0xFF6262) : s.Label;
                    g.DrawLine(scale, Polar(cx, cy, radius * (i % 4 == 0 ? .68f : .84f), angle), Polar(cx, cy, radius, angle));
                }
                if (!m.Ready) return;
                scale.Color = accent; scale.Width = 3;
                g.DrawLine(scale, new PointF(cx, cy), Polar(cx, cy, radius * .93f, 205 + m.Level * 130));
                Dot(g, s.Ink, cx, cy, 4);
            }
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

        private static RectangleF PlotBed(Graphics g, RectangleF r, Skin s, Color accent, double level, float phase)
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
                            if (!Double.IsNaN(level))
                            {
                                float sight = left + w * (float)level, my = top + h / 2, sr = Math.Min(15, h * .26f);
                                light.Color = Fade(accent, 180);
                                g.DrawEllipse(light, sight - sr, my - sr, 2 * sr, 2 * sr);
                                Cross(g, light, sight, my, sr + 4 + wave * 5);
                            }
                            break;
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
                using (var front = new SolidBrush(Color.FromArgb(210, pen.Color)))
                using (var side = new SolidBrush(Color.FromArgb(125, pen.Color)))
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
                    if (s.Id == 8) { pen.Width = 2; pen.DashStyle = DashStyle.Dash; }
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
