using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;

namespace ThreeCats
{
    internal static class NewYearScarf
    {
        static readonly Lazy<Bitmap> scarf = new Lazy<Bitmap>(() => LoadScarf(false));
        static readonly Lazy<Bitmap> band = new Lazy<Bitmap>(() => LoadScarf(true));
        static readonly Lazy<Bitmap> knit = new Lazy<Bitmap>(() => LoadScarf(false, true));

        // Keep the tufts and their contact shadows. Fade only the surrounding coat into each pose.
        static Bitmap LoadScarf(bool side, bool onlyFabric = false)
        {
            using (var stream = typeof(NewYearScarf).Assembly.GetManifestResourceStream("ThreeCats.Scarf.png"))
            using (var original = new Bitmap(stream))
            {
                var patch = side ? original.Clone(new Rectangle(20, 28, 254, 184), PixelFormat.Format32bppArgb)
                    : new Bitmap(original);
                var area = new Rectangle(Point.Empty, patch.Size);
                var data = patch.LockBits(area, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                try
                {
                    int[] pixels = new int[patch.Width * patch.Height];
                    Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
                    for (int y = 0; y < area.Height; y++)
                    for (int x = 0; x < area.Width; x++)
                    {
                        int edge = Math.Min(Math.Min(x, area.Width - 1 - x), Math.Min(y, area.Height - 1 - y));
                        int tail = side ? edge : Math.Max(266 - y, 522 - x - y / 2);
                        int alpha = Math.Max(0, Math.Min(255, 5 * Math.Min(edge, tail)));
                        int i = y * area.Width + x;
                        int color = pixels[i];
                        if (onlyFabric)
                        {
                            int red = (color >> 16) & 255, green = (color >> 8) & 255, blue = color & 255;
                            // Isolate the red fibre and gold embroidery from Erwan's cream fur.
                            bool embroidery = x >= 286 && x <= 373 && y >= 94 && y <= 206 &&
                                green > 65 && green - blue > 32;
                            int fabric = embroidery ? green - blue - 27 : red - green - Math.Max(35, green / 2);
                            alpha = Math.Min(alpha, Math.Max(0, Math.Min(255, fabric * 13)));
                            if (!embroidery && alpha < 255)
                                color = (red << 16) | (Math.Min(green, red / 2) << 8) | Math.Min(blue, red / 2);
                        }
                        pixels[i] = (color & 0xffffff) | (alpha << 24);
                    }
                    Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
                }
                finally { patch.UnlockBits(data); }
                return patch;
            }
        }

        internal static bool InSeason(DateTime date)
        {
            var calendar = new ChineseLunisolarCalendar();
            if (date < calendar.MinSupportedDateTime || date >= calendar.MaxSupportedDateTime.Date) return false;
            if (calendar.GetMonth(date) == 1 && calendar.GetDayOfMonth(date) <= 15) return true;
            DateTime tomorrow = date.AddDays(1);
            return calendar.GetMonth(tomorrow) == 1 && calendar.GetDayOfMonth(tomorrow) == 1;
        }

        // Composite once in the original sprite coordinates, before head motion or pose blending.
        internal static int[] Dress(int[] source, int width, bool daily)
        {
            var dressed = new int[source.Length];
            using (var canvas = new Bitmap(width, source.Length / width, PixelFormat.Format32bppPArgb))
            {
                var area = new Rectangle(Point.Empty, canvas.Size);
                var data = canvas.LockBits(area, ImageLockMode.WriteOnly, canvas.PixelFormat);
                try { Marshal.Copy(source, 0, data.Scan0, source.Length); }
                finally { canvas.UnlockBits(data); }
                using (var graphics = Graphics.FromImage(canvas))
                {
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    if (daily) DrawPoses(graphics, scarf.Value);
                    else Draw(graphics, scarf.Value, 901, 366, 340, 270, 0);
                }
                data = canvas.LockBits(area, ImageLockMode.ReadOnly, canvas.PixelFormat);
                try { Marshal.Copy(data.Scan0, dressed, 0, dressed.Length); }
                finally { canvas.UnlockBits(data); }
            }
            // Keep the original silhouette and the light whiskers over the knitted edge.
            for (int i = 0; i < source.Length; i++)
                if ((uint)source[i] >> 24 < 230 || (!daily && i < width * 372 && (source[i] & 255) > 222))
                    dressed[i] = source[i];
            return dressed;
        }

        internal static void DrawLifted(Graphics graphics)
        {
            Draw(graphics, scarf.Value, 767, 330, 277, 230, -5);
        }

        // Anchor the inside of the collar under the chin. The longer end points down and left.
        static void Draw(Graphics g, Bitmap scarf, float x, float y, float width, float height, float angle)
        {
            var saved = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(angle);
            g.ScaleTransform(width / 550, height / 455);
            g.DrawImage(scarf, new Rectangle(-253, -69, scarf.Width, scarf.Height));
            g.Restore(saved);
        }

        // Side views expose the knitted band at the back of the neck, with the knot hidden.
        static void Side(Graphics g, float x, float y, float angle, float length)
        {
            var saved = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(angle - 16);
            g.ScaleTransform(length / 254, .29f);
            g.DrawImage(band.Value, new Rectangle(-22, -10, 254, 184));
            g.Restore(saved);
        }

        internal static void DrawDragon(Graphics g, CostumePose pose)
        {
            var saved = g.Save();
            g.TranslateTransform(pose.Scarf.X, pose.Scarf.Y);
            g.RotateTransform(pose.Angle);
            // The pose already moves the anchor. Keep the embroidered character readable.
            g.ScaleTransform(pose.Scale, pose.Scale);
            Draw(g, scarf.Value, 0, -8, 95, 65, 0);
            g.Restore(saved);
        }

        internal static void DrawKnitted(Graphics g, int cat, CostumePose pose, int padding)
        {
            var saved = g.Save();
            g.TranslateTransform(pose.Scarf.X + padding, pose.Scarf.Y + padding);
            g.RotateTransform(pose.Angle);
            g.ScaleTransform(pose.Scale, pose.Scale);
            Draw(g, knit.Value, 0, cat == 0 ? 1 : 2, cat == 0 ? 94 : 91, cat == 0 ? 70 : 66, 0);
            g.Restore(saved);
        }

        static void DrawPoses(Graphics g, Bitmap scarf)
        {
            for (int i = 0; i < 24; i++)
            {
                var saved = g.Save();
                g.TranslateTransform(i % 6 * 256, i / 6 * 256);
                g.SetClip(new Rectangle(0, 0, 256, 256));
                switch (i)
                {
                    case 0: case 6: case 12: Draw(g, scarf, 141, 109, 103, 78, 0); break;
                    case 1: Draw(g, scarf, 139, 128, 104, 72, 0); break;
                    case 2: Draw(g, scarf, 120, 202, 93, 39, -4); break;
                    case 3: case 4:
                        g.IntersectClip(new Rectangle(0, 0, 256, 229));
                        Draw(g, scarf, 101, i == 3 ? 220 : 214, 86, 38, -6);
                        break;
                    case 5: Draw(g, scarf, 83, 188, 94, 49, -5); break;
                    case 7: Draw(g, scarf, 133, 138, 101, 62, -26); break;
                    case 8: Draw(g, scarf, 78, 196, 84, 43, -39); break;
                    case 9: Draw(g, scarf, 85, 169, 76, 39, -143); break;
                    case 10: Draw(g, scarf, 151, 181, 91, 54, 83); break;
                    case 11: Draw(g, scarf, 160, 144, 93, 71, -22); break;
                    case 13: Side(g, 119, 91, 29, 95); break;
                    case 14: Side(g, 112, 94, 29, 95); break;
                    case 15: Side(g, 122, 100, 29, 95); break;
                    case 16: Side(g, 126, 102, 29, 95); break;
                    case 17: Side(g, 128, 143, 60, 94); break;
                    case 18: case 19: case 21: case 22: Side(g, 122, 143, 62, 91); break;
                    case 20: case 23: Side(g, 116, 115, 29, 95); break;
                }
                g.Restore(saved);
            }
        }
    }
}
