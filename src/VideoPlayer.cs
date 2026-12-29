using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;

namespace Visionright
{
    internal sealed class VideoPlayer : IDisposable
    {
        // The YouTube parent origin identifies this portable application (Visionright.manifest).
        // Neither host is resolved on the network or mapped to any directory.
        private const string EmbedPage = "https://visionright.panelstudio/player";
        private const string LocalPage = "https://local.visionright.invalid/player";
        private static readonly object LoaderGate = new object();
        private static bool loaderConfigured;
        private readonly string dataRoot, loaderRoot;

        internal VideoPlayer() : this(SettingsStore.Folder) { }
        internal VideoPlayer(string dataRoot, string loaderRoot = null)
        {
            this.dataRoot = dataRoot;
            this.loaderRoot = loaderRoot ?? dataRoot;
        }

        internal bool IsMuted { get { return active != null && active.Controller != null && active.Controller.CoreWebView2.IsMuted; } }

        private sealed class Session
        {
            internal VideoSource Source;
            internal string Page, Failure;
            internal DeviceStage Stage;
            internal CoreWebView2Controller Controller;
            internal readonly Timer Timer = new Timer();
            internal readonly Stopwatch Waiting = Stopwatch.StartNew();
            internal readonly TaskCompletionSource<bool> Closed = new TaskCompletionSource<bool>();
            internal bool Ready, FileSent, Gesture, PageReady;
            internal long Readiness;
        }

        private readonly object frameLock = new object();
        private readonly Stopwatch captureWatch = new Stopwatch();
        private Session active;
        private Bitmap latest;
        private long serial;
        private bool captureBusy, disposed;
        private VideoFraming picture = VideoFraming.Default;
        internal event Action<string> ClosedOrFailed;
        internal event Action<int, int> Repositioned;
        internal event Action<string> Hint;

        internal void Open(DeviceStage stage, VideoSource source, int fps, VideoFraming framing)
        {
            if (disposed) throw new ObjectDisposedException("VideoPlayer");
            Stop();
            picture = framing;
            var s = new Session { Source = source, Stage = stage };
            active = s;
            try
            {
                if (stage == null || stage.IsDisposed) throw new InvalidOperationException("The studio preview is not available.");
                if (source == null) throw new ArgumentException("Select a video first.");
                if (source.IsYouTube && !Regex.IsMatch(source.Location, @"\A[A-Za-z0-9_-]{11}\z"))
                    throw new ArgumentException("A valid YouTube video ID is required.");
                if (!source.IsYouTube && !File.Exists(source.Location))
                    throw new FileNotFoundException("The selected local video no longer exists or is not readable.");
                s.Page = source.IsYouTube ? EmbedPage : LocalPage;
                SetFrameRate(fps);
                s.Timer.Tick += delegate { Tick(s); };
                s.Timer.Start();
                Initialize(s);
            }
            catch (Exception ex) { Fail(s, ex.Message); }
        }

        internal void SetFrameRate(int fps)
        {
            if (active != null) active.Timer.Interval = 1000 / Math.Max(1, Math.Min(30, fps));
        }

        internal void LayoutPreview()
        {
            var s = active;
            if (s == null || s.Controller == null || !Current(s)) return;
            Rectangle bounds = s.Stage.ScreenArea();
            if (bounds.Width < 8 || bounds.Height < 3) return;
            // Use panel-sized CSS coordinates at every studio size so changing window or DPI does not change the composition.
            double zoom = Math.Max(.25, Math.Min(5, bounds.Width / (FrameCodec.Width * (double)ConsoleStyle.Scale)));
            if (s.Controller.Bounds != bounds || Math.Abs(s.Controller.ZoomFactor - zoom) > .001)
                s.Controller.SetBoundsAndZoomFactor(bounds, zoom);
            s.Controller.NotifyParentWindowPositionChanged();
        }

