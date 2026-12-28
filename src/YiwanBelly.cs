using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace ThreeCats
{
    internal static class YiwanBelly
    {
        // Two separate white markings, with a strip of black fur between them.
        static readonly Rectangle upper = new Rectangle(165, 10, 746, 940);
        static readonly Rectangle lower = new Rectangle(245, 1050, 605, 398);

        internal static void Sitting(int[] pixels, int width)
        {
            // Use the upper marking as a colour mask, retaining the shadows between the legs.
            using (var stream = typeof(YiwanBelly).Assembly.GetManifestResourceStream("ThreeCats.Belly.png"))
            using (var fur = new Bitmap(stream))
            using (var tuft = new Bitmap(66, 81))
            {
                using (var g = Graphics.FromImage(tuft))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(fur, new[] { new Point(0, 9), new Point(63, 0), new Point(5, 81) }, upper, GraphicsUnit.Pixel);
                }
                for (int y = 0; y < tuft.Height; y++)
                for (int x = 0; x < tuft.Width; x++)
                {
                    // The gap narrows to the crease where the front legs meet.
                    double gap = 31 - .51 * y - Math.Abs(x - 36);
                    if (gap <= 0) continue;
                    int i = (594 + y) * width + 356 + x;
                    int color = pixels[i];
                    int light = (color >> 8) & 255;
                    Color hair = tuft.GetPixel(x, y);
                    double shade = Math.Max(0, Math.Min(1, (light - 11) / 19.0));
                    double mix = hair.A / 255.0 * shade * Math.Min(1, gap / 8);
                    int lift = (int)(mix * (hair.G - 24 - light * .8));
                    pixels[i] = color + (lift << 16) + (lift << 8) + (int)(lift * .94);
                }
            }
        }

        internal static void DrawLift(Graphics g)
        {
            using (var stream = typeof(YiwanBelly).Assembly.GetManifestResourceStream("ThreeCats.Belly.png"))
            using (var fur = new Bitmap(stream))
            using (var gap = new GraphicsPath())
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                // Keep the hanging front legs and white toes in front of the abdomen.
                gap.AddPolygon(new[] { new Point(268,464), new Point(269,512), new Point(272,553),
                    new Point(271,578), new Point(275,609), new Point(270,631), new Point(243,647), new Point(207,643), new Point(207,760),
                    new Point(376,760), new Point(376,646), new Point(334,645), new Point(313,636),
                    new Point(304,619), new Point(308,571), new Point(310,527), new Point(308,464) });
                g.SetClip(gap);
                g.DrawImage(fur, new Rectangle(232, 479, 105, 166), upper, GraphicsUnit.Pixel);
                g.DrawImage(fur, new Rectangle(240, 650, 102, 67), lower, GraphicsUnit.Pixel);
            }
        }

        internal static void DrawRoll(Graphics g, Bitmap atlas)
        {
            using (var stream = typeof(YiwanBelly).Assembly.GetManifestResourceStream("ThreeCats.Belly.png"))
            using (var fur = new Bitmap(stream))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                // The second row contains the two side poses and the belly-up pose between them.
                g.TranslateTransform(768, 256);
                using (var gap = new GraphicsPath())
                {
                    gap.AddBezier(123,172, 124,151, 145,144, 167,151);
                    gap.AddBezier(167,151, 190,157, 199,163, 198,183);
                    gap.AddBezier(198,183, 178,183, 172,199, 155,198);
                    gap.AddBezier(155,198, 149,176, 144,170, 123,175);
                    g.SetClip(gap);
                    // Sample the black flank under the markings, keeping the foreground paw clear.
                    g.DrawImage(atlas, new Rectangle(119,145,85,60), new Rectangle(651,400,43,26), GraphicsUnit.Pixel);
                    g.RotateTransform(-90);
                    g.DrawImage(fur, new Rectangle(-206, 122, 58, 52), upper, GraphicsUnit.Pixel);
                    g.DrawImage(fur, new Rectangle(-187, 174, 33, 22), lower, GraphicsUnit.Pixel);
                    g.ResetTransform();
                    g.ResetClip();
                }
                // Only a sliver is exposed between the folded legs on either side of the roll.
                g.DrawImage(fur, new[] { new Point(665,417), new Point(650,425), new Point(688,453) }, upper, GraphicsUnit.Pixel);
                g.DrawImage(fur, new[] { new Point(1153,435), new Point(1142,417), new Point(1126,455) }, upper, GraphicsUnit.Pixel);
            }
        }
    }
}
