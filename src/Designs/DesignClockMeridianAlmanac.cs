using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Visionright
{
    internal sealed partial class TelemetryDashboard
    {
        private static void ClockMeridianAlmanac(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            float w = sc.W, h = sc.H;
            RectangleF plate = sc.Tall ? new RectangleF(16, 16, w - 32, h * .40f)
                : new RectangleF(16, 16, w * .48f, h - 32);
            MeridianPlate(sc, plate);
            float x = sc.Tall ? 24 : plate.Right + 27;
            float y = sc.Tall ? plate.Bottom + 26 : 17;
            float width = w - x - 24;
            Tracked(g, "CIVIL CALENDAR", x, y + 4, 14, s.Ink, "Palatino Linotype,Georgia", FontStyle.Bold, 2.8f, StringAlignment.Near);
            FittedLabel(g, "ED. " + sc.Time.Year.ToString(Inv), new RectangleF(x + width * .70f, y, width * .30f, 29),
                15, s.Label, "Consolas", FontStyle.Bold, StringAlignment.Far);
            Fill(g, new RectangleF(x, y + 30, width, 3), s.Ink);
            Fill(g, new RectangleF(x, y + 35, width, 1), s.Ink);
            float titleH = sc.Tall ? 69 : 46;
            FittedLabel(g, sc.Title, new RectangleF(x, y + 38, width, titleH), 42, s.Ink, "Palatino Linotype,Georgia", FontStyle.Bold | FontStyle.Italic);
            y += titleH + 38;
            string day = sc.Time.ToString("dddd  /  dd MMMM", Inv).ToUpperInvariant();
            FittedLabel(g, day, new RectangleF(x, y, width, 27), 20, s.Secondary, "Consolas", FontStyle.Bold);
            y += 25;
            float timeH = sc.Tall ? 128 : 116;
            float secWidth = sc.Tall ? 61 : 84;
            PressTime(g, sc.Time.ToString("HH:mm", Inv), new RectangleF(x - 2, y + 4, width - secWidth - 12, timeH - 8), s);
            RectangleF tab = new RectangleF(x + width - secWidth, y + timeH * .21f, secWidth, timeH * .55f);
            Fill(g, tab, s.Primary);
            Fill(g, new RectangleF(tab.X, tab.Bottom + 4, tab.Width, 4), s.Rule);
            Fill(g, new RectangleF(tab.X, tab.Bottom + 4, tab.Width * sc.Time.Second / 60, 4), s.Ink);
            Center(g, sc.Time.ToString("ss", Inv), new RectangleF(tab.X, tab.Y + 1, tab.Width, tab.Height * .68f),
                35, s.Background, "Consolas", FontStyle.Bold);
            Center(g, "SEC", new RectangleF(tab.X, tab.Y + tab.Height * .65f, tab.Width, tab.Height * .32f),
                13, s.Background, "Consolas", FontStyle.Bold);
            y += timeH + (sc.Tall ? 30 : 3);
            FittedLabel(g, "FIELD NOTES", new RectangleF(x, y, width / 2, 27), 16, s.Primary, "Georgia", FontStyle.Bold);
            FittedLabel(g, sc.Blocks, new RectangleF(x + width / 2, y, width / 2, 27),
                14, s.Label, "Consolas", FontStyle.Regular, StringAlignment.Far);
            y += 29;
            ClockReadings(sc, new RectangleF(x, y, width, h - y - 19), sc.Tall ? 2 : 3);
        }

        // An illustrated, fixed twelve-hour day/night plate; not an astronomical sunrise or lunar-phase calculation.
        private static void MeridianPlate(Scene sc, RectangleF r)
        {
            Graphics g = sc.G;
            float hour = sc.Time.Hour + sc.Time.Minute / 60f + sc.Time.Second / 3600f;
            bool day = hour >= 6 && hour < 18;
            float travel = ((hour + (day ? -6 : 6)) % 24) / 12;
            Color cream = sc.S.Background, navy = sc.S.Ink, vermilion = sc.S.Primary;
            Color sky = day ? cream : navy;
            Color thread = day ? navy : cream;
            Color far = Mix(cream, navy, day ? .28f : .50f);
            Color middle = Mix(cream, navy, day ? .50f : .66f);
            Color near = Mix(cream, navy, day ? .76f : .74f);
            Color dusk = Mix(cream, vermilion, day ? .49f : .70f);
            float ex = r.Width / 480, ey = r.Height / 420, unit = Math.Min(ex, ey);
            GraphicsState state = g.Save();
            try
            {
                g.TranslateTransform(r.X, r.Y);
                g.ScaleTransform(ex, ey);
                g.SetClip(new RectangleF(0, 0, 480, 420), CombineMode.Intersect);
                Fill(g, new RectangleF(0, 0, 480, 420), sky);
                // A fixed print screen, not animated noise: the moving disc stays legible against the plate.
                using (var hatch = new HatchBrush(HatchStyle.Percent10, Fade(thread, 30), Color.Transparent))
                    g.FillRectangle(hatch, 0, 0, 480, 229);
                if (!day)
                    for (int i = 0; i < 49; i++)
                    {
                        float starX = 8 + Hash(i, 2, 81) * 464, starY = 24 + Hash(i, 3, 72) * 167;
                        Dot(g, Fade(Color.White, 110 + (i % 5) * 22), starX, starY, i % 6 == 0 ? 1.7f : 1);
                    }
                using (var pathPen = new Pen(Fade(thread, 160), 1.25f) { DashStyle = DashStyle.Dash })
                {
                    PointF previous = MeridianSkyPoint(0);
                    for (int i = 1; i <= 32; i++)
                    {
                        PointF next = MeridianSkyPoint(i / 32f);
                        g.DrawLine(pathPen, previous, next);
                        previous = next;
                    }
                }
                PointF orb = MeridianSkyPoint(travel);
                Color light = day ? vermilion : cream;
                GraphicsState disc = g.Save();
                g.TranslateTransform(orb.X, orb.Y);
                g.ScaleTransform(unit / ex, unit / ey);
                Dot(g, Fade(light, 56), 0, 0, 30);
                Dot(g, light, 0, 0, day ? 22 : 19);
                if (!day) Dot(g, sky, 7, -7, 16);
                g.Restore(disc);
                for (int i = 0; i < 3; i++)
                {
                    float k = ClockShuttle(sc.Phase + i * .19f);
                    float x = 38 + 164 * i + k * (15 + 7 * i);
                    float y = 73 + (i % 2) * 37;
                    Color c = Mix(sky, thread, .18f);
                    FillRound(g, new RectangleF(x, y, 40 + i * 7, 5), 2.5f, c);
                    FillRound(g, new RectangleF(x + 10, y - 7, 18 + i * 5, 4), 2, c);
                }
                Shape(g, far, new PointF(-8, 224), new PointF(48, 173), new PointF(77, 195), new PointF(123, 146),
                    new PointF(167, 188), new PointF(200, 159), new PointF(238, 190), new PointF(285, 139),
                    new PointF(329, 181), new PointF(378, 152), new PointF(424, 189), new PointF(452, 164),
                    new PointF(486, 195), new PointF(486, 420), new PointF(-8, 420));
                Shape(g, middle, new PointF(-8, 270), new PointF(38, 234), new PointF(69, 243), new PointF(133, 208),
                    new PointF(159, 216), new PointF(243, 125), new PointF(274, 174), new PointF(286, 168),
                    new PointF(324, 213), new PointF(363, 201), new PointF(395, 218), new PointF(486, 159),
                    new PointF(486, 420), new PointF(-8, 420));
                Shape(g, day ? cream : Mix(cream, navy, .22f), new PointF(201, 171), new PointF(243, 125),
                    new PointF(263, 157), new PointF(245, 147), new PointF(235, 156), new PointF(231, 151));
                Shape(g, dusk, new PointF(-8, 256), new PointF(70, 233), new PointF(117, 242), new PointF(168, 234),
                    new PointF(198, 225), new PointF(275, 247), new PointF(352, 236), new PointF(401, 249),
                    new PointF(486, 221), new PointF(486, 420), new PointF(-8, 420));
                Shape(g, near, new PointF(-8, 277), new PointF(54, 254), new PointF(126, 267), new PointF(175, 279),
                    new PointF(271, 252), new PointF(330, 258), new PointF(398, 242), new PointF(486, 260),
                    new PointF(486, 420), new PointF(-8, 420));
                Color forest = navy;
                Shape(g, forest, new PointF(-8, 313), new PointF(78, 281), new PointF(141, 292), new PointF(213, 278),
                    new PointF(274, 292), new PointF(350, 279), new PointF(407, 266), new PointF(486, 288),
                    new PointF(486, 420), new PointF(-8, 420));
                for (int i = 0; i < 10; i++)
                {
                    float xx = i < 6 ? 42 + 8 * i : 384 + 8 * (i - 6);
                    float baseY = i < 6 ? 293 - i : 278;
                    float ht = 12 + 22 * Hash(i, 2, 9);
                    Shape(g, forest, new PointF(xx, baseY - ht), new PointF(xx + ht * .22f, baseY + 1),
                        new PointF(xx - ht * .22f, baseY + 1));
                }
                Line(g, Fade(cream, 120), 1, 22, 323, 458, 323);
            }
            finally { g.Restore(state); }
            float left = r.Left + 22 * ex, right = r.Right - 22 * ex;
            Write(g, day ? "I.  DAY PLATE" : "II.  NIGHT PLATE", left, r.Top + 15 * ey, 15 * unit, day ? near : cream,
                "Georgia", FontStyle.Bold, StringAlignment.Near);
            Write(g, "CIVIL TIME", right, r.Top + 16 * ey, 12 * unit, day ? near : cream, "Consolas", FontStyle.Bold, StringAlignment.Far);
            Write(g, day ? "The daylight study" : "The night study", left, r.Top + 333 * ey, 28 * unit, cream,
                "Palatino Linotype,Georgia", FontStyle.Italic, StringAlignment.Near);
            Write(g, day ? "06:00  -  18:00" : "18:00  -  06:00", left, r.Top + 380 * ey, 15 * unit, cream,
                "Consolas", FontStyle.Regular, StringAlignment.Near);
            Write(g, "PLATE  " + sc.Time.DayOfYear.ToString("000", Inv), right, r.Top + 380 * ey, 15 * unit, cream, "Consolas",
                FontStyle.Bold, StringAlignment.Far);
        }

        private static PointF MeridianSkyPoint(float fraction)
        {
            return new PointF(24 + fraction * 432, 164 - 106 * (float)Math.Sin(Math.PI * fraction));
        }
    }
}
