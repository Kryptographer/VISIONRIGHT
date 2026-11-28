using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;

namespace Visionright
{
    // A family of live designs shaped by editorial web studios such as Locomotive: oversized grotesk type, hairline grids,
    // numbered sections, one signal color, marquees and eased, scroll-like motion. Weather, radar, market and PC blocks all
    // speak the same language, so a custom layout can mix them freely.
    internal sealed partial class TelemetryDashboard
    {
        // ---- Registration ----

        // Which sources a design draws on regardless of the layout's own live blocks.
        private static LiveNeed DesignNeeds(int design)
        {
            switch (design)
            {
                case 58: case 59: return LiveNeed.Weather | LiveNeed.Radar;
                case 60: return LiveNeed.Weather;
                case 61: case 62: return LiveNeed.Markets;
                default: return LiveNeed.None;
            }
        }

        // ---- Shared frame ----

        private static LiveState Worse(LiveState a, LiveState b)
        {
            return Rank(b) > Rank(a) ? b : a;
        }
        private static int Rank(LiveState s) { return s == LiveState.Offline ? 3 : s == LiveState.Stale ? 2 : s == LiveState.Waiting ? 1 : 0; }

        private static LiveState Overall(Scene sc, LiveNeed need)
        {
            LiveState worst = LiveState.Live;
            if ((need & LiveNeed.Weather) != 0) worst = Worse(worst, CellState(sc.Net, 0));
            if ((need & LiveNeed.Radar) != 0) worst = Worse(worst, CellState(sc.Net, 3));
            if ((need & LiveNeed.Markets) != 0) worst = Worse(worst, CellState(sc.Net, 12));
            return worst;
        }

        // Which sources the blocks on screen draw on, including the design's own.
        private static LiveNeed SceneNeeds(Scene sc) { return NeedsOf(sc.Codes, sc.S.Id); }

        private static DateTime ShownTime(Scene sc, LiveNeed need)
        {
            DateTime utc = sc.Net.Clock;
            bool weather = (need & (LiveNeed.Weather | LiveNeed.Radar)) != 0 && sc.Net.HasPlace && (sc.Net.Hourly != null || sc.Net.Forecast != null);
            return weather ? PlaceTime(sc.Net, utc) : utc.ToLocalTime();
        }

        private static string StateWord(Scene sc, LiveNeed need, LiveState state)
        {
            if ((need & (LiveNeed.Weather | LiveNeed.Radar)) != 0 && !sc.Net.HasPlace) return "NO PLACE";
            switch (state)
            {
                case LiveState.Live: return "LIVE";
                case LiveState.Stale: return "STALE";
                case LiveState.Offline: return "OFFLINE";
                default: return "LOADING";
            }
        }

