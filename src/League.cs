using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Web.Script.Serialization;

namespace Visionright
{
    internal enum LeagueLayout { MapAndStats = 0, MapOnly = 1 }

    // Locates the in-game minimap from screen pixels only: no game memory, files or input are touched.
    internal static class LeagueMinimap
    {
        // Largest minimap measured (MinimapScale 3.0 at 1440 px) is 558 px, about 0.3875 of the client height.
        internal const double LargestShare = 0.3875;
        private const double CornerShare = 0.6, EndSkip = 0.08, Required = 0.6;

        internal static int EstimateSide(Size client)
        {
            return Math.Max(1, Math.Min(Math.Min(client.Width, client.Height), (int)Math.Round(client.Height * LargestShare)));
        }

        // Square inspected for the minimap frame, anchored to the client's bottom-right or bottom-left corner.
        internal static int SearchSide(Size client)
        {
            return Math.Max(1, Math.Min(Math.Min(client.Width, client.Height), (int)Math.Round(client.Height * CornerShare)));
        }

        internal static Rectangle Corner(Rectangle client, int side, bool left)
        {
            side = Math.Max(1, Math.Min(side, Math.Min(client.Width, client.Height)));
            return new Rectangle(left ? client.Left : client.Right - side, client.Bottom - side, side, side);
        }

        // HUD gold (for example 142,121,71). Map lanes are khaki with green above red, so they never match.
        internal static bool Gold(int r, int g, int b)
        {
            return r >= 80 && r <= 235 && r >= g && r - b >= 30 && g - b >= 12;
        }

        // The bitmap's bottom corners are the client's bottom corners. Returns the side of the gold minimap frame, or 0.
        // The largest square whose top edge and inner vertical edge are both mostly gold wins, so champion icons
        // overlapping the frame do not matter and the whole frame is always included.
        internal static int Detect(Bitmap corner, out bool left)
        {
            left = false;
            int size = Math.Min(corner.Width, corner.Height);
            if (size < 32) return 0;
            int width = corner.Width, height = corner.Height;
            BitmapData data = corner.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            byte[] pixels;
            int stride;
            try
            {
                stride = data.Stride;
                pixels = new byte[stride * height];
                Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
            }
            finally { corner.UnlockBits(data); }
            int minimum = Math.Max(24, size / 7);
            for (int side = size; side >= minimum; side--)
            {
                int top = height - side;
                if (Score(pixels, stride, width - side, top, 0, 1, side) >= Required &&
                    Score(pixels, stride, width - side, top, 1, 0, side) >= Required) return side;
                if (Score(pixels, stride, side - 1, top, 0, 1, side) >= Required &&
                    Score(pixels, stride, 0, top, 1, 0, side) >= Required) { left = true; return side; }
            }
            return 0;
        }

        private static double Score(byte[] pixels, int stride, int x, int y, int dx, int dy, int length)
        {
            int skip = (int)(length * EndSkip), hits = 0, total = 0;
            for (int step = skip; step < length - skip; step++)
            {
                int offset = (y + dy * step) * stride + (x + dx * step) * 3;
                if (Gold(pixels[offset + 2], pixels[offset + 1], pixels[offset])) hits++;
                total++;
            }
            return total == 0 ? 0 : (double)hits / total;
        }