        internal void SetFraming(VideoFraming framing)
        {
            picture = framing;
            var s = active;
            if (s == null || !s.PageReady || !Current(s)) return;
            s.Controller.CoreWebView2.PostWebMessageAsJson(picture.ToMessage());
        }

        private async void Initialize(Session s)
        {
            try
            {
                CoreWebView2Environment env;
                string data = Path.Combine(dataRoot, "VideoWebView2");
                using (var loader = EmbeddedSdk.OpenLoader(loaderRoot))
                {
                    lock (LoaderGate)
                    {
                        if (!loaderConfigured)
                        {
                            CoreWebView2Environment.SetLoaderDllFolderPath(Path.GetDirectoryName(loader.Name));
                            loaderConfigured = true;
                        }
                    }
                    env = await CoreWebView2Environment.CreateAsync(null, data);
                }
                if (!Current(s)) return;
                var options = env.CreateCoreWebView2ControllerOptions();
                options.ProfileName = s.Source.IsYouTube ? "YouTube" : "LocalVideo";
                options.IsInPrivateModeEnabled = true;
                options.DefaultBackgroundColor = Color.Black;
                var controller = await env.CreateCoreWebView2ControllerAsync(s.Stage.Handle, options);
                if (!Current(s)) { controller.Close(); return; }
                s.Controller = controller;
                LayoutPreview();
                controller.IsVisible = true;
                controller.MoveFocusRequested += delegate(object sender, CoreWebView2MoveFocusRequestedEventArgs e) {
                    if (!Current(s)) return;
                    Form form = s.Stage.FindForm();
                    if (form != null) e.Handled = form.SelectNextControl(s.Stage, e.Reason != CoreWebView2MoveFocusReason.Previous, true, true, true);
                };
                var core = controller.CoreWebView2;
                core.IsMuted = true;
                core.IsMutedChanged += delegate { if (Current(s) && !core.IsMuted) core.IsMuted = true; };
                controller.AllowExternalDrop = false;
                var settings = core.Settings;
                settings.AreHostObjectsAllowed = false;
                settings.AreDevToolsEnabled = false;
                settings.AreDefaultContextMenusEnabled = false;
                settings.AreBrowserAcceleratorKeysEnabled = false;
                settings.AreDefaultScriptDialogsEnabled = false;
                settings.IsBuiltInErrorPageEnabled = false;
                settings.IsStatusBarEnabled = false;
                settings.IsZoomControlEnabled = false;
                settings.IsSwipeNavigationEnabled = false;
                settings.IsPasswordAutosaveEnabled = false;
                settings.IsGeneralAutofillEnabled = false;
                core.PermissionRequested += delegate(object sender, CoreWebView2PermissionRequestedEventArgs e) {
                    e.State = CoreWebView2PermissionState.Deny; e.Handled = true;
                };
                core.NewWindowRequested += delegate(object sender, CoreWebView2NewWindowRequestedEventArgs e) { e.Handled = true; };
                core.LaunchingExternalUriScheme += delegate(object sender, CoreWebView2LaunchingExternalUriSchemeEventArgs e) { e.Cancel = true; };
                core.ScreenCaptureStarting += delegate(object sender, CoreWebView2ScreenCaptureStartingEventArgs e) { e.Cancel = true; e.Handled = true; };
                core.DownloadStarting += delegate(object sender, CoreWebView2DownloadStartingEventArgs e) { e.Cancel = true; e.Handled = true; };
                core.BasicAuthenticationRequested += delegate(object sender, CoreWebView2BasicAuthenticationRequestedEventArgs e) { e.Cancel = true; };
                core.ServerCertificateErrorDetected += delegate(object sender, CoreWebView2ServerCertificateErrorDetectedEventArgs e) { e.Action = CoreWebView2ServerCertificateErrorAction.Cancel; };
                core.WindowCloseRequested += delegate { Fail(s, "The embedded video player was closed."); };
                core.ProcessFailed += delegate(object sender, CoreWebView2ProcessFailedEventArgs e) {
                    if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited ||
                        e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited ||
                        e.ProcessFailedKind == CoreWebView2ProcessFailedKind.FrameRenderProcessExited ||
                        e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessUnresponsive)
                        Fail(s, "The Edge video player stopped responding or exited. Reopen the video to retry.");
                };

                ulong? navigation = null;
                core.NavigationStarting += delegate(object sender, CoreWebView2NavigationStartingEventArgs e) {
                    if (!Current(s) || navigation.HasValue || e.Uri != s.Page) e.Cancel = true;
                    else navigation = e.NavigationId;
                };
                core.NavigationCompleted += delegate(object sender, CoreWebView2NavigationCompletedEventArgs e) {
                    if (e.NavigationId == navigation && !e.IsSuccess)
                        Fail(s, "The video player page could not open (" + e.WebErrorStatus + ").");
                };
                core.FrameCreated += delegate(object sender, CoreWebView2FrameCreatedEventArgs e) {
                    e.Frame.NavigationStarting += delegate(object frame, CoreWebView2NavigationStartingEventArgs nav) {
                        Uri uri;
                        if (!Current(s) || !s.Source.IsYouTube || !(nav.Uri == "about:blank" ||
                            (Uri.TryCreate(nav.Uri, UriKind.Absolute, out uri) && uri.Scheme == "https" && uri.IsDefaultPort &&
                             uri.UserInfo.Length == 0 && uri.Host == "www.youtube.com" && uri.AbsolutePath == "/embed/" + s.Source.Location)))
                            nav.Cancel = true;
                    };
                };

                ServePage(s, core, env);
                core.WebMessageReceived += delegate(object sender, CoreWebView2WebMessageReceivedEventArgs e) {
                    if (!Current(s) || e.Source != s.Page || core.Source != s.Page) return;
                    try { Message(s, core, env, e.TryGetWebMessageAsString()); }
                    catch (Exception ex) { Fail(s, "The video player could not initialize playback: " + ex.Message); }
                };
                core.Navigate(s.Page);
            }
            catch (WebView2RuntimeNotFoundException ex)
            {
                Fail(s, "Install or update Microsoft Edge WebView2 Runtime to play video. " + ex.Message);
            }
            catch (Exception ex)
            {
                Trace.TraceError("Video player initialization failed: {0}", ex);
                Fail(s, "Cannot start the inline video player: " + ex.Message);
            }
        }