        // Wordmark, status, clock and a scroll-progress line. Returns the area between the bar and the tape.
        private static RectangleF LocoFrame(Scene sc, Palette k, LiveNeed need, string kind)
        {
            Graphics g = sc.G;
            float w = sc.W, h = sc.H;
            if (!k.Dark)
                using (var brush = new SolidBrush(Fade(k.Ink, 14)))
                    for (int i = 0; i < 420; i++) g.FillRectangle(brush, Hash(i, 3, 58) * w, Hash(i, 4, 58) * h, 1.3f, 1.3f);
            string title = Upper(sc.Title);
            float room = w * (sc.Tall ? .5f : .34f);
            float size = Shrink(g, ref title, LocoDisplay, FontStyle.Regular, sc.Tall ? 26 : 30, 14, room);
            float cap = CapOf(LocoDisplay, FontStyle.Regular)[1];
            float top = 12 + (30 - cap * size) / 2;
            float tw = Print(g, title, 18, top, size, k.Ink, LocoDisplay, FontStyle.Regular, StringAlignment.Near);
            Print(g, "\u00AE", 18 + tw + 3, top - 1, 11, k.Hot, LocoText, FontStyle.Regular, StringAlignment.Near);
            if (!sc.Tall) Print(g, "/  " + Upper(kind), 18 + tw + 26, 24, 11, k.Dim, LocoMono, FontStyle.Regular, StringAlignment.Near);
            DateTime shown = ShownTime(sc, need);
            float right = w - 18;
            float clockW = Print(g, shown.ToString("HH:mm", Inv), right, top, size * .9f, k.Ink, LocoDisplay, FontStyle.Regular, StringAlignment.Far);
            right -= clockW + 16;
            if (!sc.Tall)
            {
                float dateW = Print(g, shown.ToString("ddd dd MMM", Inv).ToUpperInvariant(), right, 24, 11, k.Dim, LocoMono, FontStyle.Regular, StringAlignment.Far);
                right -= dateW + 18;
            }
            LiveState state = Overall(sc, need);
            string word = StateWord(sc, need, state);
            float chipW = Span(g, word, 10.5f, LocoMono, FontStyle.Bold) + 26;
            var chip = new RectangleF(right - chipW, 19, chipW, 20);
            Color tone = state == LiveState.Live ? k.Up : state == LiveState.Stale ? k.Hot : state == LiveState.Offline ? k.Down : k.Dim;
            using (var pen = new Pen(tone, 1)) g.DrawRectangle(pen, chip.X, chip.Y, chip.Width, chip.Height);
            StateDot(sc, k, chip.X + 11, chip.Y + 10, state);
            Print(g, word, chip.X + 20, chip.Y + (20 - CapOf(LocoMono, FontStyle.Bold)[1] * 10.5f) / 2, 10.5f, tone, LocoMono, FontStyle.Bold, StringAlignment.Near);
            Line(g, k.Ink, 1, 18, 50.5f, w - 18, 50.5f);
            float progress = sc.Animated ? Loop(sc.Phase, 1, 0) : 1;
            Fill(g, new RectangleF(18, 49, (w - 36) * progress, 3), k.Hot);
            var tape = new RectangleF(18, h - 34, w - 36, 24);
            LocoTape(sc, k, tape, need);
            return RectangleF.FromLTRB(18, 62, w - 18, h - 44);
        }

        private static void LocoTape(Scene sc, Palette k, RectangleF strip, LiveNeed need)
        {
            Graphics g = sc.G;
            Line(g, k.Rule, 1, strip.X, strip.Y - 4.5f, strip.Right, strip.Y - 4.5f);
            string text = TapeText(sc, need);
            float span = Span(g, text, 15, LocoMono, FontStyle.Regular);
            int cycles = Math.Max(1, (int)Math.Round(90 * 12 / Math.Max(1, span)));
            Marquee(g, strip, text, 15, k.Ink, LocoMono, FontStyle.Regular, sc.Animated ? sc.Phase : 0, cycles);
        }

