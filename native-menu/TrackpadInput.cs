using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Gesture coordinates are editor-client pixels. The viewport includes the
// original chart offset, so magnification preserves the point under the cursor.
public static class TrackpadInput
{
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern void DaisyTrackpadRegion(IntPtr window, int x, int y, int width, int height,
        int index, [In] int[] sizes, int count);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int DaisyTrackpadPending(IntPtr window);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern void DaisyTrackpadDone(IntPtr window);

    public static void RegisterRegion(Control editor, Control chart, int index, int[] sizes)
    {
        if (editor == null || chart == null || !editor.IsHandleCreated || editor.IsDisposed ||
            sizes == null || index < 0 || index >= sizes.Length) return;
        Rectangle bounds = chart.Bounds;
        DaisyTrackpadRegion(editor.Handle, bounds.X, bounds.Y, bounds.Width, bounds.Height, index, sizes, sizes.Length);
    }

    public static void FinishPreview(Control editor, Control chart)
    {
        if (!editor.IsHandleCreated || DaisyTrackpadPending(editor.Handle) == 0) return;
        try
        {
            chart.Update();
            editor.Update();
        }
        finally
        {
            DaisyTrackpadDone(editor.Handle);
        }
    }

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
