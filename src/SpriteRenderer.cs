using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ThreeCats
{
    public sealed class SpriteRenderer : IDisposable
    {
        private readonly int[] source;
        private int[] dressed;
        public bool WearScarf { get; set; }
        private readonly int sourceWidth;
        private readonly int sourceHeight;
        private readonly double[] centers = { 393, 904, 1441 };
        private readonly int[] edges = { 0, 610, 1220, 1774 };
        private readonly double[,] eyeCentersX = { { 333, 453 }, { 845, 955 }, { 1375, 1494 } };
        private readonly double[] eyeCentersY = { 243, 245, 249 };
        private Bitmap frame;
        private int[] pixels;
        public const double Aspect = 887.0 / 1774.0;

        public SpriteRenderer()
        {
            using (var stream = typeof(SpriteRenderer).Assembly.GetManifestResourceStream("ThreeCats.Cats.png"))
            using (var original = new Bitmap(stream))
            using (var converted = new Bitmap(original.Width, original.Height, PixelFormat.Format32bppPArgb))
            {
                using (var graphics = Graphics.FromImage(converted)) graphics.DrawImageUnscaled(original, 0, 0);
                sourceWidth = converted.Width;
                sourceHeight = converted.Height;
                source = new int[sourceWidth * sourceHeight];
                var data = converted.LockBits(new Rectangle(0, 0, sourceWidth, sourceHeight), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                try { Marshal.Copy(data.Scan0, source, 0, source.Length); }
                finally { converted.UnlockBits(data); }
                YiwanChest.Sitting(source, sourceWidth);
                YiwanBelly.Sitting(source, sourceWidth);
            }
        }

        public Bitmap Render(int width, double[] horizontal, double[] vertical, double musicMix, double energy, double time)
        {
            return RenderCore(width, (int)Math.Round(width * Aspect), (double)width / sourceWidth, 0, 0, 3, horizontal, vertical, musicMix, energy, time);
        }

        public static Size CatFrameSize(int groupWidth)
        {
            return new Size(Math.Max(1, (int)Math.Ceiling(groupWidth * 850.0 / 1774)), Math.Max(1, (int)Math.Round(groupWidth * Aspect)));
        }

        public static Point CatFootOffset(int groupWidth)
        {
            return new Point((int)Math.Round(groupWidth * 425.0 / 1774), (int)Math.Round(groupWidth * 825.0 / 1774));
        }

        private static double BodyAngle(double musicMix, double energy, double time)
        {
            return Math.Sin(time * 3.5) * (.008 + energy * .014) * musicMix;
        }

        private static double HeadAngle(int cat, double horizontal, double musicMix, double energy, double time, double pat)
        {
            return (horizontal * .065 + (cat == 1 ? -.085 : .085) * pat) * (1 - musicMix) + Math.Sin(time * 3.5) * (.025 + energy * .055) * musicMix;
        }

        private static double HeadOffsetY(double vertical, double musicMix, double energy, double time, double pat)
        {
            return (vertical * 9 - 12 * pat) * (1 - musicMix) + Math.Sin(time * 7) * (3 + energy * 13) * musicMix;
        }

        private static double HeadBlend(double y)
        {
            double blend = Math.Max(0, Math.Min(1, (480 - y) / 155.0));
            return blend * blend * (3 - 2 * blend);
        }

        internal static CostumePose GetCostumePose(int cat, int width, double horizontal, double vertical,
            double musicMix, double energy, double time, double pat)
        {
            double body = BodyAngle(musicMix, energy, time);
            double head = HeadAngle(cat, horizontal, musicMix, energy, time, pat);
            double x = horizontal * 13 * (1 - musicMix);
            double y = HeadOffsetY(vertical, musicMix, energy, time, pat);
            double crownY = cat == 2 ? 145 : 135;
            double neckY = cat == 0 ? 360 : cat == 1 ? 391 : 370;
            double scale = width / 1774.0;
            return new CostumePose(WarpLandmark(crownY, x, y, head, body, scale),
                WarpLandmark(neckY, x, y, head, body, scale), (float)((body + head) * 180 / Math.PI),
                width / 600f * (cat == 1 ? 1.06f : cat == 2 ? .96f : 1f));
        }

        private static PointF WarpLandmark(double y, double offsetX, double offsetY, double head, double body, double scale)
        {
            // The sprite uses the inverse of this transform to sample the face.
            double blend = HeadBlend(y);
            double angle = head * blend;
            double x = offsetX * blend - Math.Sin(angle) * (y - 335);
            double relativeY = 335 + offsetY * blend + Math.Cos(angle) * (y - 335) - 825;
            return new PointF((float)((425 + Math.Cos(body) * x - Math.Sin(body) * relativeY) * scale),
                (float)((825 + Math.Sin(body) * x + Math.Cos(body) * relativeY) * scale));
        }

        public Bitmap RenderCat(int cat, int groupWidth, double horizontal, double vertical, double musicMix, double energy,
            double time, double lids = 0, double pat = 0)
        {
            if (cat < 0 || cat >= 3) throw new ArgumentOutOfRangeException("cat");
            if (groupWidth < 1) throw new ArgumentOutOfRangeException("groupWidth");
            Size size = CatFrameSize(groupWidth);
            double[] gazeX = new double[3], gazeY = new double[3];
            gazeX[cat] = horizontal;
            gazeY[cat] = vertical;
            return RenderCore(size.Width, size.Height, groupWidth / 1774.0, centers[cat] - 425, cat, cat + 1,
                gazeX, gazeY, musicMix, energy, time, lids, pat);
        }

        private Bitmap RenderCore(int width, int height, double scale, double originX, int firstCat, int endCat, double[] horizontal, double[] vertical, double musicMix, double energy, double time, double lids = 0, double pat = 0)
        {
            if (frame == null || frame.Width != width || frame.Height != height)
            {
                if (frame != null) frame.Dispose();
                frame = new Bitmap(width, height, PixelFormat.Format32bppPArgb);
                pixels = new int[width * height];
            }
            Array.Clear(pixels, 0, pixels.Length);

            // A continuous inverse warp bends the neck without exposing a layer seam.
            double sway = BodyAngle(musicMix, energy, time);
            for (int cat = firstCat; cat < endCat; cat++)
            {
                int[] artwork = source;
                if (cat == 1 && WearScarf)
                {
                    if (dressed == null) dressed = NewYearScarf.Dress(source, sourceWidth, false);
                    artwork = dressed;
                }
                double center = centers[cat];
                double headAngle = HeadAngle(cat, horizontal[cat], musicMix, energy, time, pat);
                double offsetX = horizontal[cat] * 13 * (1 - musicMix);
                double offsetY = HeadOffsetY(vertical[cat], musicMix, energy, time, pat);
                double bodyCos = Math.Cos(sway);
                double bodySin = Math.Sin(sway);
                int fromX = Math.Max(0, (int)((edges[cat] - 28 - originX) * scale));
                int toX = Math.Min(width, (int)Math.Ceiling((edges[cat + 1] + 28 - originX) * scale));
                for (int y = 0; y < height; y++)
                {
                    double sourceY = (y + 0.5) / scale;
                    double blend = HeadBlend(sourceY);
                    double cosine = Math.Cos(headAngle * blend);
                    double sine = Math.Sin(headAngle * blend);
                    for (int x = fromX; x < toX; x++)
                    {
                        double dx = (x + 0.5) / scale + originX - center;
                        double dy = sourceY - 825;
                        double bodyX = center + bodyCos * dx + bodySin * dy;
                        double bodyY = 825 - bodySin * dx + bodyCos * dy;
                        double headX = bodyX - center - offsetX * blend;
                        double headY = bodyY - 335 - offsetY * blend;
                        int sampleX = (int)Math.Floor(center + cosine * headX + sine * headY);
                        int sampleY = (int)Math.Floor(335 - sine * headX + cosine * headY);
                        if (sampleX < edges[cat] || sampleX >= edges[cat + 1] || sampleY < 0 || sampleY >= sourceHeight) continue;
                        if (lids > 0 && Math.Abs(sampleY - eyeCentersY[cat]) < 46)
                            sampleY = LidSample(cat, ref sampleX, sampleY, lids, pat);
                        // Deform only the iris interior. Eye outlines and original eye colors stay anchored.
                        if (sampleY > 222 && sampleY < 273 && lids < .9)
                        {
                            for (int eye = 0; eye < 2; eye++)
                            {
                                double eyeX = sampleX - eyeCentersX[cat, eye];
                                double eyeY = sampleY - eyeCentersY[cat];
                                double distance = eyeX * eyeX / 400.0 + eyeY * eyeY / 289.0;
                                if (distance >= 1) continue;
                                double weight = Math.Min(1, (1 - distance) * 2);
                                sampleX = (int)Math.Floor(sampleX - horizontal[cat] * 7 * weight + 0.5);
                                sampleY = (int)Math.Floor(sampleY - vertical[cat] * 5 * weight + 0.5);
                                break;
                            }
                        }
                        int color = artwork[sampleY * sourceWidth + sampleX];
                        if ((color & unchecked((int)0xff000000)) != 0) pixels[y * width + x] = color;
                    }
                }
            }
            var locked = frame.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            try { Marshal.Copy(pixels, 0, locked.Scan0, pixels.Length); }
            finally { frame.UnlockBits(locked); }
            return frame;
        }

        // Draw the lids in source coordinates so that they rotate with the head.
        private int LidSample(int cat, ref int x, int y, double lids, double pat)
        {
            int eye = x < centers[cat] ? 0 : 1;
            double dx = x - eyeCentersX[cat, eye];
            if (Math.Abs(dx) >= 37) return y;
            double center = eyeCentersY[cat] + dx * (eye == 0 ? .21 : -.21);
            double radius = Math.Sqrt(1 - dx * dx / (37 * 37));
            double edge = 29 * radius;
            double dy = y - center;
            if (Math.Abs(dy) > edge + 10) return y;
            double arc = 4 + (pat * 2 - 1) * (dx * dx / 110 - 5);
            double line = (1 - lids) * center + lids * (eyeCentersY[cat] + arc);
            double distance = Math.Abs(y - line);
            double gap = edge * (1 - lids);
            if (distance < gap) return y;
            if (Math.Abs(dx) <= 30 && distance < gap + 5 * lids * radius)
            {
                x = (int)eyeCentersX[cat, eye] + (int)(dx * .18);
                return (int)eyeCentersY[cat];
            }
            // Pull fur from just above and below the open eye, tapering at the corners.
            double side = y < line ? -1 : 1;
            double span = edge + 10 + side * (center - line) - gap;
            if (span <= 0) return y;
            double progress = (distance - gap) / span;
            return (int)Math.Round(center + side * (edge + 10 * progress));
        }

        public void Dispose() { if (frame != null) frame.Dispose(); }
    }
}