        private static string TapeText(Scene sc, LiveNeed need)
        {
            LiveSnapshot live = sc.Net;
            bool metric = live.Settings.Metric;
            var parts = new List<string>();
            if ((need & (LiveNeed.Weather | LiveNeed.Radar)) != 0)
            {
                WxObservation o = live.Observation;
                if (o != null)
                {
                    parts.Add("NOW " + Degrees(o.TempC, metric) + TempUnit(metric) + " " + Upper(o.Text));
                    parts.Add("WIND " + (Bearing(o.WindDeg) + " " + Speed(o.WindKph, metric)).Trim() + " " + SpeedUnit(metric).ToUpperInvariant());
                }
                WxDay[] days = live.Days();
                if (days.Length > 0 && !Double.IsNaN(days[0].HighF)) parts.Add("TODAY H " + DegreesF(days[0].HighF, metric) + "\u00B0 L " + DegreesF(days[0].LowF, metric) + "\u00B0");
                if (live.Hourly != null && live.Hourly.Length > 0)
                {
                    double peak = 0;
                    for (int i = 0; i < Math.Min(12, live.Hourly.Length); i++) if (!Double.IsNaN(live.Hourly[i].Pop)) peak = Math.Max(peak, live.Hourly[i].Pop);
                    parts.Add("RAIN CHANCE " + Math.Round(peak).ToString("0", Inv) + "%");
                }
                if (live.Alerts != null) parts.Add(live.Alerts.Length == 0 ? "NO ACTIVE ALERTS" : "ALERT " + Upper(live.Alerts[0].Event));
                if (!live.HasPlace) parts.Add("SET A PLACE IN STUDIO > TELEMETRY > LIVE DATA");
            }
            if ((need & LiveNeed.Markets) != 0)
                foreach (QuoteSlot slot in live.Quotes)
                    if (slot.Data != null) parts.Add(slot.Symbol + " " + Price(slot.Data.Price) + " " + Percent2(slot.Data.Percent));
            foreach (Meter m in sc.M)
                if (m.Ready && !IsLive(sc.Codes[m.Ordinal - 1])) parts.Add(m.Short + " " + m.Full.ToUpperInvariant());
            if (parts.Count == 0) parts.Add("VISIONRIGHT LIVE DESIGNS");
            string joined = String.Join("   \u2022   ", parts.ToArray());
            return joined + "   \u2022   ";
        }

        // ---- Layout of an arbitrary mix ----

        private static float WideWeight(int code)
        {
            if (!IsLive(code)) return .8f;
            switch (code - LiveBase)
            {
                case 3: return 1.3f;
                case 2: return 1.6f;
                case 1: return 1.4f;
                case 12: return 1.45f;
                case 0: return 1.1f;
                case 4: return .9f;
                case 5: return 1.1f;
                default: return 1f;
            }
        }

        private static float TallHeight(int code, float width)
        {
            if (!IsLive(code)) return 210;
            switch (code - LiveBase)
            {
                case 3: return width * .98f;
                case 2: return 360;
                case 1: return 250;
                case 12: return 400;
                case 0: return 320;
                case 4: return 240;
                case 5: return 300;
                default: return 310;
            }
        }

        private static void RowOf(List<int> members, RectangleF row, float gap, RectangleF[] cells, int[] codes)
        {
            float total = 0;
            foreach (int i in members) total += WideWeight(codes[i]);
            float usable = row.Width - gap * (members.Count - 1), x = row.X;
            foreach (int i in members)
            {
                float cw = usable * WideWeight(codes[i]) / total;
                cells[i] = new RectangleF(x, row.Y, cw, row.Height);
                x += cw + gap;
            }
        }

        // One rectangle per block, plus the number each shows. A radar block takes a tall column of its own and reads (01);
        // the rest flow into one or two rows (or a single column on a portrait panel) in proportion to what each widget wants.
        private static RectangleF[] Arrange(Scene sc, RectangleF area, float gap, out int[] ordinals)
        {
            int n = sc.Codes.Length;
            var cells = new RectangleF[n];
            ordinals = new int[n];
            for (int i = 0; i < n; i++) ordinals[i] = i + 1;
            if (n == 0) return cells;
            if (sc.Tall)
            {
                float total = 0;
                foreach (int code in sc.Codes) total += TallHeight(code, area.Width);
                float scale = (area.Height - gap * (n - 1)) / total, y = area.Y;
                for (int i = 0; i < n; i++)
                {
                    float ch = TallHeight(sc.Codes[i], area.Width) * scale;
                    cells[i] = new RectangleF(area.X, y, area.Width, ch);
                    y += ch + gap;
                }
                return cells;
            }
            var rest = new List<int>();
            for (int i = 0; i < n; i++) rest.Add(i);
            RectangleF body = area;
            int radar = n >= 2 && n <= 6 ? Array.IndexOf(sc.Codes, LiveBase + 3) : -1;
            if (radar >= 0)
            {
                float rw = Math.Min(area.Height * 1.05f, area.Width * .42f);
                cells[radar] = new RectangleF(area.X, area.Y, rw, area.Height);
                body = RectangleF.FromLTRB(area.X + rw + gap, area.Y, area.Right, area.Bottom);
                rest.Remove(radar);
                ordinals[radar] = 1;
                for (int i = 0; i < rest.Count; i++) ordinals[rest[i]] = i + 2;
            }
            int m = rest.Count;
            int rows = m <= 2 ? 1 : body.Width / m < 330 ? 2 : 1;
            if (m > 6) rows = 2;
            int first = (m + rows - 1) / rows;
            float rh = (body.Height - gap * (rows - 1)) / rows;
            for (int r = 0; r < rows; r++)
            {
                var members = rest.GetRange(r * first, Math.Min(first, m - r * first));
                if (members.Count > 0) RowOf(members, new RectangleF(body.X, body.Y + r * (rh + gap), body.Width, rh), gap, cells, sc.Codes);
            }
            return cells;
        }

