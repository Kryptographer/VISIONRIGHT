using System;
using System.Drawing;
using System.Windows.Forms;

namespace Visionright
{
    internal sealed class DeckEditor : Panel
    {
        private readonly Caption tileCaption = new Caption("Tile to edit"), nameCaption = new Caption("Tile label"),
            urlCaption = new Caption("Web address"), colorCaption = new Caption("Tile color");
        private readonly Picker slot = new Picker("Tile to edit");
        private readonly Segmented kind = new Segmented("Tile type", "Web link", "Live stat");
        private readonly Picker metric = new Picker("Live statistic");
        private readonly TextField name = new TextField("Tile label", LinkDeck.LabelLimit), url = new TextField("Web address", LinkDeck.UrlLimit);
        private readonly TextField hex = new TextField("Tile color in hex", 7);
        private readonly Button swatch = new Button { Text = "Choose color...", AccessibleName = "Choose tile color",
            FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false };
        private readonly ActionButton save = new ActionButton("Save tile", ActionKind.Primary),
            clear = new ActionButton("Clear tile", ActionKind.Secondary), open = new ActionButton("Open link", ActionKind.Secondary);
        private readonly Note help = new Note { TextSize = 12 };
        internal LinkDeck Deck { get; private set; }
        internal event Action Changed;
        internal event Action<Uri> OpenRequested;

        internal DeckEditor()
        {
            BackColor = ConsoleStyle.Surface;
            Controls.AddRange(new Control[] { tileCaption, slot, nameCaption, name, kind, urlCaption, url, metric, colorCaption, hex, swatch, save, clear, open, help });
            for (int index = 0; index < TelemetryDashboard.StatIds.Length; index++) metric.Add(TelemetryDashboard.StatPickerName(index));
            metric.SelectedIndex = 0;
            kind.SelectedIndex = 0;
            url.Cue = "https://example.com";
            hex.Cue = "#RRGGBB";
            hex.ValueChanged += delegate {
                Color color;
                if (!LinkDeck.TryColor(hex.Value, out color)) color = SystemColors.Control;
                swatch.BackColor = color; swatch.ForeColor = LinkDeck.Ink(color);
            };
            swatch.Click += delegate {
                Color color;
                if (!LinkDeck.TryColor(hex.Value, out color)) color = Deck[slot.SelectedIndex] == null ? LinkDeck.DefaultColor : Deck[slot.SelectedIndex].Fill;
                using (var dialog = new ColorDialog { Color = color, FullOpen = true, AnyColor = true, SolidColorOnly = true })
                    if (dialog.ShowDialog(FindForm()) == DialogResult.OK) hex.Value = LinkDeck.Hex(dialog.Color);
            };
            for (int i = 0; i < LinkDeck.Count; i++) slot.Add("Tile " + (i + 1).ToString("00"));
            Deck = LinkDeck.Empty;
            kind.SelectedIndexChanged += delegate { UpdateType(); };
            metric.SelectedIndexChanged += delegate { UpdateType(); };
            slot.SelectedIndexChanged += delegate { LoadTile(); };
            slot.SelectedIndex = 0;
            save.Click += delegate {
                Color color;
                if (!LinkDeck.TryColor(hex.Value, out color)) { help.Text = "Enter a six-digit hex color such as #2468AC, or choose a color."; return; }
                try
                {
                    SetDeck(kind.SelectedIndex == 1
                        ? Deck.SetStat(slot.SelectedIndex, name.Value, TelemetryDashboard.StatIds[metric.SelectedIndex], color)
                        : Deck.Set(slot.SelectedIndex, name.Value, url.Value, color));
                }
                catch (FormatException error) { help.Text = error.Message; return; }
                help.Text = kind.SelectedIndex == 1 ? "Stat saved. The board updates while visible or streaming." : "Tile saved. Press it in the preview to open the link.";
                if (Changed != null) Changed();
            };
            clear.Click += delegate { SetDeck(Deck.Clear(slot.SelectedIndex)); if (Changed != null) Changed(); };
            open.Click += delegate { Press(slot.SelectedIndex); };
        }

