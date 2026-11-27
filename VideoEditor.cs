using System;
using System.Windows.Forms;

namespace Visionright
{
    internal sealed class VideoEditor : Panel
    {
        private readonly Segmented source = new Segmented("Video source", "Local file", "YouTube link");
        private readonly Caption sourceLabel = new Caption("Video source"), loopLabel = new Caption("Loop"),
            inLabel = new Caption("From"), outLabel = new Caption("Until");
        private readonly TextField path = new TextField("Selected file or YouTube link", 4096);
        private readonly ActionButton browse = new ActionButton("Choose file", ActionKind.Secondary);
        private readonly Segmented loop = new Segmented("Loop range", "Whole video", "Section");
        private readonly TextField from = new TextField("Loop start", 24), until = new TextField("Loop end", 24);
        private readonly ActionButton apply = new ActionButton("Preview / apply", ActionKind.Secondary);
        private readonly Note message = new Note { TextSize = 12 };
        private string local = "", link = "";
        private bool restoring;
        internal event EventHandler ApplyRequested;
        internal event EventHandler SourceKindChanged;
        internal bool IsYouTube { get { return source.SelectedIndex == 1; } }
        internal VideoSource Draft() { return VideoSource.Parse(source.SelectedIndex == 1, path.Value, loop.SelectedIndex == 1, from.Value, until.Value); }
        internal void Message(string value) { message.Text = value; }

        internal VideoEditor()
        {
            BackColor = ConsoleStyle.Shell;
            AutoScroll = true;
            Controls.AddRange(new Control[] { sourceLabel, source, path, browse, loopLabel, loop, inLabel, from, outLabel, until, apply, message });
            source.SelectedIndex = 0;
            loop.SelectedIndex = 0;
            from.Value = "0:00"; until.Value = "0:10";
            inLabel.SetValue("s / m:ss"); outLabel.SetValue("s / m:ss");
            source.SelectedIndexChanged += delegate
            {
                if (!restoring)
                {
                    if (source.SelectedIndex == 1) local = path.Value; else link = path.Value;
                    path.Value = source.SelectedIndex == 1 ? link : local;
                }
                RefreshFields();
                if (!restoring && SourceKindChanged != null) SourceKindChanged(this, EventArgs.Empty);
            };
            loop.SelectedIndexChanged += delegate { RefreshFields(); };
            browse.Click += delegate
            {
                using (var picker = new OpenFileDialog { Title = "Choose a video to loop", Filter = VideoSource.FileFilter,
                    CheckFileExists = true, Multiselect = false, RestoreDirectory = true })
                    if (picker.ShowDialog(FindForm()) == DialogResult.OK) path.Value = picker.FileName;
            };
            apply.Click += delegate { if (ApplyRequested != null) ApplyRequested(this, EventArgs.Empty); };
            RefreshFields();
        }

        internal void Restore(VideoSource saved)
        {
            if (saved == null) return;
            restoring = true;
            try
            {
                source.SelectedIndex = saved.IsYouTube ? 1 : 0;
                if (saved.IsYouTube) link = saved.Input; else local = saved.Input;
                path.Value = saved.Input;
                loop.SelectedIndex = saved.Segment ? 1 : 0;
                if (saved.Segment) { from.Value = VideoSource.SecondsText(saved.StartSeconds); until.Value = VideoSource.SecondsText(saved.EndSeconds); }
            }
            finally { restoring = false; }
            RefreshFields();
        }
        private void RefreshFields()
        {
            bool youtube = source.SelectedIndex == 1, section = loop.SelectedIndex == 1;
            browse.Visible = !youtube;
            path.Cue = youtube ? "Paste a YouTube video link" : "Choose a local video file";
            from.Enabled = until.Enabled = inLabel.Enabled = outLabel.Enabled = section;
            message.Text = youtube ? "Plays muted in the official YouTube embed. Internet and an embeddable video are required."
                : "Plays muted on this PC. The file is not uploaded. Preview or start streaming to apply.";
            PerformLayout();
        }
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (apply == null || message == null || ClientSize.Width < 8) return;
            int gap = ConsoleStyle.Px(8), h = ConsoleStyle.Px(35), label = ConsoleStyle.Px(20);
            int w = ClientSize.Width - gap, y = AutoScrollPosition.Y;
            int srcW = (w - gap) / 2, half = (w - 3 * gap) / 4;
            sourceLabel.SetBounds(0, y, srcW, label); loopLabel.SetBounds(srcW + gap, y, w - srcW - gap, label); y += label + gap;
            source.SetBounds(0, y, srcW, h); loop.SetBounds(srcW + gap, y, w - srcW - gap, h); y += h + gap;
            int pickW = source.SelectedIndex == 1 ? 0 : Math.Min(ConsoleStyle.Px(145), w / 3);
            path.SetBounds(0, y, w - (pickW == 0 ? 0 : pickW + gap), h);
            browse.SetBounds(w - pickW, y, pickW, h); y += h + gap;
            inLabel.SetBounds(0, y, half, label); outLabel.SetBounds(half + gap, y, half, label); y += label + gap;
            from.SetBounds(0, y, half, h); until.SetBounds(half + gap, y, half, h);
            apply.SetBounds(srcW + gap, y, w - srcW - gap, h); y += h + gap;
            message.SetBounds(0, y, w, Math.Max(ConsoleStyle.Px(42), message.Measure(w)));
        }
    }
}
