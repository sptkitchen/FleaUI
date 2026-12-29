using System;

namespace FleaUI.Client;

internal readonly struct CatalogRowWindow
{
    private CatalogRowWindow(int start, int endExclusive, int firstVisible, int visibleEndExclusive)
    {
        Start = start;
        EndExclusive = endExclusive;
        FirstVisible = firstVisible;
        VisibleEndExclusive = visibleEndExclusive;
    }

    public int Start { get; }
    public int EndExclusive { get; }
    public int FirstVisible { get; }
    public int VisibleEndExclusive { get; }
    public int Count => EndExclusive - Start;

    public static float RevealOffset(int index, int count, int columns, float viewport, float rowHeight)
    {
        if (index < 0 || index >= count || columns <= 0 || viewport <= 0 || rowHeight <= 0) return 0;
        float height = ((count + columns - 1) / columns) * rowHeight;
        float center = (index / columns + .5f) * rowHeight;
        return Math.Clamp(center - viewport / 2, 0, Math.Max(0, height - viewport));
    }

    public static CatalogRowWindow Calculate(int itemCount, int columns, float scrollY,
        float viewportHeight, float rowHeight, int prefetchRows = 1)
    {
        if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns));
        if (rowHeight <= 0f) throw new ArgumentOutOfRangeException(nameof(rowHeight));
        if (itemCount <= 0) return default;
        var rowCount = (int)Math.Ceiling(itemCount / (double)columns);
        var offset = Math.Max(0f, scrollY);
        var first = Math.Min(rowCount - 1, (int)Math.Floor(offset / rowHeight));
        var visibleEnd = Math.Min(rowCount, Math.Max(first + 1,
            (int)Math.Ceiling((offset + Math.Max(1f, viewportHeight)) / rowHeight)));
        var prefetch = Math.Max(0, prefetchRows);
        return new CatalogRowWindow(Math.Max(0, first - prefetch), Math.Min(rowCount, visibleEnd + prefetch),
            first, visibleEnd);
    }

    public static int SlotFor(int dataRow, int poolCapacity)
    {
        if (dataRow < 0) throw new ArgumentOutOfRangeException(nameof(dataRow));
        if (poolCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(poolCapacity));
        return dataRow % poolCapacity;
    }
}