        internal void SetDeck(LinkDeck value) { Deck = value; LoadTile(); }
        private void LoadTile()
        {
            LinkDeck.Tile tile = Deck[slot.SelectedIndex];
            bool stat = tile != null && tile.IsStat;
            metric.SelectedIndex = stat ? tile.MetricIndex : 0;
            kind.SelectedIndex = stat ? 1 : 0;
            name.Value = tile == null ? "" : tile.Label;
            url.Value = tile == null || stat ? "" : tile.Url.AbsoluteUri;
            hex.Value = LinkDeck.Hex(tile == null ? LinkDeck.DefaultColor : tile.Fill);
            clear.Enabled = tile != null;
            UpdateType();
        }

        private void UpdateType()
        {
            bool stat = kind.SelectedIndex == 1;
            metric.Visible = stat; url.Visible = !stat;
            urlCaption.Text = stat ? "Live statistic" : "Web address";
            urlCaption.Invalidate();
            name.Cue = stat ? TelemetryDashboard.StatNames[metric.SelectedIndex] : "";
            open.Enabled = !stat && Deck[slot.SelectedIndex] != null && !Deck[slot.SelectedIndex].IsStat;
            bool live = stat && metric.SelectedIndex >= TelemetryDashboard.MetricIds.Length;
            help.Text = live ? "Uses live National Weather Service or Yahoo Finance data. Set the place and watchlist under Telemetry > Live data. Leave the label blank to use the name."
                : stat ? "Uses local Windows counters. Leave the label blank to use the statistic's name."
                : "Press a saved link in the studio preview to open it in your browser.";
        }

        internal void Press(int index)
        {
            if (index < 0 || index >= LinkDeck.Count) return;
            LinkDeck.Tile tile = Deck[index];
            if (tile == null || tile.IsStat) { slot.SelectedIndex = index; name.SelectNextControl(null, true, true, true, false); return; }
            OpenLink(index);
        }

        internal void OpenLink(int index)
        {
            if (index < 0 || index >= LinkDeck.Count) return;
            LinkDeck.Tile tile = Deck[index];
            if (tile != null && !tile.IsStat && OpenRequested != null) OpenRequested(tile.Url);
        }

        internal int ContentHeight(int width)
        {
            return 3 * ConsoleStyle.Px(20) + 5 * ConsoleStyle.Px(35) + 8 * ConsoleStyle.Px(8) +
                Math.Max(ConsoleStyle.Px(64), help.Measure(width));
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (help == null || ClientSize.Width < 8) return;
            int gap = ConsoleStyle.Px(8), h = ConsoleStyle.Px(35), caption = ConsoleStyle.Px(20);
            int w = ClientSize.Width, third = Math.Max(1, (w - 2 * gap) / 3), x = third + gap, y = 0;
            tileCaption.SetBounds(0, y, third, caption); nameCaption.SetBounds(x, y, w - x, caption); y += caption + gap;
            slot.SetBounds(0, y, third, h); name.SetBounds(x, y, w - x, h); y += h + gap;
            kind.SetBounds(0, y, w, h); y += h + gap;
            urlCaption.SetBounds(0, y, w, caption); y += caption + gap;
            url.SetBounds(0, y, w, h); metric.Bounds = url.Bounds; y += h + gap;
            colorCaption.SetBounds(0, y, w, caption); y += caption + gap;
            hex.SetBounds(0, y, third, h); swatch.SetBounds(x, y, w - x, h); y += h + gap;
            save.SetBounds(0, y, third, h); clear.SetBounds(x, y, third, h); open.SetBounds(2 * x, y, w - 2 * x, h); y += h + gap;
            help.SetBounds(0, y, w, Math.Max(ConsoleStyle.Px(64), help.Measure(w)));
        }
    }
}