        // Fills every cell and draws the hairline gutters between them.
        private static void Mosaic(Scene sc, Palette k, RectangleF area, float gap)
        {
            int[] ordinals;
            RectangleF[] cells = Arrange(sc, area, gap, out ordinals);
            for (int i = 0; i < cells.Length; i++) BlockCell(sc, k, i, cells[i], ordinals[i]);
        }

        // Draws the single "set a place" screen and returns true when a weather design has nowhere to look up.
        private static bool NeedsPlace(Scene sc, Palette k, RectangleF body)
        {
            if (sc.Net.HasPlace) return false;
            CellMessage(sc, k, body, new[] { "SET A PLACE", "Studio > Telemetry > Live data > Weather place   (ZIP, City ST or latitude,longitude)" });
            return true;
        }

        // ---- 58: Locomotive Sky ----

        private static void LocoSky(Scene sc)
        {
            Graphics g = sc.G;
            Palette k = PaletteOf(sc.S);
            RectangleF body = LocoFrame(sc, k, LiveNeed.Weather | LiveNeed.Radar, "Weather");
            if (NeedsPlace(sc, k, body)) return;
            float gap = 22;
            if (sc.Tall)
            {
                float y = body.Y, nowH = 360, radarH = Math.Min(body.Width * .86f, body.Height * .32f);
                WxNowCell(sc, k, new RectangleF(body.X, y, body.Width, nowH), 1, true); y += nowH + gap;
                float forecastH = body.Bottom - y - radarH - gap;
                WxRadarCell(sc, k, new RectangleF(body.X, y, body.Width, radarH), 2); y += radarH + gap;
                WxForecastCell(sc, k, new RectangleF(body.X, y, body.Width, Math.Max(120, forecastH)), 3);
                return;
            }
            float heroW = body.Width * .43f;
            WxNowCell(sc, k, new RectangleF(body.X, body.Y, heroW, body.Height), 1, true);
            float midX = body.X + heroW + gap, midW = body.Width * .24f;
            WxForecastCell(sc, k, new RectangleF(midX, body.Y, midW, body.Height), 2);
            float rx = midX + midW + gap, rw = body.Right - rx;
            float radarHeight = body.Height * .6f;
            WxRadarCell(sc, k, new RectangleF(rx, body.Y, rw, radarHeight), 3);
            WxHourlyCell(sc, k, new RectangleF(rx, body.Y + radarHeight + 14, rw, body.Height - radarHeight - 14), 4);
        }

        // ---- 59: Radar Room ----