        private static string Resource(string file)
        {
            using (var stream = typeof(VideoPlayer).Assembly.GetManifestResourceStream("Visionright." + file))
            using (var reader = new StreamReader(stream, Encoding.UTF8)) return reader.ReadToEnd();
        }

        private void ServePage(Session s, CoreWebView2 core, CoreWebView2Environment env)
        {
            VideoSource source = s.Source;
            string nonce = Guid.NewGuid().ToString("N");
            string config = String.Format(CultureInfo.InvariantCulture, "{{segment:{0},start:{1:R},end:{2:R},id:'{3}'}}",
                source.Segment ? "true" : "false", source.Segment ? source.StartSeconds : 0, source.Segment ? source.EndSeconds : 0,
                source.IsYouTube ? source.Location : "");
            byte[] html = Encoding.UTF8.GetBytes(Resource("VideoPlayer.html").Replace("@NONCE@", nonce).Replace("@CONFIG@", config)
                .Replace("@SCRIPT@", Resource(source.IsYouTube ? "VideoYouTube.js" : "VideoLocal.js")));
            string csp = "default-src 'none'; base-uri 'none'; object-src 'none'; form-action 'none'; frame-ancestors 'none'; " +
                "style-src 'unsafe-inline'; script-src 'nonce-" + nonce + "' " +
                (source.IsYouTube ? "https://www.youtube.com https://s.ytimg.com; frame-src https://www.youtube.com; connect-src https://www.youtube.com; img-src data: https://i.ytimg.com;"
                                  : "; frame-src 'none'; media-src blob:;");
            string headers = "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\n" +
                "Referrer-Policy: strict-origin-when-cross-origin\r\nContent-Security-Policy: " + csp;
            string filter = source.IsYouTube ? "https://visionright.panelstudio/*" : "*";
            core.AddWebResourceRequestedFilter(filter, CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.All);
            core.WebResourceRequested += delegate(object sender, CoreWebView2WebResourceRequestedEventArgs e) {
                if (Current(s) && e.ResourceContext == CoreWebView2WebResourceContext.Document && e.Request.Method == "GET" && e.Request.Uri == s.Page)
                    e.Response = env.CreateWebResourceResponse(new MemoryStream(html, false), 200, "OK", headers);
                else if (!source.IsYouTube && Current(s) && e.ResourceContext == CoreWebView2WebResourceContext.Media &&
                    e.Request.Uri.StartsWith("blob:https://local.visionright.invalid/", StringComparison.Ordinal)) return;
                else e.Response = env.CreateWebResourceResponse(null, 403, "Forbidden", "Cache-Control: no-store");
            };
        }

