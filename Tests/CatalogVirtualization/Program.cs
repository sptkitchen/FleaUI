using FleaUI.Client;

var tests = new (string Name, Action Run)[]
{
    ("Empty catalogs and partial final rows stay in bounds", EmptyAndPartial),
    ("Viewport boundaries include every partially visible row", ViewportBoundaries),
    ("Elastic scrolling clamps to the actual catalog", ElasticOffsets),
    ("Tall viewports and prefetch ranges remain bounded", TallAndPrefetch),
    ("Every active row owns a distinct reusable slot", UniqueSlots),
    ("One-row scrolling retains all overlapping row identities", SingleRowScroll),
    ("Fast jumps preserve overlapping rows without slot aliasing", FastScroll),
};
foreach (var test in tests)
{
    test.Run();
    Console.WriteLine("PASS " + test.Name);
}
Console.WriteLine($"{tests.Length} catalog virtualization regressions passed.");

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static CatalogRowWindow Window(int items = 100, int columns = 5, float offset = 0f, float height = 820f, int prefetch = 1) =>
    CatalogRowWindow.Calculate(items, columns, offset, height, 205f, prefetch);

static void Expect(CatalogRowWindow window, int start, int end, int first, int visibleEnd)
{
    Check(window.Start == start && window.EndExclusive == end && window.FirstVisible == first && window.VisibleEndExclusive == visibleEnd,
        $"Expected [{start},{end}) / visible [{first},{visibleEnd}); got [{window.Start},{window.EndExclusive}) / visible [{window.FirstVisible},{window.VisibleEndExclusive}).");
}

static IEnumerable<int> Rows(CatalogRowWindow window) => Enumerable.Range(window.Start, window.Count);

static void EmptyAndPartial()
{
    Expect(Window(items: 0), 0, 0, 0, 0);
    Expect(Window(items: 1), 0, 1, 0, 1);
    Expect(Window(items: 101, offset: 4100f), 19, 21, 20, 21);
    Expect(Window(items: 99, offset: 3895f), 18, 20, 19, 20);
}

static void ViewportBoundaries()
{
    Expect(Window(), 0, 5, 0, 4);
    Expect(Window(offset: 1f), 0, 6, 0, 5);
    Expect(Window(offset: 205f), 0, 6, 1, 5);
    Expect(Window(offset: 2050f), 9, 15, 10, 14);
    Expect(Window(offset: 2051f), 9, 16, 10, 15);
    Expect(Window(height: 0f), 0, 2, 0, 1);
}

static void ElasticOffsets()
{
    Expect(Window(offset: -100f), 0, 5, 0, 4);
    Expect(Window(offset: 3280f), 15, 20, 16, 20);
    Expect(Window(offset: 100000f), 18, 20, 19, 20);
}

static void TallAndPrefetch()
{
    Expect(Window(height: 10000f), 0, 20, 0, 20);
    Expect(Window(offset: 2050f, prefetch: 0), 10, 14, 10, 14);
    Expect(Window(offset: 2050f, prefetch: 2), 8, 16, 10, 14);
    Expect(Window(offset: 2050f, prefetch: -1), 10, 14, 10, 14);
}

static void UniqueSlots()
{
    foreach (var columns in new[] { 5, 6, 7 })
    foreach (var items in new[] { 1, 6, 45, 100, 301 })
    foreach (var height in new[] { 1f, 204f, 205f, 820f, 1024f, 2400f })
    for (var offset = -100f; offset < items * 205f / columns + 500f; offset += 87.5f)
    {
        var window = Window(items, columns, offset, height);
        var rows = (items + columns - 1) / columns;
        Check(0 <= window.Start && window.Start <= window.FirstVisible && window.FirstVisible < window.VisibleEndExclusive
            && window.VisibleEndExclusive <= window.EndExclusive && window.EndExclusive <= rows, "Row window escaped catalog bounds.");
        var pool = Math.Max(8, window.Count);
        var slots = Rows(window).Select(row => CatalogRowWindow.SlotFor(row, pool)).ToArray();
        Check(slots.Distinct().Count() == window.Count, "Two simultaneously active rows cannot own the same slot.");
    }
}

static void SingleRowScroll()
{
    var before = Window(items: 1000, offset: 2050f);
    var after = Window(items: 1000, offset: 2255f);
    var oldRows = Rows(before).ToHashSet();
    var newRows = Rows(after).ToHashSet();
    Check(newRows.Except(oldRows).Count() == 1 && oldRows.Except(newRows).Count() == 1,
        "One full row of scrolling should introduce only one new row.");
    var mapping = oldRows.ToDictionary(row => row, row => CatalogRowWindow.SlotFor(row, 8));
    Check(newRows.Intersect(oldRows).All(row => mapping[row] == CatalogRowWindow.SlotFor(row, 8)),
        "Retained rows must retain their pool identities.");
    var fractional = Window(items: 1000, offset: 2051f);
    Check(Rows(fractional).Except(oldRows).Count() == 1,
        "A newly exposed partial row needs exactly one additional row, not a full pool rebind.");
}

static void FastScroll()
{
    var before = Window(items: 1000, offset: 2050f);
    var jump = Window(items: 1000, offset: 2665f);
    Check(Rows(jump).Except(Rows(before)).Count() == 3, "Three-row jump should introduce three rows.");
    var distant = Window(items: 1000, offset: 20500f);
    Check(!Rows(distant).Intersect(Rows(before)).Any(), "Distant windows should share no data rows.");
    var slots = Rows(distant).Select(row => CatalogRowWindow.SlotFor(row, 8));
    Check(slots.Distinct().Count() == distant.Count, "Distant jump must still produce unique slots.");
}
