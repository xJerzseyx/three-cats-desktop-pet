using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ThreeCats
{
    internal static class YiwanChest
    {
        // Recolour light chest hairs in the original pose, keeping the outline and dark leg shadows.
        static void Trim(int[] pixels, int stride, int cx, int cy, int radius, int depth, int angle,
            int minY = 0, int maxX = int.MaxValue, bool sitting = false)
        {
            double sin = Math.Sin(angle * Math.PI / 180);
            double cos = Math.Cos(angle * Math.PI / 180);
            int extent = radius + depth;
            int left = Math.Max(0, cx - extent), right = Math.Min(Math.Min(maxX, cx + extent), stride - 1);
            int top = Math.Max(minY, cy - extent), bottom = Math.Min(cy + extent, pixels.Length / stride - 1);
            int width = right - left + 1;
            var original = new int[width * (bottom - top + 1)];
            for (int y = top; y <= bottom; y++)
                Array.Copy(pixels, y * stride + left, original, (y - top) * width, width);
            for (int y = top; y <= bottom; y++)
            for (int x = left; x <= right; x++)
            {
                double u = ((x - cx) * cos + (y - cy) * sin) / radius;
                if (Math.Abs(u) > 1) continue;
                double v = ((y - cy) * cos - (x - cx) * sin) / depth;
                if (v < -.23 || v > 1) continue;
                int i = y * stride + x;
                int color = pixels[i];
                int light = (color >> 8) & 255;
                if ((uint)color >> 24 < 205) continue;
                int red = (color >> 16) & 255;
                if (v < .18 && Math.Abs(u) > .56 && light > 235) continue;
                // The long right whisker crosses the edge of the seated cat's ruff.
                if (sitting && x > 514 && red - light < 16 && Math.Abs(x - 526 - .8 * (y - 396)) < 2.5) continue;
                // Follow the direction and uneven tips of the original short hairs.
                double tuft = Math.Sin(26 * u + 4 * Math.Sin(18 * u)) + .6 * Math.Sin(107 * u + 5 * Math.Sin(34 * u));
                double edge = -.17 * u * u + .009 * tuft + (light - 194) * .0008;
                if (v < edge) continue;

                // Suppress the old bib's antialiased outline, including its dark fringe.
                double fringe = 1;
                if (light < 95)
                {
                    int step = radius > 60 ? 7 : 2;
                    int distance = step + 1;
                    for (int row = Math.Max(top, y - step); row <= Math.Min(bottom, y + step); row++)
                    for (int col = Math.Max(left, x - step); col <= Math.Min(right, x + step); col++)
                    {
                        if (((original[(row - top) * width + col - left] >> 8) & 255) > 115)
                            distance = Math.Min(distance, Math.Max(Math.Abs(col - x), Math.Abs(row - y)));
                    }
                    if (distance > step) continue;
                    fringe = Math.Min(1, (step + 1 - distance) * 1.4 / step);
                }
                double strand = (light - 206) * .25 * Math.Max(0, Math.Min(1, (light - 164) / 45.0));
                int shade = (int)(55 + strand + 4 * u * u - 9 * v);
                double mix = fringe * Math.Min(1, (v - edge) * Math.Min(17, depth));
                int r = (int)(red * (1 - mix) + (shade + 10) * mix);
                int g = (int)(light * (1 - mix) + shade * mix);
                int b = (int)((color & 255) * (1 - mix) + (shade - 1) * mix);
                pixels[i] = (color & unchecked((int)0xff000000)) | (r << 16) | (g << 8) | b;
            }
        }

        internal static void Sitting(int[] pixels, int width)
        {
            Trim(pixels, width, 394, 398, 139, 171, 0, sitting: true);
        }

        internal static void Lifted(Bitmap image)
        {
            var rect = new Rectangle(0, 310, image.Width, 156);
            var data = image.LockBits(rect, ImageLockMode.ReadWrite, image.PixelFormat);
            try
            {
                var pixels = new int[rect.Width * rect.Height];
                Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
                Trim(pixels, rect.Width, 295, 36, 97, 102, -3);
                Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            }
            finally { image.UnlockBits(data); }
        }

        internal static void Daily(int[] pixels)
        {
            // Anchors follow the chin through each visible turn. Eating hides the ruff.
            for (int i = 0; i < 24; i++)
            {
                int x = i % 6 * 256, y = i / 6 * 256;
                switch (i)
                {
                    case 0: case 6: case 12: Trim(pixels, 1536, x+143, y+123, 43, 47, 0); break;
                    case 1: Trim(pixels, 1536, x+145, y+142, 42, 40, 0); break;
                    case 2: Trim(pixels, 1536, x+128, y+201, 31, 20, 0); break;
                    case 3: Trim(pixels, 1536, x+109, y+222, 18, 5, 0); break;
                    case 4: Trim(pixels, 1536, x+107, y+214, 24, 13, -3); break;
                    case 5: Trim(pixels, 1536, x+113, y+199, 31, 24, 0); break;
                    case 7: Trim(pixels, 1536, x+148, y+145, 43, 42, -24); break;
                    case 8: Trim(pixels, 1536, x+86, y+190, 41, 33, -29); break;
                    case 9: Trim(pixels, 1536, x+98, y+177, 33, 30, -136, y+158, x+123); break;
                    case 10: Trim(pixels, 1536, x+154, y+187, 32, 32, 78); break;
                    case 11: Trim(pixels, 1536, x+174, y+151, 46, 53, -18); break;
                    case 13: Trim(pixels, 1536, x+176, y+137, 32, 44, 13); break;
                    case 14: Trim(pixels, 1536, x+183, y+140, 32, 44, 15); break;
                    case 15: Trim(pixels, 1536, x+194, y+143, 29, 38, 14); break;
                    case 16: Trim(pixels, 1536, x+199, y+144, 29, 41, 15); break;
                    case 20: case 23: Trim(pixels, 1536, x+181, y+177, 31, 37, 14); break;
                }
            }
        }
    }
}