        internal static bool Black(Bitmap image)
        {
            BitmapData data = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                var row = new byte[Math.Abs(data.Stride)];
                for (int y = 0; y < image.Height; y += 8)
                {
                    Marshal.Copy(new IntPtr(data.Scan0.ToInt64() + (long)y * data.Stride), row, 0, row.Length);
                    for (int x = 0; x < image.Width * 3; x += 24)
                        if (row[x] > 6 || row[x + 1] > 6 || row[x + 2] > 6) return false;
                }
                return true;
            }
            finally { image.UnlockBits(data); }
        }
    }

    // Finds the running game's window (the client/lobby is a different process) and reports its client area.
    internal sealed class LeagueWindow
    {
        private const string Title = "League of Legends (TM) Client";

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect { public int Left, Top, Right, Bottom; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string title);
        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr window);
        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr window, out Rect rect);
        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr window, ref Point point);

        private IntPtr handle;
        private readonly Stopwatch sinceScan = new Stopwatch();

        internal bool Minimized { get; private set; }

        // Client area in physical desktop pixels, or false while no game is running or it is minimized.
        internal bool TryClient(out Rectangle client)
        {
            client = Rectangle.Empty;
            Minimized = false;
            if (handle == IntPtr.Zero || !IsWindow(handle))
            {
                handle = IntPtr.Zero;
                if (sinceScan.IsRunning && sinceScan.ElapsedMilliseconds < 2000) return false;
                sinceScan.Restart();
                handle = Find();
                if (handle == IntPtr.Zero) return false;
            }
            if (IsIconic(handle)) { Minimized = true; return false; }
            Rect rect;
            var origin = Point.Empty;
            if (!GetClientRect(handle, out rect) || !ClientToScreen(handle, ref origin)) { handle = IntPtr.Zero; return false; }
            client = new Rectangle(origin.X, origin.Y, rect.Right - rect.Left, rect.Bottom - rect.Top);
            return client.Width >= 64 && client.Height >= 64;
        }

        private static IntPtr Find()
        {
            IntPtr window = FindWindow(null, Title);
            if (window != IntPtr.Zero) return window;
            Process[] games = Process.GetProcessesByName("League of Legends");
            try
            {
                foreach (Process game in games)
                    if (game.MainWindowHandle != IntPtr.Zero) return game.MainWindowHandle;
            }
            finally { foreach (Process game in games) game.Dispose(); }
            return IntPtr.Zero;
        }
    }

    // Only what the game already shows the player on its HUD and scoreboard.
    internal sealed class LeagueSnapshot
    {
        internal string Mode = "", Champion = "", Team = "";
        internal double GameTime, Gold, WardScore, Respawn;
        internal int Level, Kills, Deaths, Assists, CreepScore;
        internal int OrderKills, ChaosKills, OrderTowers, ChaosTowers, OrderDragons, ChaosDragons;
        internal bool Dead;
        internal long Received = Stopwatch.GetTimestamp();

        internal double Age { get { return (Stopwatch.GetTimestamp() - Received) / (double)Stopwatch.Frequency; } }

        internal static LeagueSnapshot Parse(string json)
        {
            var root = new JavaScriptSerializer { MaxJsonLength = Int32.MaxValue }.DeserializeObject(json) as Dictionary<string, object>;
            if (root == null) return null;
            var game = Child(root, "gameData");
            if (game == null) return null;
            var snapshot = new LeagueSnapshot { Mode = Text(game, "gameMode"), GameTime = Number(game, "gameTime") };
            var me = Child(root, "activePlayer");
            var teams = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (object item in Items(root, "allPlayers"))
            {
                var player = item as Dictionary<string, object>;
                if (player == null) continue;
                string team = Text(player, "team");
                var scores = Child(player, "scores");
                int kills = scores == null ? 0 : (int)Number(scores, "kills");
                if (team == "ORDER") snapshot.OrderKills += kills;
                else if (team == "CHAOS") snapshot.ChaosKills += kills;
                foreach (string key in new[] { "riotId", "riotIdGameName", "summonerName" })
                    if (Text(player, key).Length > 0) teams[Text(player, key)] = team;
                if (me == null || snapshot.Champion.Length > 0 || !SamePlayer(me, player)) continue;
                snapshot.Champion = Text(player, "championName");
                snapshot.Team = team;
                snapshot.Level = (int)Number(player, "level");
                snapshot.Dead = Flag(player, "isDead");
                snapshot.Respawn = Number(player, "respawnTimer");
                if (scores == null) continue;
                snapshot.Kills = kills;
                snapshot.Deaths = (int)Number(scores, "deaths");
                snapshot.Assists = (int)Number(scores, "assists");
                snapshot.CreepScore = (int)Number(scores, "creepScore");
                snapshot.WardScore = Number(scores, "wardScore");
            }
            if (me != null)
            {
                snapshot.Gold = Number(me, "currentGold");
                if (snapshot.Level == 0) snapshot.Level = (int)Number(me, "level");
            }
            var events = Child(root, "events");
            foreach (object item in events == null ? new object[0] : Items(events, "Events"))
            {
                var happened = item as Dictionary<string, object>;
                if (happened == null) continue;
                string name = Text(happened, "EventName");
                if (name == "TurretKilled")
                {
                    string turret = Text(happened, "TurretKilled");
                    if (turret.Contains("_T1_")) snapshot.ChaosTowers++;
                    else if (turret.Contains("_T2_")) snapshot.OrderTowers++;
                }
                else if (name == "DragonKill")
                {
                    string team;
                    if (!teams.TryGetValue(Text(happened, "KillerName"), out team)) continue;
                    if (team == "ORDER") snapshot.OrderDragons++;
                    else if (team == "CHAOS") snapshot.ChaosDragons++;
                }
            }
            return snapshot;
        }

        private static bool SamePlayer(Dictionary<string, object> me, Dictionary<string, object> player)
        {
            foreach (string key in new[] { "riotId", "summonerName", "riotIdGameName" })
            {
                string mine = Text(me, key);
                if (mine.Length > 0 && String.Equals(mine, Text(player, key), StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static Dictionary<string, object> Child(Dictionary<string, object> parent, string key)
        {
            object value;
            return parent.TryGetValue(key, out value) ? value as Dictionary<string, object> : null;
        }

        private static IEnumerable Items(Dictionary<string, object> parent, string key)
        {
            object value;
            var list = parent.TryGetValue(key, out value) ? value as IList : null;
            return list ?? (IEnumerable)new object[0];
        }

        private static string Text(Dictionary<string, object> parent, string key)
        {
            object value;
            return parent.TryGetValue(key, out value) && value is string ? (string)value : "";
        }

        private static double Number(Dictionary<string, object> parent, string key)
        {
            object value;
            if (!parent.TryGetValue(key, out value) || value == null || value is string || value is bool) return 0;
            var number = value as IConvertible;
            return number == null ? 0 : number.ToDouble(CultureInfo.InvariantCulture);
        }

        private static bool Flag(Dictionary<string, object> parent, string key)
        {
            object value;
            return parent.TryGetValue(key, out value) && value is bool && (bool)value;
        }
    }

    // Polls Riot's official local Live Client Data API, which the game serves on 127.0.0.1:2999 during a match.
    internal sealed class LeagueFeed : IDisposable
    {
        private const string Address = "https://127.0.0.1:2999/liveclientdata/allgamedata";
        private readonly ManualResetEvent stop = new ManualResetEvent(false);
        private readonly Thread thread;
        private LeagueSnapshot latest;

        static LeagueFeed()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        internal LeagueFeed()
        {
            thread = new Thread(Poll) { IsBackground = true, Name = "League live data" };
            thread.Start();
        }

        // Null once the match ends or the API stops answering.
        internal LeagueSnapshot Latest
        {
            get
            {
                LeagueSnapshot snapshot = Volatile.Read(ref latest);
                return snapshot != null && snapshot.Age < 5 ? snapshot : null;
            }
        }

        private void Poll()
        {
            int delay = 0;
            while (!stop.WaitOne(delay))
            {
                try
                {
                    LeagueSnapshot snapshot = LeagueSnapshot.Parse(Fetch());
                    Volatile.Write(ref latest, snapshot);
                    delay = snapshot == null ? 2000 : 1000;
                }
                catch (WebException) { delay = 2000; }
                catch (IOException) { delay = 2000; }
                catch (ArgumentException) { delay = 2000; }
                catch (InvalidOperationException) { delay = 2000; }
            }
        }

        private static string Fetch()
        {
            var request = (HttpWebRequest)WebRequest.Create(Address);
            request.Proxy = null;
            request.Timeout = 1500;
            request.ReadWriteTimeout = 1500;
            request.AllowAutoRedirect = false;
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
                return reader.ReadToEnd();
        }

        public void Dispose()
        {
            stop.Set();
            thread.Join(3000);
            stop.Dispose();
        }
    }

    // Panel layout and the graphite/amber match card drawn beside the minimap.
    internal static class LeagueCard
    {
        private static readonly Color Back = Color.FromArgb(17, 19, 21), Grid = Color.FromArgb(31, 34, 38);

        internal static void Layout(Size canvas, LeagueLayout layout, bool mapOnLeft, out Rectangle map, out Rectangle stats)
        {
            int side = Math.Min(canvas.Width, canvas.Height);
            if (layout == LeagueLayout.MapOnly)
            {
                map = new Rectangle((canvas.Width - side) / 2, (canvas.Height - side) / 2, side, side);
                stats = Rectangle.Empty;
            }
            else if (canvas.Width >= canvas.Height)
            {
                map = new Rectangle(mapOnLeft ? 0 : canvas.Width - side, 0, side, side);
                stats = new Rectangle(mapOnLeft ? side : 0, 0, canvas.Width - side, side);
            }
            else
            {
                map = new Rectangle(0, 0, side, side);
                stats = new Rectangle(0, side, side, canvas.Height - side);
            }
        }

        internal static string Clock(double seconds)
        {
            int total = Math.Max(0, (int)seconds);
            return (total / 60).ToString(CultureInfo.InvariantCulture) + ":" + (total % 60).ToString("00", CultureInfo.InvariantCulture);
        }

        internal static void Background(Graphics g, Rectangle area)
        {
            using (var back = new SolidBrush(Back)) g.FillRectangle(back, area);
            using (var grid = new Pen(Grid))
            {
                for (int x = area.Left + 32; x < area.Right; x += 64) g.DrawLine(grid, x, area.Top, x, area.Bottom);
                for (int y = area.Top + 32; y < area.Bottom; y += 64) g.DrawLine(grid, area.Left, y, area.Right, y);
            }
        }

        // Full-panel message while no match is on screen.
        internal static void Waiting(Graphics g, Size canvas, string heading, string detail)
        {
            Prepare(g);
            Rectangle all = new Rectangle(Point.Empty, canvas);
            Background(g, all);
            bool tall = canvas.Height > canvas.Width;
            int pad = tall ? 40 : 56;
            using (var amber = new SolidBrush(ConsoleStyle.Accent))
            using (var ink = new SolidBrush(ConsoleStyle.Text))
            using (var muted = new SolidBrush(ConsoleStyle.Muted))
            using (var small = new Font("Segoe UI Semibold", 22, GraphicsUnit.Pixel))
            using (var big = new Font("Segoe UI Semibold", tall ? 46 : 60, GraphicsUnit.Pixel))
            using (var body = new Font("Segoe UI", tall ? 22 : 25, GraphicsUnit.Pixel))
            {
                int top = tall ? 360 : 72;
                g.FillRectangle(amber, pad, top, 54, 5);
                g.DrawString("LEAGUE OF LEGENDS   /   MINIMAP", small, amber, pad - 3, top + 24);
                var text = new RectangleF(pad - 4, top + 66, canvas.Width - pad * 2, canvas.Height - top - 66);
                SizeF used = g.MeasureString(heading, big, (int)text.Width);
                g.DrawString(heading, big, ink, text);
                text.Y += used.Height + 14; text.Height -= used.Height + 14;
                g.DrawString(detail, body, muted, text);
            }
        }

        internal static void Stats(Graphics g, Rectangle area, LeagueSnapshot snapshot, bool mapOnLeft, bool tall)
        {
            Prepare(g);
            Background(g, area);
            using (var edge = new Pen(ConsoleStyle.Edge, 2))
            {
                if (tall) g.DrawLine(edge, area.Left, area.Top + 1, area.Right, area.Top + 1);
                else if (mapOnLeft) g.DrawLine(edge, area.Left + 1, area.Top, area.Left + 1, area.Bottom);
                else g.DrawLine(edge, area.Right - 1, area.Top, area.Right - 1, area.Bottom);
            }
            int pad = tall ? 30 : 34;
            Rectangle inner = Rectangle.Inflate(area, -pad, -pad);
            using (var amber = new SolidBrush(ConsoleStyle.Accent))
            using (var ink = new SolidBrush(ConsoleStyle.Text))
            using (var muted = new SolidBrush(ConsoleStyle.Muted))
            using (var caption = new Font("Segoe UI Semibold", 17, GraphicsUnit.Pixel))
            {
                g.FillRectangle(amber, inner.Left, inner.Top, 46, 5);
                string mode = snapshot == null || snapshot.Mode.Length == 0 ? "LIVE MATCH" : snapshot.Mode.ToUpperInvariant();
                g.DrawString("LEAGUE OF LEGENDS   /   " + mode, caption, amber, inner.Left - 3, inner.Top + 16);
                if (snapshot == null)
                {
                    using (var big = new Font("Segoe UI Semibold", 40, GraphicsUnit.Pixel))
                    using (var body = new Font("Segoe UI", 21, GraphicsUnit.Pixel))
                    {
                        g.DrawString("Waiting for match data", big, ink, new RectangleF(inner.Left - 3, inner.Top + 54, inner.Width, 110));
                        g.DrawString("Live stats appear once the match is running. The minimap is shown either way.", body, muted,
                            new RectangleF(inner.Left, inner.Top + (tall ? 170 : 116), inner.Width, 90));
                    }
                    return;
                }
                double now = snapshot.GameTime + Math.Min(3, snapshot.Age);
                string clock = Clock(now);
                using (var clockFont = new Font("Segoe UI Semibold", 42, GraphicsUnit.Pixel))
                {
                    SizeF clockSize = g.MeasureString(clock, clockFont);
                    float clockX = inner.Right - clockSize.Width + 4;
                    g.DrawString(clock, clockFont, ink, clockX, inner.Top + 46);
                    string champion = snapshot.Champion.Length > 0 ? snapshot.Champion : "Spectating";
                    using (Font name = Fit(g, champion, 42, clockX - inner.Left - 16))
                        g.DrawString(champion, name, ink, inner.Left - 4, inner.Top + 46 + (42 - name.Size) * 0.8f);
                    string level = snapshot.Level > 0 ? "LEVEL " + snapshot.Level : "";
                    if (snapshot.Dead)
                    {
                        string respawn = "RESPAWN  " + Math.Max(0, (int)Math.Ceiling(snapshot.Respawn - Math.Min(3, snapshot.Age))) + "s";
                        SizeF pill = g.MeasureString(respawn, caption);
                        var box = new RectangleF(inner.Right - pill.Width - 14, inner.Top + 102, pill.Width + 14, pill.Height + 6);
                        g.FillRectangle(amber, box);
                        using (var dark = new SolidBrush(ConsoleStyle.AccentText))
                            g.DrawString(respawn, caption, dark, box.X + 7, box.Y + 3);
                    }
                    else g.DrawString("GAME TIME", caption, muted, inner.Right - g.MeasureString("GAME TIME", caption).Width + 2, inner.Top + 104);
                    g.DrawString(level, caption, muted, inner.Left - 2, inner.Top + 104);
                }
                int top = inner.Top + 148, bottom = inner.Bottom - 44, gap = 14;
                int tileWidth = (inner.Width - gap) / 2, tileHeight = (bottom - top - gap) / 2;
                double minutes = now / 60;
                string kda = snapshot.Deaths == 0 ? "Perfect KDA" :
                    ((snapshot.Kills + snapshot.Assists) / (double)snapshot.Deaths).ToString("0.0", CultureInfo.InvariantCulture) + " KDA";
                bool chaos = snapshot.Team == "CHAOS";
                int allyKills = chaos ? snapshot.ChaosKills : snapshot.OrderKills, enemyKills = chaos ? snapshot.OrderKills : snapshot.ChaosKills;
                Tile(g, new Rectangle(inner.Left, top, tileWidth, tileHeight), "K / D / A",
                    snapshot.Kills + " / " + snapshot.Deaths + " / " + snapshot.Assists, kda, tall);
                Tile(g, new Rectangle(inner.Left + tileWidth + gap, top, tileWidth, tileHeight), "CREEP SCORE",
                    snapshot.CreepScore.ToString(CultureInfo.InvariantCulture),
                    minutes >= 1 ? (snapshot.CreepScore / minutes).ToString("0.0", CultureInfo.InvariantCulture) + " per min" : "—", tall);
                Tile(g, new Rectangle(inner.Left, top + tileHeight + gap, tileWidth, tileHeight), "GOLD",
                    Math.Floor(snapshot.Gold).ToString("#,0", CultureInfo.InvariantCulture),
                    "Ward score " + Math.Floor(snapshot.WardScore).ToString(CultureInfo.InvariantCulture), tall);
                Tile(g, new Rectangle(inner.Left + tileWidth + gap, top + tileHeight + gap, tileWidth, tileHeight),
                    snapshot.Team.Length > 0 ? "TEAM KILLS" : "BLUE – RED", allyKills + " – " + enemyKills,
                    snapshot.Team.Length > 0 ? "Your team first" : "Kills", tall);
                int allyTowers = chaos ? snapshot.ChaosTowers : snapshot.OrderTowers, enemyTowers = chaos ? snapshot.OrderTowers : snapshot.ChaosTowers;
                int allyDragons = chaos ? snapshot.ChaosDragons : snapshot.OrderDragons, enemyDragons = chaos ? snapshot.OrderDragons : snapshot.ChaosDragons;
                g.DrawString("TOWERS  " + allyTowers + " – " + enemyTowers + "      DRAGONS  " + allyDragons + " – " + enemyDragons,
                    caption, muted, inner.Left - 2, inner.Bottom - 22);
            }
        }

        private static void Tile(Graphics g, Rectangle box, string label, string value, string detail, bool tall)
        {
            using (var surface = new SolidBrush(ConsoleStyle.Surface)) g.FillRectangle(surface, box);
            using (var edge = new Pen(ConsoleStyle.Edge)) g.DrawRectangle(edge, box);
            using (var muted = new SolidBrush(ConsoleStyle.Muted))
            using (var ink = new SolidBrush(ConsoleStyle.Text))
            using (var label_ = new Font("Segoe UI Semibold", 15, GraphicsUnit.Pixel))
            using (var small = new Font("Segoe UI", 17, GraphicsUnit.Pixel))
            using (Font big = Fit(g, value, tall ? 40 : 44, box.Width - 32))
            {
                g.DrawString(label, label_, muted, box.Left + 14, box.Top + 12);
                float middle = box.Top + box.Height / 2f - big.Size * 0.62f + 6;
                g.DrawString(value, big, ink, box.Left + 11, middle);
                g.DrawString(detail, small, muted, box.Left + 15, box.Bottom - 30);
            }
        }

        private static Font Fit(Graphics g, string text, float size, float width)
        {
            while (true)
            {
                var font = new Font("Segoe UI Semibold", size, GraphicsUnit.Pixel);
                if (size <= 16 || g.MeasureString(text, font).Width <= width) return font;
                font.Dispose();
                size -= 2;
            }
        }

        private static void Prepare(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        }
    }

    // Per-stream League state: game window, cached minimap location and the cached match card.
    internal sealed class LeagueScene : IDisposable
    {
        private readonly LeagueWindow window = new LeagueWindow();
        private readonly Stopwatch sinceDetect = new Stopwatch();
        private LeagueFeed feed;
        private Bitmap search, card;
        private string cardKey = "";
        private Rectangle lastClient;
        private int side;
        private bool left, detected, black;

        internal Rectangle Region { get; private set; }
        internal string Detail { get; private set; }
        internal bool Found { get { return !Region.IsEmpty; } }
        internal bool MapOnLeft { get { return left; } }
        internal bool Black { get { return black; } }
        internal bool Minimized { get { return window.Minimized; } }

        // Finds the game and its minimap. Detection reruns every two seconds and whenever the window changes.
        internal void Update(CaptureOptions options)
        {
            Rectangle client;
            if (!window.TryClient(out client))
            {
                Region = Rectangle.Empty;
                Detail = window.Minimized ? "League is minimized" : "waiting for a match";
                return;
            }
            if (!options.LeagueAuto)
            {
                side = options.LeagueSize; left = false; detected = false; black = false;
                lastClient = client;
            }
            else if (client != lastClient || !sinceDetect.IsRunning || sinceDetect.ElapsedMilliseconds >= 2000)
            {
                bool resized = client.Size != lastClient.Size;
                lastClient = client;
                sinceDetect.Restart();
                int span = LeagueMinimap.SearchSide(client.Size);
                if (search == null || search.Width != client.Width || search.Height != span)
                {
                    if (search != null) search.Dispose();
                    search = new Bitmap(client.Width, span, PixelFormat.Format24bppRgb);
                }
                using (Graphics g = Graphics.FromImage(search))
                    g.CopyFromScreen(client.Left, client.Bottom - span, 0, 0, search.Size, CopyPixelOperation.SourceCopy);
                bool flipped;
                int found = Detect(search, span, out flipped);
                if (found > 0) { side = found; left = flipped; detected = true; black = false; }
                else
                {
                    black = LeagueMinimap.Black(search);
                    if (resized || side == 0) { side = LeagueMinimap.EstimateSide(client.Size); left = false; detected = false; }
                }
            }
            Region = LeagueMinimap.Corner(client, side, left);
            Detail = black ? "capture is black: set League to Borderless" :
                "minimap " + Region.Width + "×" + Region.Height + (options.LeagueAuto ? detected ? " (auto-detected)" : " (estimated)" : " (manual size)");
        }

        // The minimap can sit in either bottom corner, so both ends of the strip are searched.
        internal static int Detect(Bitmap strip, int span, out bool flipped)
        {
            flipped = false;
            if (strip.Width <= span * 2)
            {
                int square = Math.Min(strip.Width, span);
                using (Bitmap right = strip.Clone(new Rectangle(strip.Width - square, 0, square, span), PixelFormat.Format24bppRgb))
                {
                    bool leftSide;
                    int found = LeagueMinimap.Detect(right, out leftSide);
                    if (found > 0 && !leftSide) return found;
                }
                using (Bitmap leftSquare = strip.Clone(new Rectangle(0, 0, square, span), PixelFormat.Format24bppRgb))
                {
                    bool leftSide;
                    int found = LeagueMinimap.Detect(leftSquare, out leftSide);
                    flipped = found > 0 && leftSide;
                    return flipped ? found : 0;
                }
            }
            using (Bitmap right = strip.Clone(new Rectangle(strip.Width - span, 0, span, span), PixelFormat.Format24bppRgb))
            using (Bitmap leftSquare = strip.Clone(new Rectangle(0, 0, span, span), PixelFormat.Format24bppRgb))
            {
                bool ignored;
                int found = LeagueMinimap.Detect(right, out ignored);
                if (found > 0 && !ignored) return found;
                found = LeagueMinimap.Detect(leftSquare, out ignored);
                flipped = found > 0 && ignored;
                return flipped ? found : 0;
            }
        }

        // Live stats are only polled while the card is on the panel.
        internal LeagueSnapshot Stats(bool wanted)
        {
            if (!wanted)
            {
                if (feed != null) { feed.Dispose(); feed = null; }
                return null;
            }
            if (feed == null) feed = new LeagueFeed();
            return feed.Latest;
        }

        internal Bitmap Card(Size size, LeagueSnapshot snapshot, bool mapOnLeft, bool tall)
        {
            string key = size.Width + "x" + size.Height + "|" + mapOnLeft + "|" + (snapshot == null ? "none" :
                snapshot.Received + "|" + (int)(snapshot.GameTime + Math.Min(3, snapshot.Age)));
            if (card != null && card.Size == size && key == cardKey) return card;
            if (card == null || card.Size != size)
            {
                if (card != null) card.Dispose();
                card = new Bitmap(size.Width, size.Height, PixelFormat.Format24bppRgb);
            }
            using (Graphics g = Graphics.FromImage(card))
                LeagueCard.Stats(g, new Rectangle(Point.Empty, size), snapshot, mapOnLeft, tall);
            cardKey = key;
            return card;
        }

        public void Dispose()
        {
            if (feed != null) feed.Dispose();
            feed = null;
            if (search != null) search.Dispose();
            search = null;
            if (card != null) card.Dispose();
            card = null;
        }
    }
}
