using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Visionright
{
    internal sealed class DashboardEditor : Panel
    {
        private readonly Caption library = new Caption("Sensor library"), board = new Caption("Panel blocks");
        private readonly Note description = new Note { TextSize = 12 };
        private readonly Picker sensor = new Picker("Metric to add"), tile = new Picker("Block to edit");
        private readonly ActionButton add = new ActionButton("Add block", ActionKind.Secondary);
        private readonly ActionButton remove = new ActionButton("Remove", ActionKind.Secondary);
        private readonly ActionButton earlier = new ActionButton("Earlier", ActionKind.Secondary);
        private readonly ActionButton later = new ActionButton("Later", ActionKind.Secondary);
        private readonly Caption skin = new Caption("Dashboard design");
        private readonly Picker section = new Picker("Design section");
        private readonly Picker theme = new Picker("Dashboard design");
        private readonly ActionButton previous = new ActionButton("Previous design", ActionKind.Secondary) { Arrow = -1 };
        private readonly ActionButton next = new ActionButton("Next design", ActionKind.Secondary) { Arrow = 1 };
        private readonly Toggle motion = new Toggle("Animate dashboard");
        private readonly Caption naming = new Caption("Dashboard title");
        private readonly TextField title = new TextField("Dashboard title", TelemetryDashboard.TitleLimit);
        private readonly ActionButton machine = new ActionButton("Use PC name", ActionKind.Secondary);
        private readonly List<string> ids = new List<string>();
        private int current = -1;
        private bool busy;
        internal event EventHandler Changed;
        internal string LayoutValue { get { return String.Join(",", ids); } }
        internal int Theme { get { return current; } set { Select(value); } }
        internal bool Motion { get { return motion.Checked; } set { motion.Checked = value; } }
        // Blank means the dashboard shows this computer's name.
        internal string TitleValue { get { return TelemetryDashboard.CleanTitle(title.Value); } set { title.Value = value ?? ""; } }

        internal DashboardEditor()
        {
            BackColor = ConsoleStyle.Shell;
            AutoScroll = true;
            Controls.AddRange(new Control[] { skin, section, previous, theme, next, motion, naming, title, machine,
                library, sensor, add, board, tile, earlier, later, remove, description });
            library.SetValue(TelemetryDashboard.MetricIds.Length + " metrics");
            for (int i = 0; i < TelemetryDashboard.SectionNames.Length; i++)
                section.Add(TelemetryDashboard.SectionNames[i] + "  /  " + TelemetryDashboard.SectionDesigns[i].Length);
            string pc = TelemetryDashboard.MachineTitle();
            title.Cue = pc.Length > 0 ? pc : "THIS PC";
            naming.SetValue("Blank = PC name");
            Theme = TelemetryDashboard.BrowseOrder()[0]; Motion = true;
            section.SelectedIndexChanged += delegate { if (!busy && section.SelectedIndex >= 0) Select(TelemetryDashboard.SectionDesigns[section.SelectedIndex][0]); };
            theme.SelectedIndexChanged += delegate
            {
                int[] shown = current < 0 ? new int[0] : TelemetryDashboard.SectionDesigns[TelemetryDashboard.SectionOf(current)];
                if (!busy && theme.SelectedIndex >= 0) Select(shown[theme.SelectedIndex]);
            };
            previous.Click += delegate { Cycle(-1); };
            next.Click += delegate { Cycle(1); };
            motion.CheckedChanged += delegate { if (Changed != null) Changed(this, EventArgs.Empty); };
            machine.Enabled = false;
            title.ValueChanged += delegate
            {
                machine.Enabled = TitleValue.Length > 0;
                if (Changed != null) Changed(this, EventArgs.Empty);
            };
            machine.Click += delegate { title.Value = ""; };
            foreach (string name in TelemetryDashboard.MetricNames) sensor.Add(name);
            sensor.SelectedIndexChanged += delegate { Buttons(); };
            tile.SelectedIndexChanged += delegate { Buttons(); };
            add.Click += delegate { ids.Add(TelemetryDashboard.MetricIds[sensor.SelectedIndex]); Commit(ids.Count - 1); };
            remove.Click += delegate { int i = tile.SelectedIndex; ids.RemoveAt(i); Commit(Math.Min(i, ids.Count - 1)); };
            earlier.Click += delegate { MoveBlock(-1); };
            later.Click += delegate { MoveBlock(1); };
            LoadLayout(TelemetryDashboard.DefaultLayout);
        }

        internal void LoadLayout(string value)
        {
            if (!TelemetryDashboard.ValidLayout(value)) throw new ArgumentException("Invalid dashboard layout.");
            ids.Clear(); ids.AddRange(value.Split(','));
            RefreshList(0);
            sensor.SelectedIndex = Array.FindIndex(TelemetryDashboard.MetricIds, id => !ids.Contains(id));
            if (sensor.SelectedIndex < 0) sensor.SelectedIndex = 0;
        }

        private void MoveBlock(int step)
        {
            int from = tile.SelectedIndex, to = from + step;
            string item = ids[from]; ids.RemoveAt(from); ids.Insert(to, item); Commit(to);
        }

        // Shows one design: switches the section, refills the design list and reports a change once.
        private void Select(int id)
        {
            if (id < 0 || id >= TelemetryDashboard.ThemeNames.Length) throw new ArgumentOutOfRangeException("id");
            if (id == current) return;
            int group = TelemetryDashboard.SectionOf(id);
            int[] shown = TelemetryDashboard.SectionDesigns[group];
            busy = true;
            try
            {
                if (section.SelectedIndex != group) section.SelectedIndex = group;
                var names = new string[shown.Length];
                for (int i = 0; i < shown.Length; i++) names[i] = TelemetryDashboard.ThemeNames[shown[i]];
                theme.SetItems(names);
                theme.SelectedIndex = Array.IndexOf(shown, id);
                current = id;
            }
            finally { busy = false; }
            skin.SetValue((theme.SelectedIndex + 1) + " / " + shown.Length);
            if (Changed != null) Changed(this, EventArgs.Empty);
        }

        // The arrows walk every design in section order and wrap, so the last design leads back to the first.
        internal void Cycle(int step)
        {
            int[] order = TelemetryDashboard.BrowseOrder();
            int at = Math.Max(0, Array.IndexOf(order, current));
            Select(order[((at + step) % order.Length + order.Length) % order.Length]);
        }

        private void RefreshList(int selected)
        {
            tile.Clear();
            for (int i = 0; i < ids.Count; i++)
                tile.Add((i + 1).ToString("00") + "  /  " + TelemetryDashboard.MetricNames[Array.IndexOf(TelemetryDashboard.MetricIds, ids[i])]);
            tile.SelectedIndex = selected;
            board.SetValue(ids.Count == 6 ? "6 / 6  -  remove to add" : ids.Count + " / 6");
            Buttons();
        }

        private void Commit(int selected)
        {
            RefreshList(selected);
            if (Changed != null) Changed(this, EventArgs.Empty);
        }

        private void Buttons()
        {
            int i = tile.SelectedIndex, s = sensor.SelectedIndex;
            description.Text = s < 0 ? "" : TelemetryDashboard.MetricDescriptions[s];
            add.Enabled = ids.Count < 6 && s >= 0 && !ids.Contains(TelemetryDashboard.MetricIds[s]);
            remove.Enabled = ids.Count > 1 && i >= 0;
            earlier.Enabled = i > 0;
            later.Enabled = i >= 0 && i + 1 < ids.Count;
        }

        // Height the builder needs at a given width; the studio gives it this much room when it can.
        internal int ContentHeight(int width)
        {
            int gap = ConsoleStyle.Px(8), header = ConsoleStyle.Px(20), h = ConsoleStyle.Px(36);
            return 2 * header + 5 * h + 8 * gap + description.Measure(Math.Max(1, width));
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            // Children move first so the base pass sizes the scroll bars from their new bounds. Showing or hiding the
            // scroll bar changes the client width, so settle once more at the new width.
            int used = ClientSize.Width;
            if (later != null && used > 0) Arrange();
            base.OnLayout(e);
            if (later != null && ClientSize.Width > 0 && ClientSize.Width != used) { Arrange(); base.OnLayout(e); }
        }

        private void Arrange()
        {
            int gap = ConsoleStyle.Px(8), header = ConsoleStyle.Px(20), h = ConsoleStyle.Px(36), width = ClientSize.Width;
            // Leave room for the vertical scroll bar before it appears so rows never spill sideways.
            if (!VerticalScroll.Visible && ContentHeight(width) > ClientSize.Height)
                width = Math.Max(1, width - SystemInformation.VerticalScrollBarWidth);
            int col = (width - 3 * gap) / 2, x = width - col;
            // Design controls come first so the arrows stay in view on short windows.
            int y = AutoScrollPosition.Y;
            skin.SetBounds(0, y, col, header); naming.SetBounds(x, y, col, header); y += header + gap;
            section.SetBounds(0, y, col, h); title.SetBounds(x, y, col, h);
            y += h + gap;
            int arrow = Math.Min(h, col / 5);
            previous.SetBounds(0, y, arrow, h);
            theme.SetBounds(arrow + gap, y, Math.Max(1, col - 2 * (arrow + gap)), h);
            next.SetBounds(col - arrow, y, arrow, h);
            machine.SetBounds(x, y, col, h);
            y += h + gap;
            motion.SetBounds(0, y, col, h);
            y += h + gap * 2;
            library.SetBounds(0, y, col, header); board.SetBounds(x, y, col, header); y += header + gap;
            sensor.SetBounds(0, y, col, h); tile.SetBounds(x, y, col, h); y += h + gap;
            int w = (col - 2 * gap) / 3;
            add.SetBounds(0, y, col, h);
            earlier.SetBounds(x, y, w, h); later.SetBounds(x + w + gap, y, w, h);
            remove.SetBounds(x + (w + gap) * 2, y, col - (w + gap) * 2, h);
            y += h + gap;
            description.SetBounds(0, y, width, description.Measure(width));
        }
    }
}
