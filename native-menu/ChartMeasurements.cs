using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

// Diagram canvases need a drawing context only when they actually render.
// A single scratch context per thread is enough for the invariant text
// measurements performed while their geometry is being arranged.
public static class ChartMeasurements
{
    [ThreadStatic] private static Font defaultFont;
    [ThreadStatic] private static Bitmap measurementBitmap;
    [ThreadStatic] private static Graphics measurementGraphics;
    [ThreadStatic] private static Font canvasFont;
    [ThreadStatic] private static Font labelFont;
    [ThreadStatic] private static Dictionary<string, Size> canvasSizes;
    [ThreadStatic] private static Dictionary<string, Size> labelSizes;
    private const int CacheCapacity = 4096;

    public static Font DefaultFont()
    {
        return defaultFont ??= new Font(FontFamily.GenericSansSerif, 12);
    }

    public static Graphics MeasurementGraphics(Graphics current)
    {
        if (current != null) return current;
        if (measurementGraphics == null)
        {
            measurementBitmap = new Bitmap(1, 1);
            measurementGraphics = Graphics.FromImage(measurementBitmap);
        }
        return measurementGraphics;
    }

    private static Dictionary<string, Size> Cache(ref Font cachedFont,
        Font font, ref Dictionary<string, Size> cache)
    {
        if (cache == null) cache = new Dictionary<string, Size>(StringComparer.Ordinal);
        if (!ReferenceEquals(cachedFont, font))
        {
            cache.Clear();
            cachedFont = font;
        }
        return cache;
    }

    private static void Remember(Dictionary<string, Size> cache, string text, Size size)
    {
        // Bound the cache even when a document contains tens of thousands of
        // distinct expressions. Keep unusually large expressions out of it.
        if (cache.Count == CacheCapacity) cache.Clear();
        cache[text] = size;
    }

    public static Size MeasureCanvas(IDeviceContext context, string text, Font font,
        Size proposed, TextFormatFlags flags)
    {
        // Only cache on our unchanged scratch surface, for the editor's
        // unbounded measurements with the original formatting flags.
        if (!ReferenceEquals(context, measurementGraphics) || font == null || text == null || text.Length > 512 ||
            proposed.Width != int.MaxValue || proposed.Height != int.MaxValue || (int)flags != 268437760)
            return TextRenderer.MeasureText(context, text, font, proposed, flags);
        var cache = Cache(ref canvasFont, font, ref canvasSizes);
        if (cache.TryGetValue(text, out var size)) return size;
        size = TextRenderer.MeasureText(context, text, font, proposed, flags);
        Remember(cache, text, size);
        return size;
    }

    public static Size MeasureLabel(string text, Font font)
    {
        if (font == null || text == null || text.Length > 512)
            return TextRenderer.MeasureText(text, font);
        var cache = Cache(ref labelFont, font, ref labelSizes);
        if (cache.TryGetValue(text, out var size)) return size;
        size = TextRenderer.MeasureText(text, font);
        Remember(cache, text, size);
        return size;
    }
}
