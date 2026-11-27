using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace Visionright
{
    internal static class FrameCodec
    {
        internal const int Width = 1280;
        internal const int Height = 480;
        private static readonly ImageCodecInfo Jpeg = Array.Find(
            ImageCodecInfo.GetImageEncoders(), codec => codec.FormatID == ImageFormat.Jpeg.Guid);

        internal static byte[] Encode(Bitmap frame)
        {
            return Encode(frame, 85);
        }

        // Starts at the requested quality and only steps down when a frame would exceed the firmware limit.
        internal static byte[] Encode(Bitmap frame, int startQuality)
        {
            if (frame.Width != Width || frame.Height != Height)
                throw new ArgumentException("The wire image must be 1280x480.");
            if (startQuality < 25 || startQuality > 100) throw new ArgumentOutOfRangeException("startQuality");
            for (long quality = startQuality; quality >= 25; quality -= 10)
            {
                using (var output = new MemoryStream(256 * 1024))
                using (var parameters = new EncoderParameters(1))
                {
                    parameters.Param[0] = new EncoderParameter(Encoder.Quality, quality);
                    frame.Save(output, Jpeg, parameters);
                    if (output.Length < 450000) return Packet(output.ToArray());
                }
            }
            throw new IOException("JPEG exceeds the firmware's 450000-byte limit.");
        }

        internal static byte[] Packet(byte[] jpeg)
        {
            if (jpeg == null || jpeg.Length < 4 || jpeg[0] != 0xFF || jpeg[1] != 0xD8 ||
                jpeg[jpeg.Length - 2] != 0xFF || jpeg[jpeg.Length - 1] != 0xD9 || jpeg.Length >= 450000)
                throw new ArgumentException("Expected a complete JPEG smaller than 450000 bytes.");
            var packet = new byte[((jpeg.Length + 20 + 511) / 512) * 512];
            using (var writer = new BinaryWriter(new MemoryStream(packet)))
            {
                writer.Write(new byte[] { 0xDA, 0xDB, 0xDC, 0xDD, 2, 0, 0, 0 });
                writer.Write((ushort)Width);
                writer.Write((ushort)Height);
                writer.Write(2);
                writer.Write(jpeg.Length);
                writer.Write(jpeg);
            }
            return packet;
        }

        internal static Rectangle Fit(Size source, Size destination)
        {
            if (source.Width <= 0 || source.Height <= 0 || destination.Width <= 0 || destination.Height <= 0)
                throw new ArgumentException("Image dimensions must be positive.");
            double scale = Math.Min((double)destination.Width / source.Width, (double)destination.Height / source.Height);
            int width = Math.Max(1, (int)Math.Round(source.Width * scale));
            int height = Math.Max(1, (int)Math.Round(source.Height * scale));
            return new Rectangle((destination.Width - width) / 2, (destination.Height - height) / 2, width, height);
        }

        internal static Bitmap Pattern(int number)
        {
            var image = new Bitmap(Width, Height, PixelFormat.Format24bppRgb);
            using (Graphics graphics = Graphics.FromImage(image))
            using (var title = new Font("Segoe UI", 44, FontStyle.Bold))
            using (var detail = new Font("Segoe UI", 24))
            {
                graphics.Clear(Color.FromArgb(15, 23, 42));
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.FillRectangle(Brushes.Red, 32, 36, 180, 50);
                graphics.FillRectangle(Brushes.Lime, 232, 36, 180, 50);
                graphics.FillRectangle(Brushes.Blue, 432, 36, 180, 50);
                graphics.DrawString("THERMALRIGHT DESKTOP", title, Brushes.White, 30, 140);
                graphics.DrawString("Custom USB video | 1280 x 480 | Frame " + number, detail, Brushes.White, 34, 238);
                graphics.DrawString("TOP LEFT", detail, Brushes.White, 34, 370);
                graphics.FillEllipse(Brushes.Cyan, 900 + number % 200, 360, 50, 50);
            }
            return image;
        }
    }
}
