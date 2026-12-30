using System;
using System.Drawing;
using ThreeCats;

internal static class RendererTests
{
    private static void Assert(bool condition, string label)
    {
        if (!condition)
        {
            throw new Exception(label);
        }
    }

    private static int CountChangedPixels(Bitmap previous, Bitmap current)
    {
        int changedPixels = 0;
        for (int y = 0; y < previous.Height; y++)
        {
            for (int x = 0; x < previous.Width; x++)
            {
                if (previous.GetPixel(x, y) != current.GetPixel(x, y))
                {
                    changedPixels++;
                }
            }
        }
        return changedPixels;
    }

    private static void Main()
    {
        Assert(SpriteRenderer.CatFrameSize(1774) == new Size(850, 887), "Full resolution canvas");
        Assert(SpriteRenderer.CatFrameSize(1) == new Size(1, 1), "Minimum canvas dimensions");
        Assert(SpriteRenderer.CatFootOffset(1774) == new Point(425, 825), "Full resolution foot pivot");
        Assert(SpriteRenderer.CatFrameSize(600) == new Size(288, 300), "Scaled canvas rounding");
        Assert(SpriteRenderer.CatFootOffset(600) == new Point(144, 279), "Scaled foot pivot rounding");

        int[] centers = { 393, 904, 1441 };
        int[] sourceEdges = { 0, 610, 1220, 1774 };
        using (var renderer = new SpriteRenderer())
        using (var groupRenderer = new SpriteRenderer())
        {
            Bitmap group = groupRenderer.Render(1774, new double[3], new double[3], 0, 0, 0);
            Assert(group.GetPixel(394, 386).G > 120 && group.GetPixel(304, 378).G > 120
                && group.GetPixel(482, 378).G > 120, "Yiwan keeps a wide white ruff under the chin");
            Assert(group.GetPixel(394, 464).G > 175 && group.GetPixel(394, 526).G > 175 &&
                group.GetPixel(394, 583).G < 100, "Original white chest ruff ends above the belly tuft");
            Assert(group.GetPixel(392, 614).G > 150 && group.GetPixel(392, 630).G > 120,
                "A little white belly fur shows between seated Yiwan's legs");
            Assert(group.GetPixel(366, 614).G < 95 && group.GetPixel(418, 614).G < 95 &&
                group.GetPixel(392, 658).G < 95, "Front legs and the lower crease stay dark");
            for (int cat = 0; cat < 3; cat++)
            {
                Bitmap single = renderer.RenderCat(cat, 1774, 0, 0, 0, 0, 0);
                int mismatches = 0;
                for (int y = 0; y < 887; y++)
                {
                    for (int x = 0; x < 850; x++)
                    {
                        int sourceX = x + centers[cat] - 425;
                        int expectedArgb = 0;
                        if (sourceX >= sourceEdges[cat] && sourceX < sourceEdges[cat + 1])
                        {
                            expectedArgb = group.GetPixel(sourceX, y).ToArgb();
                        }
                        if (single.GetPixel(x, y).ToArgb() != expectedArgb)
                        {
                            mismatches++;
                        }
                    }
                }
                Assert(mismatches == 0, "Cat " + cat + " crop equality and transparent identity boundaries");

                using (var previous = (Bitmap)single.Clone())
                {
                    Bitmap repeated = renderer.RenderCat(cat, 1774, 0, 0, 0, 0, 0);
                    Assert(object.ReferenceEquals(single, repeated), "Cat " + cat + " output bitmap reuse");
                    Bitmap looking = renderer.RenderCat(cat, 1774, 1, 1, 0, 0, 0);
                    Assert(CountChangedPixels(previous, looking) > 0, "Cat " + cat + " gaze response");
                }

                using (var previous = (Bitmap)renderer.RenderCat(cat, 1774, 0, 0, 1, 0.5, 1).Clone())
                {
                    Bitmap looking = renderer.RenderCat(cat, 1774, 1, 1, 1, 0.5, 1);
                    Assert(CountChangedPixels(previous, looking) > 0, "Cat " + cat + " pupil response during music");
                }
                foreach (int width in new[] { 240, 300, 600, 1200 })
                using (var open = (Bitmap)renderer.RenderCat(cat, width, 0, 0, 0, 0, 0).Clone())
                {
                    if (cat == 0)
                        Assert(open.GetPixel(424 * width / 1774, 615 * width / 1774).G > 120,
                            "Seated belly fur remains visible at width " + width);
                    Bitmap closed = renderer.RenderCat(cat, width, 0, 0, 0, 0, 0, 1);
                    int left = 0, right = 0;
                    for (int y = 0; y < closed.Height; y++)
                    for (int x = 0; x < closed.Width; x++)
                    {
                        if (open.GetPixel(x, y) == closed.GetPixel(x, y)) continue;
                        Assert(y >= .11 * width && y <= .17 * width, "Blink stays in eye region");
                        if (x < closed.Width / 2) left++;
                        else right++;
                    }
                    Assert(left > 0 && right > 0, "Both eyes blink at width " + width);
                    Bitmap pat = renderer.RenderCat(cat, width, 0, 0, 0, 0, 0, 1, 1);
                    Assert(CountChangedPixels(open, pat) > left + right, "Pat also moves head");
                    Assert(CountChangedPixels(open, renderer.RenderCat(cat, width, 0, 0, 0, 0, 0)) == 0,
                        "Expression returns to exact original pixels");
                }
                Console.WriteLine("Cat " + cat + " identity, gaze, music and cache checks passed");
            }
            Bitmap resized = renderer.RenderCat(0, 600, 0, 0, 0, 0, 0);
            Assert(resized.Size == new Size(288, 300), "Output cache resize dimensions");
            using (var normal = (Bitmap)renderer.Render(600, new double[3], new double[3], 0, 0, 0).Clone())
            {
                renderer.WearScarf = true;
                Bitmap festive = renderer.Render(600, new double[3], new double[3], 0, 0, 0);
                Assert(CountChangedPixels(normal, festive) > 1000, "Visible scarf on Erwan");
                for (int y = 0; y < normal.Height; y++)
                for (int x = 0; x < normal.Width; x++)
                    if (normal.GetPixel(x, y) != festive.GetPixel(x, y))
                        Assert(x > 225 && x < 375 && y > 106 && y < 205, "Scarf limited to Erwan's neck and chest");
                renderer.WearScarf = false;
                Assert(CountChangedPixels(normal, renderer.Render(600, new double[3], new double[3], 0, 0, 0)) == 0,
                    "Removing scarf restores original pixels");
            }
        }
        Console.WriteLine("Renderer tests passed");
    }
}
