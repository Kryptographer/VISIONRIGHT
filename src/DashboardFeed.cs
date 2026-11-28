using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;

namespace Visionright
{
    // One sampler feeds the studio and the USB sender, even when the USB stream is stopped.
    internal sealed class DashboardFeed : IDisposable
    {
        private const double FailureGraceSeconds = 2;
        private readonly object gate = new object();
        private readonly AutoResetEvent wake = new AutoResetEvent(false);
        private readonly LiveData net = new LiveData();
        private Thread thread;
        private string layout, error, title = "";
        private LinkDeck deck;
        private LiveSettings network = LiveSettings.Default;
        private int rotation, theme, generation;
        private bool motion;
        private long revision;
        private bool closing;
        private Bitmap latest;

        internal void Configure(string next, int angle, int design, bool animate, string name, LinkDeck nextDeck, LiveSettings live = null)
        {
            name = TelemetryDashboard.CleanTitle(name);
            live = live ?? LiveSettings.Default;
            lock (gate)
            {
                if (closing || (deck == nextDeck && network.Same(live) && layout == next &&
                    (next == null || (rotation == angle && theme == design && motion == animate && title == name)))) return;
                deck = nextDeck;
                network = live;
                net.Configure(live);
                layout = next; rotation = angle; theme = design; motion = animate; title = name; generation++; error = null;
                if (latest != null) { latest.Dispose(); latest = null; }
                if (thread == null)
                {
                    thread = new Thread(Run) { IsBackground = true, Name = "Visionright local telemetry" };
                    thread.Start();
                }
                wake.Set();
            }
        }

        // What the live sources are doing, for the studio's Live data note.
        internal string LiveStatus() { return net.Status(); }

        internal Bitmap Copy(string wanted, int angle, ref long seen, LinkDeck wantedDeck = null)
        {
            lock (gate)
            {
                if (wantedDeck != deck || wanted != layout || rotation != angle) return null;
                if (error != null) throw new IOException("Telemetry unavailable: " + error);
                if (latest == null || revision == seen) return null;
                seen = revision;
                return latest.Clone(new Rectangle(Point.Empty, latest.Size), PixelFormat.Format24bppRgb);
            }
        }

        private void Run()
        {
            TelemetryDashboard sampler = null;
            Stopwatch failing = null;
            int failingVersion = -1;
            try
            {
                while (true)
                {
                    string current, name; int angle, version, design; bool animate;
                    LinkDeck currentDeck;
                    lock (gate)
                    {
                        if (closing) return;
                        current = layout; currentDeck = deck; angle = rotation; version = generation; design = theme; animate = motion; name = title;
                    }
                    if (current == null && currentDeck == null)
                    {
                        if (sampler != null) { sampler.Dispose(); sampler = null; }
                        wake.WaitOne(); continue;
                    }
                    Bitmap frame = null;
                    try
                    {
                        if (sampler == null) sampler = new TelemetryDashboard();
                        net.Want(currentDeck != null ? TelemetryDashboard.DeckNeeds(currentDeck) : TelemetryDashboard.NeedsOf(current, design));
                        LiveSnapshot snapshot = net.Current;
                        if (currentDeck != null) frame = currentDeck.Render(sampler.DeckReadings(snapshot), TelemetryDashboard.DeckCaptions(snapshot), snapshot);
                        else
                        {
                            Size size = DesktopCapture.Canvas(angle);
                            frame = new Bitmap(size.Width, size.Height, PixelFormat.Format24bppRgb);
                            using (Graphics g = Graphics.FromImage(frame)) sampler.Draw(g, size, current, design, animate, name, snapshot);
                            FrameRenderer.Rotate(frame, angle);
                        }
                        lock (gate)
                        {
                            if (version == generation && !closing)
                            {
                                if (latest != null) latest.Dispose();
                                latest = frame; frame = null; revision++; error = null;
                            }
                        }
                        failing = null;
                    }
                    catch (Exception ex)
                    {
                        // Keep streaming the last good frame through a one-off drawing failure; report only a persistent one.
                        if (failing == null || failingVersion != version) { failing = Stopwatch.StartNew(); failingVersion = version; }
                        if (failing.Elapsed.TotalSeconds >= FailureGraceSeconds)
                            lock (gate) { if (version == generation) error = ex.Message; }
                    }
                    finally { if (frame != null) frame.Dispose(); }
                    wake.WaitOne(animate ? 100 : 1000);
                }
            }
            finally { if (sampler != null) sampler.Dispose(); }
        }

        public void Dispose()
        {
            lock (gate) { closing = true; wake.Set(); }
            if (thread != null) thread.Join();
            net.Dispose();
            if (latest != null) latest.Dispose();
            wake.Dispose();
        }
    }
}