        private void Message(Session s, CoreWebView2 core, CoreWebView2Environment env, string text)
        {
            if (text == "framing")
            {
                s.PageReady = true;
                SetFraming(picture);
            }
            else if (!s.Source.IsYouTube && text != null && text.StartsWith("pan:", StringComparison.Ordinal))
            {
                string[] parts = text.Split(':');
                int x, y;
                if (parts.Length == 3 && Int32.TryParse(parts[1], out x) && Int32.TryParse(parts[2], out y) &&
                    x >= 0 && x <= 100 && y >= 0 && y <= 100)
                {
                    picture.X = x; picture.Y = y;
                    if (Repositioned != null) Repositioned(x, y);
                }
            }
            else if (text == "file" && !s.Source.IsYouTube && !s.FileSent && core.Source == LocalPage)
            {
                s.FileSent = true;
                var file = env.CreateWebFileSystemFileHandle(s.Source.Location, CoreWebView2FileSystemHandlePermission.ReadOnly);
                core.PostWebMessageAsJson("\"file\"", new List<object> { file });
            }
            else if (text == "playing")
            {
                s.Ready = true;
                s.Gesture = false;
                s.Waiting.Reset();
            }
            else if (text == "waiting")
            {
                s.Ready = false;
                s.Readiness++;
                s.Waiting.Restart();
            }
            else if (text == "gesture")
            {
                s.Gesture = true;
                if (Hint != null) Hint("Click Play in the studio preview to start this YouTube video.");
            }
            else if (text != null && text.StartsWith("error:", StringComparison.Ordinal))
                Fail(s, text.Substring(6, Math.Min(300, text.Length - 6)));
        }

