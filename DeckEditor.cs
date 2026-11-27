using System;
using System.Drawing;
using System.Windows.Forms;

namespace Visionright
{
    internal sealed class DeckEditor : Panel
    {
        private readonly Caption tileCaption = new Caption("Tile to edit"), nameCaption = new Caption("Button label"),
            urlCaption = new Caption("Web address"), colorCaption = new Caption("Tile color");
        private readonly Picker slot = new Picker("Tile to edit");
        private readonly TextField name = new TextField("Button label", LinkDeck.LabelLimit), url = new TextField("Web address", LinkDeck.UrlLimit);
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
            Controls.AddRange(new Control[] { tileCaption, slot, nameCaption, name, urlCaption, url, colorCaption, hex, swatch, save, clear, open, help });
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
            slot.SelectedIndexChanged += delegate { LoadTile(); };
            slot.SelectedIndex = 0;
            save.Click += delegate {
                Color color;
                if (!LinkDeck.TryColor(hex.Value, out color)) { help.Text = "Enter a six-digit hex color such as #2468AC, or choose a color."; return; }
                try { SetDeck(Deck.Set(slot.SelectedIndex, name.Value, url.Value, color)); }
                catch (FormatException error) { help.Text = error.Message; return; }
                help.Text = "Tile saved. Press it in the preview to open the link.";
                if (Changed != null) Changed();
            };
            clear.Click += delegate { SetDeck(Deck.Clear(slot.SelectedIndex)); if (Changed != null) Changed(); };
            open.Click += delegate { Press(slot.SelectedIndex); };
        }

        internal void SetDeck(LinkDeck value) { Deck = value; LoadTile(); }
        private void LoadTile()
        {
            LinkDeck.Tile tile = Deck[slot.SelectedIndex];
            name.Value = tile == null ? "" : tile.Label;
            url.Value = tile == null ? "" : tile.Url.AbsoluteUri;
            hex.Value = LinkDeck.Hex(tile == null ? LinkDeck.DefaultColor : tile.Fill);
            clear.Enabled = open.Enabled = tile != null;
            help.Text = "Choose a tile here to edit it. Press a saved tile in the studio preview to open its link in your browser.";
        }

        internal void Press(int index)
        {
            if (index < 0 || index >= LinkDeck.Count) return;
            LinkDeck.Tile tile = Deck[index];
            if (tile == null) { slot.SelectedIndex = index; name.SelectNextControl(null, true, true, true, false); return; }
            if (OpenRequested != null) OpenRequested(tile.Url);
        }

        internal int ContentHeight(int width)
        {
            return 3 * ConsoleStyle.Px(20) + 4 * ConsoleStyle.Px(35) + 7 * ConsoleStyle.Px(8) +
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
            urlCaption.SetBounds(0, y, w, caption); y += caption + gap;
            url.SetBounds(0, y, w, h); y += h + gap;
            colorCaption.SetBounds(0, y, w, caption); y += caption + gap;
            hex.SetBounds(0, y, third, h); swatch.SetBounds(x, y, w - x, h); y += h + gap;
            save.SetBounds(0, y, third, h); clear.SetBounds(x, y, third, h); open.SetBounds(2 * x, y, w - 2 * x, h); y += h + gap;
            help.SetBounds(0, y, w, Math.Max(ConsoleStyle.Px(64), help.Measure(w)));
        }
    }
}
