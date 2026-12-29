using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Visionright
{
    // The studio window: brand rail, mode tabs and the live 8:3 output on the left, settings pane on the right and
    // actions in the footer. Layout is manual and DPI-aware (ConsoleStyle.Scale) so every control sits on one HUD grid.
    internal sealed class MainForm : Form
    {
        private const int HotkeyId = 0x5154;
        private const int KeepAliveMilliseconds = 1000;
        private const int RailWidth = 64, TopBar = 64, PaneWidth = 400, Footer = 72, Gutter = 28, SideColumn = 260;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr window, int id);
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr window);
        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr icon);
        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint period);
        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint period);

        private static readonly string[] SetupSteps = { "Check driver", "Find display", "Extend desktop", "Stream to panel" };
        private static readonly string[] SetupDetails =
        {
            "Use a separately installed MttVDD driver",
            "1280 \u00D7 480 virtual output comes online",
            "Windows places it beside your monitors",
            "Visionright mirrors it to the Trofeo Vision"
        };

        private static readonly CaptureMode[] Modes = { CaptureMode.Zone, CaptureMode.FollowPointer, CaptureMode.Fill, CaptureMode.Fit,
            CaptureMode.Standalone, CaptureMode.Telemetry, CaptureMode.Video, CaptureMode.Deck };
        private readonly ModeNav nav;
        private readonly CaptureMode[] availableModes;
        private readonly DeckEditor deckEditor = new DeckEditor();
        private LinkDeck shownDeck;
        private readonly ActionButton deckMonitorButton = new ActionButton("Open deck monitor", ActionKind.Secondary);
        private DeckMonitor deckMonitor;
        private bool deckMonitorRequested, deckMonitorAttempted;
        private string deckDirections;
        private readonly VideoEditor videoEditor = new VideoEditor();
        private readonly VideoPlayer video;
        private VideoSource savedVideo, playingVideo;
        private int videoFps;
        private VideoFraming picture = VideoFraming.Default;
        private bool updatingPicture;
        private readonly DashboardEditor dashboardEditor = new DashboardEditor();
        private readonly DashboardFeed dashboard = new DashboardFeed();
        private long dashboardSeen = -1;
        private readonly Heading outputHeading = new Heading("01", "Output preview");
        private readonly DeviceStage stage = new DeviceStage();
        private readonly Heading contextHeading = new Heading("02", "Panel area");
        private readonly ActionButton outlineButton = new ActionButton("Show red outline", ActionKind.Secondary)
            { AccessibleDescription = "Show or hide the capture boundary on your desktop." };
        private readonly ZoneMap map = new ZoneMap();
        private readonly Caption positionCaption = new Caption("Position");
        private readonly Stepper zoneX = new Stepper("Panel area left edge", 0, 32767) { Prefix = "X" };
        private readonly Stepper zoneY = new Stepper("Panel area top edge", 0, 32767) { Prefix = "Y" };
        private readonly Caption placeCaption = new Caption("Quick place");
        private readonly PlaceButton[] places =
        {
            new PlaceButton(ContentAlignment.TopLeft, "Top left"),
            new PlaceButton(ContentAlignment.TopRight, "Top right"),
            new PlaceButton(ContentAlignment.MiddleCenter, "Center"),
            new PlaceButton(ContentAlignment.BottomLeft, "Bottom left"),
            new PlaceButton(ContentAlignment.BottomRight, "Bottom right")
        };
        private readonly ActionButton snap = new ActionButton("Move a window here", ActionKind.Secondary) { HasChevron = true };
        private readonly Note hint = new Note { TextSize = 12 };
        private readonly Note modeNote = new Note();
        private readonly Note setupNote = new Note { Family = ConsoleStyle.Display, TextSize = 16, Strong = true };
        private readonly Note setupInfo = new Note { TextSize = 12 };
        private readonly Checklist checklist = new Checklist();
        private readonly Pane pane = new Pane { LeftRule = true, AutoScroll = true };
        private readonly Heading sourceHeading = new Heading("03", "Source");
        private readonly Caption fitCaption = new Caption("Frame video"), sizeCaption = new Caption("Zoom");
        private readonly Segmented fitMode = new Segmented("Video framing", "Fit", "Fill", "Stretch");
        private readonly Slider clipZoom = new Slider("Local video zoom", 50, 250) { Suffix = "%" };
        private readonly Slider embedSize = new Slider("YouTube player size", 50, 100) { Suffix = "%" };
        private readonly ActionButton resetFrame = new ActionButton("Reset framing", ActionKind.Secondary);
        private readonly Note frameHelp = new Note { TextSize = 12 };
        private readonly Caption monitorCaption = new Caption("Monitor");
        private readonly Picker monitor = new Picker("Monitor");
        private readonly Caption areaCaption = new Caption("Capture area");
        private readonly Segmented area = new Segmented("Capture area", "1:1", "1.5\u00D7", "2\u00D7", "3\u00D7");
        private readonly Heading signalHeading = new Heading("04", "Signal");
        private readonly Caption fpsCaption = new Caption("Frame rate");
        private readonly Slider fps = new Slider("Frame rate", 1, 30) { Suffix = "FPS" };
        private readonly Caption rotationCaption = new Caption("Panel rotation");
        private readonly Segmented rotation = new Segmented("Panel rotation", "0\u00B0", "90\u00B0", "180\u00B0", "270\u00B0");
        private readonly Caption qualityCaption = new Caption("Image quality");
        private readonly Segmented quality = new Segmented("Image quality", "Sharp", "Balanced", "Smooth");
        private readonly Heading overlayHeading = new Heading("05", "Overlay");
        private readonly Toggle cursor = new Toggle("Show cursor");
        private readonly Toggle outline = new Toggle("Outline on desktop");
        private readonly StatusLine status = new StatusLine();
        private readonly ActionButton hide = new ActionButton("Hide to tray", ActionKind.Ghost);
        private readonly ActionButton stop = new ActionButton("Stop", ActionKind.Secondary);
        private readonly ActionButton start = new ActionButton("Start streaming", ActionKind.Primary);
        private readonly ActionButton usbScreen = new ActionButton("Choose USB screen", ActionKind.Secondary) { HasChevron = true };
        private readonly ZoneOutline outlineWindow = new ZoneOutline();
        private readonly ContextMenuStrip snapMenu = new ContextMenuStrip();
        private readonly ContextMenuStrip screenMenu = new ContextMenuStrip();
        private readonly ContextMenuStrip trayMenu = new ContextMenuStrip();
        private readonly ToolStripMenuItem trayStart, trayStop;
        private readonly BackgroundWorker worker = new BackgroundWorker { WorkerSupportsCancellation = true };
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 250 };
        private readonly System.Windows.Forms.Timer releaseTimer = new System.Windows.Forms.Timer { Interval = 750 };
        private readonly NotifyIcon tray = new NotifyIcon();
        private readonly object frameLock = new object();
        private readonly Stopwatch rateClock = new Stopwatch();
        private readonly bool autoStart, smoke;
        private readonly PanelDevice secondaryPanel;
        private readonly Action openPrimary;
        private readonly string statusPath;
        private string primaryPanelId;
        private PanelDevice openPanel;
        private MainForm secondStudio;
        private readonly Icon brandIcon;
        private readonly IntPtr brandHandle;

        private Bitmap pendingPreview;
        private Rectangle streamedRegion, contextBox;
        private CaptureOptions active, persisted, baseline;
        private StandaloneDisplay standaloneTarget;
        private string standaloneKey = "", setupProgress = "", setupError;
        private string ownedTarget = "";
        private int setupStep;
        private long captured, frames, bytes, ratedCaptured, ratedFrames, ratedBytes;
        private double ratedSeconds;
        private double customScale = 1;
        private string rates = "", readout = "", telemetry = "", notice, idleMessage = "Ready. Press Start streaming.";
        private DateTime noticeUntil;
        private Stopwatch smokeClock;
        private int smokeStep, statusTicks;
        private volatile bool previewWanted;
        private bool provisioning, ownsDisplay, startWhenReady, restartPending, resumeOnUnlock, closing, failed, resourcesDisposed,
            loading, syncing, settingsDirty, outlineReady, hotkeyRegistered, smokeFinished, ready, trayHinted;
        private CaptureMode lastMode;
        internal int ExitCode { get; private set; }
        internal static readonly string StatusPath = Path.Combine(SettingsStore.Folder, "status.txt");

        internal MainForm(bool autoStart, bool smoke) : this(autoStart, smoke, false) { }

        internal MainForm(bool autoStart, bool smoke, bool openTelemetry, PanelDevice panel = null, Action openPrimary = null)
        {
            this.autoStart = autoStart;
            this.smoke = smoke;
            this.openPrimary = openPrimary;
            secondaryPanel = panel;
            deckMonitorAttempted = panel != null;
            if (!smoke && panel == null) primaryPanelId = SettingsStore.LoadPrimaryPanel();
            CaptureOptions options = smoke ? SettingsStore.Defaults() : SettingsStore.Load(panel);
            statusPath = panel == null ? StatusPath : Path.Combine(SettingsStore.PanelFolder(panel), "status.txt");
            video = new VideoPlayer(SettingsStore.PanelFolder(panel), SettingsStore.Folder);
            availableModes = panel == null ? Modes : Array.FindAll(Modes, mode => mode != CaptureMode.Standalone);
            nav = panel == null ? new ModeNav("Panel area", "Follow", "Fill", "Fit", "Standalone", "Telemetry", "Video", "Deck") :
                new ModeNav("Panel area", "Follow", "Fill", "Fit", "Telemetry", "Video", "Deck");
            using (Graphics screen = Graphics.FromHwnd(IntPtr.Zero)) ConsoleStyle.Scale = screen.DpiX / 96f;
            Text = PanelTitle();
            AutoScaleMode = AutoScaleMode.None;
            BackColor = ConsoleStyle.Shell;
            ForeColor = ConsoleStyle.Text;
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            SetStyle(ControlStyles.ResizeRedraw, true);

            using (var mark = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(mark))
                {
                    g.Clear(Color.Transparent);
                    ConsoleStyle.Mark(g, new Rectangle(0, 0, 32, 32));
                }
                brandHandle = mark.GetHicon();
            }
            brandIcon = Icon.FromHandle(brandHandle);
            Icon = brandIcon;

            Rectangle work = Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
            MinimumSize = new Size(Math.Min(Px(1120), work.Width), Math.Min(Px(720), work.Height));
            ClientSize = new Size(Math.Min(Px(1280), work.Width - Px(40)), Math.Min(Px(980), work.Height - Px(40)));

            pane.BackColor = ConsoleStyle.Surface;
            pane.Controls.AddRange(new Control[] { sourceHeading, monitorCaption, monitor, areaCaption, area, signalHeading,
                fpsCaption, fps, rotationCaption, rotation, qualityCaption, quality, overlayHeading, cursor, outline,
                fitCaption, fitMode, sizeCaption, clipZoom, embedSize, resetFrame, frameHelp, deckEditor });
            Controls.AddRange(new Control[] { usbScreen, nav, outputHeading, stage, contextHeading, outlineButton, deckMonitorButton, map, dashboardEditor, videoEditor, positionCaption, zoneX, zoneY, placeCaption });
            Controls.AddRange(places);
            Controls.AddRange(new Control[] { snap, hint, modeNote, checklist, setupNote, setupInfo, pane, status, hide, stop, start });
            outputHeading.Note = "1280 \u00D7 480 \u00B7 8:3";
            checklist.SetSteps(SetupSteps, SetupDetails);

            nav.SelectedIndexChanged += delegate { ModeChanged(); };
            deckEditor.Changed += delegate { OptionsChanged(); };
            deckMonitorButton.Click += delegate {
                if (deckMonitorRequested) { CloseDeckMonitor(); ReleaseStandalone(); }
                else RequestDeckMonitor(true);
                OptionsChanged();
                LayoutStudio();
            };
            deckEditor.OpenRequested += delegate(Uri link) {
                if (CurrentMode != CaptureMode.Deck) return;
                try { using (Process.Start(new ProcessStartInfo(link.AbsoluteUri) { UseShellExecute = true, Verb = "open" })) { } }
                catch (Win32Exception error) { Notify("Cannot open the default browser: " + error.Message); }
                catch (InvalidOperationException error) { Notify("Cannot open the default browser: " + error.Message); }
            };
            stage.MouseClick += delegate(object sender, MouseEventArgs e) {
                if (e.Button == MouseButtons.Left && CurrentMode == CaptureMode.Deck)
                    deckEditor.Press(LinkDeck.Hit(stage.ScreenArea(), e.Location));
            };
            dashboardEditor.Changed += delegate { OptionsChanged(); };
            videoEditor.ApplyRequested += delegate { OpenVideo(true); };
            videoEditor.SourceKindChanged += delegate { if (ready && !loading) LayoutPane(); };
            video.ClosedOrFailed += VideoEnded;
            video.Hint += delegate(string text) { videoEditor.Message(text); Notify(text); };
            fitMode.SelectedIndexChanged += delegate { if (!updatingPicture) { picture.Mode = (VideoFit)fitMode.SelectedIndex; PictureChanged(); } };
            clipZoom.ValueChanged += delegate { if (!updatingPicture) { picture.Zoom = clipZoom.Value; PictureChanged(); } };
            embedSize.ValueChanged += delegate { if (!updatingPicture) { picture.YouTubeSize = embedSize.Value; PictureChanged(); } };
            video.Repositioned += delegate(int x, int y) { picture.X = x; picture.Y = y; SavePicture(); };
            resetFrame.Click += delegate {
                if (PictureForYouTube) picture.YouTubeSize = 100;
                else { picture.Mode = VideoFit.Fit; picture.Zoom = 100; picture.X = picture.Y = 50; }
                LoadPicture(); PictureChanged();
            };
            monitor.SelectedIndexChanged += delegate { OptionsChanged(); };
            area.SelectedIndexChanged += delegate { OptionsChanged(); };
            rotation.SelectedIndexChanged += delegate { OptionsChanged(); };
            quality.SelectedIndexChanged += delegate { OptionsChanged(); };
            fps.ValueChanged += delegate { OptionsChanged(); };
            cursor.CheckedChanged += delegate { OptionsChanged(); };
            outlineButton.Click += delegate { outline.Checked = !outline.Checked; };
            outline.CheckedChanged += delegate
            {
                outlineButton.AccessibleName = outlineButton.Text = outline.Checked ? "Hide red outline" : "Show red outline";
                OptionsChanged();
            };
            zoneX.ValueChanged += delegate { OptionsChanged(); };
            zoneY.ValueChanged += delegate { OptionsChanged(); };
            map.Edited += MapEdited;
            foreach (PlaceButton place in places)
            {
                PlaceButton button = place;
                button.Click += delegate { MoveZone(button.Place); };
            }
            snap.Click += delegate { ShowSnapMenu(); };
            start.Click += delegate { StartStreaming(); };
            stop.Click += delegate { StopClicked(); };
            hide.Click += delegate { HideToTray(); };
            worker.DoWork += Stream;
            worker.RunWorkerCompleted += StreamFinished;
            timer.Tick += Tick;
            releaseTimer.Tick += delegate
            {
                releaseTimer.Stop();
                if (!WantsIndependentDisplay) DetachNow(false);
            };
            FormClosing += WindowClosing;
            SystemEvents.SessionSwitch += SessionChanged;
            SystemEvents.DisplaySettingsChanged += DisplaysChanged;

            DarkMenuRenderer.Apply(snapMenu);
            DarkMenuRenderer.Apply(screenMenu);
            DarkMenuRenderer.Apply(trayMenu);
            snapMenu.ShowImageMargin = false;
            screenMenu.ShowImageMargin = false;
            screenMenu.ShowCheckMargin = true;
            UpdateScreenLabel();
            usbScreen.Click += delegate {
                ListPanels(screenMenu.Items);
                screenMenu.Show(usbScreen, new Point(0, usbScreen.Height));
            };
            trayMenu.ShowImageMargin = false;
            trayMenu.ShowCheckMargin = true;
            trayStart = (ToolStripMenuItem)trayMenu.Items.Add("Start streaming", null, delegate { StartStreaming(); });
            trayStop = (ToolStripMenuItem)trayMenu.Items.Add("Stop", null, delegate { StopClicked(); });
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Open studio", null, delegate { ShowStudio(); });
            if (panel == null && !smoke)
            {
                var panels = new ToolStripMenuItem("USB panels");
                trayMenu.Items.Add(panels);
                panels.DropDownOpening += delegate { ListPanels(panels.DropDownItems); };
                // Seed the submenu so Windows shows its arrow before the first refresh.
                panels.DropDownItems.Add("Find connected panels");
                var startup = new ToolStripMenuItem("Start at Windows sign-in");
                trayMenu.Items.Add(startup);
                trayMenu.Opening += delegate { RefreshStartup(startup, false); };
                startup.Click += delegate { RefreshStartup(startup, true); };
            }
            trayMenu.Items.Add(panel == null ? "Exit Visionright" : "Close second panel", null, delegate { RequestClose(); });
            tray.Icon = brandIcon;
            tray.Text = Text;
            tray.ContextMenuStrip = trayMenu;
            tray.MouseDoubleClick += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ShowStudio(); };
            tray.Visible = !smoke;

            stage.Image = ConsoleStyle.IdleFrame();
            if (openTelemetry) options.Mode = CaptureMode.Telemetry;
            ready = true;
            ApplyToControls(options);
            LayoutStudio();
            timer.Start();
        }

        private static int Px(float value) { return ConsoleStyle.Px(value); }

        private CaptureMode CurrentMode { get { return availableModes[Math.Max(0, nav.SelectedIndex)]; } }
        private double AreaScale { get { return area.SelectedIndex < 0 ? customScale : SettingsStore.Scales[area.SelectedIndex]; } }
        private bool PictureForYouTube { get { return playingVideo == null ? videoEditor.IsYouTube : playingVideo.IsYouTube; } }

        private void ApplyToControls(CaptureOptions options)
        {
            loading = true;
            try
            {
                baseline = options.Clone();
                standaloneKey = options.StandaloneKey ?? "";
                LoadMonitors(options.Monitor, options.MonitorKey, true);
                nav.SelectedIndex = Math.Max(0, Array.IndexOf(availableModes, options.Mode));
                deckEditor.SetDeck(options.Deck);
                savedVideo = options.Video;
                videoEditor.Restore(savedVideo);
                picture = options.Picture;
                LoadPicture();
                dashboardEditor.LoadLayout(options.DashboardLayout);
                dashboardEditor.Theme = options.DashboardTheme; dashboardEditor.Motion = options.DashboardMotion;
                dashboardEditor.TitleValue = options.DashboardTitle;
                dashboardEditor.LiveValue = options.Live;
                lastMode = CurrentMode;
                customScale = options.ZoneScale;
                area.SelectedIndex = Array.IndexOf(SettingsStore.Scales, customScale);
                fps.Value = options.FramesPerSecond;
                quality.SelectedIndex = Math.Max(0, Array.IndexOf(SettingsStore.Qualities, options.Quality));
                rotation.SelectedIndex = Math.Max(0, Array.IndexOf(SettingsStore.Rotations, options.Rotation));
                cursor.Checked = options.Cursor;
                outline.Checked = options.Outline;
                zoneX.Value = options.ZoneX;
                zoneY.Value = options.ZoneY;
            }
            finally { loading = false; }
            OptionsChanged();
            settingsDirty = false;
        }

        private void LoadMonitors(string preferred, string key, bool initial)
        {
            monitor.Clear();
            List<StandaloneDisplay> identities;
            try { identities = StandaloneDisplay.Query(false); }
            catch (IOException error) { idleMessage = error.Message; return; }
            foreach (Screen screen in Screen.AllScreens)
            {
                StandaloneDisplay identity = identities.Find(item => item.Source == screen.DeviceName);
                if (identity == null) continue;
                var choice = new MonitorChoice(screen, identity.Target);
                monitor.Add(choice);
                if (String.Equals(choice.Key, key, StringComparison.OrdinalIgnoreCase) ||
                    (smoke && String.IsNullOrEmpty(key) && choice.Name == preferred)) monitor.SelectedIndex = monitor.Count - 1;
            }
            // With no saved monitor yet, start on the primary one, shown in Source. A saved monitor that is
            // missing, or one that disappears later, is never replaced by another desktop.
            if (!initial || !String.IsNullOrEmpty(key) || monitor.SelectedIndex >= 0 || monitor.Count == 0) return;
            int pick = 0;
            for (int i = 0; i < monitor.Count; i++)
                if (((MonitorChoice)monitor[i]).Primary) { pick = i; break; }
            monitor.SelectedIndex = pick;
        }

        private Screen SelectedScreen()
        {
            var choice = monitor.SelectedItem as MonitorChoice;
            return choice == null ? null : Array.Find(Screen.AllScreens, item => item.DeviceName == choice.Name);
        }

        // Starts from the loaded settings so options the studio does not show (League layout) survive a save.
        private CaptureOptions ReadControls()
        {
            CaptureOptions options = baseline.Clone();
            var choice = monitor.SelectedItem as MonitorChoice;
            if (choice != null) { options.Monitor = choice.Name; options.MonitorKey = choice.Key; }
            else { options.Monitor = ""; options.MonitorKey = ""; }
            options.DashboardLayout = dashboardEditor.LayoutValue;
            options.DashboardTheme = dashboardEditor.Theme;
            options.DashboardMotion = dashboardEditor.Motion;
            options.DashboardTitle = dashboardEditor.TitleValue;
            options.Live = dashboardEditor.LiveValue;
            options.StandaloneKey = standaloneKey;
            options.Mode = CurrentMode;
            options.Video = savedVideo;
            options.Deck = deckEditor.Deck;
            options.Picture = picture;
            options.ZoneScale = AreaScale;
            options.ZoneX = zoneX.Value;
            options.ZoneY = zoneY.Value;
            options.FramesPerSecond = fps.Value;
            options.Quality = SettingsStore.Qualities[Math.Max(0, quality.SelectedIndex)];
            options.Rotation = SettingsStore.Rotations[Math.Max(0, rotation.SelectedIndex)];
            options.Cursor = cursor.Checked;
            options.Outline = outline.Checked;
            return options;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            outlineReady = true;
            OptionsChanged();
            if (smoke && autoStart) StartStreaming();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ConsoleStyle.TitleBar(Handle);
            try
            {
                float scale = GetDpiForWindow(Handle) / 96f;
                if (scale > 0 && Math.Abs(scale - ConsoleStyle.Scale) > 0.01f) Rescale(scale, Rectangle.Empty);
            }
            catch (EntryPointNotFoundException) { }
            hotkeyRegistered = secondaryPanel == null && RegisterHotKey(Handle, HotkeyId, 0x1 | 0x2 | 0x4000, (uint)Keys.P);
            UpdateHint();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (hotkeyRegistered) UnregisterHotKey(Handle, HotkeyId);
            hotkeyRegistered = false;
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312 && m.WParam.ToInt64() == HotkeyId)
            {
                IntPtr window = GetForegroundWindow();
                if (WindowSnapper.IsMovable(window)) SnapWindow(window);
                else Notify("Click the window you want on the panel, then press Ctrl+Alt+P.");
                return;
            }
            if (m.Msg == 0x02E0)
            {
                int left = Marshal.ReadInt32(m.LParam, 0), top = Marshal.ReadInt32(m.LParam, 4);
                var suggested = new Rectangle(left, top, Marshal.ReadInt32(m.LParam, 8) - left, Marshal.ReadInt32(m.LParam, 12) - top);
                Rescale((m.WParam.ToInt64() & 0xFFFF) / 96f, suggested);
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }

        // Per-monitor DPI: WinForms does not rescale this manually laid-out window, so every metric is re-derived.
        private void Rescale(float scale, Rectangle suggested)
        {
            if (scale <= 0) return;
            float ratio = scale / ConsoleStyle.Scale;
            ConsoleStyle.Scale = scale;
            Rectangle work = Screen.FromHandle(Handle).WorkingArea;
            MinimumSize = Size.Empty;
            if (suggested.Width > 0 && suggested.Height > 0) Bounds = suggested;
            else ClientSize = new Size(Math.Min((int)(ClientSize.Width * ratio), work.Width - Px(40)),
                Math.Min((int)(ClientSize.Height * ratio), work.Height - Px(40)));
            MinimumSize = new Size(Math.Min(Px(1120), work.Width), Math.Min(Px(720), work.Height));
            LayoutStudio();
            Invalidate(true);
        }

        private void UpdateHint()
        {
            hint.Text = "Drag inside to move. Drag an edge or corner to resize. " + (hotkeyRegistered
                ? "Ctrl+Alt+P moves the active window onto it."
                : secondaryPanel != null ? "Use Move a window here for this panel." :
                    "Ctrl+Alt+P is taken by another app; use Move a window here.");
            if (ready) LayoutContext(contextBox);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            ConsoleStyle.Prepare(g);
            g.Clear(ConsoleStyle.Shell);
            int width = ClientSize.Width, height = ClientSize.Height;
            int rail = Px(RailWidth), top = Px(TopBar), footerTop = height - Px(Footer), one = Math.Max(1, Px(1));
            using (var line = new SolidBrush(ConsoleStyle.Hairline))
            {
                g.FillRectangle(line, rail - one, 0, one, height);
                g.FillRectangle(line, rail, top - one, width - rail, one);
                g.FillRectangle(line, rail, footerTop, width - rail, one);
            }
            int mark = Px(28);
            ConsoleStyle.Mark(g, new Rectangle((rail - mark) / 2, (top - mark) / 2, mark, mark));

            Font small = ConsoleStyle.Font(ConsoleStyle.Display, 10);
            const string Signature = "VISIONRIGHT  /  V1";
            float signature = ConsoleStyle.TrackedWidth(g, Signature, small, 0.3f);
            int tickEnd = height - Px(28) - Px(18) - (int)signature - Px(28);
            using (var tick = new SolidBrush(ConsoleStyle.Edge))
                for (int y = top + Px(24), step = 0; y < tickEnd; y += Px(16), step++)
                {
                    int length = step % 4 == 0 ? Px(14) : Px(6);
                    g.FillRectangle(tick, rail - one - length, y, length, one);
                }
            GraphicsState state = g.Save();
            g.TranslateTransform(rail / 2f, height - Px(28));
            g.RotateTransform(-90);
            using (var red = new SolidBrush(ConsoleStyle.Accent)) g.FillRectangle(red, 0, -Px(3), Px(6), Px(6));
            ConsoleStyle.Label(g, Signature, small, ConsoleStyle.Dim, Px(18), 0, 0.3f);
            g.Restore(state);

            Font brand = ConsoleStyle.Font(ConsoleStyle.Display, 15);
            float x = rail + Px(Gutter), middle = top / 2f;
            x += ConsoleStyle.Label(g, "VISIONRIGHT", brand, ConsoleStyle.Text, x, middle, 0.24f) + Px(16);
            x += ConsoleStyle.Label(g, "/", brand, ConsoleStyle.Dim, x, middle, 0) + Px(16);
            ConsoleStyle.Label(g, "DISPLAY STUDIO", brand, ConsoleStyle.Muted, x, middle, 0.24f);
            const string Spec = "TROFEO VISION  \u00B7  1280 \u00D7 480";
            Font mono = ConsoleStyle.Font(ConsoleStyle.Mono, 11);
            float specWidth = ConsoleStyle.TrackedWidth(g, Spec, mono, 0.04f);
            if (usbScreen.Left - Px(16) - specWidth > x + Px(185))
                ConsoleStyle.Label(g, Spec, mono, ConsoleStyle.Dim, usbScreen.Left - Px(16) - specWidth, middle, 0.04f);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdatePreviewVisibility();
            if (ready) LayoutStudio();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdatePreviewVisibility();
        }

        private void UpdatePreviewVisibility()
        {
            bool wanted = Visible && WindowState != FormWindowState.Minimized;
            if (wanted == previewWanted) return;
            previewWanted = wanted;
            if (ready && !resourcesDisposed) ConfigureDashboard();
        }

        private void ConfigureDashboard()
        {
            bool needed = previewWanted || worker.IsBusy || deckMonitor != null;
            bool telemetryMode = needed && CurrentMode == CaptureMode.Telemetry;
            var liveDeck = needed && CurrentMode == CaptureMode.Deck && deckEditor.Deck.HasStats ? deckEditor.Deck : null;
            dashboard.Configure(telemetryMode ? dashboardEditor.LayoutValue : null,
                telemetryMode ? SettingsStore.Rotations[Math.Max(0, rotation.SelectedIndex)] : 0,
                dashboardEditor.Theme, telemetryMode && dashboardEditor.Motion, dashboardEditor.TitleValue, liveDeck, dashboardEditor.LiveValue);
        }

        protected override void OnMove(EventArgs e)
        {
            base.OnMove(e);
            if (ready && !resourcesDisposed) video.LayoutPreview();
        }

        private void ShowStudio()
        {
            if (closing) return;
            Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            outlineReady = true;
            RequestDeckMonitor(false);
            OptionsChanged();
            Activate();
        }

        internal void RunInTray(Action ready = null)
        {
            previewWanted = false;
            // A hidden handle receives session/shutdown messages and lets Exit close the form
            // even when it has never been shown. Application.Run(form) would show it on launch.
            if (!IsHandleCreated) CreateHandle();
            FormClosed += delegate { Application.ExitThread(); };
            if (autoStart) BeginInvoke((Action)StartStreaming);
            if (ready != null) BeginInvoke(ready);
            Application.Run();
        }

        private string PanelTitle()
        {
            if (secondaryPanel != null) return "Visionright - Panel 2 (" + secondaryPanel.Label + ")";
            return primaryPanelId == null ? "Visionright" : "Visionright - Panel 1 (" + primaryPanelId.Substring(0, 12) + ")";
        }

        private void AssignPrimary(PanelDevice panel)
        {
            SettingsStore.SavePrimaryPanel(panel);
            primaryPanelId = panel.Id;
            tray.Text = Text = PanelTitle();
            UpdateScreenLabel();
        }

        private void UpdateScreenLabel()
        {
            usbScreen.Text = secondaryPanel != null ? "USB screen: Panel 2" :
                primaryPanelId != null ? "USB screen: Panel 1" : "Choose USB screen";
            usbScreen.AccessibleName = usbScreen.Text;
            usbScreen.AccessibleDescription = "Select which Thermalright panel's content and settings to edit.";
        }

        private void PanelError(string message)
        {
            Notify(message);
            if (!Visible) tray.ShowBalloonTip(6000, Text, message, ToolTipIcon.Warning);
        }

        private void ListPanels(ToolStripItemCollection items)
        {
            while (items.Count > 0) items[0].Dispose();
            if (secondaryPanel != null)
            {
                AddPanelTargets(items, null);
                return;
            }
            List<PanelDevice> panels;
            try { panels = PanelDevice.Find(); }
            catch (IOException error) { items.Add(error.Message).Enabled = false; return; }
            AddPanelTargets(items, panels);
        }

        internal void AddPanelTargets(ToolStripItemCollection items, List<PanelDevice> panels)
        {
            if (secondaryPanel != null)
            {
                items.Add("Panel 1", null, delegate { if (openPrimary != null) openPrimary(); }).Enabled = openPrimary != null;
                ((ToolStripMenuItem)items.Add("Panel 2 (" + secondaryPanel.Label + ")", null, delegate { ShowStudio(); })).Checked = true;
                return;
            }
            if (panels.Count == 0) items.Add("No matching USB panels connected").Enabled = false;
            bool primaryPresent = panels.Exists(panel => panel.Id == primaryPanelId);
            foreach (var panel in panels)
            {
                if (panel.Id == primaryPanelId)
                    ((ToolStripMenuItem)items.Add("Panel 1 (" + panel.Label + ")", null, delegate { ShowStudio(); })).Checked = true;
                else if (openPanel != null && panel.Id == openPanel.Id)
                    items.Add("Panel 2 (" + panel.Label + ")", null, delegate { ShowSecondStudio(); });
                else
                {
                    if (!primaryPresent && !worker.IsBusy && !provisioning)
                        items.Add((primaryPanelId == null ? "Use as Panel 1 (" : "Reassign Panel 1 (") + panel.Label + ")",
                            null, delegate {
                                try { AssignPrimary(panel); ShowStudio(); }
                                catch (IOException error) { PanelError(error.Message); }
                                catch (UnauthorizedAccessException error) { PanelError(error.Message); }
                            });
                    if (primaryPanelId != null && openPanel == null)
                        items.Add("Open as Panel 2 (" + panel.Label + ")", null, delegate { OpenSecondStudio(panel); });
                }
            }
            if (primaryPanelId != null && !primaryPresent)
                ((ToolStripMenuItem)items.Add("Panel 1 (" + primaryPanelId.Substring(0, 12) + ") disconnected",
                    null, delegate { ShowStudio(); })).Checked = true;
            if (openPanel != null && !panels.Exists(panel => panel.Id == openPanel.Id))
                items.Add("Panel 2 (" + openPanel.Label + ") disconnected", null, delegate { ShowSecondStudio(); });
        }

        private void OpenSecondStudio(PanelDevice panel)
        {
            if (closing || openPanel != null || panel.Id == primaryPanelId || primaryPanelId == null) return;
            openPanel = panel;
            // WinForms and WebView2 keep their own STA and DPI state for each studio.
            var thread = new Thread(delegate()
            {
                string failure = null;
                try
                {
                    using (var studio = new MainForm(false, false, false, panel, delegate { Post(ShowStudio); }))
                        studio.RunInTray(delegate {
                            Post(delegate {
                                secondStudio = studio;
                                if (closing) studio.Post(studio.RequestClose);
                                else ShowSecondStudio();
                            });
                        });
                }
                catch (IOException error) { failure = error.Message; }
                catch (UnauthorizedAccessException error) { failure = error.Message; }
                finally
                {
                    Post(delegate {
                        secondStudio = null;
                        openPanel = null;
                        if (closing) Close();
                        else if (failure != null) PanelError("Could not open Panel 2: " + failure);
                    });
                }
            }) { IsBackground = true, Name = "Visionright second studio" };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        private void ShowSecondStudio()
        {
            if (secondStudio != null && !closing) secondStudio.Post(secondStudio.ShowStudio);
        }

        private void RequestClose()
        {
            closing = true;
            resumeOnUnlock = restartPending = startWhenReady = false;
            Close();
        }

        private void RefreshStartup(ToolStripMenuItem item, bool toggle)
        {
            try
            {
                if (toggle) LoginStartup.SetEnabled(!LoginStartup.IsEnabled());
                item.Checked = LoginStartup.IsEnabled();
                item.Enabled = true;
                item.Text = "Start at Windows sign-in";
            }
            catch (IOException error) { StartupError(item, error); }
            catch (UnauthorizedAccessException error) { StartupError(item, error); }
            catch (System.Security.SecurityException error) { StartupError(item, error); }
        }

        private void StartupError(ToolStripMenuItem item, Exception error)
        {
            item.Enabled = item.Checked = false;
            item.Text = "Start at Windows sign-in (unavailable)";
            string message = "Cannot access the sign-in setting: " + error.Message;
            Notify(message);
            tray.ShowBalloonTip(5000, "Visionright", message, ToolTipIcon.Warning);
        }

        private void HideToTray()
        {
            if (!worker.IsBusy) { outlineReady = false; outlineWindow.Hide(); }
            Hide();
            if (trayHinted) return;
            trayHinted = true;
            tray.ShowBalloonTip(4000, "Visionright", worker.IsBusy
                ? "Still streaming to the panel. Double-click the tray icon to reopen."
                : "Visionright is in the tray. Double-click the icon to reopen.", ToolTipIcon.None);
        }

        private void LayoutStudio()
        {
            if (!ready || ClientSize.Width <= 0 || ClientSize.Height <= 0) return;
            SuspendLayout();
            int width = ClientSize.Width, height = ClientSize.Height;
            int rail = Px(RailWidth), top = Px(TopBar), footerTop = height - Px(Footer), gutter = Px(Gutter), paneWidth = Px(PaneWidth);
            usbScreen.SetBounds(width - gutter - Px(211), (top - Px(38)) / 2, Px(211), Px(38));

            int buttonHeight = Px(44), buttonTop = footerTop + (Px(Footer) - buttonHeight) / 2, gap = Px(12);
            start.SetBounds(width - gutter - Px(196), buttonTop, Px(196), buttonHeight);
            stop.SetBounds(start.Left - gap - Px(112), buttonTop, Px(112), buttonHeight);
            hide.SetBounds(stop.Left - gap - Px(150), buttonTop, Px(150), buttonHeight);
            status.SetBounds(rail + gutter, footerTop + 1, Math.Max(0, hide.Left - Px(24) - rail - gutter), Px(Footer) - 1);

            pane.SetBounds(width - paneWidth, top, paneWidth, Math.Max(0, footerTop - top));
            LayoutPane();

            int left = rail + gutter, column = Math.Max(Px(240), width - paneWidth - gutter - left);
            int y = top + Px(22), bottom = footerTop - Px(22);
            nav.SetBounds(left, y, column, Px(46));
            y += Px(46) + Px(22);
            outputHeading.SetBounds(left, y, column, Px(28));
            y += Px(28) + Px(14);
            int ideal = (column - Px(28)) * 3 / 8 + Px(88);
            // The zone editor (with its hint), the dashboard builder or the setup checklist below the stage takes priority
            // over stage height.
            int contextNeed = Math.Max(Px(194) + hint.Measure(Px(SideColumn)), Px(240));
            if (CurrentMode == CaptureMode.Telemetry) contextNeed = Math.Max(contextNeed, dashboardEditor.ContentHeight(column));
            if (CurrentMode == CaptureMode.Deck) contextNeed = modeNote.Measure(column);
            int minimumStage = CurrentMode == CaptureMode.Video ? Px(288) : Px(160);
            int stageHeight = Math.Max(minimumStage, Math.Min(ideal, bottom - y - Px(62) - contextNeed));
            stage.SetBounds(left, y, column, stageHeight);
            video.LayoutPreview();
            y += stageHeight + Px(20);
            outlineButton.Visible = CurrentMode == CaptureMode.Zone;
            deckMonitorButton.Visible = CurrentMode == CaptureMode.Deck && secondaryPanel == null;
            Control contextAction = CurrentMode == CaptureMode.Deck && secondaryPanel == null ? deckMonitorButton : CurrentMode == CaptureMode.Zone ? outlineButton : null;
            int actionWidth = contextAction == null ? 0 : Px(180);
            contextHeading.SetBounds(left, y, column - (actionWidth == 0 ? 0 : actionWidth + gap), Px(28));
            if (contextAction != null) contextAction.SetBounds(left + column - actionWidth, y, actionWidth, Px(28));
            y += Px(28) + Px(14);
            contextBox = new Rectangle(left, y, column, Math.Max(0, bottom - y));
            LayoutContext(contextBox);
            ResumeLayout(false);
            Invalidate();
        }

        // The area under the second heading changes with the mode: the zone editor, a map with a note, or the
        // standalone setup checklist.
        private void LayoutContext(Rectangle box)
        {
            CaptureMode mode = CurrentMode;
            bool zone = mode == CaptureMode.Zone, standalone = mode == CaptureMode.Standalone, metrics = mode == CaptureMode.Telemetry;
            bool clip = mode == CaptureMode.Video, deck = mode == CaptureMode.Deck;
            contextHeading.Text = deck ? "Using the deck" : clip ? "Video player" : metrics ? "Dashboard builder" : zone ? "Panel area" : mode == CaptureMode.FollowPointer ? "Follow pointer" :
                mode == CaptureMode.Fill ? "Fill monitor" : mode == CaptureMode.Fit ? "Fit monitor" : "Independent screen";
            contextHeading.Note = deck ? (deckMonitor == null ? "Studio" : "Extended desktop") : clip ? "Muted / 1280 x 480" : metrics ? "Local sensors / 1 s refresh" : standalone ? "Automatic setup" : zone ? "Drag to move or resize" : "Live map";
            contextHeading.Invalidate();
            positionCaption.Visible = zoneX.Visible = zoneY.Visible = placeCaption.Visible = zone;
            foreach (PlaceButton place in places) place.Visible = zone;
            snap.Visible = zone || standalone;
            modeNote.Visible = !zone && !standalone && !metrics && !clip;
            checklist.Visible = setupNote.Visible = setupInfo.Visible = standalone;
            dashboardEditor.Visible = metrics;
            videoEditor.Visible = clip;
            stage.Cursor = deck ? Cursors.Hand : Cursors.Default;
            map.Visible = !standalone && !metrics && !clip && !deck;
            hint.Visible = false;
            if (box.Width <= 0 || box.Height <= 0) return;
            if (metrics) { dashboardEditor.Bounds = box; return; }
            if (clip) { videoEditor.Bounds = box; return; }
            if (deck) { modeNote.SetBounds(box.X, box.Y, box.Width, Math.Min(box.Height, modeNote.Measure(box.Width))); return; }

            int side = Px(SideColumn), gap = Px(24);
            int mapWidth = Math.Max(Px(160), box.Width - side - gap);
            int x = box.X + mapWidth + gap, y = box.Y;
            if (!standalone) map.SetBounds(box.X, box.Y, mapWidth, box.Height);
            if (zone)
            {
                positionCaption.SetBounds(x, y, side, Px(18));
                y += Px(24);
                int half = (side - Px(8)) / 2;
                zoneX.SetBounds(x, y, half, Px(36));
                zoneY.SetBounds(x + half + Px(8), y, side - half - Px(8), Px(36));
                y += Px(50);
                placeCaption.SetBounds(x, y, side, Px(18));
                y += Px(24);
                int spacing = Px(6), each = (side - spacing * (places.Length - 1)) / places.Length;
                for (int index = 0; index < places.Length; index++)
                {
                    int cell = index == places.Length - 1 ? side - index * (each + spacing) : each;
                    places[index].SetBounds(x + index * (each + spacing), y, cell, Px(32));
                }
                y += Px(46);
                snap.SetBounds(x, y, side, Px(38));
                y += Px(50);
                int room = box.Bottom - y, need = hint.Measure(side);
                hint.Visible = room >= need;
                hint.SetBounds(x, y, side, need);
            }
            else if (!standalone)
                modeNote.SetBounds(x, y, side, Math.Min(box.Height, modeNote.Measure(side)));
            else
            {
                int listWidth = Math.Min(Px(420), box.Width * 55 / 100), listHeight = Math.Min(box.Height, Px(240));
                checklist.SetBounds(box.X, box.Y, listWidth, listHeight);
                int infoLeft = box.X + listWidth + Px(40), infoWidth = Math.Max(Px(140), box.Right - infoLeft);
                int snapHeight = Px(38), snapTop = Math.Max(box.Y, box.Y + listHeight - snapHeight);
                int noteHeight = Math.Min(setupNote.Measure(infoWidth), Math.Max(0, snapTop - box.Y));
                setupNote.SetBounds(infoLeft, box.Y, infoWidth, noteHeight);
                int infoTop = box.Y + noteHeight + Px(12);
                setupInfo.SetBounds(infoLeft, infoTop, infoWidth, Math.Max(0, Math.Min(setupInfo.Measure(infoWidth), snapTop - Px(16) - infoTop)));
                snap.SetBounds(infoLeft, snapTop, Math.Min(infoWidth, Px(260)), snapHeight);
            }
        }

        private void Place(Control control, int x, ref int y, int width, int height, int after)
        {
            control.SetBounds(x, y, width, Px(height));
            y += Px(height) + Px(after);
        }

        private void LayoutPane()
        {
            int gutter = Px(Gutter), width = Math.Max(Px(200), pane.ClientSize.Width - gutter * 2);
            int y = Px(26) + pane.AutoScrollPosition.Y;
            bool clip = CurrentMode == CaptureMode.Video, deck = CurrentMode == CaptureMode.Deck, local = !PictureForYouTube;
            bool desktopControls = !clip && !deck;
            sourceHeading.Text = deck ? "Deck tiles" : clip ? "Picture" : "Source";
            deckEditor.Visible = deck;
            monitorCaption.Visible = monitor.Visible = areaCaption.Visible = area.Visible = desktopControls;
            rotationCaption.Visible = rotation.Visible = overlayHeading.Visible = cursor.Visible = outline.Visible = desktopControls;
            fitCaption.Visible = fitMode.Visible = clipZoom.Visible = clip && local;
            embedSize.Visible = clip && !local;
            sizeCaption.Visible = resetFrame.Visible = frameHelp.Visible = clip;
            Place(sourceHeading, gutter, ref y, width, 28, 18);
            if (deck)
            {
                int height = deckEditor.ContentHeight(width);
                deckEditor.SetBounds(gutter, y, width, height);
                y += height + Px(18);
            }
            else if (clip)
            {
                if (local)
                {
                    Place(fitCaption, gutter, ref y, width, 18, 8);
                    Place(fitMode, gutter, ref y, width, 38, 16);
                }
                sizeCaption.Text = local ? "Zoom" : "YouTube player size";
                Place(sizeCaption, gutter, ref y, width, 18, 4);
                Place(local ? clipZoom : embedSize, gutter, ref y, width, 40, 8);
                Place(resetFrame, gutter, ref y, width, 34, 8);
                frameHelp.Text = local ? "Fit keeps the whole picture. Fill crops the edges. Stretch uses every pixel. Drag the picture in the preview to reposition it."
                    : "Resize the whole YouTube player. YouTube controls its video's aspect ratio and black bars.";
                Place(frameHelp, gutter, ref y, width, (int)Math.Ceiling(frameHelp.Measure(width) / ConsoleStyle.Scale), 22);
            }
            else if (desktopControls)
            {
                Place(monitorCaption, gutter, ref y, width, 18, 8);
                Place(monitor, gutter, ref y, width, 40, 20);
                Place(areaCaption, gutter, ref y, width, 18, 8);
                Place(area, gutter, ref y, width, 38, 34);
            }
            Place(signalHeading, gutter, ref y, width, 28, 18);
            Place(fpsCaption, gutter, ref y, width, 18, 4);
            Place(fps, gutter, ref y, width, 40, 16);
            if (desktopControls)
            {
                Place(rotationCaption, gutter, ref y, width, 18, 8);
                Place(rotation, gutter, ref y, width, 38, 20);
            }
            Place(qualityCaption, gutter, ref y, width, 18, 8);
            Place(quality, gutter, ref y, width, 38, 34);
            if (desktopControls)
            {
                Place(overlayHeading, gutter, ref y, width, 28, 14);
                Place(cursor, gutter, ref y, width, 36, 6);
                Place(outline, gutter, ref y, width, 36, 26);
            }
            pane.AutoScrollMinSize = new Size(0, y - pane.AutoScrollPosition.Y);
        }

        private void ModeChanged()
        {
            if (loading) return;
            CaptureMode mode = CurrentMode;
            bool continueIntoDeck = mode == CaptureMode.Deck && worker.IsBusy && !worker.CancellationPending;
            if (lastMode == CaptureMode.Deck && deckMonitorRequested && mode != CaptureMode.Deck)
            {
                CloseDeckMonitor();
                ReleaseStandalone();
            }
            if (lastMode == CaptureMode.Standalone && mode != CaptureMode.Standalone) ReleaseStandalone();
            if (mode == CaptureMode.Video || lastMode == CaptureMode.Video || mode == CaptureMode.Deck || lastMode == CaptureMode.Deck)
            {
                startWhenReady = restartPending = resumeOnUnlock = false;
                StopStreaming();
                Interlocked.Exchange(ref active, null);
                CloseVideo();
                idleMessage = mode == CaptureMode.Video ? "Choose a video, then preview it or start streaming." :
                    mode == CaptureMode.Deck ? "Press a tile here. Start streaming to show the grid on the panel." : "Ready. Press Start streaming.";
            }
            if (CaptureOptions.IsPanelSource(mode) || CaptureOptions.IsPanelSource(lastMode))
                ResetStage();
            lastMode = mode;
            if (mode == CaptureMode.Deck)
            {
                deckMonitorAttempted = secondaryPanel != null;
                RequestDeckMonitor(false);
            }
            OptionsChanged();
            LayoutStudio();
            if (mode == CaptureMode.Standalone && !smoke) EnsureStandalone(true);
            if (continueIntoDeck) StartStreaming();
        }

        private void ResetStage()
        {
            lock (frameLock)
            {
                if (pendingPreview != null) pendingPreview.Dispose();
                pendingPreview = null;
            }
            Image old = stage.Image;
            shownDeck = CurrentMode == CaptureMode.Deck ? deckEditor.Deck : null;
            stage.Image = shownDeck != null ? shownDeck.Render() : ConsoleStyle.IdleFrame();
            if (deckMonitor != null) deckMonitor.Invalidate();
            if (old != null) old.Dispose();
            dashboardSeen = -1;
        }

        private void CloseVideo()
        {
            playingVideo = null;
            video.Stop();
            if (ready && !closing && !resourcesDisposed) LayoutPane();
        }

        private void LoadPicture()
        {
            updatingPicture = true;
            try { fitMode.SelectedIndex = (int)picture.Mode; clipZoom.Value = picture.Zoom; embedSize.Value = picture.YouTubeSize; }
            finally { updatingPicture = false; }
        }
        private void PictureChanged()
        {
            if (loading || resourcesDisposed) return;
            video.SetFraming(picture);
            SavePicture();
        }
        private void SavePicture()
        {
            if (persisted != null) persisted.Picture = picture;
            if (!smoke) settingsDirty = true;
        }

        private void VideoEnded(string reason)
        {
            if (resourcesDisposed || CurrentMode != CaptureMode.Video || playingVideo == null) return;
            playingVideo = null;
            LayoutPane();
            Interlocked.Exchange(ref active, null);
            restartPending = resumeOnUnlock = false;
            StopStreaming(); ResetStage(); OptionsChanged();
            idleMessage = reason;
            videoEditor.Message(reason);
            Notify(reason);
        }

        private bool OpenVideo(bool apply)
        {
            if (closing || resourcesDisposed || CurrentMode != CaptureMode.Video) return false;
            VideoSource next;
            try
            {
                next = videoEditor.Draft();
                if (!next.IsYouTube && (new DriveInfo(Path.GetPathRoot(next.Location)).DriveType == DriveType.Network || !File.Exists(next.Location)))
                    throw new FormatException("This video is not available on a local drive. Choose the file again.");
            }
            catch (FormatException error) { videoEditor.Message(error.Message); Notify(error.Message); return false; }
            if (!apply && next.SameAs(playingVideo)) return true;
            if (worker.IsBusy)
            {
                restartPending = !worker.CancellationPending || restartPending;
                StopStreaming();
            }
            Interlocked.Exchange(ref active, null);
            playingVideo = next;
            ResetStage();
            try { video.Open(stage, next, fps.Value, picture); }
            catch (Exception error)
            {
                CloseVideo(); restartPending = false; StopStreaming(); OptionsChanged();
                idleMessage = "Cannot open video: " + error.Message; videoEditor.Message(idleMessage); Notify(idleMessage); return false;
            }
            if (playingVideo == null) return false;
            savedVideo = next; videoFps = fps.Value;
            LayoutPane();
            failed = false;
            videoEditor.Message(next.Segment ? "Muted section: " + VideoSource.SecondsText(next.StartSeconds) + " to " +
                VideoSource.SecondsText(next.EndSeconds) + " seconds. Changes take effect with Preview / apply."
                : "Muted whole-video loop. Choose Section to set loop points.");
            OptionsChanged();
            return true;
        }

        // Every signal setting applies live; the video source and markers are committed explicitly.
        private void OptionsChanged(Point? offset = null)
        {
            if (!ready || loading || syncing || resourcesDisposed) return;
            CaptureMode mode = CurrentMode;
            bool standalone = mode == CaptureMode.Standalone, zoneMode = mode == CaptureMode.Zone;
            bool metrics = mode == CaptureMode.Telemetry, clip = mode == CaptureMode.Video, deck = mode == CaptureMode.Deck;
            timer.Interval = metrics || clip ? 100 : 250;
            var angle = SettingsStore.Rotations[Math.Max(0, rotation.SelectedIndex)];
            Screen screen = SelectedScreen();
            standaloneTarget = null;
            if (standalone)
            {
                try
                {
                    standaloneTarget = StandaloneDisplay.Select(StandaloneDisplay.Find(), standaloneKey);
                    if (standaloneTarget != null)
                    {
                        standaloneKey = standaloneTarget.Target;
                        screen = DesktopCapture.FindScreen(standaloneTarget.Source);
                    }
                }
                catch (IOException) { standaloneTarget = null; screen = SelectedScreen(); }
            }
            if (standaloneTarget != null) setupStep = 3;
            else if (!provisioning && setupError == null) setupStep = 0;
            if (deck && deckMonitorRequested && !provisioning && !closing) SyncDeckMonitor();
            ConfigureDashboard();
            monitor.Enabled = monitorCaption.Enabled = !standalone && !CaptureOptions.IsPanelSource(mode);
            cursor.Enabled = !CaptureOptions.IsPanelSource(mode);
            if (CaptureOptions.IsPanelSource(mode))
            {
                persisted = ReadControls();
                CaptureOptions feed = persisted.Clone();
                if (deck)
                {
                    if (shownDeck != feed.Deck) ResetStage();
                    feed.DeckOnMonitor = deckMonitor != null;
                    if (feed.DeckOnMonitor) feed.Cursor = true;
                    modeNote.Text = setupError != null ? "Board only: the mouse cannot enter the USB panel. " + setupError : (feed.DeckOnMonitor
                        ? deckDirections + (worker.IsBusy ? "" : " Start streaming to show its pointer on the USB panel.")
                        : deckMonitorRequested ? "Preparing the Windows Deck display..."
                        : secondaryPanel != null ? "Board only: click tiles in the studio. The Windows Deck monitor is available on Panel 1."
                        : "Board only: click tiles in the studio. Open deck monitor to use your mouse on a prepared 1280 x 480 MttVDD display.");
                }
                if (clip || deck)
                {
                    feed.Rotation = 0;
                    if (clip && playingVideo != null && videoFps != fps.Value) { videoFps = fps.Value; video.SetFrameRate(videoFps); }
                }
                Interlocked.Exchange(ref active, clip && playingVideo == null ? null : feed);
                outlineWindow.Hide(); outline.Enabled = false;
                area.Enabled = areaCaption.Enabled = false;
                rotation.Enabled = rotationCaption.Enabled = metrics;
                monitorCaption.SetValue(deck ? "Link deck" : clip ? "Video player" : "Local sensors"); areaCaption.SetValue("1280 \u00D7 480");
                rotationCaption.SetValue(!metrics || angle % 180 == 0 ? "Landscape" : "Portrait");
                qualityCaption.SetValue("JPEG " + persisted.Quality);
                readout = deck ? (feed.DeckOnMonitor ? "DECK  /  WINDOWS MONITOR" : deckMonitorRequested ? "DECK  /  CONNECTING" : "DECK  /  BOARD ONLY")
                    : clip ? "VIDEO  /  MUTED" : "HARDWARE TELEMETRY";
                if (!smoke) settingsDirty = true;
                UpdateControls(); return;
            }
            if (screen == null && standalone) screen = Screen.PrimaryScreen; // Layout only; never used as the stream source.
            if (screen == null)
            {
                Interlocked.Exchange(ref active, null);
                if (worker.IsBusy) startWhenReady = restartPending = resumeOnUnlock = false;
                StopStreaming(); outlineWindow.Hide();
                readout = "SELECT A MONITOR";
                idleMessage = "Select a monitor in Source before streaming. No other desktop is substituted.";
                monitorCaption.SetValue("Selection required"); map.Visible = false;
                area.Enabled = snap.Enabled = outlineButton.Enabled = false;
                UpdateControls(); return;
            }

            Rectangle bounds = screen.Bounds;
            if (!standalone)
            {
                Size zone = DesktopCapture.ZoneSize(bounds.Size, DesktopCapture.Canvas(SettingsStore.Rotations[Math.Max(0, rotation.SelectedIndex)]),
                    AreaScale);
                syncing = true;
                try
                {
                    zoneX.Maximum = Math.Max(0, bounds.Width - zone.Width);
                    zoneY.Maximum = Math.Max(0, bounds.Height - zone.Height);
                    if (offset.HasValue)
                    {
                        zoneX.Value = offset.Value.X;
                        zoneY.Value = offset.Value.Y;
                    }
                }
                finally { syncing = false; }
            }
            persisted = ReadControls();
            CaptureOptions options = persisted.Clone();
            if (standalone)
            {
                options.Rotation = 0;
                options.ZoneScale = 1;
                if (standaloneTarget != null) options.Monitor = standaloneTarget.Source;
                else if (worker.IsBusy)
                {
                    // The screen vanished mid-stream (display change); resume as soon as it is back.
                    startWhenReady = true;
                    StopStreaming();
                }
            }
            Interlocked.Exchange(ref active, standalone && standaloneTarget == null ? null : options);

            Rectangle region = DesktopCapture.Region(options, bounds, System.Windows.Forms.Cursor.Position);
            Rectangle relative = region;
            relative.Offset(-bounds.X, -bounds.Y);
            string name = screen.DeviceName.Replace(@"\\.\", "");
            string detail = standalone ? "independent screen" : mode == CaptureMode.FollowPointer ? "follows pointer" :
                mode == CaptureMode.Fit ? "whole monitor, fitted" : mode == CaptureMode.Fill ? "whole monitor, cropped to 8:3" :
                region.Size == DesktopCapture.Canvas(options.Rotation) ? "1:1 native pixels" : "scaled to 1280 \u00D7 480";
            map.SetState(bounds, screen.WorkingArea, relative, DesktopCapture.Canvas(options.Rotation), zoneMode, name + "   " + bounds.Width + " \u00D7 " + bounds.Height,
                region.Width + " \u00D7 " + region.Height + "  \u00B7  " + detail);
            if (zoneMode && options.Outline && outlineReady) outlineWindow.ShowAround(region, bounds);
            else outlineWindow.Hide();
            readout = standalone && standaloneTarget == null ? "NO INDEPENDENT SCREEN" :
                (standalone ? "INDEPENDENT " : "") + name + "  \u00B7  " + region.Width + " \u00D7 " + region.Height;

            monitor.Enabled = monitorCaption.Enabled = !standalone;
            area.Enabled = areaCaption.Enabled = !standalone && (zoneMode || mode == CaptureMode.FollowPointer);
            rotation.Enabled = rotationCaption.Enabled = !standalone;
            outline.Enabled = zoneMode;
            outlineButton.Enabled = zoneMode;
            map.Visible = !standalone;
            zoneX.Enabled = zoneY.Enabled = positionCaption.Enabled = zoneMode;
            snap.Enabled = !standalone || standaloneTarget != null;
            monitorCaption.SetValue(standalone ? "Virtual" : "");
            areaCaption.SetValue(standalone ? FrameCodec.Width + " \u00D7 " + FrameCodec.Height :
                (area.Enabled && area.SelectedIndex == -1 ? "Custom  " : "") + region.Width + " \u00D7 " + region.Height);
            rotationCaption.SetValue(options.Rotation % 180 == 0 ? "Landscape" : "Portrait");
            qualityCaption.SetValue("JPEG " + options.Quality);
            modeNote.Text = mode == CaptureMode.FollowPointer
                ? "A 1280 \u00D7 480 window follows your pointer around the monitor, so whatever you point at appears on the panel. Capture area sets how much of the desktop it takes in."
                : mode == CaptureMode.Fill
                    ? "The whole monitor is scaled to fill the panel and cropped to 8:3, so there are no black bars."
                    : "The whole monitor is scaled to fit inside the panel with black bars, so nothing is cropped.";
            if (!smoke) settingsDirty = true;
            if (standalone && standaloneTarget != null && startWhenReady && !provisioning)
            {
                startWhenReady = false;
                StartStreaming();
            }
            UpdateControls();
        }

        private void MapEdited(Point offset, double? scale)
        {
            if (scale.HasValue)
            {
                customScale = scale.Value;
                syncing = true;
                try { area.SelectedIndex = Array.IndexOf(SettingsStore.Scales, customScale); }
                finally { syncing = false; }
            }
            OptionsChanged(offset);
        }

        private void MoveZone(ContentAlignment place)
        {
            Screen screen = SelectedScreen();
            CaptureOptions options = Volatile.Read(ref active);
            if (screen == null || options == null || CurrentMode != CaptureMode.Zone) return;
            Size zone = DesktopCapture.ZoneSize(screen.Bounds.Size, DesktopCapture.Canvas(options.Rotation), options.ZoneScale);
            OptionsChanged(DesktopCapture.Preset(screen.Bounds, screen.WorkingArea, zone, place));
        }

        private void ShowSnapMenu()
        {
            var old = new ToolStripItem[snapMenu.Items.Count];
            snapMenu.Items.CopyTo(old, 0);
            snapMenu.Items.Clear();
            foreach (ToolStripItem item in old) item.Dispose();
            foreach (WindowChoice window in WindowSnapper.List())
            {
                IntPtr handle = window.Handle;
                string title = window.Title.Length > 70 ? window.Title.Substring(0, 67) + "..." : window.Title;
                snapMenu.Items.Add(title.Replace("&", "&&"), null, delegate { SnapWindow(handle); });
            }
            if (snapMenu.Items.Count == 0) snapMenu.Items.Add("No movable windows found").Enabled = false;
            snapMenu.Show(snap, new Point(0, snap.Height));
        }

        private void SnapWindow(IntPtr handle)
        {
            if (CaptureOptions.IsPanelSource(CurrentMode)) { Notify("This mode has no desktop capture area."); return; }
            Screen screen = SelectedScreen();
            if (CurrentMode == CaptureMode.Standalone)
            {
                try
                {
                    StandaloneDisplay display = StandaloneDisplay.Select(StandaloneDisplay.Find(), standaloneKey);
                    if (display == null) { Notify("The independent screen is still being set up."); return; }
                    screen = DesktopCapture.FindScreen(display.Source);
                }
                catch (IOException error) { Notify(error.Message); return; }
            }
            else if (CurrentMode != CaptureMode.Zone) nav.SelectedIndex = (int)CaptureMode.Zone;
            CaptureOptions options = Volatile.Read(ref active);
            if (options == null || screen == null) { Notify("Select a display before moving a window."); return; }
            Rectangle target = DesktopCapture.Region(options, screen.Bounds, Point.Empty);
            string title = WindowSnapper.Title(handle);
            try
            {
                Rectangle result = WindowSnapper.Snap(handle, target);
                Notify(result == target
                    ? "Moved \"" + title + "\" onto the panel (" + target.Width + " \u00D7 " + target.Height + ")."
                    : "Moved \"" + title + "\"; the app limited itself to " + result.Width + " \u00D7 " + result.Height + ".");
            }
            catch (IOException error) { Notify("Could not move \"" + title + "\": " + error.Message); }
            catch (InvalidOperationException error) { Notify(error.Message); }
        }

        private void Notify(string text)
        {
            notice = text;
            noticeUntil = DateTime.UtcNow.AddSeconds(6);
            status.Message = text;
        }

        private void Post(Action action)
        {
            try { if (IsHandleCreated && !IsDisposed) BeginInvoke(action); }
            catch (InvalidOperationException) { }
        }

        // Capture fails on the secure desktop, so streaming pauses while Windows is locked and resumes on unlock.
        private void SessionChanged(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock)
                Post(delegate
                {
                    bool pendingDeck = CurrentMode == CaptureMode.Deck && (startWhenReady || restartPending);
                    if (resourcesDisposed || (!worker.IsBusy && playingVideo == null && !pendingDeck)) return;
                    resumeOnUnlock = pendingDeck || (worker.IsBusy && !worker.CancellationPending);
                    if (pendingDeck) startWhenReady = restartPending = false;
                    if (CurrentMode == CaptureMode.Video) { CloseVideo(); Interlocked.Exchange(ref active, null); ResetStage(); }
                    StopStreaming();
                    Notify(resumeOnUnlock ? "Paused while Windows is locked. Streaming resumes when you sign back in." :
                        "Video preview closed while Windows was locked.");
                });
            else if (e.Reason == SessionSwitchReason.SessionUnlock)
                Post(delegate
                {
                    if (resourcesDisposed || !resumeOnUnlock) return;
                    resumeOnUnlock = false;
                    StartStreaming();
                });
        }

        private void DisplaysChanged(object sender, EventArgs e)
        {
            CaptureOptions streaming = Volatile.Read(ref active);
            if (streaming != null && !CaptureOptions.IsPanelSource(streaming.Mode))
                Interlocked.CompareExchange(ref active, null, streaming);
            Post(delegate
            {
                if (resourcesDisposed) return;
                var choice = monitor.SelectedItem as MonitorChoice;
                loading = true;
                try { LoadMonitors(choice == null ? null : choice.Name, choice == null ? null : choice.Key, false); }
                finally { loading = false; }
                OptionsChanged();
                if (deckMonitor != null) LayoutStudio();
            });
        }

        // Attach a prepared virtual screen without elevating or changing driver packages.

        private bool WantsIndependentDisplay { get { return CurrentMode == CaptureMode.Standalone || (CurrentMode == CaptureMode.Deck && deckMonitorRequested); } }

        // Only called for user actions (including --start), never from settings restoration or display notifications.
        // A manual close or failed attempt lasts for this Deck visit, not just until the next preview refresh.
        private void RequestDeckMonitor(bool retry)
        {
            if (secondaryPanel != null || smoke || closing || resourcesDisposed || CurrentMode != CaptureMode.Deck || deckMonitorRequested ||
                (deckMonitorAttempted && !retry)) return;
            deckMonitorAttempted = deckMonitorRequested = true;
            EnsureStandalone(false);
        }

        private StandaloneDisplay DeckTarget()
        {
            if (closing || !deckMonitorRequested || CurrentMode != CaptureMode.Deck || String.IsNullOrEmpty(standaloneKey)) return null;
            return StandaloneDisplay.Select(StandaloneDisplay.Find(), standaloneKey);
        }

        private void SyncDeckMonitor()
        {
            StandaloneDisplay target;
            try
            {
                if (deckMonitor == null)
                {
                    deckMonitor = new DeckMonitor(() => stage.Image, DeckTarget, deckEditor.OpenLink, reason => {
                        DeckMonitorLost(reason); OptionsChanged(); LayoutStudio();
                    });
                    deckMonitor.FormClosed += delegate(object sender, FormClosedEventArgs e) {
                        if (sender != deckMonitor) return;
                        deckMonitor = null; deckMonitorRequested = false;
                        if (closing || resourcesDisposed) return;
                        ReleaseStandalone(); OptionsChanged(); LayoutStudio();
                    };
                }
                target = deckMonitor.PlaceOnTarget();
            }
            catch (IOException error) { DeckMonitorLost(error.Message); return; }
            try
            {
                var placement = DeckPlacement.Observe(DeckPlacement.Desktop(target.Source), target, out deckDirections);
                if (placement != null) baseline.DeckAnchor = placement;
            }
            catch (IOException error) { deckDirections = "Deck is open, but its shared edge could not be determined. " + error.Message; }
        }

        private void CloseDeckMonitor()
        {
            deckMonitorRequested = false;
            var window = deckMonitor;
            deckMonitor = null;
            if (window != null) window.Dispose();
        }

        private void DeckMonitorLost(string reason)
        {
            Interlocked.Exchange(ref active, null);
            restartPending = resumeOnUnlock = false;
            StopStreaming();
            CloseDeckMonitor();
            ReleaseStandalone();
            setupError = reason;
            Notify(reason);
        }

        private void EnsureStandalone(bool startAfter)
        {
            if (!WantsIndependentDisplay || resourcesDisposed) return;
            releaseTimer.Stop();
            if (startAfter) startWhenReady = true;
            if (provisioning) return;
            setupError = null;
            if (CurrentMode == CaptureMode.Standalone && standaloneTarget != null)
            {
                if (startWhenReady) { startWhenReady = false; StartStreaming(); }
                UpdateControls();
                return;
            }
            provisioning = true;
            setupStep = 0;
            setupProgress = "Preparing the 1280 \u00D7 480 independent screen...";
            status.Message = setupProgress;
            string key = standaloneKey;
            bool forDeck = CurrentMode == CaptureMode.Deck;
            DeckPlacement placement = baseline.DeckAnchor;
            var thread = new Thread(delegate()
            {
                StandaloneDisplay result = null;
                bool attached = false;
                Exception failure = null;
                try { result = VirtualScreen.Provision(key, forDeck, placement, delegate(string message) { Post(delegate { SetupProgress(message); }); }, out attached); }
                catch (Exception error) { failure = error; }
                Post(delegate { SetupFinished(result, failure, attached); });
            });
            thread.IsBackground = true;
            thread.Name = "Visionright setup";
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            UpdateControls();
        }

        private void SetupProgress(string message)
        {
            if (resourcesDisposed || !provisioning) return;
            setupProgress = message;
            int step = message.StartsWith("Starting the", StringComparison.Ordinal) ? 1 :
                message.StartsWith("Extending", StringComparison.Ordinal) ? 2 : 0;
            setupStep = Math.Max(setupStep, step);
            if (notice == null) status.Message = message;
            UpdateControls();
        }

        private void SetupFinished(StandaloneDisplay result, Exception error, bool attached)
        {
            if (resourcesDisposed) return;
            provisioning = false;
            bool startDeck = CurrentMode == CaptureMode.Deck && deckMonitorRequested && startWhenReady;
            if (startDeck) startWhenReady = false;
            if (error != null && WantsIndependentDisplay)
            {
                if (deckMonitorRequested) CloseDeckMonitor();
                setupError = error.Message;
                startWhenReady = false;
                if (CurrentMode == CaptureMode.Deck)
                {
                    idleMessage = "No mouse-accessible Deck monitor. Check Windows Display settings and retry, or choose Stream board only.";
                    Notify(idleMessage + " " + error.Message);
                    if (!Visible) tray.ShowBalloonTip(5000, "Visionright Deck", idleMessage, ToolTipIcon.Warning);
                }
                else
                {
                    idleMessage = "Independent screen setup paused. Press Start streaming to retry.";
                    Notify(error is OperationCanceledException ? error.Message : "Independent screen setup paused: " + error.Message);
                }
            }
            else if (result != null)
            {
                standaloneKey = result.Target;
                if (attached) { ownsDisplay = true; ownedTarget = result.Target; }
                setupStep = 3;
            }
            if (!WantsIndependentDisplay) DetachNow(true);
            if (closing) { DetachNow(true); Close(); return; }
            OptionsChanged();
            if (CurrentMode == CaptureMode.Deck) LayoutStudio();
            if (startDeck && deckMonitor != null) StartStreaming();
            UpdateControls();
        }

        private void ReleaseStandalone()
        {
            startWhenReady = false;
            setupError = null;
            if (ownsDisplay) { releaseTimer.Stop(); releaseTimer.Start(); }
        }

        // Removes the screen Visionright attached so no window is stranded on a desktop area nobody can see.
        private void DetachNow(bool quiet)
        {
            releaseTimer.Stop();
            if (!ownsDisplay || provisioning) return;
            try
            {
                if (!VirtualScreen.Detach(ownedTarget))
                {
                    if (!quiet) Notify("The attached display could not be identified or detached. No substitute was used.");
                    return;
                }
            }
            catch (IOException error)
            {
                if (!quiet) Notify("Could not remove the independent screen: " + error.Message);
                return;
            }
            ownsDisplay = false;
            ownedTarget = "";
            standaloneTarget = null;
            if (!quiet) Notify("Independent screen removed from the desktop.");
        }

        private void UpdateSetupText()
        {
            string note, info;
            if (provisioning)
            {
                note = "Setting up the independent screen";
                info = setupProgress + " No administrator access is used.";
            }
            else if (setupError != null)
            {
                note = "Setup paused";
                info = setupError.IndexOf("press Start", StringComparison.OrdinalIgnoreCase) >= 0 ? setupError : setupError + " Press Start streaming to retry.";
            }
            else if (standaloneTarget != null)
            {
                Rectangle bounds = standaloneTarget.Bounds;
                note = worker.IsBusy ? "Independent screen live" : "Independent screen ready";
                info = "Windows treats the panel as its own 1280 \u00D7 480 monitor at " + bounds.X + ", " + bounds.Y +
                    ". Drag windows onto it or use Move a window here." + (worker.IsBusy ? "" : " Press Start streaming to show it on the panel.");
            }
            else
            {
                note = "Independent screen offline";
                info = "Start streaming to use a prepared MttVDD 1280 \u00D7 480 output. Driver installation is handled separately by an administrator.";
            }
            setupNote.Text = note;
            setupInfo.Text = info;
            if (CurrentMode == CaptureMode.Standalone) LayoutContext(contextBox);
        }

        private void UpdateControls()
        {
            bool busy = worker.IsBusy;
            bool deck = CurrentMode == CaptureMode.Deck;
            deckMonitorButton.Text = deckMonitorButton.AccessibleName = deckMonitorRequested ? (provisioning ? "Cancel setup" : "Close deck monitor")
                : setupError != null ? "Retry deck monitor" : "Open deck monitor";
            start.Text = start.AccessibleName = trayStart.Text = deck && deckMonitorAttempted && !deckMonitorRequested ? "Stream board only" : "Start streaming";
            start.Enabled = !busy && (!provisioning || (deck && deckMonitorRequested && !startWhenReady)) &&
                (CaptureOptions.IsPanelSource(CurrentMode) || CurrentMode == CaptureMode.Standalone || monitor.SelectedItem != null);
            stop.Enabled = busy || startWhenReady || playingVideo != null;
            trayStart.Enabled = start.Enabled;
            trayStop.Enabled = stop.Enabled;
            UpdateSetupText();
            UpdateIndicator();
        }

        private void UpdateIndicator()
        {
            bool busy = worker.IsBusy, standalone = CurrentMode == CaptureMode.Standalone;
            long sent = Interlocked.Read(ref frames);
            bool waiting = standalone && standaloneTarget == null;
            string value = failed ? "ERROR" : provisioning ? "SETTING UP" : waiting && !busy ? (setupError != null ? "SETUP PAUSED" : "OFFLINE") :
                !busy ? "READY" : worker.CancellationPending ? "STOPPING" : sent > 0 ? "STREAMING" : "CONNECTING";
            bool live = value == "STREAMING";
            Color tone = live || failed || setupError != null ? ConsoleStyle.Accent : value == "READY" ? ConsoleStyle.Text : ConsoleStyle.Muted;
            status.SetState(value, tone);
            string overlay = !waiting ? null : provisioning ? "Setting up independent screen" :
                setupError != null ? "Setup paused" : "Independent screen offline";
            stage.SetState(value, live, readout, busy ? telemetry : "", overlay);
            bool working = provisioning || (busy && standalone && standaloneTarget != null && sent == 0);
            checklist.SetProgress(busy && !waiting && sent > 0 ? SetupSteps.Length : setupStep, setupError != null, working);
        }

        internal void StartStreaming()
        {
            if (resourcesDisposed || closing) return;
            if (CurrentMode == CaptureMode.Deck)
            {
                RequestDeckMonitor(false);
                if (deckMonitorRequested && provisioning)
                {
                    startWhenReady = true;
                    UpdateControls();
                    return;
                }
            }
            if (worker.IsBusy)
            {
                if (worker.CancellationPending) restartPending = true;
                return;
            }
            if (CurrentMode == CaptureMode.Standalone && standaloneTarget == null)
            {
                if (!smoke) EnsureStandalone(true);
                return;
            }
            PanelDevice panel;
            try
            {
                panel = PanelDevice.Select(PanelDevice.Find(), secondaryPanel == null ? primaryPanelId : secondaryPanel.Id);
                if (!smoke && primaryPanelId == null && secondaryPanel == null) AssignPrimary(panel);
            }
            catch (IOException error)
            {
                PanelError(error.Message + (primaryPanelId == null && secondaryPanel == null && !smoke ?
                    " Choose a USB screen in Display Studio or use USB panels in the tray menu." : ""));
                if (smoke) { Console.Error.WriteLine(error.Message); ExitCode = 1; failed = true; Close(); }
                return;
            }
            catch (UnauthorizedAccessException error) { PanelError(error.Message); return; }
            if (CurrentMode == CaptureMode.Video && !OpenVideo(false)) return;
            if (Volatile.Read(ref active) == null) return;
            captured = frames = bytes = ratedCaptured = ratedFrames = ratedBytes = 0;
            ratedSeconds = 0;
            failed = false;
            rateClock.Restart();
            if (smoke && smokeClock == null) smokeClock = Stopwatch.StartNew();
            rates = CurrentMode == CaptureMode.Video ? "Waiting for the muted player and the 1280 \u00D7 480 panel..." :
                "Connecting to the 1280 \u00D7 480 panel...";
            telemetry = "";
            notice = null;
            status.Message = rates;
            worker.RunWorkerAsync(panel);
            ConfigureDashboard();
            UpdateControls();
        }

        private void StopClicked()
        {
            startWhenReady = restartPending = resumeOnUnlock = false;
            StopStreaming();
            if (CurrentMode == CaptureMode.Video)
            {
                CloseVideo(); Interlocked.Exchange(ref active, null); ResetStage();
                videoEditor.Message("Playback stopped. Preview or start streaming to play again.");
                idleMessage = "Video stopped.";
            }
            UpdateControls();
        }

        private void StopStreaming()
        {
            if (!worker.IsBusy || worker.CancellationPending) return;
            worker.CancelAsync();
            status.Message = "Stopping after the current frame...";
        }

        // Unchanged frames are not re-encoded or re-sent; the sender repeats the last frame once a second so the
        // panel does not fall back to its built-in image (it does after roughly two seconds without frames).
        private void Stream(object sender, DoWorkEventArgs e)
        {
            timeBeginPeriod(1);
            try
            {
                using (var device = new HidDevice((PanelDevice)e.Argument))
                using (var renderer = new FrameRenderer())
                {
                    device.Identify();
                    using (var usb = new FrameSender(device.Write, KeepAliveMilliseconds))
                    {
                        var detector = new ChangeDetector();
                        var schedule = Stopwatch.StartNew();
                        var sincePreview = Stopwatch.StartNew();
                        int packetQuality = 0;
                        bool previewStale = false;
                        long seen = -1, videoRevision = -1;
                        CaptureOptions sentDeck = null;
                        double next = 0;
                        while (!worker.CancellationPending)
                        {
                            usb.ThrowIfFailed();
                            CaptureOptions options = Volatile.Read(ref active);
                            if (worker.CancellationPending || options == null) break;
                            if (CaptureOptions.IsPanelSource(options.Mode) && !options.DeckOnMonitor)
                            {
                                using (Bitmap tileFrame = options.Mode == CaptureMode.Deck && !options.Deck.HasStats ? (sentDeck == options ? null : options.Deck.Render()) :
                                    options.Mode == CaptureMode.Video ? video.Copy(ref videoRevision) :
                                    CopyTelemetryFrame(options, ref seen))
                                {
                                    if (tileFrame != null)
                                    {
                                        if (detector.Changed(tileFrame) || options.Quality != packetQuality)
                                        {
                                            byte[] packet = FrameCodec.Encode(tileFrame, options.Quality);
                                            if (worker.CancellationPending || !Object.ReferenceEquals(Volatile.Read(ref active), options))
                                            { detector.Reset(); continue; }
                                            usb.Post(packet);
                                        }
                                        packetQuality = options.Quality;
                                        if (options.Mode == CaptureMode.Deck) sentDeck = options;
                                        Interlocked.Increment(ref captured);
                                        lock (frameLock) streamedRegion = new Rectangle(Point.Empty, tileFrame.Size);
                                    }
                                }
                                Interlocked.Exchange(ref frames, usb.Frames);
                                Interlocked.Exchange(ref bytes, usb.Bytes);
                                int delay = Math.Max(33, 1000 / options.FramesPerSecond);
                                while (delay > 0 && !worker.CancellationPending)
                                {
                                    int slice = Math.Min(50, delay);
                                    Thread.Sleep(slice); delay -= slice;
                                    if (!Object.ReferenceEquals(Volatile.Read(ref active), options)) break;
                                }
                                next = schedule.Elapsed.TotalMilliseconds;
                                continue;
                            }
                            Bitmap frame = renderer.Render(options);
                            if (frame == null) { detector.Reset(); Thread.Sleep(33); continue; }
                            Interlocked.Increment(ref captured);
                            if (detector.Changed(frame) || options.Quality != packetQuality)
                            {
                                byte[] packet = FrameCodec.Encode(frame, options.Quality);
                                if (worker.CancellationPending || !Object.ReferenceEquals(Volatile.Read(ref active), options))
                                {
                                    detector.Reset(); continue;
                                }
                                usb.Post(packet);
                                packetQuality = options.Quality;
                                previewStale = true;
                            }
                            Interlocked.Exchange(ref frames, usb.Frames);
                            Interlocked.Exchange(ref bytes, usb.Bytes);
                            Bitmap copy = null;
                            if (previewStale && previewWanted && !options.DeckOnMonitor && sincePreview.ElapsedMilliseconds >= 200)
                            {
                                copy = new Bitmap(frame);
                                previewStale = false;
                                sincePreview.Restart();
                            }
                            lock (frameLock)
                            {
                                streamedRegion = renderer.LastRegion;
                                if (copy != null)
                                {
                                    if (pendingPreview != null) pendingPreview.Dispose();
                                    pendingPreview = copy;
                                }
                            }
                            next += 1000.0 / options.FramesPerSecond;
                            double now = schedule.Elapsed.TotalMilliseconds;
                            if (next < now - 100) next = now;
                            double wait;
                            while (!worker.CancellationPending && (wait = next - schedule.Elapsed.TotalMilliseconds) > 0)
                                Thread.Sleep((int)Math.Min(20, Math.Ceiling(wait)));
                        }
                    }
                    // Stop the keep-alive worker first so a queued desktop frame cannot follow this one.
                    using (var blank = new Bitmap(FrameCodec.Width, FrameCodec.Height, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                        device.Write(FrameCodec.Encode(blank, 65));
                }
            }
            finally { timeEndPeriod(1); }
        }

        private void UpdateFeedPreview()
        {
            if ((!previewWanted && deckMonitor == null) || (CurrentMode != CaptureMode.Telemetry && !(CurrentMode == CaptureMode.Deck && deckEditor.Deck.HasStats))) return;
            CaptureOptions opts = Volatile.Read(ref active);
            if (opts == null) return;
            try
            {
                Bitmap image = CopyTelemetryFrame(opts, ref dashboardSeen);
                if (image == null) return;
                Image old = stage.Image; stage.Image = image;
                if (deckMonitor != null) deckMonitor.Invalidate();
                if (old != null) old.Dispose();
            }
            catch (IOException error) { idleMessage = error.Message; }
        }

        private Bitmap CopyTelemetryFrame(CaptureOptions options, ref long seen)
        {
            return options.Mode == CaptureMode.Deck ? dashboard.Copy(null, 0, ref seen, options.Deck)
                : dashboard.Copy(options.DashboardLayout, options.Rotation, ref seen);
        }

        private void Tick(object sender, EventArgs e)
        {
            lock (frameLock)
            {
                if (pendingPreview != null)
                {
                    if (CaptureOptions.IsPanelSource(CurrentMode)) pendingPreview.Dispose();
                    else
                    {
                        Image old = stage.Image;
                        stage.Image = pendingPreview;
                        if (old != null) old.Dispose();
                    }
                    pendingPreview = null;
                }
            }
            UpdateFeedPreview();
            bool second = ++statusTicks % (1000 / timer.Interval) == 0, busy = worker.IsBusy;
            if (second && CurrentMode == CaptureMode.Telemetry && dashboardEditor.Visible) dashboardEditor.SetLiveStatus(dashboard.LiveStatus());
            if (second && busy) UpdateRates();
            if (notice != null && DateTime.UtcNow < noticeUntil) status.Message = notice;
            else
            {
                notice = null;
                if (busy) { if (!worker.CancellationPending && Interlocked.Read(ref captured) > 0) status.Message = rates; }
                else status.Message = provisioning ? setupProgress : idleMessage;
            }
            UpdateIndicator();
            if (second)
            {
                try { WriteStatus(busy ? (CurrentMode == CaptureMode.Video && Interlocked.Read(ref frames) == 0 ? "Connecting" : "Streaming") :
                    provisioning ? "SettingUp" : failed ? "Error" : "Stopped"); }
                catch (IOException error) { ReportStatusError(error); }
                catch (UnauthorizedAccessException error) { ReportStatusError(error); }
                if (settingsDirty) SaveSettings();
            }
            if (smoke) SmokeStep();
        }

        private void UpdateRates()
        {
            double seconds = rateClock.Elapsed.TotalSeconds;
            double span = Math.Max(0.001, seconds - ratedSeconds);
            long nowCaptured = Interlocked.Read(ref captured), nowFrames = Interlocked.Read(ref frames), nowBytes = Interlocked.Read(ref bytes);
            Rectangle region;
            lock (frameLock) region = streamedRegion;
            CaptureOptions options = Volatile.Read(ref active);
            if (options == null) return;
            bool native = region.Size == DesktopCapture.Canvas(options.Rotation);
            double capturedRate = (nowCaptured - ratedCaptured) / span, sentRate = (nowFrames - ratedFrames) / span,
                kilobytes = (nowBytes - ratedBytes) / 1000.0 / span;
            rates = String.Format("{0}{1} \u00D7 {2} {3}   \u00B7   {4:0.0} fps captured, {5:0.0} sent (unchanged frames skipped)   \u00B7   {6:0} KB/s",
                options.Mode == CaptureMode.Standalone ? "Independent screen   \u00B7   " : "", region.Width, region.Height,
                native ? "at 1:1" : "\u2192 1280 \u00D7 480", capturedRate, sentRate, kilobytes);
            telemetry = String.Format("{0:0.0} FPS  /  {1:0} KB/S", capturedRate, kilobytes);
            ratedCaptured = nowCaptured; ratedFrames = nowFrames; ratedBytes = nowBytes; ratedSeconds = seconds;
        }

        private void SaveSettings()
        {
            settingsDirty = false;
            if (persisted == null || smoke) return;
            try { SettingsStore.Save(persisted, secondaryPanel); }
            catch (IOException error) { Notify("Settings not saved: " + error.Message); }
            catch (UnauthorizedAccessException error) { Notify("Settings not saved: " + error.Message); }
        }

        // --gui-smoke switches every mirror mode and a rotation live while streaming, then closes.
        private void SmokeStep()
        {
            if (smokeClock == null || smokeFinished || failed) return;
            long elapsed = smokeClock.ElapsedMilliseconds;
            if (smokeStep < 4 && elapsed >= 700 * (smokeStep + 1))
            {
                smokeStep++;
                Console.WriteLine("GUI smoke: step " + smokeStep + " after captured=" + Interlocked.Read(ref captured) +
                    " sent=" + Interlocked.Read(ref frames));
                if (smokeStep <= 3) nav.SelectedIndex = smokeStep;
                else { nav.SelectedIndex = 0; rotation.SelectedIndex = 1; }
            }
            else if (smokeStep == 4 && elapsed >= 3600)
            {
                smokeFinished = true;
                Close();
            }
        }

        private void ReportStatusError(Exception error)
        {
            timer.Stop();
            StopStreaming();
            failed = true;
            ExitCode = 1;
            idleMessage = "Cannot write app status: " + error.Message;
            status.Message = idleMessage;
            if (smoke) Close();
            else if (Visible) MessageBox.Show(this, idleMessage, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            else tray.ShowBalloonTip(5000, "Visionright", idleMessage, ToolTipIcon.Error);
        }

        private void StreamFinished(object sender, RunWorkerCompletedEventArgs e)
        {
            rateClock.Stop();
            ConfigureDashboard();
            telemetry = "";
            if (e.Error != null)
            {
                failed = true;
                ExitCode = 1;
                restartPending = startWhenReady = false;
                idleMessage = "Stopped: " + e.Error.Message;
                notice = null;
                Console.Error.WriteLine("ERROR: " + e.Error.Message);
                if (!smoke && !closing)
                {
                    if (Visible) MessageBox.Show(this, idleMessage, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                    else tray.ShowBalloonTip(6000, "Visionright stopped", e.Error.Message, ToolTipIcon.Warning);
                }
            }
            else if (!failed && CurrentMode != CaptureMode.Video) idleMessage = "Stopped. The panel returns to its built-in image after a moment.";
            if (notice == null) status.Message = idleMessage;
            ResetStage();
            UpdateControls();
            if (closing || smoke) { Close(); return; }
            if (restartPending)
            {
                restartPending = false;
                StartStreaming();
            }
            else if (startWhenReady && !failed && CurrentMode == CaptureMode.Standalone && standaloneTarget == null) EnsureStandalone(true);
        }

        private void WindowClosing(object sender, FormClosingEventArgs e)
        {
            if (!smoke && !closing && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                HideToTray();
                return;
            }
            if (openPanel != null)
            {
                closing = true;
                if (secondStudio != null) secondStudio.Post(secondStudio.RequestClose);
                e.Cancel = true;
                return;
            }
            if (provisioning) { closing = true; startWhenReady = false; e.Cancel = true; return; }
            if (worker.IsBusy)
            {
                closing = true;
                StopStreaming();
                e.Cancel = true;
                return;
            }
            timer.Stop();
            releaseTimer.Stop();
            CloseDeckMonitor();
            CloseVideo();
            outlineWindow.Hide();
            if (!smoke) DetachNow(true);
            if (settingsDirty) SaveSettings();
            if (smoke)
                Console.WriteLine("GUI smoke: captured=" + Interlocked.Read(ref captured) + " sent=" +
                    Interlocked.Read(ref frames) + " bytes=" + Interlocked.Read(ref bytes) + " steps=" + smokeStep);
            try { WriteStatus(failed ? "Error" : "Stopped"); }
            catch (IOException error) { Console.Error.WriteLine("ERROR: " + error.Message); ExitCode = 1; }
            catch (UnauthorizedAccessException error) { Console.Error.WriteLine("ERROR: " + error.Message); ExitCode = 1; }
        }

        private void WriteStatus(string state)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(statusPath));
            File.WriteAllText(statusPath, "UTC=" + DateTime.UtcNow.ToString("O") + Environment.NewLine +
                "BuildId=" + typeof(MainForm).Module.ModuleVersionId + Environment.NewLine +
                "State=" + state + Environment.NewLine + "Mode=" + CurrentMode + Environment.NewLine +
                (CurrentMode == CaptureMode.Deck ? "DeckMonitor=" + (deckMonitor != null ? "Interactive" : deckMonitorRequested ? "Opening" :
                    setupError != null ? "Unavailable" : deckMonitorAttempted ? "BoardOnly" : "NotRequested") + Environment.NewLine : "") +
                "Captured=" + Interlocked.Read(ref captured) + Environment.NewLine +
                "Frames=" + Interlocked.Read(ref frames) + Environment.NewLine +
                "Bytes=" + Interlocked.Read(ref bytes) + Environment.NewLine,
                System.Text.Encoding.UTF8);
        }

        protected override void Dispose(bool disposing)
        {
            bool release = disposing && !resourcesDisposed;
            if (release)
            {
                resourcesDisposed = true;
                CloseDeckMonitor();
                SystemEvents.SessionSwitch -= SessionChanged;
                SystemEvents.DisplaySettingsChanged -= DisplaysChanged;
                timer.Dispose();
                releaseTimer.Dispose();
                tray.Visible = false;
                tray.Dispose();
                trayMenu.Dispose();
                snapMenu.Dispose();
                screenMenu.Dispose();
                outlineWindow.Dispose();
                video.Dispose();
                dashboard.Dispose();
                worker.Dispose();
                lock (frameLock)
                {
                    if (pendingPreview != null) pendingPreview.Dispose();
                    pendingPreview = null;
                }
                Image image = stage.Image;
                stage.Image = null;
                if (image != null) image.Dispose();
            }
            base.Dispose(disposing);
            if (release)
            {
                brandIcon.Dispose();
                DestroyIcon(brandHandle);
            }
        }

        private sealed class MonitorChoice
        {
            internal readonly string Name, Key;
            internal readonly bool Primary, PanelSized;
            private readonly string label;

            internal MonitorChoice(Screen screen, string key)
            {
                Name = screen.DeviceName;
                Key = key;
                Primary = screen.Primary;
                Size size = screen.Bounds.Size;
                PanelSized = size == new Size(FrameCodec.Width, FrameCodec.Height) || size == new Size(FrameCodec.Height, FrameCodec.Width);
                label = Name.Replace(@"\\.\", "") + "  " + size.Width + " \u00D7 " + size.Height +
                    (Primary ? "  \u00B7 primary" : "") + (PanelSized ? "  \u00B7 panel size" : "");
            }

            public override string ToString() { return label; }
        }
    }
}