        private async void Tick(Session s)
        {
            if (!Current(s)) return;
            if (!s.Ready)
            {
                if (s.Waiting.Elapsed.TotalSeconds >= (s.Gesture ? 120 : 45))
                    Fail(s, s.Gesture ? "YouTube required a click on Play. Apply the link again and click Play in the studio preview."
                        : s.Source.IsYouTube ? "YouTube did not start playback. Check connectivity and whether this video permits embedding."
                        : "The local video did not start. Check its format and loop points.");
                return;
            }
            if (captureBusy)
            {
                if (captureWatch.Elapsed.TotalSeconds > 15) Fail(s, "The embedded player stopped returning video frames. Reopen it to retry.");
                return;
            }
            captureBusy = true;
            captureWatch.Restart();
            long readiness = s.Readiness;
            MemoryStream stream = new MemoryStream();
            try
            {
                // Closing a controller can abandon its native completion callback. Release
                // the one-capture gate on close even if that dead controller never replies.
                Task capture = s.Source.IsYouTube ?
                    s.Controller.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg, stream) :
                    CaptureLocal(s.Controller.CoreWebView2, stream);
                if (await Task.WhenAny(capture, s.Closed.Task) != capture)
                {
                    DiscardClosedCapture(capture, stream);
                    stream = null;
                    return;
                }
                await capture;
                if (!Current(s) || !s.Ready || s.Readiness != readiness || stream.Length == 0) return;
                stream.Position = 0;
                Bitmap frame = await Task.Run(() => Decode(stream));
                if (!Current(s) || !s.Ready || s.Readiness != readiness) { frame.Dispose(); return; }
                lock (frameLock)
                {
                    if (latest != null) latest.Dispose();
                    latest = frame;
                    serial++;
                }
            }
            catch (Exception ex) { Fail(s, "Cannot capture the embedded video frame: " + ex.Message); }
            finally { if (stream != null) stream.Dispose(); captureBusy = false; }
        }

        // The studio may be smaller than the panel (or in the tray). Sample the chosen file's decoded frame,
        // not an upscaled screenshot of the studio. The script uses the same rectangle as the live preview.
        private static async Task CaptureLocal(CoreWebView2 core, Stream target)
        {
            string value = await core.ExecuteScriptAsync("window.panelFrame()");
            if (value == "null") return;
            const string prefix = "\"data:image/jpeg;base64,";
            if (value == null || !value.StartsWith(prefix, StringComparison.Ordinal) || !value.EndsWith("\"", StringComparison.Ordinal) ||
                value.Length > 4 * 1024 * 1024) throw new IOException("The local video returned an invalid panel frame.");
            byte[] jpeg = Convert.FromBase64String(value.Substring(prefix.Length, value.Length - prefix.Length - 1));
            target.Write(jpeg, 0, jpeg.Length);
        }

        private static async void DiscardClosedCapture(Task capture, Stream stream)
        {
            try { await capture.ConfigureAwait(false); }
            catch (Exception) { /* The owning WebView has already been closed. */ }
            finally { stream.Dispose(); }
        }

        private static Bitmap Decode(Stream stream)
        {
            using (Image image = Image.FromStream(stream))
            {
                var bitmap = new Bitmap(1280, 480, PixelFormat.Format24bppRgb);
                try
                {
                    using (Graphics g = Graphics.FromImage(bitmap))
                    {
                        g.Clear(Color.Black);
                        double scale = Math.Min(1280.0 / image.Width, 480.0 / image.Height);
                        int w = Math.Max(1, (int)Math.Round(image.Width * scale)), h = Math.Max(1, (int)Math.Round(image.Height * scale));
                        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                        g.DrawImage(image, new Rectangle((1280 - w) / 2, (480 - h) / 2, w, h), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel);
                    }
                    return bitmap;
                }
                catch { bitmap.Dispose(); throw; }
            }
        }

        internal Bitmap Copy(ref long seen)
        {
            lock (frameLock)
            {
                if (latest == null || seen == serial) return null;
                Bitmap copy = (Bitmap)latest.Clone();
                seen = serial;
                return copy;
            }
        }

        private bool Current(Session s) { return active == s && s.Failure == null; }

        private void Fail(Session s, string message)
        {
            if (!Current(s)) return;
            s.Failure = message;
            s.Timer.Stop();
            ClearFrame();
            // Do not destroy a WebView from inside one of its own COM event callbacks.
            if (s.Stage != null && s.Stage.IsHandleCreated && !s.Stage.IsDisposed)
                s.Stage.BeginInvoke((Action)delegate { if (active == s) { Stop(); Notify(message); } });
            else { Stop(); Notify(message); }
        }

        private void Notify(string message)
        {
            var handler = ClosedOrFailed;
            if (handler != null) handler(message);
        }

        private void ClearFrame()
        {
            lock (frameLock) { if (latest != null) { latest.Dispose(); latest = null; } }
        }

        internal void Stop()
        {
            var s = active;
            active = null;
            ClearFrame();
            if (s == null) return;
            s.Timer.Dispose();
            s.Closed.TrySetResult(true);
            if (s.Controller != null) s.Controller.Close();
            if (s.Stage != null && !s.Stage.IsDisposed) s.Stage.Invalidate();
        }

        public void Dispose() { disposed = true; Stop(); }
    }
}
