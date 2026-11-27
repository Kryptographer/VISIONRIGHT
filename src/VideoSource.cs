using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace Visionright
{
    internal sealed class VideoSource
    {
        internal readonly bool IsYouTube, Segment;
        internal readonly string Location;
        internal readonly double StartSeconds, EndSeconds;
        internal const string FileFilter = "Video files (*.mp4;*.m4v;*.webm;*.ogv;*.mov)|*.mp4;*.m4v;*.webm;*.ogv;*.mov";
        private static readonly Regex VideoId = new Regex(@"\A[A-Za-z0-9_-]{11}\z");
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private VideoSource(bool youtube, string location, bool segment, double start, double end)
        {
            IsYouTube = youtube; Location = location; Segment = segment; StartSeconds = start; EndSeconds = end;
        }

        internal bool SameAs(VideoSource other)
        {
            return other != null && IsYouTube == other.IsYouTube && Segment == other.Segment &&
                StartSeconds == other.StartSeconds && EndSeconds == other.EndSeconds &&
                String.Equals(Location, other.Location, IsYouTube ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
        }

        internal static string SecondsText(double seconds) { return seconds.ToString("0.###", Inv); }
        internal string Input { get { return IsYouTube ? "https://www.youtube.com/watch?v=" + Location : Location; } }

        internal static VideoSource Parse(bool youtube, string input, bool segment, string from, string until)
        {
            string text = (input ?? "").Trim();
            if (text.Length == 0 || text.Length > 4096 || Array.Exists(text.ToCharArray(), Char.IsControl))
                throw new FormatException(youtube ? "Paste a YouTube video link first." : "Choose a local video file first.");
            string location = youtube ? YouTubeId(text) : LocalPath(text);
            double start = 0, end = 0;
            if (segment)
            {
                start = TimeValue(from); end = TimeValue(until);
                if (end <= start) throw new FormatException("Loop end must be later than loop start.");
            }
            return new VideoSource(youtube, location, segment, start, end);
        }

        private static string LocalPath(string path)
        {
            if (path.Length < 4 || !Regex.IsMatch(path, @"\A[A-Za-z]:\\") || path.IndexOf(':', 2) >= 0 ||
                path.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || path.IndexOfAny(new[] { '*', '?', '/' }) >= 0)
                throw new FormatException("Choose a video on a local drive, not a URL or network path.");
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext != ".mp4" && ext != ".m4v" && ext != ".webm" && ext != ".ogv" && ext != ".mov")
                throw new FormatException("Choose an MP4, M4V, WebM, OGV or MOV video.");
            try { return Path.GetFullPath(path); }
            catch (PathTooLongException) { throw new FormatException("The video file path is too long."); }
        }

        private static string YouTubeId(string text)
        {
            Uri uri;
            if (text.IndexOf("://", StringComparison.Ordinal) < 0) text = "https://" + text;
            if (!Uri.TryCreate(text, UriKind.Absolute, out uri) ||
                (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) || !uri.IsDefaultPort || uri.UserInfo.Length != 0)
                throw new FormatException("Enter a YouTube watch, Shorts or share link.");
            string id = null, host = uri.IdnHost.ToLowerInvariant(), path = uri.AbsolutePath;
            if (host == "youtu.be") id = path.Substring(1);
            else if (host == "youtube.com" || host == "www.youtube.com" || host == "m.youtube.com" || host == "music.youtube.com")
            {
                if (path == "/watch")
                {
                    foreach (string pair in uri.Query.TrimStart('?').Split('&'))
                        if (pair.StartsWith("v=", StringComparison.Ordinal))
                        {
                            if (id != null) throw new FormatException("The link contains more than one video ID.");
                            id = pair.Substring(2);
                        }
                }
                else if (path.StartsWith("/shorts/", StringComparison.Ordinal) || path.StartsWith("/embed/", StringComparison.Ordinal) ||
                    path.StartsWith("/live/", StringComparison.Ordinal)) id = path.Substring(path.IndexOf('/', 1) + 1);
            }
            if (id == null || !VideoId.IsMatch(id))
                throw new FormatException("Use a link to one YouTube video, not a channel or playlist.");
            return id;
        }

        private static double TimeValue(string input)
        {
            string text = (input ?? "").Trim();
            if (!Regex.IsMatch(text, @"\A(?:[0-9]{1,7}:){0,2}[0-9]{1,8}(?:\.[0-9]{1,3})?\z"))
                throw new FormatException("Use seconds, m:ss or h:mm:ss for each loop point (for example 1:30.5).");
            double value = 0;
            string[] parts = text.Split(':');
            for (int i = 0; i < parts.Length; i++)
            {
                double part = Double.Parse(parts[i], Inv);
                if (i > 0 && part >= 60) throw new FormatException("Minutes and seconds after a colon must be below 60.");
                value = value * 60 + part;
            }
            if (value > 99999999) throw new FormatException("The loop point is too large.");
            return value;
        }
    }
}
