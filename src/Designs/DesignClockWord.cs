using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;

namespace Visionright
{
    // Word clock: the classic 11 x 10 letter plate; the words for the time (5-minute steps) light up.
    internal sealed partial class TelemetryDashboard
    {
        private const string ClockWordLetters = "ITLISASTIME" + "ACQUARTERDC" + "TWENTYFIVEX" + "HALFBTENFTO" + "PASTERUNINE"
            + "ONESIXTHREE" + "FOURFIVETWO" + "EIGHTELEVEN" + "SEVENTWELVE" + "TENSEOCLOCK";
        private const int ClockWordCols = 11, ClockWordRows = 10;
        private static readonly string[] ClockWordHourNames = { "TWELVE", "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN",
            "EIGHT", "NINE", "TEN", "ELEVEN" };
        // row, column, length for each hour word, indexed by hour % 12.
        private static readonly int[][] ClockWordHourSpots = {
            new[] { 8, 5, 6 }, new[] { 5, 0, 3 }, new[] { 6, 8, 3 }, new[] { 5, 6, 5 }, new[] { 6, 0, 4 }, new[] { 6, 4, 4 },
            new[] { 5, 3, 3 }, new[] { 8, 0, 5 }, new[] { 7, 0, 5 }, new[] { 4, 7, 4 }, new[] { 9, 0, 3 }, new[] { 7, 5, 6 } };

        private static void ClockWordMark(bool[] lit, StringBuilder phrase, int row, int col, int len, string text)
        {
            for (int i = 0; i < len; i++) lit[row * ClockWordCols + col + i] = true;
            if (text != null)
            {
                if (phrase.Length > 0) phrase.Append(' ');
                phrase.Append(text);
            }
        }

        // Lights the words for `t` and returns the sentence they spell.
        private static string ClockWordCompose(DateTime t, bool[] lit)
        {
            var phrase = new StringBuilder();
            int step = t.Minute / 5, hour = t.Hour % 12;
            if (step >= 7) hour = (hour + 1) % 12;
            ClockWordMark(lit, phrase, 0, 0, 2, "IT");
            ClockWordMark(lit, phrase, 0, 3, 2, "IS");
            switch (step)
            {
                case 1: case 11: ClockWordMark(lit, phrase, 2, 6, 4, "FIVE"); break;
                case 2: case 10: ClockWordMark(lit, phrase, 3, 5, 3, "TEN"); break;
                case 3: case 9:
                    ClockWordMark(lit, phrase, 1, 0, 1, "A");
                    ClockWordMark(lit, phrase, 1, 2, 7, "QUARTER");
                    break;
                case 4: case 8: ClockWordMark(lit, phrase, 2, 0, 6, "TWENTY"); break;
                case 5: case 7:
                    ClockWordMark(lit, phrase, 2, 0, 6, "TWENTY");
                    ClockWordMark(lit, phrase, 2, 6, 4, "FIVE");
                    break;
                case 6: ClockWordMark(lit, phrase, 3, 0, 4, "HALF"); break;
            }
            if (step >= 1 && step <= 6) ClockWordMark(lit, phrase, 4, 0, 4, "PAST");
            else if (step >= 7) ClockWordMark(lit, phrase, 3, 9, 2, "TO");
            int[] spot = ClockWordHourSpots[hour];
            ClockWordMark(lit, phrase, spot[0], spot[1], spot[2], ClockWordHourNames[hour]);
            if (step == 0) ClockWordMark(lit, phrase, 9, 5, 6, "O'CLOCK");
            return phrase.ToString();
        }

        // HH:MM centred on (cx, cy); the colon breathes with the phase.
        private static void ClockWordTime(Scene sc, float cx, float cy, float px)
        {
            cy += px * .2f;
            string hh = sc.Time.Hour.ToString("00", Inv), mm = sc.Time.Minute.ToString("00", Inv);
            float wH = Measure(sc.G, "00", Numeral, FontStyle.Regular, px), wC = Measure(sc.G, ":", Numeral, FontStyle.Regular, px);
            float trim = px * .1f, x = cx - (2 * wH + wC - 6 * trim) / 2 - trim;
            Center(sc.G, hh, new RectangleF(x, cy - px, wH, px * 2), px, sc.S.Ink, Numeral, FontStyle.Regular);
            x += wH - 2 * trim;
            Center(sc.G, ":", new RectangleF(x, cy - px - px * .04f, wC, px * 2), px, Fade(sc.S.Primary, 150 + (int)(105 * Pulse(sc.Phase, 12, 0))),
                Numeral, FontStyle.Regular);
            x += wC - 2 * trim;
            Center(sc.G, mm, new RectangleF(x, cy - px, wH, px * 2), px, sc.S.Ink, Numeral, FontStyle.Regular);
        }

