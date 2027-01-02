using System;
using System.Drawing;

// Gesture coordinates are editor-client pixels. The viewport includes the
// original chart offset, so magnification preserves the point under the cursor.
public static class TrackpadInput
{
    public static int ZoomIndex(int index, int steps, int count) =>
        (int)Math.Clamp((long)index + steps, 0, count - 1);

    public static bool IsChartPoint(Rectangle bounds, long packed) =>
        bounds.Contains((short)packed, (short)(packed >> 16));

    public static Point Anchor(Rectangle window, int oldScale, int newScale, Rectangle bounds, long packed)
    {
        if (oldScale <= 0 || newScale <= 0) return window.Location;
        int x = (short)packed - bounds.Left, y = (short)(packed >> 16) - bounds.Top;
        double ratio = (double)newScale / oldScale;
        return new Point(Offset(window.Left, x, ratio), Offset(window.Top, y, ratio));
    }

    private static int Offset(int origin, int anchor, double ratio) =>
        (int)Math.Clamp(Math.Round(((double)origin + anchor) * ratio - anchor), int.MinValue, int.MaxValue);
}
