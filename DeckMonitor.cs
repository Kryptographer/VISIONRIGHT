using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Visionright
{
    // A real desktop window, independent of the studio's visibility. The studio owns the frame.
    internal sealed class DeckMonitor : Form
    {
        private readonly Func<Image> frame;
        private readonly Func<StandaloneDisplay> resolveTarget;
        private readonly Action<int> press;
        private readonly Action<string> lost;

        internal DeckMonitor(Func<Image> frame, Func<StandaloneDisplay> resolveTarget, Action<int> press, Action<string> lost)
        {
            this.frame = frame;
            this.resolveTarget = resolveTarget;
            this.press = press;
            this.lost = lost;
            Text = "Visionright Deck";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            BackColor = Color.Black;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        internal StandaloneDisplay PlaceOnTarget()
        {
            StandaloneDisplay target = resolveTarget();
            if (target == null) throw new IOException("The Deck display is no longer an extended, non-primary 1280x480 MttVDD monitor.");
            if (Bounds != target.Bounds) Bounds = target.Bounds;
            if (!Visible) Show();
            if (RectangleToScreen(ClientRectangle) != target.Bounds)
                throw new IOException("Windows could not place the Deck window on the verified display.");
            return target;
        }

        protected override void WndProc(ref Message m)
        {
            // Handle clicks without making the launcher the user's active application.
            if (m.Msg == 0x0021) { m.Result = new IntPtr(3); return; } // WM_MOUSEACTIVATE / MA_NOACTIVATE
            base.WndProc(ref m);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Image image = frame();
            if (image != null) e.Graphics.DrawImage(image, ClientRectangle);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            int slot = LinkDeck.Hit(ClientRectangle, e.Location);
            if (slot < 0) return;
            // A topology change can move this window before the studio receives its display notification.
            try
            {
                StandaloneDisplay target = resolveTarget();
                if (target == null || RectangleToScreen(ClientRectangle) != target.Bounds)
                    throw new IOException("The Deck display changed. Open the deck monitor again.");
            }
            catch (IOException error) { lost(error.Message); return; }
            press(slot);
        }
    }
}