        private static void RadarRoom(Scene sc)
        {
            Graphics g = sc.G;
            Palette k = PaletteOf(sc.S);
            RectangleF body = LocoFrame(sc, k, LiveNeed.Weather | LiveNeed.Radar, "Radar");
            if (NeedsPlace(sc, k, body)) return;
            float gap = 18;
            LiveSnapshot live = sc.Net;
            RectangleF window = sc.Tall ? new RectangleF(body.X, body.Y, body.Width, Math.Min(body.Height * .46f, body.Width * 1.05f))
                : new RectangleF(body.X, body.Y, body.Width * .5f, body.Height);
            DrawRadarRoom(sc, k, window);
            RectangleF rest = sc.Tall ? RectangleF.FromLTRB(body.X, window.Bottom + gap, body.Right, body.Bottom)
                : RectangleF.FromLTRB(window.Right + gap + 6, body.Y, body.Right, body.Bottom);
            if (sc.Tall)
            {
                float nowH = Math.Min(330, rest.Height * .5f);
                WxNowCell(sc, k, new RectangleF(rest.X, rest.Y, rest.Width, nowH), 2);
                WxHourlyCell(sc, k, RectangleF.FromLTRB(rest.X, rest.Y + nowH + gap, rest.Right, rest.Bottom), 3);
                return;
            }
            float nowHeight = rest.Height * .52f;
            WxNowCell(sc, k, new RectangleF(rest.X, rest.Y, rest.Width, nowHeight), 2);
            WxHourlyCell(sc, k, RectangleF.FromLTRB(rest.X, rest.Y + nowHeight + gap, rest.Right, rest.Bottom), 3);
        }

        // The full-bleed picture with the label plate, a sweeping beam and any active alert pinned to its corner.
        private static void DrawRadarRoom(Scene sc, Palette k, RectangleF window)
        {
            Graphics g = sc.G;
            LiveSnapshot live = sc.Net;
            RadarLoop loop = live.Radar;
            LiveState state = CellState(live, 3);
            RectangleF c = CellHead(sc, k, window, 1, "Live radar", state, Freshness(state, live.RadarInfo, live.Clock, loop == null ? "" : "NOAA RIDGE  " + loop.Station));
            string[] gate = WxGate(live, live.RadarInfo, loop != null && loop.Frames.Length > 0);
            if (gate != null) { CellMessage(sc, k, c, gate); return; }
            RectangleF view = RectangleF.FromLTRB(c.X, c.Y + 2, c.Right, c.Bottom);
            RadarPicture(sc, k, view, true, loop, .5f, .5f);
            RadarOverlay(sc, k, view, loop, loop.Station, true, Math.Max(.8f, Math.Min(1.4f, view.Height / 380f)));
            if (live.Alerts != null && live.Alerts.Length > 0)
            {
                WxAlert top = live.Alerts[0];
                string label = Upper(top.Event);
                float size = Shrink(g, ref label, LocoMono, FontStyle.Bold, 12, 8, view.Width * .5f);
                float lw = Span(g, label, size, LocoMono, FontStyle.Bold) + 22;
                var tag = new RectangleF(view.Right - lw - 8, view.Y + 8, lw, 24);
                Fill(g, tag, AlertColor(k, top.Rank));
                Print(g, label, tag.X + 11, tag.Y + (24 - CapOf(LocoMono, FontStyle.Bold)[1] * size) / 2, size, Color.White, LocoMono, FontStyle.Bold, StringAlignment.Near);
            }
            using (var pen = new Pen(k.Rule, 1)) g.DrawRectangle(pen, view.X, view.Y, view.Width - 1, view.Height - 1);
        }

        // ---- 60: Forecast Ledger ----

