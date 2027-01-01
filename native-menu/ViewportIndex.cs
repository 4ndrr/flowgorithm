using System;
using System.Collections.Generic;
using System.Drawing;

// A vertical interval index for the larger chart containers. The index is
// constructed once per layout and returns candidates in original draw order.
public sealed class ViewportIndex
{
    private readonly Entry[] entries;
    private readonly long[] maximumBottom;

    private struct Entry
    {
        public Rectangle Bounds;
        public int Order;
    }

    public ViewportIndex(Rectangle[] bounds)
    {
        entries = new Entry[bounds.Length];
        for (int i = 0; i < bounds.Length; i++)
            entries[i] = new Entry { Bounds = bounds[i], Order = i };
        Array.Sort(entries, (a, b) => a.Bounds.Y.CompareTo(b.Bounds.Y));
        maximumBottom = new long[Math.Max(1, checked(entries.Length * 4))];
        if (entries.Length > 0) Build(1, 0, entries.Length);
    }

    private long Build(int node, int first, int end)
    {
        if (end - first == 1)
            return maximumBottom[node] = (long)entries[first].Bounds.Y + entries[first].Bounds.Height;
        int middle = first + (end - first) / 2;
        return maximumBottom[node] = Math.Max(Build(node * 2, first, middle), Build(node * 2 + 1, middle, end));
    }

    public int[] Query(Rectangle view, int padding)
    {
        if (entries.Length == 0) return Array.Empty<int>();
        var matches = new List<int>();
        Collect(1, 0, entries.Length, view, padding, matches);
        // The editor sorts by drawing layer, which may differ from Y order.
        matches.Sort();
        return matches.ToArray();
    }

    private void Collect(int node, int first, int end, Rectangle view, int padding, List<int> matches)
    {
        if (maximumBottom[node] < (long)view.Y - padding ||
            entries[first].Bounds.Y > (long)view.Y + view.Height + padding)
            return;
        if (end - first == 1)
        {
            if (Intersects(entries[first].Bounds, view, padding)) matches.Add(entries[first].Order);
            return;
        }
        int middle = first + (end - first) / 2;
        Collect(node * 2, first, middle, view, padding, matches);
        Collect(node * 2 + 1, middle, end, view, padding, matches);
    }

    public static bool Intersects(Rectangle bounds, Rectangle view, int padding)
    {
        return (long)bounds.X + bounds.Width + padding >= view.X &&
               (long)bounds.Y + bounds.Height + padding >= view.Y &&
               (long)bounds.X - padding <= (long)view.X + view.Width &&
               (long)bounds.Y - padding <= (long)view.Y + view.Height;
    }

    public static Rectangle Translate(Rectangle bounds, int x, int y)
    {
        bounds.Offset(x, y);
        return bounds;
    }
}
