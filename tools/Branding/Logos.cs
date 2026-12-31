using SkiaSharp;
using static Branding.Curves;

namespace Branding;

/// <summary>
/// XGoodFit's logo and icon (branding/README.md): RMC-BestFit's two overlapping densities and its
/// blue-to-red gradient, with an X over them. Below 48 px it's drawn bolder (thicker strokes,
/// whole-pixel margins) so it stays legible; from 48 px up it's the same drawing.
/// </summary>
internal static class Logos
{
    private static readonly SKColor Blue = SKColor.Parse("#2F6BEA");
    private static readonly SKColor Violet = SKColor.Parse("#7C4DEB");
    private static readonly SKColor Rose = SKColor.Parse("#E83A62");
    private static readonly SKColor Ink = SKColor.Parse("#1E1B4B");

    public const string Idea =
        "The non-exceedance and exceedance curves cross into the X, over RMC-BestFit's pair of densities, on a light tile.";

    // A length in drawing units that's at least `pixels` wide in an image of `size` pixels.
    private static float AtLeast(float units, float pixels, int size) => MathF.Max(units, pixels * Drawing.Size / size);

    // The blue-to-red gradient, across from x0 to x1.
    private static Gradient Across(float x0, float x1) =>
        new(new SKPoint(x0, 0), new SKPoint(x1, 0), (0, Blue), (0.5f, Violet), (1, Rose));

    // The area under a curve from x0 to x1, closed along the baseline.
    private static SKPath Area(SKPath curve, float x0, float x1, float baseline)
    {
        var area = new SKPath(curve);
        area.LineTo(x1, baseline);
        area.LineTo(x0, baseline);
        area.Close();
        return area;
    }

    // A stroke's outline, with round caps and joins.
    private static SKPath Outline(SKPath path, float width)
    {
        using var paint = new SKPaint { Style = SKPaintStyle.Stroke, StrokeWidth = width, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round };
        var outline = new SKPath();
        paint.GetFillPath(path, outline);
        return outline;
    }

    // Two strokes crossing, the second over the first with a gap around it.
    private static (SKPath Under, SKPath Over) OverUnder(SKPath under, SKPath over, float width, float gap) =>
        (Outline(under, width).Op(Outline(over, width + 2 * gap), SKPathOp.Difference) ?? throw new InvalidOperationException("Path operation failed."),
         Outline(over, width));

    // A tile: a rounded square inset by `margin`, snapped to whole pixels in an image of `size` pixels.
    private static SKPath Tile(int size, out float margin)
    {
        float pixel = Drawing.Size / size;
        margin = MathF.Max(1, MathF.Round(16 / pixel)) * pixel;
        float side = Drawing.Size - 2 * margin;
        return RoundedSquare(margin, margin, side, side * 0.225f);
    }

    // RMC-BestFit's arrangement: a lower density on the left, a taller one on the right, overlapping.
    private static (SKPath Left, SKPath Right) Pair(float baseline, float x0, float x1, float leftMode, float leftHeight, float rightMode, float rightHeight)
    {
        float Left(float x) => baseline - leftHeight * Bell(x, leftMode, 26, 36);
        float Right(float x) => baseline - rightHeight * Bell(x, rightMode, 30, 36);
        return (Area(Plot(new SKPath(), Left, x0, x1, 24), x0, x1, baseline), Area(Plot(new SKPath(), Right, x0, x1, 24), x0, x1, baseline));
    }

    public static Drawing Draw(int size)
    {
        SKPath tile = Tile(size, out float margin);
        // The densities rise from the tile's foot, their peaks between the X's arms.
        float foot = Drawing.Size - margin;
        (SKPath left, SKPath right) = Pair(foot, margin, foot, 88, foot - 128, 168, foot - 98);
        left = Clip(left, tile);
        right = Clip(right, tile);

        // The X: a distribution's non-exceedance probability (its CDF, rising) and its exceedance
        // probability (falling), crossing at the median.
        static float Cdf(float x) => 1 / (1 + MathF.Exp(-(x - 128) / 20));
        SKPath rising = Plot(new SKPath(), x => 200 - 144 * Cdf(x), 56, 200, 16);
        SKPath falling = Plot(new SKPath(), x => 56 + 144 * Cdf(x), 56, 200, 16);
        // At 16 px a gap would break the X up: the arms cross solid.
        (SKPath under, SKPath over) = OverUnder(falling, rising, AtLeast(20, 2, size), size <= 16 ? 0 : AtLeast(8, 1, size));

        float edge = AtLeast(2, 0.375f, size);
        return new Drawing()
            .Fill(tile, new Gradient(new SKPoint(0, margin), new SKPoint(0, Drawing.Size - margin), (0, SKColors.White), (1, SKColor.Parse("#ECEAFB"))))
            .Stroke(Inset(tile, edge / 2), Ink.WithAlpha(36), edge)
            .Fill(left, Across(margin, foot)).Fill(right, new Brush(SKColors.Black, Across(margin, foot), 0.8f))
            .Fill(under, Ink).Fill(over, Ink);
    }

    private static SKPath Clip(SKPath path, SKPath clip) =>
        path.Op(clip, SKPathOp.Intersect) ?? throw new InvalidOperationException("Path operation failed.");

    // A tile's outline moved in by `inset`, for an edge drawn inside it.
    private static SKPath Inset(SKPath tile, float inset)
    {
        SKRect bounds = tile.Bounds;
        return RoundedSquare(bounds.Left + inset, bounds.Top + inset, bounds.Width - 2 * inset, (bounds.Width - 2 * inset) * 0.225f);
    }
}