        private static void ForecastLedger(Scene sc)
        {
            Graphics g = sc.G;
            Palette k = PaletteOf(sc.S);
            RectangleF body = LocoFrame(sc, k, LiveNeed.Weather, "Forecast");
            if (NeedsPlace(sc, k, body)) return;
            float gap = 20;
            if (sc.Tall)
            {
                float nowH = 250, hourlyH = 200, alertsH = 130;
                float forecastH = body.Height - nowH - hourlyH - alertsH - gap * 3, y = body.Y;
                WxNowCell(sc, k, new RectangleF(body.X, y, body.Width, nowH), 1); y += nowH + gap;
                WxForecastCell(sc, k, new RectangleF(body.X, y, body.Width, forecastH), 2); y += forecastH + gap;
                WxHourlyCell(sc, k, new RectangleF(body.X, y, body.Width, hourlyH), 3); y += hourlyH + gap;
                WxAlertsCell(sc, k, new RectangleF(body.X, y, body.Width, alertsH), 4);
                return;
            }
            float top = body.Height * .6f;
            WxForecastCell(sc, k, new RectangleF(body.X, body.Y, body.Width, top), 1);
            float y2 = body.Y + top + gap;
            float hourlyW = body.Width * .5f, h2 = body.Bottom - y2;
            WxHourlyCell(sc, k, new RectangleF(body.X, y2, hourlyW, h2), 2);
            float x3 = body.X + hourlyW + gap, w3 = (body.Right - x3 - gap) * .5f;
            WxNowCell(sc, k, new RectangleF(x3, y2, w3 + 40, h2), 3);
            WxAlertsCell(sc, k, new RectangleF(x3 + w3 + 40 + gap, y2, body.Right - (x3 + w3 + 40 + gap), h2), 4);
        }

        // ---- 61: Locomotive Tape ----

        private static void LocoTapeDesign(Scene sc)
        {
            Graphics g = sc.G;
            Palette k = PaletteOf(sc.S);
            RectangleF body = LocoFrame(sc, k, LiveNeed.Markets, "Markets");
            float gap = 18;
            LiveSnapshot live = sc.Net;
            int others = Math.Max(0, live.Quotes.Length - 1);
            if (live.Quotes.Length == 0)
            {
                CellMessage(sc, k, body, new[] { "ADD A SYMBOL", "Studio > Telemetry > Live data > Watchlist" });
                return;
            }
            if (sc.Tall)
            {
                float heroH = Math.Min(body.Height * .45f, 560);
                QuoteCell(sc, k, 0, new RectangleF(body.X, body.Y, body.Width, heroH), 1);
                RectangleF rest = RectangleF.FromLTRB(body.X, body.Y + heroH + gap, body.Right, body.Bottom);
                for (int i = 0; i < others; i++)
                {
                    float rowH = rest.Height / others;
                    TapeRow(sc, k, i + 1, new RectangleF(rest.X, rest.Y + i * rowH, rest.Width, rowH));
                }
                return;
            }
            float heroHeight = others == 0 ? body.Height : body.Height * .58f;
            QuoteCell(sc, k, 0, new RectangleF(body.X, body.Y, body.Width, heroHeight), 1);
            if (others == 0) return;
            float y = body.Y + heroHeight + gap, cw = (body.Width - gap * (others - 1)) / others, ch = body.Bottom - y;
            for (int i = 0; i < others; i++) TapeCell(sc, k, i + 1, new RectangleF(body.X + i * (cw + gap), y, cw, ch));
        }

        // A compact quote tile: symbol, price, change and today's trace.
        private static void TapeCell(Scene sc, Palette k, int slotIndex, RectangleF r)
        {
            Graphics g = sc.G;
            LiveSnapshot live = sc.Net;
            QuoteSlot slot = live.Slot(slotIndex);
            LiveState state = CellState(live, 6 + slotIndex);
            RectangleF c = CellHead(sc, k, r, slotIndex + 1, slot.Symbol, state, state == LiveState.Live ? "" : Freshness(state, slot.Info, live.Clock, ""));
            string[] gate = QuoteGate(slot, live.Clock);
            if (gate != null) { CellMessage(sc, k, c, gate); return; }
            Quote q = slot.Data;
            Color tone = Move(k, q.Change);
            float u = Math.Max(.6f, Math.Min(1.4f, Math.Min(c.Width / 240f, c.Height / 120f)));
            RectangleF p = Big(g, Price(q.Price), c.X, c.Y + 6, Math.Min(c.Height * .34f, 34 * u), c.Width * .95f, k.Ink, LocoDisplay, FontStyle.Regular, StringAlignment.Near);
            Triangle(g, tone, c.X, p.Bottom + 12 * u, 9 * u, q.Change >= 0);
            Print(g, Percent2(q.Percent), c.X + 14 * u, p.Bottom + 10 * u, 13 * u, tone, LocoText, FontStyle.Regular, StringAlignment.Near);
            RectangleF plot = RectangleF.FromLTRB(c.X, p.Bottom + 34 * u, c.Right, c.Bottom - 2);
            if (plot.Height > 12) MiniTrace(sc, k, q, plot, tone);
        }