        private static float ClockWordTimeFactor(Scene sc)
        {
            return (2 * Measure(sc.G, "00", Numeral, FontStyle.Regular, 100) + Measure(sc.G, ":", Numeral, FontStyle.Regular, 100)
                - 60) / 100;
        }

        private static void ClockWordTicks(Scene sc, float x, float y, float width, float height, int step)
        {
            float gap = 6, w = (width - gap * 11) / 12;
            for (int i = 0; i < 12; i++)
            {
                var r = new RectangleF(x + i * (w + gap), y, w, height);
                if (i <= step && sc.Live) FillRound(sc.G, r, 2, i == step ? sc.S.Primary : Fade(sc.S.Primary, 90));
                else FillRound(sc.G, r, 2, sc.S.Rule);
            }
        }

        private static void ClockWord(Scene sc)
        {
            Graphics g = sc.G;
            Skin s = sc.S;
            var lit = new bool[ClockWordCols * ClockWordRows];
            string phrase = ClockWordCompose(sc.Time, lit);
            float cw, ch, pad;
            if (sc.Tall) { pad = 14; cw = (sc.W - 32 - pad * 2) / ClockWordCols; ch = cw * 1.08f; }
            else { pad = 22; ch = (sc.H - 32 - pad * 2) / ClockWordRows; cw = ch * 1.3f; }
            float gw = cw * ClockWordCols, gh = ch * ClockWordRows;
            var plate = new RectangleF(16, 16, gw + pad * 2, gh + pad * 2);
            FillRound(g, plate, 22, s.Panel);
            StrokeRound(g, plate, 22, s.Rule, 1.5f);
            float gx = plate.X + pad, gy = plate.Y + pad;

            // Minute dots in the plate corners.
            int extra = sc.Time.Minute % 5;
            var corners = new[] { new PointF(plate.X + pad / 2, plate.Y + pad / 2), new PointF(plate.Right - pad / 2, plate.Y + pad / 2),
                new PointF(plate.Right - pad / 2, plate.Bottom - pad / 2), new PointF(plate.X + pad / 2, plate.Bottom - pad / 2) };
            for (int i = 0; i < 4; i++)
            {
                if (i < extra)
                {
                    float b = Pulse(sc.Phase, 6, i * .25f);
                    Dot(g, Fade(s.Secondary, 40 + (int)(30 * b)), corners[i].X, corners[i].Y, 9);
                    Dot(g, s.Secondary, corners[i].X, corners[i].Y, 4.5f);
                }
                else Dot(g, s.Rule, corners[i].X, corners[i].Y, 3.5f);
            }

            // Soft glow behind the lit letters, then every letter.
            float letterPx = Math.Min(ch * .78f, cw * .92f);
            float sweep = Loop(sc.Phase, 1, 0);
            using (var font = Type(Numeral, letterPx, FontStyle.Regular))
            using (var fmt = Plain(StringAlignment.Center))
            {
                fmt.LineAlignment = StringAlignment.Center;
                for (int i = 0; i < lit.Length; i++)
                {
                    int row = i / ClockWordCols, col = i % ClockWordCols;
                    var cell = new RectangleF(gx + col * cw, gy + row * ch + letterPx * .02f, cw, ch);
                    Color c;
                    if (lit[i])
                    {
                        float breath = Pulse(sc.Phase, 6, Hash(col, row, 29));
                        c = Mix(s.Primary, Color.White, .12f + .38f * breath);
                        using (var path = new GraphicsPath())
                        {
                            path.AddString(ClockWordLetters[i].ToString(), font.FontFamily, (int)font.Style, letterPx, cell, fmt);
                            using (var wide = new Pen(Fade(s.Primary, 10 + (int)(14 * breath)), letterPx * .5f) { LineJoin = LineJoin.Round })
                                g.DrawPath(wide, path);
                            using (var near = new Pen(Fade(s.Primary, 22 + (int)(30 * breath)), letterPx * .24f) { LineJoin = LineJoin.Round })
                                g.DrawPath(near, path);
                            using (var brush = new SolidBrush(c)) g.FillPath(brush, path);
                        }
                        continue;
                    }
                    else
                    {
                        float d = ((col + .5f) * cw + (row + .5f) * ch) / (gw + gh);
                        float dist = Math.Abs(d - sweep);
                        dist = Math.Min(dist, 1 - dist);
                        float band = Math.Max(0, 1 - dist / .09f);
                        c = Mix(s.Label, s.Ink, band * .28f);
                    }
                    using (var brush = new SolidBrush(c)) g.DrawString(ClockWordLetters[i].ToString(), font, brush, cell, fmt);
                }
            }

            string title = sc.Title;
            string date = sc.Live ? sc.Time.ToString("dddd d MMMM", Inv).ToUpperInvariant() : "NO SIGNAL";
            int step = sc.Time.Minute / 5;
            if (!sc.Tall)
            {
                float x0 = plate.Right + 56, w = sc.W - 16 - x0;
                float tp = Fit(g, ref title, Semibold, FontStyle.Regular, 28, 12, w);
                Write(g, title, x0, 28, tp, s.Secondary, Semibold, FontStyle.Regular, StringAlignment.Near);
                Line(g, s.Rule, 2, x0, 28 + tp * 1.5f, x0 + w, 28 + tp * 1.5f);
                float px = Math.Min(250, w / ClockWordTimeFactor(sc));
                ClockWordTime(sc, x0 + w / 2, 186, px);
                string ph = phrase;
                float pp = Fit(g, ref ph, Semibold, FontStyle.Regular, 30, 14, w);
                Write(g, ph, x0 + w / 2, 318, pp, s.Primary, Semibold, FontStyle.Regular, StringAlignment.Center);
                string d2 = date;
                float dp = Fit(g, ref d2, Semibold, FontStyle.Regular, 26, 12, w);
                Write(g, d2, x0 + w / 2, 372, dp, s.Ink, Semibold, FontStyle.Regular, StringAlignment.Center);
                ClockWordTicks(sc, x0, sc.H - 16 - 8, w, 8, step);
            }
            else
            {
                float x0 = 24, w = sc.W - 48;
                float tp = Fit(g, ref title, Semibold, FontStyle.Regular, 30, 12, w);
                Write(g, title, x0 + w / 2, plate.Bottom + 28, tp, s.Secondary, Semibold, FontStyle.Regular, StringAlignment.Center);
                Line(g, s.Rule, 2, x0, plate.Bottom + 28 + tp * 1.5f, x0 + w, plate.Bottom + 28 + tp * 1.5f);
                float px = 300;
                float wd = Measure(g, "00", Numeral, FontStyle.Regular, px) - px * .2f;
                if (wd > w) px *= w / wd;
                float cy1 = plate.Bottom + 212 + px * .2f, cy2 = cy1 + px * .86f;
                Center(g, sc.Time.Hour.ToString("00", Inv), new RectangleF(x0, cy1 - px, w, px * 2), px, s.Ink, Numeral, FontStyle.Regular);
                Center(g, sc.Time.Minute.ToString("00", Inv), new RectangleF(x0, cy2 - px, w, px * 2), px, s.Primary, Numeral, FontStyle.Regular);
                float ph0 = cy2 + px * .3f;
                string ph = phrase;
                float pp = Fit(g, ref ph, Semibold, FontStyle.Regular, 32, 14, w);
                Write(g, ph, x0 + w / 2, ph0, pp, s.Secondary, Semibold, FontStyle.Regular, StringAlignment.Center);
                string d2 = date;
                float dp = Fit(g, ref d2, Semibold, FontStyle.Regular, 28, 12, w);
                Write(g, d2, x0 + w / 2, ph0 + 56, dp, s.Ink, Semibold, FontStyle.Regular, StringAlignment.Center);
                ClockWordTicks(sc, x0, sc.H - 16 - 8, w, 8, step);
            }
        }
    }
}
