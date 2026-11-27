using System.Globalization;

namespace Visionright
{
    internal enum VideoFit { Fit, Fill, Stretch }

    // Value type: the studio's editable picture settings are copied with each settings snapshot.
    internal struct VideoFraming
    {
        internal VideoFit Mode;
        internal int Zoom, X, Y, YouTubeSize;
        internal static VideoFraming Default
        {
            get { return new VideoFraming { Mode = VideoFit.Fit, Zoom = 100, X = 50, Y = 50, YouTubeSize = 100 }; }
        }

        internal string ToMessage()
        {
            return string.Format(CultureInfo.InvariantCulture,
                "{{\"type\":\"framing\",\"mode\":{0},\"zoom\":{1},\"x\":{2},\"y\":{3},\"youtubeSize\":{4}}}",
                (int)Mode, Zoom, X, Y, YouTubeSize);
        }
    }
}
