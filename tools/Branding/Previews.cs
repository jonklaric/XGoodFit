using SkiaSharp;

namespace Branding;

/// <summary>Sheets that show icons at their real sizes on light and dark backgrounds, to judge them by.</summary>
internal static class Previews
{
    /// <summary>An icon on a sheet: a label, and its image at each size.</summary>
    public sealed record Row(string Label, Func<int, SKBitmap> Image);

    /// <summary>A light and a dark background (a light and a dark taskbar, Dock or panel).</summary>
    public static readonly (string Name, SKColor Color, SKColor Text)[] Backgrounds =
    [
        ("Light", new SKColor(0xF3, 0xF3, 0xF3), new SKColor(0x55, 0x55, 0x55)),
        ("Dark", new SKColor(0x20, 0x20, 0x20), new SKColor(0xB0, 0xB0, 0xB0)),
    ];

    private const int Pad = 16, LabelHeight = 26, CaptionHeight = 20;

    /// <summary>
    /// Each row's icon at <paramref name="sizes"/> (largest first) and its smallest size magnified
    /// <paramref name="magnify"/> times, pixel for pixel, on each background.
    /// </summary>
    public static SKBitmap Sheet(string title, IReadOnlyList<Row> rows, int[] sizes, int magnify)
    {
        int smallest = sizes.Min();
        int panelWidth = Pad + sizes.Sum(size => size + Pad) + smallest * magnify + Pad;
        int panelHeight = Pad + sizes.Max() + CaptionHeight + Pad / 2;
        int width = Pad + Backgrounds.Length * (panelWidth + Pad);
        int rowHeight = LabelHeight + panelHeight + Pad;
        int height = Pad + LabelHeight + rows.Count * rowHeight;

        var sheet = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(sheet);
        canvas.Clear(SKColors.White);
        using var titleFont = new SKFont(SKTypeface.Default, 17) { Edging = SKFontEdging.Antialias };
        using var font = new SKFont(SKTypeface.Default, 13) { Edging = SKFontEdging.Antialias };
        using var ink = new SKPaint { IsAntialias = true, Color = new SKColor(0x22, 0x22, 0x22) };
        canvas.DrawText(title, Pad, Pad + 16, SKTextAlign.Left, titleFont, ink);

        for (int r = 0; r < rows.Count; r++)
        {
            int top = Pad + LabelHeight + r * rowHeight;
            canvas.DrawText(rows[r].Label, Pad, top + 17, SKTextAlign.Left, font, ink);
            var images = sizes.ToDictionary(size => size, rows[r].Image);
            for (int b = 0; b < Backgrounds.Length; b++)
            {
                (_, SKColor color, SKColor text) = Backgrounds[b];
                float left = Pad + b * (panelWidth + Pad), panelTop = top + LabelHeight;
                using var fill = new SKPaint { Color = color };
                canvas.DrawRect(left, panelTop, panelWidth, panelHeight, fill);
                using var caption = new SKPaint { IsAntialias = true, Color = text };
                float x = left + Pad, baseline = panelTop + Pad + sizes.Max();
                foreach (int size in sizes)
                {
                    canvas.DrawBitmap(images[size], x, baseline - size);
                    canvas.DrawText($"{size}", x + size / 2f, baseline + 15, SKTextAlign.Center, font, caption);
                    x += size + Pad;
                }
                using SKImage small = SKImage.FromBitmap(images[smallest]);
                var zoomed = SKRect.Create(x, baseline - smallest * magnify, smallest * magnify, smallest * magnify);
                canvas.DrawImage(small, zoomed, new SKSamplingOptions(SKFilterMode.Nearest), null);
                canvas.DrawText($"{smallest} ×{magnify}", zoomed.MidX, baseline + 15, SKTextAlign.Center, font, caption);
            }
            foreach (SKBitmap image in images.Values)
                image.Dispose();
        }
        return sheet;
    }
}
