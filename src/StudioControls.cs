using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Visionright
{
    // Base for Visionright's custom-painted controls: flicker-free, hover/press tracking, ambient background,
    // keyboard focus cue and DPI-aware metrics read from ConsoleStyle at paint time.
    internal abstract class StudioControl : Control
    {
        protected bool hover, pressed;

        protected StudioControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            ForeColor = ConsoleStyle.Text;
        }

        protected static int Px(float value) { return ConsoleStyle.Px(value); }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { hover = pressed = false; Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ConsoleStyle.Prepare(g);
            g.Clear(BackColor);
            Draw(g);
            if (Focused && ShowFocusCues && Enabled)
                using (var pen = new Pen(ConsoleStyle.Text) { DashStyle = DashStyle.Dot })
                    g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        protected abstract void Draw(Graphics g);

        // Vertically centred single-line text with an ellipsis when it does not fit.
        protected static void Body(Graphics g, string text, Font font, Color color, Rectangle box, TextFormatFlags align)
        {
            TextRenderer.DrawText(g, text, font, box, color, align | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        }

        protected static void Chevron(Graphics g, Color color, float x, float y, float size)
        {
            SmoothingMode mode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var pen = new Pen(color, Math.Max(1.5f, size / 4)))
                g.DrawLines(pen, new[] { new PointF(x, y), new PointF(x + size / 2, y + size / 2), new PointF(x + size, y) });
            g.SmoothingMode = mode;
        }
    }

    internal enum ActionKind { Primary, Secondary, Ghost }

    // Square HUD button. Primary is pure red with black type; hover adds corner brackets.
    internal sealed class ActionButton : StudioControl, IButtonControl
    {
        internal ActionKind Kind;
        internal bool HasChevron;
        // -1 or 1 draws a left or right arrow instead of the label; the label remains the accessible name.
        internal int Arrow;
        public DialogResult DialogResult { get; set; }

        internal ActionButton(string text, ActionKind kind)
        {
            Text = text;
            Kind = kind;
            AccessibleName = text;
            AccessibleRole = AccessibleRole.PushButton;
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        public void NotifyDefault(bool value) { }
        public void PerformClick() { if (Enabled && Visible) OnClick(EventArgs.Empty); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { pressed = true; Focus(); Invalidate(); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { PerformClick(); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void Draw(Graphics g)
        {
            var box = new Rectangle(0, 0, Width, Height);
            Color fill = BackColor, ink = ConsoleStyle.Text, frame = Color.Empty;
            if (!Enabled)
            {
                ink = ConsoleStyle.Dim;
                if (Kind != ActionKind.Ghost) frame = ConsoleStyle.Hairline;
                if (Kind == ActionKind.Primary) fill = ConsoleStyle.Raised;
            }
            else if (Kind == ActionKind.Primary)
            {
                fill = pressed ? Color.FromArgb(214, 0, 0) : hover ? ConsoleStyle.AccentHover : ConsoleStyle.Accent;
                ink = ConsoleStyle.AccentText;
            }
            else if (Kind == ActionKind.Secondary)
            {
                fill = pressed ? ConsoleStyle.Raised : BackColor;
                frame = hover || Focused ? ConsoleStyle.EdgeHover : ConsoleStyle.Edge;
            }
            else ink = hover || Focused ? ConsoleStyle.Text : ConsoleStyle.Muted;
            using (var brush = new SolidBrush(fill)) g.FillRectangle(brush, box);
            if (frame != Color.Empty) ConsoleStyle.Frame(g, box, frame);
            if (Enabled && hover && Kind != ActionKind.Ghost)
                ConsoleStyle.Brackets(g, box, Px(7), Math.Max(2, Px(2)), Kind == ActionKind.Primary ? ConsoleStyle.Text : ConsoleStyle.Accent);
            if (Arrow != 0)
            {
                float arm = Px(6), cx = Width / 2f, cy = Height / 2f, tip = Math.Sign(Arrow) * arm / 2;
                SmoothingMode mode = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(ink, Math.Max(1.5f, Px(2))))
                    g.DrawLines(pen, new[] { new PointF(cx - tip, cy - arm), new PointF(cx + tip, cy), new PointF(cx - tip, cy + arm) });
                g.SmoothingMode = mode;
                return;
            }
            Font font = ConsoleStyle.Font(ConsoleStyle.Display, 13);
            string text = Text.ToUpperInvariant();
            float width = ConsoleStyle.TrackedWidth(g, text, font, 0.14f), chevron = HasChevron ? Px(16) : 0;
            float x = (Width - width - chevron) / 2;
            ConsoleStyle.Label(g, text, font, ink, x, Height / 2f, 0.14f);
            if (HasChevron) Chevron(g, ink, x + width + Px(8), Height / 2f - Px(2), Px(8));
        }
    }

    // Square on/off switch with a tracked label.
    internal sealed class Toggle : StudioControl
    {
        private bool value;
        internal event EventHandler CheckedChanged;

        internal Toggle(string text)
        {
            Text = text;
            AccessibleName = text;
            AccessibleRole = AccessibleRole.CheckButton;
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        internal bool Checked
        {
            get { return value; }
            set
            {
                if (this.value == value) return;
                this.value = value;
                AccessibilityNotifyClients(AccessibleEvents.StateChange, -1);
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        protected override AccessibleObject CreateAccessibilityInstance() { return new ToggleAccessible(this); }

        protected override void OnClick(EventArgs e) { Focus(); Checked = !Checked; base.OnClick(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { Checked = !Checked; e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void Draw(Graphics g)
        {
            int w = Px(36), h = Px(18), knob = Px(10);
            var track = new Rectangle(Width - w - 1, (Height - h) / 2, w, h);
            Color ink = !Enabled ? ConsoleStyle.Dim : value || hover ? ConsoleStyle.Text : ConsoleStyle.Muted;
            ConsoleStyle.Label(g, Text.ToUpperInvariant(), ConsoleStyle.Font(ConsoleStyle.Display, 12), ink, 0, Height / 2f, 0.14f);
            bool on = value && Enabled;
            using (var fill = new SolidBrush(on ? ConsoleStyle.Accent : BackColor)) g.FillRectangle(fill, track);
            ConsoleStyle.Frame(g, track, on ? ConsoleStyle.Accent : hover && Enabled ? ConsoleStyle.EdgeHover : ConsoleStyle.Edge);
            int inset = (h - knob) / 2;
            var dot = new Rectangle(value ? track.Right - inset - knob : track.Left + inset, track.Top + inset, knob, knob);
            using (var brush = new SolidBrush(on ? ConsoleStyle.AccentText : !Enabled ? ConsoleStyle.Edge : ConsoleStyle.Muted))
                g.FillRectangle(brush, dot);
        }

        private sealed class ToggleAccessible : ControlAccessibleObject
        {
            private readonly Toggle owner;
            internal ToggleAccessible(Toggle owner) : base(owner) { this.owner = owner; }
            public override AccessibleRole Role { get { return AccessibleRole.CheckButton; } }
            public override AccessibleStates State
            {
                get { return base.State | (owner.Checked ? AccessibleStates.Checked : AccessibleStates.None); }
            }
            public override string DefaultAction { get { return owner.Checked ? "Uncheck" : "Check"; } }
            public override void DoDefaultAction() { owner.Checked = !owner.Checked; }
        }
    }

    // Base for single-choice controls; keeps the ComboBox-style SelectedIndex API.
    internal abstract class ChoiceControl : StudioControl
    {
        protected readonly List<string> items = new List<string>();
        private int selected = -1;
        internal event EventHandler SelectedIndexChanged;

        internal int Count { get { return items.Count; } }

        internal void SetItems(params string[] values)
        {
            items.Clear();
            items.AddRange(values);
            if (selected >= items.Count) selected = -1;
            Invalidate();
        }

        internal int SelectedIndex
        {
            get { return selected; }
            set
            {
                if (value < -1 || value >= items.Count) throw new ArgumentOutOfRangeException("value");
                if (selected == value) return;
                selected = value;
                AccessibleValue();
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        private void AccessibleValue()
        {
            AccessibleDescription = selected >= 0 ? items[selected] : "";
            AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
        }

        protected override bool IsInputKey(Keys key)
        {
            Keys code = key & Keys.KeyCode;
            return code == Keys.Left || code == Keys.Right || code == Keys.Up || code == Keys.Down || base.IsInputKey(key);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            int step = e.KeyCode == Keys.Left || e.KeyCode == Keys.Up ? -1 : e.KeyCode == Keys.Right || e.KeyCode == Keys.Down ? 1 : 0;
            if (step != 0 && items.Count > 0)
            {
                SelectedIndex = Math.Max(0, Math.Min(items.Count - 1, selected + step));
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }
    }

    // Equal-width segments; the active one is raised with a red underline.
    internal sealed class Segmented : ChoiceControl
    {
        private int hot = -1;

        internal Segmented(string name, params string[] values)
        {
            SetItems(values);
            AccessibleName = name;
            AccessibleRole = AccessibleRole.ComboBox;
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        private Rectangle Cell(int index)
        {
            int left = Width * index / Math.Max(1, items.Count), right = Width * (index + 1) / Math.Max(1, items.Count);
            return new Rectangle(left, 0, right - left, Height);
        }

        private int Hit(Point point)
        {
            for (int index = 0; index < items.Count; index++) if (Cell(index).Contains(point)) return index;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int index = Hit(e.Location);
            if (index != hot) { hot = index; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { hot = -1; base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int index = Hit(e.Location);
            if (e.Button == MouseButtons.Left && index >= 0) { Focus(); SelectedIndex = index; }
            base.OnMouseDown(e);
        }

        protected override void Draw(Graphics g)
        {
            Font font = ConsoleStyle.Font(ConsoleStyle.Display, 12);
            for (int index = 0; index < items.Count; index++)
            {
                Rectangle cell = Cell(index);
                bool active = index == SelectedIndex;
                if (active)
                {
                    using (var raised = new SolidBrush(Enabled ? ConsoleStyle.Raised : BackColor)) g.FillRectangle(raised, cell);
                    using (var bar = new SolidBrush(Enabled ? ConsoleStyle.Accent : ConsoleStyle.Edge))
                        g.FillRectangle(bar, cell.Left, cell.Bottom - Px(3), cell.Width, Px(3));
                }
                else if (index == hot && Enabled)
                    using (var raised = new SolidBrush(Color.FromArgb(12, 12, 12))) g.FillRectangle(raised, cell);
                if (index > 0)
                    using (var line = new SolidBrush(ConsoleStyle.Hairline)) g.FillRectangle(line, cell.Left, Px(8), 1, Height - Px(16));
                string text = items[index].ToUpperInvariant();
                Color ink = !Enabled ? ConsoleStyle.Dim : active || index == hot ? ConsoleStyle.Text : ConsoleStyle.Muted;
                float width = ConsoleStyle.TrackedWidth(g, text, font, 0.1f);
                ConsoleStyle.Label(g, text, font, ink, cell.Left + (cell.Width - width) / 2, Height / 2f - Px(1), 0.1f);
            }
            ConsoleStyle.Frame(g, new Rectangle(0, 0, Width, Height), ConsoleStyle.Edge);
        }
    }

    // Drop-down list drawn as a HUD field; the list opens as a dark menu.
    internal sealed class Picker : ChoiceControl
    {
        private readonly List<object> values = new List<object>();
        private readonly ContextMenuStrip menu = new ContextMenuStrip();

        internal Picker(string name)
        {
            AccessibleName = name;
            AccessibleRole = AccessibleRole.ComboBox;
            TabStop = true;
            Cursor = Cursors.Hand;
            DarkMenuRenderer.Apply(menu);
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = true;
            menu.Closed += delegate { Invalidate(); };
        }

        internal object SelectedItem { get { return SelectedIndex < 0 ? null : values[SelectedIndex]; } }
        internal object this[int index] { get { return values[index]; } }

        internal void Clear()
        {
            if (SelectedIndex >= 0) SelectedIndex = -1;
            values.Clear();
            SetItems();
        }

        internal void Add(object value)
        {
            values.Add(value);
            items.Add(value.ToString());
            Invalidate();
        }

        internal void Open()
        {
            var stale = new ToolStripItem[menu.Items.Count];
            menu.Items.CopyTo(stale, 0);
            menu.Items.Clear();
            foreach (ToolStripItem old in stale) old.Dispose();
            menu.Font = ConsoleStyle.Font(ConsoleStyle.Body, 13);
            for (int index = 0; index < items.Count; index++)
            {
                int choice = index;
                var item = new ToolStripMenuItem(items[index].Replace("&", "&&")) { Checked = index == SelectedIndex };
                item.Click += delegate { SelectedIndex = choice; };
                menu.Items.Add(item);
            }
            menu.MinimumSize = new Size(Width, 0);
            menu.Show(this, new Point(0, Height + 1));
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && items.Count > 0) { Focus(); Open(); }
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F4 || e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter || (e.Alt && e.KeyCode == Keys.Down))
            {
                if (items.Count > 0) Open();
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void Draw(Graphics g)
        {
            var box = new Rectangle(0, 0, Width, Height);
            bool open = menu.Visible;
            ConsoleStyle.Frame(g, box, !Enabled ? ConsoleStyle.Hairline : open || hover ? ConsoleStyle.EdgeHover : ConsoleStyle.Edge);
            if (open) using (var bar = new SolidBrush(ConsoleStyle.Accent)) g.FillRectangle(bar, 0, Height - Px(2), Width, Px(2));
            string text = SelectedIndex >= 0 ? items[SelectedIndex] : "None";
            Body(g, text, ConsoleStyle.Font(ConsoleStyle.Body, 13), Enabled ? ConsoleStyle.Text : ConsoleStyle.Dim,
                new Rectangle(Px(14), 0, Width - Px(44), Height), TextFormatFlags.Left);
            Chevron(g, Enabled ? ConsoleStyle.Muted : ConsoleStyle.Dim, Width - Px(24), Height / 2f - Px(2), Px(9));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) menu.Dispose();
            base.Dispose(disposing);
        }
    }

    // Numbered mode tabs along a hairline; the active tab carries a red bar under its label.
    internal sealed class ModeNav : ChoiceControl
    {
        private int hot = -1;
        private bool showNumbers;
        private readonly List<Rectangle> cells = new List<Rectangle>(), labels = new List<Rectangle>();

        internal ModeNav(params string[] values)
        {
            SetItems(values);
            AccessibleName = "Display mode";
            AccessibleRole = AccessibleRole.PageTabList;
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        private static Font Title { get { return ConsoleStyle.Font(ConsoleStyle.Display, 13); } }
        private static Font Number { get { return ConsoleStyle.Font(ConsoleStyle.Mono, 11); } }

        private void Measure(Graphics g)
        {
            cells.Clear();
            labels.Clear();
            int x = 0, total = 0;
            var widths = new int[items.Count];
            for (int index = 0; index < items.Count; index++)
            {
                widths[index] = (int)Math.Ceiling(ConsoleStyle.TrackedWidth(g, (index + 1).ToString("00"), Number, 0.05f) + Px(10) +
                    ConsoleStyle.TrackedWidth(g, items[index].ToUpperInvariant(), Title, 0.14f));
                total += widths[index];
            }
            showNumbers = total + Px(4) * items.Count <= Width;
            if (!showNumbers)
            {
                total = 0;
                for (int i = 0; i < items.Count; i++)
                {
                    widths[i] = (int)Math.Ceiling(ConsoleStyle.TrackedWidth(g, items[i].ToUpperInvariant(), Title, 0.14f));
                    total += widths[i];
                }
            }
            int gap = Math.Max(0, Math.Min(Px(20), (Width - total) / Math.Max(1, items.Count * 2 - 1)));
            for (int index = 0; index < items.Count; index++)
            {
                int pad = index == 0 ? 0 : gap, width = widths[index];
                labels.Add(new Rectangle(x + pad, 0, width, Height));
                cells.Add(new Rectangle(x, 0, pad + width + gap, Height));
                x += pad + width + gap;
            }
        }

        private int Hit(Point point)
        {
            for (int index = 0; index < cells.Count; index++) if (cells[index].Contains(point)) return index;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int index = Hit(e.Location);
            if (index != hot) { hot = index; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { hot = -1; base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            int index = Hit(e.Location);
            if (e.Button == MouseButtons.Left && index >= 0) { Focus(); SelectedIndex = index; }
            base.OnMouseDown(e);
        }

        protected override void Draw(Graphics g)
        {
            Measure(g);
            using (var line = new SolidBrush(ConsoleStyle.Hairline)) g.FillRectangle(line, 0, Height - 1, Width, 1);
            float middle = Height / 2f;
            for (int index = 0; index < labels.Count; index++)
            {
                Rectangle label = labels[index];
                bool active = index == SelectedIndex;
                float x = label.Left;
                if (showNumbers) x += ConsoleStyle.Label(g, (index + 1).ToString("00"), Number, active ? ConsoleStyle.Accent : ConsoleStyle.Dim, x, middle, 0.05f) + Px(10);
                ConsoleStyle.Label(g, items[index].ToUpperInvariant(), Title, active || index == hot ? ConsoleStyle.Text : ConsoleStyle.Muted, x, middle, 0.14f);
                if (active || index == hot)
                    using (var bar = new SolidBrush(active ? ConsoleStyle.Accent : ConsoleStyle.Edge))
                        g.FillRectangle(bar, label.Left, Height - Px(3), label.Width, Px(3));
            }
        }
    }
    // Section heading: red index, tracked title, hairline divider and an optional note on the right.
    internal sealed class Heading : StudioControl
    {
        private string index, note = "";

        internal Heading(string index, string text)
        {
            this.index = index;
            Text = text;
            AccessibleRole = AccessibleRole.StaticText;
            AccessibleName = text;
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
        }

        internal string Note { get { return note; } set { note = value ?? ""; Invalidate(); } }
        internal string Index { get { return index; } set { index = value; Invalidate(); } }

        protected override void Draw(Graphics g)
        {
            Font font = ConsoleStyle.Font(ConsoleStyle.Display, 13), mono = ConsoleStyle.Font(ConsoleStyle.Mono, 11);
            float middle = Height / 2f - Px(3), x = 0;
            x += ConsoleStyle.Label(g, index, mono, ConsoleStyle.Accent, x, middle, 0.05f) + Px(10);
            x += ConsoleStyle.Label(g, "/", font, ConsoleStyle.Dim, x, middle, 0) + Px(10);
            x += ConsoleStyle.Label(g, Text.ToUpperInvariant(), font, ConsoleStyle.Text, x, middle, 0.16f);
            if (note.Length > 0)
            {
                Font small = ConsoleStyle.Font(ConsoleStyle.Display, 11);
                string text = note.ToUpperInvariant();
                float width = ConsoleStyle.TrackedWidth(g, text, small, 0.14f);
                if (Width - width > x + Px(24)) ConsoleStyle.Label(g, text, small, ConsoleStyle.Muted, Width - width, middle, 0.14f);
            }
            ConsoleStyle.Divider(g, 0, Width, Height - Px(1));
        }
    }

    // Small tracked caption above a field.
    internal sealed class Caption : StudioControl
    {
        internal string Value = "";

        internal Caption(string text)
        {
            Text = text;
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            AccessibleRole = AccessibleRole.StaticText;
        }

        internal void SetValue(string value) { if (value != Value) { Value = value ?? ""; Invalidate(); } }

        protected override void Draw(Graphics g)
        {
            Font font = ConsoleStyle.Font(ConsoleStyle.Display, 11);
            ConsoleStyle.Label(g, Text.ToUpperInvariant(), font, Enabled ? ConsoleStyle.Muted : ConsoleStyle.Dim, 0, Height / 2f, 0.16f);
            if (Value.Length == 0) return;
            Font mono = ConsoleStyle.Font(ConsoleStyle.Mono, 12);
            float width = ConsoleStyle.TrackedWidth(g, Value, mono, 0);
            ConsoleStyle.Label(g, Value, mono, Enabled ? ConsoleStyle.Text : ConsoleStyle.Dim, Width - width, Height / 2f, 0);
        }
    }

    // Single-line entry framed like a picker. Control characters (pasted line breaks, Ctrl+Backspace) never reach the value.
    internal sealed class TextField : StudioControl
    {
        private const int CueBanner = 0x1501;
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr show, string text);

        private readonly TextBox box = new TextBox();
        private string cue = "";
        internal event EventHandler ValueChanged;

        internal TextField(string name, int limit)
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            Cursor = Cursors.IBeam;
            AccessibleRole = AccessibleRole.Grouping;
            AccessibleName = name;
            box.AccessibleName = name;
            box.BorderStyle = BorderStyle.None;
            box.MaxLength = limit;
            box.TabStop = true;
            Controls.Add(box);
            box.HandleCreated += delegate { ApplyCue(); };
            box.GotFocus += delegate { Invalidate(); };
            box.LostFocus += delegate { Invalidate(); };
            box.MouseEnter += delegate { hover = true; Invalidate(); };
            box.MouseLeave += delegate { hover = false; Invalidate(); };
            // A single-line edit box beeps on Enter/Escape and has no Ctrl+A on older Windows.
            box.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Escape) e.SuppressKeyPress = true;
                else if (e.Control && e.KeyCode == Keys.A) { box.SelectAll(); e.SuppressKeyPress = true; }
            };
            box.TextChanged += delegate
            {
                string clean = Strip(box.Text);
                if (clean != box.Text)
                {
                    int caret = Math.Max(0, box.SelectionStart - (box.Text.Length - clean.Length));
                    box.Text = clean;
                    box.SelectionStart = Math.Min(caret, clean.Length);
                    return;
                }
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            };
        }

        internal string Value { get { return box.Text; } set { box.Text = Strip(value); } }

        // Grey hint shown while the field is empty.
        internal string Cue
        {
            get { return cue; }
            set { cue = value ?? ""; ApplyCue(); }
        }

        private void ApplyCue() { if (box.IsHandleCreated) SendMessage(box.Handle, CueBanner, (IntPtr)1, cue); }

        private static string Strip(string text)
        {
            if (String.IsNullOrEmpty(text)) return "";
            var clean = new System.Text.StringBuilder(text.Length);
            foreach (char ch in text) if (!Char.IsControl(ch)) clean.Append(ch);
            return clean.ToString();
        }

        protected override void OnMouseDown(MouseEventArgs e) { box.Focus(); base.OnMouseDown(e); }
        protected override void OnEnabledChanged(EventArgs e) { box.Enabled = Enabled; base.OnEnabledChanged(e); }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            Font font = ConsoleStyle.Font(ConsoleStyle.Body, 13);
            if (box.Font != font) box.Font = font;
            box.BackColor = BackColor;
            box.ForeColor = ConsoleStyle.Text;
            int inset = Px(14), height = box.PreferredHeight;
            box.SetBounds(inset, Math.Max(0, (Height - height) / 2), Math.Max(1, Width - inset * 2), height);
        }

        protected override void Draw(Graphics g)
        {
            var frame = new Rectangle(0, 0, Width, Height);
            bool active = box.Focused;
            ConsoleStyle.Frame(g, frame, !Enabled ? ConsoleStyle.Hairline : active || hover ? ConsoleStyle.EdgeHover : ConsoleStyle.Edge);
            if (active) using (var bar = new SolidBrush(ConsoleStyle.Accent)) g.FillRectangle(bar, 0, Height - Px(2), Width, Px(2));
        }
    }

    // Word-wrapped body copy.
    internal sealed class Note : StudioControl
    {
        internal string Family = ConsoleStyle.Body;
        internal float TextSize = 13;
        internal bool Strong;

        internal Note()
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            AccessibleRole = AccessibleRole.StaticText;
        }

        protected override void OnTextChanged(EventArgs e) { AccessibleName = Text; Invalidate(); base.OnTextChanged(e); }

        internal int Measure(int width)
        {
            Size size = TextRenderer.MeasureText(Text, ConsoleStyle.Font(Family, TextSize), new Size(width, 10000),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            return size.Height;
        }

        protected override void Draw(Graphics g)
        {
            TextRenderer.DrawText(g, Text, ConsoleStyle.Font(Family, TextSize), new Rectangle(0, 0, Width, Height),
                Strong ? ConsoleStyle.Text : ConsoleStyle.Muted,
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        }
    }

    // Horizontal value slider with a numeric readout.
    internal sealed class Slider : StudioControl
    {
        private int minimum, maximum = 100, value;
        private bool dragging;
        internal string Suffix = "";
        internal event EventHandler ValueChanged;

        internal Slider(string name, int minimum, int maximum)
        {
            this.minimum = minimum;
            this.maximum = maximum;
            value = minimum;
            AccessibleName = name;
            AccessibleRole = AccessibleRole.Slider;
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        internal int Value
        {
            get { return value; }
            set
            {
                int next = Math.Max(minimum, Math.Min(maximum, value));
                if (next == this.value) return;
                this.value = next;
                AccessibleDescription = next + Suffix;
                AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        private Rectangle Track { get { return new Rectangle(Px(2), Height / 2 - Px(1), Width - Px(76), Px(2)); } }

        private void SetFrom(int x)
        {
            Rectangle track = Track;
            double share = Math.Max(0, Math.Min(1, (x - track.Left) / (double)Math.Max(1, track.Width)));
            Value = minimum + (int)Math.Round(share * (maximum - minimum));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { Focus(); dragging = true; Capture = true; SetFrom(e.X); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e) { if (dragging) SetFrom(e.X); base.OnMouseMove(e); }
        protected override void OnMouseUp(MouseEventArgs e) { dragging = false; Capture = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Value += Math.Sign(e.Delta);
            base.OnMouseWheel(e);
        }

        protected override bool IsInputKey(Keys key)
        {
            Keys code = key & Keys.KeyCode;
            return code == Keys.Left || code == Keys.Right || code == Keys.Up || code == Keys.Down || base.IsInputKey(key);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Left: case Keys.Down: Value -= 1; break;
                case Keys.Right: case Keys.Up: Value += 1; break;
                case Keys.PageDown: Value -= 5; break;
                case Keys.PageUp: Value += 5; break;
                case Keys.Home: Value = minimum; break;
                case Keys.End: Value = maximum; break;
                default: base.OnKeyDown(e); return;
            }
            e.Handled = true;
        }

        protected override void Draw(Graphics g)
        {
            Rectangle track = Track;
            double share = (value - minimum) / (double)Math.Max(1, maximum - minimum);
            int filled = (int)Math.Round(track.Width * share);
            using (var empty = new SolidBrush(ConsoleStyle.Edge)) g.FillRectangle(empty, track);
            using (var full = new SolidBrush(Enabled ? ConsoleStyle.Accent : ConsoleStyle.Dim))
                g.FillRectangle(full, track.Left, track.Top, filled, track.Height);
            using (var tick = new SolidBrush(ConsoleStyle.Hairline))
                for (int step = 0; step <= 4; step++)
                    g.FillRectangle(tick, track.Left + track.Width * step / 4, track.Bottom + Px(5), 1, Px(4));
            int thumbWidth = Px(6), thumbHeight = Px(18);
            var thumb = new Rectangle(track.Left + filled - thumbWidth / 2, Height / 2 - thumbHeight / 2, thumbWidth, thumbHeight);
            using (var brush = new SolidBrush(!Enabled ? ConsoleStyle.Dim : hover || dragging ? ConsoleStyle.Text : Color.FromArgb(220, 220, 220)))
                g.FillRectangle(brush, thumb);
            Font big = ConsoleStyle.Font(ConsoleStyle.Display, 20), small = ConsoleStyle.Font(ConsoleStyle.Display, 11);
            string number = value.ToString();
            float suffixWidth = ConsoleStyle.TrackedWidth(g, Suffix, small, 0.14f);
            float numberWidth = ConsoleStyle.TrackedWidth(g, number, big, 0.02f);
            float right = Width - Px(2);
            ConsoleStyle.Label(g, Suffix, small, ConsoleStyle.Muted, right - suffixWidth, Height / 2f + Px(3), 0.14f);
            ConsoleStyle.Label(g, number, big, Enabled ? ConsoleStyle.Text : ConsoleStyle.Dim, right - suffixWidth - Px(6) - numberWidth, Height / 2f, 0.02f);
        }
    }

    // Numeric field with square minus/plus buttons; hold to repeat, type digits to enter a value.
    internal sealed class Stepper : StudioControl
    {
        private int minimum, maximum, value, increment = 1, held, repeats;
        private string typed;
        private readonly Timer repeat = new Timer();
        internal string Prefix = "", Suffix = "";
        internal event EventHandler ValueChanged;

        internal Stepper(string name, int minimum, int maximum)
        {
            this.minimum = minimum;
            this.maximum = maximum;
            value = minimum;
            AccessibleName = name;
            AccessibleRole = AccessibleRole.SpinButton;
            TabStop = true;
            repeat.Tick += delegate
            {
                repeat.Interval = 45;
                repeats++;
                Value += held * increment * (repeats > 30 ? 25 : repeats > 12 ? 5 : 1);
            };
        }

        internal int Increment { get { return increment; } set { increment = Math.Max(1, value); } }
        internal int Minimum { get { return minimum; } set { minimum = value; if (maximum < minimum) maximum = minimum; Value = this.value; Invalidate(); } }
        internal int Maximum { get { return maximum; } set { maximum = Math.Max(minimum, value); Value = this.value; Invalidate(); } }

        internal int Value
        {
            get { return value; }
            set
            {
                int next = Math.Max(minimum, Math.Min(maximum, value));
                if (next == this.value) return;
                this.value = next;
                AccessibleDescription = next.ToString();
                AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1);
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        private int ButtonWidth { get { return Math.Min(Height, Px(34)); } }

        private int Hit(Point point)
        {
            if (point.X < ButtonWidth) return -1;
            if (point.X >= Width - ButtonWidth) return 1;
            return 0;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            Commit();
            held = e.Button == MouseButtons.Left ? Hit(e.Location) : 0;
            if (held != 0)
            {
                Value += held * increment;
                repeats = 0;
                repeat.Interval = 380;
                repeat.Start();
            }
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e) { held = 0; repeat.Stop(); Invalidate(); base.OnMouseUp(e); }
        protected override void OnMouseMove(MouseEventArgs e) { Invalidate(); base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { held = 0; repeat.Stop(); base.OnMouseLeave(e); }
        protected override void OnLostFocus(EventArgs e) { Commit(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { typed = null; held = 0; repeat.Stop(); base.OnEnabledChanged(e); }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Value += Math.Sign(e.Delta) * increment * (ModifierKeys == Keys.Shift ? 10 : 1);
            base.OnMouseWheel(e);
        }

        private void Commit()
        {
            if (typed == null) return;
            int parsed;
            string text = typed;
            typed = null;
            if (Int32.TryParse(text, out parsed)) Value = parsed;
            Invalidate();
        }

        protected override bool IsInputKey(Keys key)
        {
            Keys code = key & Keys.KeyCode;
            return code == Keys.Up || code == Keys.Down || base.IsInputKey(key);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            int factor = e.Shift ? 10 : 1;
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Right) { Commit(); Value += increment * factor; e.Handled = true; }
            else if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Left) { Commit(); Value -= increment * factor; e.Handled = true; }
            else if (e.KeyCode == Keys.Enter) { Commit(); e.Handled = true; }
            else if (e.KeyCode == Keys.Escape && typed != null) { typed = null; Invalidate(); e.Handled = true; }
            else if (e.KeyCode == Keys.Back && typed != null)
            {
                typed = typed.Length > 1 ? typed.Substring(0, typed.Length - 1) : "";
                Invalidate();
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            if (e.KeyChar >= '0' && e.KeyChar <= '9' && (typed == null || typed.Length < 6))
            {
                typed = (typed ?? "") + e.KeyChar;
                Invalidate();
                e.Handled = true;
            }
            base.OnKeyPress(e);
        }

        protected override void Draw(Graphics g)
        {
            var box = new Rectangle(0, 0, Width, Height);
            int button = ButtonWidth;
            Point mouse = PointToClient(MousePosition);
            int over = hover && Enabled ? Hit(mouse) : 0;
            ConsoleStyle.Frame(g, box, !Enabled ? ConsoleStyle.Hairline : hover || Focused ? ConsoleStyle.EdgeHover : ConsoleStyle.Edge);
            for (int side = -1; side <= 1; side += 2)
            {
                var cell = new Rectangle(side < 0 ? 0 : Width - button, 0, button, Height);
                bool disabled = !Enabled || (side < 0 ? value <= minimum : value >= maximum);
                if (over == side && !disabled)
                    using (var raised = new SolidBrush(held == side ? ConsoleStyle.Accent : ConsoleStyle.Raised)) g.FillRectangle(raised, cell);
                using (var line = new SolidBrush(ConsoleStyle.Hairline))
                    g.FillRectangle(line, side < 0 ? cell.Right - 1 : cell.Left, 0, 1, Height);
                Color ink = disabled ? ConsoleStyle.Dim : held == side && over == side ? ConsoleStyle.AccentText : ConsoleStyle.Text;
                int arm = Px(5), thick = Math.Max(1, Px(2));
                int cx = cell.Left + cell.Width / 2, cy = Height / 2;
                using (var brush = new SolidBrush(ink))
                {
                    g.FillRectangle(brush, cx - arm, cy - thick / 2, arm * 2, thick);
                    if (side > 0) g.FillRectangle(brush, cx - thick / 2, cy - arm, thick, arm * 2);
                }
            }
            var middle = new Rectangle(button, 0, Width - button * 2, Height);
            Font font = ConsoleStyle.Font(ConsoleStyle.Mono, 14), small = ConsoleStyle.Font(ConsoleStyle.Display, 11);
            string text = typed != null ? typed + "_" : value.ToString();
            float prefixWidth = Prefix.Length > 0 ? ConsoleStyle.TrackedWidth(g, Prefix, small, 0.14f) + Px(8) : 0;
            float suffixWidth = Suffix.Length > 0 ? ConsoleStyle.TrackedWidth(g, Suffix, small, 0.14f) + Px(4) : 0;
            float textWidth = ConsoleStyle.TrackedWidth(g, text, font, 0);
            float x = middle.Left + (middle.Width - prefixWidth - textWidth - suffixWidth) / 2;
            if (Prefix.Length > 0) ConsoleStyle.Label(g, Prefix, small, ConsoleStyle.Accent, x, Height / 2f, 0.14f);
            x += prefixWidth;
            ConsoleStyle.Label(g, text, font, !Enabled ? ConsoleStyle.Dim : typed != null ? ConsoleStyle.Accent : ConsoleStyle.Text, x, Height / 2f, 0);
            if (Suffix.Length > 0) ConsoleStyle.Label(g, Suffix, small, ConsoleStyle.Muted, x + textWidth + Px(4), Height / 2f + Px(1), 0.14f);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) repeat.Dispose();
            base.Dispose(disposing);
        }
    }

    // Placement preset: a miniature screen with the target corner filled.
    internal sealed class PlaceButton : StudioControl
    {
        internal readonly ContentAlignment Place;

        internal PlaceButton(ContentAlignment place, string name)
        {
            Place = place;
            AccessibleName = name;
            AccessibleRole = AccessibleRole.PushButton;
            TabStop = true;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { pressed = true; Focus(); Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void Draw(Graphics g)
        {
            var box = new Rectangle(0, 0, Width, Height);
            if (pressed && Enabled) using (var raised = new SolidBrush(ConsoleStyle.Raised)) g.FillRectangle(raised, box);
            ConsoleStyle.Frame(g, box, !Enabled ? ConsoleStyle.Hairline : hover ? ConsoleStyle.EdgeHover : ConsoleStyle.Edge);
            int w = Px(20), h = Px(12);
            var screen = new Rectangle((Width - w) / 2, (Height - h) / 2, w, h);
            ConsoleStyle.Frame(g, screen, Enabled ? ConsoleStyle.Muted : ConsoleStyle.Dim);
            int bw = Px(8), bh = Px(4), inset = Px(2);
            int x = Place == ContentAlignment.TopLeft || Place == ContentAlignment.BottomLeft ? screen.Left + inset :
                Place == ContentAlignment.MiddleCenter ? screen.Left + (screen.Width - bw) / 2 : screen.Right - inset - bw;
            int y = Place == ContentAlignment.TopLeft || Place == ContentAlignment.TopRight ? screen.Top + inset :
                Place == ContentAlignment.MiddleCenter ? screen.Top + (screen.Height - bh) / 2 : screen.Bottom - inset - bh;
            using (var fill = new SolidBrush(!Enabled ? ConsoleStyle.Dim : hover ? ConsoleStyle.AccentHover : ConsoleStyle.Accent))
                g.FillRectangle(fill, x, y, bw, bh);
        }
    }

    // The live 8:3 output shown inside HUD brackets with telemetry around it.
    internal sealed class DeviceStage : StudioControl
    {
        private Image image;
        private string state = "STANDBY", readout = "", telemetry = "", overlay;
        private bool live;

        internal DeviceStage()
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            AccessibleRole = AccessibleRole.Graphic;
            AccessibleName = "Panel preview";
        }

        // The stage does not own the image; the caller disposes replaced frames.
        internal Image Image { get { return image; } set { image = value; Invalidate(ScreenArea()); } }
        internal int Chrome { get { return Px(30); } }

        internal void SetState(string state, bool live, string readout, string telemetry, string overlay)
        {
            if (this.state == state && this.live == live && this.readout == readout && this.telemetry == telemetry && this.overlay == overlay) return;
            this.state = state;
            this.live = live;
            this.readout = readout ?? "";
            this.telemetry = telemetry ?? "";
            this.overlay = overlay;
            Invalidate();
        }

        internal Rectangle ScreenArea()
        {
            int top = Chrome, bottom = Chrome, inset = Px(14);
            int width = Width - inset * 2, height = Height - top - bottom - inset * 2;
            if (width * 3 > height * 8) width = height * 8 / 3; else height = width * 3 / 8;
            return new Rectangle((Width - width) / 2, top + inset + (Height - top - bottom - inset * 2 - height) / 2, Math.Max(1, width), Math.Max(1, height));
        }

        protected override void Draw(Graphics g)
        {
            Rectangle screen = ScreenArea();
            Rectangle frame = Rectangle.Inflate(screen, Px(14), Px(14));
            ConsoleStyle.Glow(g, new Rectangle(frame.Right - frame.Width * 2 / 3, frame.Top - frame.Height / 2, frame.Width, frame.Height * 2));
            ConsoleStyle.Frame(g, frame, ConsoleStyle.Hairline);
            ConsoleStyle.Brackets(g, frame, Px(18), Math.Max(2, Px(2)), live ? ConsoleStyle.Accent : ConsoleStyle.Muted);
            using (var tick = new SolidBrush(ConsoleStyle.Edge))
                for (int step = 1; step < 32; step++)
                {
                    int x = frame.Left + frame.Width * step / 32;
                    g.FillRectangle(tick, x, frame.Bottom + Px(4), 1, step % 4 == 0 ? Px(8) : Px(4));
                }
            using (var black = new SolidBrush(Color.Black)) g.FillRectangle(black, screen);
            if (image != null)
            {
                InterpolationMode mode = g.InterpolationMode;
                PixelOffsetMode offset = g.PixelOffsetMode;
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                Rectangle fit = FrameCodec.Fit(image.Size, screen.Size);
                fit.Offset(screen.Location);
                g.DrawImage(image, fit);
                g.InterpolationMode = mode;
                g.PixelOffsetMode = offset;
            }
            if (overlay != null)
            {
                using (var shade = new SolidBrush(Color.FromArgb(205, 0, 0, 0))) g.FillRectangle(shade, screen);
                int band = Px(88);
                var strip = new Rectangle(screen.Left, screen.Top + (screen.Height - band) / 2, screen.Width, band);
                using (var solid = new SolidBrush(Color.FromArgb(250, 4, 4, 4))) g.FillRectangle(solid, strip);
                using (var edge = new Pen(ConsoleStyle.Edge))
                {
                    g.DrawLine(edge, strip.Left, strip.Top, strip.Right - 1, strip.Top);
                    g.DrawLine(edge, strip.Left, strip.Bottom - 1, strip.Right - 1, strip.Bottom - 1);
                }
                Font big = ConsoleStyle.Font(ConsoleStyle.Display, 20);
                string text = overlay.ToUpperInvariant();
                float width = ConsoleStyle.TrackedWidth(g, text, big, 0.16f);
                using (var bar = new SolidBrush(ConsoleStyle.Accent))
                    g.FillRectangle(bar, screen.Left + (screen.Width - Px(48)) / 2, screen.Top + screen.Height / 2 - Px(26), Px(48), Px(4));
                ConsoleStyle.Label(g, text, big, ConsoleStyle.Text, screen.Left + (screen.Width - width) / 2, screen.Top + screen.Height / 2f + Px(4), 0.16f);
            }
            Font label = ConsoleStyle.Font(ConsoleStyle.Display, 11), mono = ConsoleStyle.Font(ConsoleStyle.Mono, 11);
            float top = frame.Top - Px(14);
            int dot = Px(8);
            using (var brush = new SolidBrush(live ? ConsoleStyle.Accent : ConsoleStyle.Dim))
                g.FillRectangle(brush, frame.Left, (int)(top - dot / 2f), dot, dot);
            ConsoleStyle.Label(g, state, label, live ? ConsoleStyle.Text : ConsoleStyle.Muted, frame.Left + dot + Px(8), top, 0.18f);
            if (readout.Length > 0)
            {
                float width = ConsoleStyle.TrackedWidth(g, readout, mono, 0);
                ConsoleStyle.Label(g, readout, mono, ConsoleStyle.Muted, frame.Right - width, top, 0);
            }
            float bottom = frame.Bottom + Px(22);
            ConsoleStyle.Label(g, "OUTPUT  1280 \u00D7 480  /  8:3", label, ConsoleStyle.Dim, frame.Left, bottom, 0.16f);
            if (telemetry.Length > 0)
            {
                float width = ConsoleStyle.TrackedWidth(g, telemetry, mono, 0);
                ConsoleStyle.Label(g, telemetry, mono, live ? ConsoleStyle.Text : ConsoleStyle.Muted, frame.Right - width, bottom, 0);
            }
        }
    }

    // Footer status: state chip and the latest message.
    internal sealed class StatusLine : StudioControl
    {
        private string state = "READY", message = "";
        private Color tone = Color.White;

        internal StatusLine()
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            AccessibleRole = AccessibleRole.StatusBar;
            AccessibleName = "Status";
        }

        internal string Message
        {
            get { return message; }
            set
            {
                value = value ?? "";
                if (value == message) return;
                message = value;
                AccessibleDescription = state + ": " + value;
                AccessibilityNotifyClients(AccessibleEvents.NameChange, -1);
                Invalidate();
            }
        }

        internal string State { get { return state; } }

        internal void SetState(string value, Color color)
        {
            if (value == state && color == tone) return;
            state = value;
            tone = color;
            AccessibleDescription = state + ": " + message;
            Invalidate();
        }

        protected override void Draw(Graphics g)
        {
            Font font = ConsoleStyle.Font(ConsoleStyle.Display, 12);
            int dot = Px(8);
            float middle = Height / 2f;
            using (var brush = new SolidBrush(tone)) g.FillRectangle(brush, 0, (int)(middle - dot / 2f), dot, dot);
            float x = dot + Px(10);
            x += ConsoleStyle.Label(g, state, font, ConsoleStyle.Text, x, middle, 0.18f) + Px(16);
            using (var line = new SolidBrush(ConsoleStyle.Edge)) g.FillRectangle(line, x, middle - Px(8), 1, Px(16));
            x += Px(16);
            Body(g, message, ConsoleStyle.Font(ConsoleStyle.Body, 13), ConsoleStyle.Muted,
                new Rectangle((int)x, 0, Math.Max(0, Width - (int)x), Height), TextFormatFlags.Left);
        }
    }

    // Numbered setup steps with done / active / failed markers.
    internal sealed class Checklist : StudioControl
    {
        private string[] steps = new string[0], details = new string[0];
        private int current;
        private bool failed;
        private readonly Timer pulse = new Timer { Interval = 60 };
        private int phase;

        internal Checklist()
        {
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            AccessibleRole = AccessibleRole.List;
            AccessibleName = "Independent screen setup";
            pulse.Tick += delegate { phase = (phase + 1) % 32; Invalidate(); };
        }

        internal void SetSteps(string[] steps, string[] details)
        {
            this.steps = steps;
            this.details = details;
            Invalidate();
        }

        // current = index of the step in progress; steps before it are done; steps.Length means all done.
        internal void SetProgress(int current, bool failed, bool working)
        {
            if (this.current != current || this.failed != failed) { this.current = current; this.failed = failed; Invalidate(); }
            AccessibleDescription = current >= steps.Length ? "Complete" : (failed ? "Failed at " : "At ") + steps[Math.Max(0, current)];
            if (working && !pulse.Enabled) pulse.Start();
            else if (!working && pulse.Enabled) { pulse.Stop(); Invalidate(); }
        }

        protected override void Draw(Graphics g)
        {
            if (steps.Length == 0) return;
            int row = Height / steps.Length, box = Px(18);
            Font font = ConsoleStyle.Font(ConsoleStyle.Display, 13), mono = ConsoleStyle.Font(ConsoleStyle.Mono, 11);
            Font body = ConsoleStyle.Font(ConsoleStyle.Body, 12);
            for (int index = 0; index < steps.Length; index++)
            {
                int y = row * index, middle = y + row / 2;
                bool done = index < current, active = index == current, bad = active && failed;
                if (index < steps.Length - 1)
                    using (var line = new SolidBrush(done ? ConsoleStyle.Accent : ConsoleStyle.Hairline))
                        g.FillRectangle(line, box / 2, middle + box / 2 + Px(3), Math.Max(1, Px(1)), row - box - Px(6));
                var marker = new Rectangle(0, middle - box / 2, box, box);
                if (done)
                {
                    using (var fill = new SolidBrush(ConsoleStyle.Accent)) g.FillRectangle(fill, marker);
                    SmoothingMode mode = g.SmoothingMode;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var pen = new Pen(ConsoleStyle.AccentText, Math.Max(2, Px(2))))
                        g.DrawLines(pen, new[] { new PointF(marker.Left + box * 0.24f, marker.Top + box * 0.52f),
                            new PointF(marker.Left + box * 0.43f, marker.Top + box * 0.7f), new PointF(marker.Left + box * 0.78f, marker.Top + box * 0.3f) });
                    g.SmoothingMode = mode;
                }
                else if (bad)
                {
                    ConsoleStyle.Frame(g, marker, ConsoleStyle.Accent);
                    using (var fill = new SolidBrush(ConsoleStyle.Accent))
                    {
                        g.FillRectangle(fill, marker.Left + box / 2 - Px(1), marker.Top + Px(4), Px(2), box / 2 - Px(1));
                        g.FillRectangle(fill, marker.Left + box / 2 - Px(1), marker.Bottom - Px(6), Px(2), Px(2));
                    }
                }
                else if (active)
                {
                    ConsoleStyle.Frame(g, marker, ConsoleStyle.Text);
                    int alpha = pulse.Enabled ? 80 + (int)(175 * Math.Abs(Math.Sin(phase * Math.PI / 32))) : 255;
                    using (var fill = new SolidBrush(Color.FromArgb(alpha, ConsoleStyle.Accent)))
                        g.FillRectangle(fill, Rectangle.Inflate(marker, -Px(5), -Px(5)));
                }
                else ConsoleStyle.Frame(g, marker, ConsoleStyle.Edge);
                float x = box + Px(16);
                Color ink = done || active ? ConsoleStyle.Text : ConsoleStyle.Muted;
                x += ConsoleStyle.Label(g, (index + 1).ToString("00"), mono, bad || active ? ConsoleStyle.Accent : ConsoleStyle.Dim, x, middle - Px(8), 0.05f) + Px(10);
                ConsoleStyle.Label(g, steps[index].ToUpperInvariant(), font, ink, x, middle - Px(8), 0.14f);
                if (index < details.Length)
                    Body(g, details[index], body, done ? ConsoleStyle.Muted : ConsoleStyle.Dim,
                        new Rectangle(box + Px(16), middle, Width - box - Px(16), Px(18)), TextFormatFlags.Left);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) pulse.Dispose();
            base.Dispose(disposing);
        }
    }

    // A flat container that paints its own background and an optional left hairline.
    internal sealed class Pane : Panel
    {
        internal bool LeftRule;

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr window, string app, string list);

        internal Pane()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!ConsoleStyle.HighContrast) SetWindowTheme(Handle, "DarkMode_Explorer", null);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(BackColor);
            if (LeftRule) using (var line = new SolidBrush(ConsoleStyle.Hairline)) e.Graphics.FillRectangle(line, 0, 0, 1, Height);
            base.OnPaint(e);
        }

        protected override void OnScroll(ScrollEventArgs se) { Invalidate(true); base.OnScroll(se); }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Invalidate(true); }
    }

    // Dark, square menus for the tray, the pickers and the window list.
    internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        internal static void Apply(ToolStrip strip)
        {
            if (ConsoleStyle.HighContrast) return;
            strip.Renderer = new DarkMenuRenderer();
            strip.BackColor = ConsoleStyle.Surface;
            strip.ForeColor = ConsoleStyle.Text;
        }

        internal DarkMenuRenderer() : base(new DarkColors()) { RoundedEdges = false; }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (var brush = new SolidBrush(Color.FromArgb(10, 10, 10))) e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            using (var brush = new SolidBrush(Color.FromArgb(10, 10, 10))) e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Rectangle r = new Rectangle(Point.Empty, e.ToolStrip.Size);
            ConsoleStyle.Frame(e.Graphics, r, ConsoleStyle.Edge);
            using (var bar = new SolidBrush(ConsoleStyle.Accent)) e.Graphics.FillRectangle(bar, 0, 0, r.Width, 2);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected || !e.Item.Enabled) return;
            var r = new Rectangle(2, 0, e.Item.Width - 4, e.Item.Height);
            using (var brush = new SolidBrush(ConsoleStyle.Raised)) e.Graphics.FillRectangle(brush, r);
            using (var bar = new SolidBrush(ConsoleStyle.Accent)) e.Graphics.FillRectangle(bar, r.Left, r.Top, 3, r.Height);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = !e.Item.Enabled ? ConsoleStyle.Dim : e.Item.Selected ? ConsoleStyle.Text : Color.FromArgb(214, 214, 214);
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle r = e.ImageRectangle;
            int size = Math.Min(r.Width, r.Height) / 2;
            using (var brush = new SolidBrush(ConsoleStyle.Accent))
                e.Graphics.FillRectangle(brush, r.Left + (r.Width - size) / 2, r.Top + (r.Height - size) / 2, size, size);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            using (var brush = new SolidBrush(ConsoleStyle.Hairline))
                e.Graphics.FillRectangle(brush, 8, e.Item.Height / 2, e.Item.Width - 16, 1);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = ConsoleStyle.Muted;
            base.OnRenderArrow(e);
        }

        private sealed class DarkColors : ProfessionalColorTable
        {
            public override Color MenuItemSelected { get { return ConsoleStyle.Raised; } }
            public override Color MenuItemBorder { get { return Color.Transparent; } }
            public override Color MenuBorder { get { return ConsoleStyle.Edge; } }
            public override Color ToolStripDropDownBackground { get { return Color.FromArgb(10, 10, 10); } }
            public override Color ImageMarginGradientBegin { get { return Color.FromArgb(10, 10, 10); } }
            public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(10, 10, 10); } }
            public override Color ImageMarginGradientEnd { get { return Color.FromArgb(10, 10, 10); } }
            public override Color SeparatorDark { get { return ConsoleStyle.Hairline; } }
            public override Color SeparatorLight { get { return ConsoleStyle.Hairline; } }
            public override Color CheckBackground { get { return Color.Transparent; } }
            public override Color CheckSelectedBackground { get { return Color.Transparent; } }
            public override Color CheckPressedBackground { get { return Color.Transparent; } }
        }
    }
}