        private static void TapeRow(Scene sc, Palette k, int slotIndex, RectangleF r)
        {
            QuoteSlot slot = sc.Net.Slot(slotIndex);
            BoardRow(sc, k, slot, r, slotIndex);
        }

        // ---- 62: Ledger Board ----

        private static void LedgerBoard(Scene sc)
        {
            Palette k = PaletteOf(sc.S);
            RectangleF body = LocoFrame(sc, k, LiveNeed.Markets, "Markets");
            float gap = 24;
            if (sc.Tall)
            {
                float heroH = Math.Min(430, body.Height * .4f);
                QuoteCell(sc, k, 0, new RectangleF(body.X, body.Y, body.Width, heroH), 1);
                BoardCell(sc, k, RectangleF.FromLTRB(body.X, body.Y + heroH + gap, body.Right, body.Bottom), 2);
                return;
            }
            float boardW = body.Width * .62f;
            BoardCell(sc, k, new RectangleF(body.X, body.Y, boardW, body.Height), 1);
            QuoteCell(sc, k, 0, RectangleF.FromLTRB(body.X + boardW + gap, body.Y, body.Right, body.Bottom), 2);
        }

        // ---- 63: Locomotive Index (paper, mixed grid) ----

        private static void LocoIndex(Scene sc)
        {
            Palette k = PaletteOf(sc.S);
            LiveNeed need = SceneNeeds(sc);
            RectangleF body = LocoFrame(sc, k, need, "Index");
            Mosaic(sc, k, body, 22);
        }

        // ---- 64: Locomotive Noir (hero and index list) ----

        private static void LocoNoir(Scene sc)
        {
            Graphics g = sc.G;
            Palette k = PaletteOf(sc.S);
            LiveNeed need = SceneNeeds(sc);
            RectangleF body = LocoFrame(sc, k, need, "Index");
            int n = sc.Codes.Length;
            float gap = 22;
            if (n == 1) { BlockCell(sc, k, 0, body); return; }
            RectangleF hero, rail;
            if (sc.Tall)
            {
                hero = new RectangleF(body.X, body.Y, body.Width, body.Height * .46f);
                rail = RectangleF.FromLTRB(body.X, hero.Bottom + gap, body.Right, body.Bottom);
            }
            else
            {
                hero = new RectangleF(body.X, body.Y, body.Width * .56f, body.Height);
                rail = RectangleF.FromLTRB(hero.Right + gap, body.Y, body.Right, body.Bottom);
            }
            BlockCell(sc, k, 0, hero);
            float rowH = rail.Height / (n - 1);
            for (int i = 1; i < n; i++)
            {
                var row = new RectangleF(rail.X, rail.Y + (i - 1) * rowH, rail.Width, rowH - (i < n - 1 ? 4 : 0));
                if (row.Width < 70 || row.Height < 50) continue;
                GraphicsState state = g.Save();
                try
                {
                    g.SetClip(row, CombineMode.Intersect);
                    MeterCell(sc, k, sc.M[i], row, i + 1);
                }
                finally { g.Restore(state); }
            }
        }

        // ---- 65: Locomotive Scroll (eased carousel) ----

        private static void LocoScroll(Scene sc)
        {
            Graphics g = sc.G;
            Palette k = PaletteOf(sc.S);
            LiveNeed need = SceneNeeds(sc);
            RectangleF body = LocoFrame(sc, k, need, "Scroll");
            int n = sc.Codes.Length;
            if (!sc.Animated || n == 1)
            {
                Mosaic(sc, k, body, 22);
                return;
            }
            float railW = sc.Tall ? 0 : 150;
            RectangleF stage = RectangleF.FromLTRB(body.X + (sc.Tall ? 0 : railW + 18), body.Y + (sc.Tall ? 44 : 0), body.Right, body.Bottom);
            float t = sc.Phase * n;
            int current = Math.Min(n - 1, (int)t);
            float local = t - current;
            const float hold = .78f;
            float slide = local < hold ? 0 : Ease((local - hold) / (1 - hold));
            int next = (current + 1) % n;
            // Contents travel at full speed; the faint ghost numeral behind them lags for parallax depth.
            GraphicsState state = g.Save();
            try
            {
                g.SetClip(stage, CombineMode.Intersect);
                float shift = stage.Width * slide;
                ScrollPane(sc, k, current, stage, -shift);
                if (slide > 0) ScrollPane(sc, k, next, stage, stage.Width - shift);
            }
            finally { g.Restore(state); }
            ScrollRail(sc, k, body, railW, current, local, slide);
        }

        private static void ScrollPane(Scene sc, Palette k, int index, RectangleF stage, float dx)
        {
            Graphics g = sc.G;
            GraphicsState state = g.Save();
            try
            {
                g.TranslateTransform(dx, 0);
                // The ghost numeral counter-shifts, so it travels slower than the content in front of it.
                Big(g, (index + 1).ToString("00", Inv), stage.Right - 8 - dx * .3f, stage.Y + stage.Height * .1f, stage.Height * .8f, stage.Width * .5f,
                    Fade(k.Ink, k.Dark ? 20 : 26), LocoDisplay, FontStyle.Regular, StringAlignment.Far, true, 1.5f);
                BlockCell(sc, k, index, RectangleF.Inflate(stage, -2, 0));
            }
            finally { g.Restore(state); }
        }

        private static void ScrollRail(Scene sc, Palette k, RectangleF body, float railW, int current, float local, float slide)
        {
            Graphics g = sc.G;
            int n = sc.Codes.Length;
            if (sc.Tall)
            {
                float cw = body.Width / n;
                for (int i = 0; i < n; i++)
                {
                    float x = body.X + i * cw;
                    Fill(g, new RectangleF(x + 2, body.Y + 20, cw - 4, 3), Fade(k.Rule, 200));
                    float fill = i < current ? 1 : i == current ? Math.Min(1, local / .78f) : 0;
                    Fill(g, new RectangleF(x + 2, body.Y + 20, (cw - 4) * fill, 3), k.Hot);
                    Print(g, (i + 1).ToString("00", Inv), x + 2, body.Y, 11, i == current ? k.Hot : k.Dim, LocoMono, FontStyle.Bold, StringAlignment.Near);
                }
                return;
            }
            float rowH = Math.Min(60, (body.Height - 10) / n);
            for (int i = 0; i < n; i++)
            {
                float y = body.Y + i * rowH;
                bool on = i == current;
                Line(g, k.Rule, 1, body.X, y + .5f, body.X + railW, y + .5f);
                Print(g, (i + 1).ToString("00", Inv), body.X, y + 9, 12, on ? k.Hot : k.Dim, LocoMono, FontStyle.Bold, StringAlignment.Near);
                string name = Upper(BlockName(sc.Codes[i], sc.Net.Settings));
                float ns = Shrink(g, ref name, LocoDisplay, FontStyle.Regular, on ? 20 : 15, 9, railW - 38);
                Print(g, name, body.X + 32, y + (on ? 7 : 10), ns, on ? k.Ink : k.Dim, LocoDisplay, FontStyle.Regular, StringAlignment.Near);
                float fill = i < current ? 1 : on ? Math.Min(1, local / .78f) : 0;
                Fill(g, new RectangleF(body.X + 32, y + rowH - 8, (railW - 38) * fill, 2), k.Hot);
            }
        }
    }
}
