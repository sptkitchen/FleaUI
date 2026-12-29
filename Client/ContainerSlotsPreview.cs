using System;
using System.Collections.Generic;
using System.Linq;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using EFT.Utilities;
using UnityEngine;
using UnityEngine.UI;
using InventoryGrid = EFT.InventoryLogic.Grid;
using CornerBuffer = Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<UnityEngine.Vector3>;

namespace FleaUI.Client;

/// <summary>Read-only storage geometry; never opens or registers an inventory view.</summary>
internal sealed class ContainerSlotsPreview : MaskableGraphic
{
    public ContainerSlotsPreview(System.IntPtr ptr) : base(ptr) { }
    private readonly struct Pocket
    {
        public readonly Rect Bounds;
        public readonly int Columns;
        public readonly int Rows;
        public Pocket(Rect bounds, int columns, int rows)
        {
            Bounds = bounds;
            Columns = columns;
            Rows = rows;
        }
    }

    private static readonly Dictionary<string, Pocket[]> Layouts = new(StringComparer.Ordinal);
    private Pocket[] _pockets = Array.Empty<Pocket>();
    private RectTransform? _previewArea;
    private RectTransform? _actions;
    private RectTransform _parent = null!;
    // Unity fills this array in place. A converted managed array would lose the writes.
    private readonly CornerBuffer _corners = new(4);

    public bool HasStorage => _pockets.Length > 0;

    public void Show(Item item, RectTransform parent)
    {
        Clear();
        _parent = parent;
        if (item?.TryCast<CompoundItem>() is not CompoundItem compound || !compound.Grids.Any(grid => grid.GridWidth > 0 && grid.GridHeight > 0)) return;
        try
        {
            var layoutName = item.GetItemComponent<GridLayoutComponent>()?.Template.LayoutName ?? string.Empty;
            var key = layoutName + ":" + string.Join(";", compound.Grids.Select(grid => $"{grid.GridWidth}x{grid.GridHeight}"));
            if (!Layouts.TryGetValue(key, out _pockets!))
            {
                Pocket[]? native = null;
                try
                {
                    native = ReadNativeLayout(layoutName, compound.Grids, parent);
                }
                catch (Exception exception)
                {
                    Plugin.Log.LogWarning($"Unable to measure storage layout '{layoutName}': {exception.GetBaseException().Message}");
                }
                if (native == null && !string.IsNullOrEmpty(layoutName))
                    Plugin.Log.LogWarning($"Storage layout '{layoutName}' unavailable; showing separate pockets by their dimensions.");
                _pockets = native ?? BuildGeneratedLayout(compound.Grids);
                Layouts[key] = _pockets;
            }
            raycastTarget = false;
            // Hidden until native layout has settled and supplied the preview bounds.
            gameObject.SetActive(false);
            SetVerticesDirty();
        }
        catch (Exception exception)
        {
            _pockets = Array.Empty<Pocket>();
            Plugin.Log.LogWarning($"Storage preview unavailable for {item.TemplateId}: {exception.GetBaseException().Message}");
        }
    }

    public void AttachToPreview(RectTransform previewArea, RectTransform? actions)
    {
        _previewArea = previewArea;
        _actions = actions;
        if (!HasStorage) return;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        Position();
    }

    public void Clear()
    {
        _pockets = Array.Empty<Pocket>();
        _previewArea = null;
        _actions = null;
        gameObject.SetActive(false);
        SetVerticesDirty();
    }

    private void LateUpdate() => Position();

    private void Position()
    {
        if (_previewArea == null || _parent == null || !HasStorage) return;
        var preview = LocalBounds(_previewArea, _parent, _corners);
        var area = _parent.rect;
        var bottom = Mathf.Max(area.yMin + 8f, preview.yMin + 8f);
        var top = Mathf.Min(area.yMax - 8f, preview.yMax - 8f);
        if (_actions != null && _actions.gameObject.activeInHierarchy)
        {
            // The native holder reserves room for more actions than are usually
            // visible. Start below the actual buttons, not that empty reservation.
            for (var index = 0; index < _actions.childCount; index++)
            {
                if (_actions.GetChild(index)?.TryCast<RectTransform>() is RectTransform action && action.gameObject.activeInHierarchy)
                    top = Mathf.Min(top, LocalBounds(action, _parent, _corners).yMin - 10f);
            }
        }
        // The drawing stays in the model band, above characteristics and plates.
        var height = Mathf.Max(0f, top - bottom);
        rectTransform.anchorMin = rectTransform.anchorMax = Vector2.zero;
        rectTransform.pivot = Vector2.zero;
        var position = new Vector2(area.width * 0.71f, bottom - area.yMin);
        var size = new Vector2(area.width * 0.28f, height);
        if (rectTransform.anchoredPosition != position) rectTransform.anchoredPosition = position;
        if (rectTransform.sizeDelta != size) rectTransform.sizeDelta = size;
    }

    private static Rect LocalBounds(RectTransform rect, RectTransform relativeTo, CornerBuffer corners)
    {
        rect.GetWorldCorners(corners);
        var min = relativeTo.InverseTransformPoint(corners[0]);
        var max = relativeTo.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private static Pocket[]? ReadNativeLayout(string layoutName, InventoryGrid[] grids, RectTransform parent)
    {
        if (string.IsNullOrEmpty(layoutName)) return null;
        var prefab = ResourcesCache.Pop<ContainedGridsView>("UI/Rig Layouts/" + layoutName)?.TryCast<TemplatedGridsView>();
        if (prefab == null || prefab._presetGridViews == null || prefab._presetGridViews.Length < grids.Length)
            return null;

        // Instantiate only the layout prefab, beneath an inactive host. Never call
        // Show(): it would register inventory owners, item views, and drag handlers.
        var staging = UiFactory.Rect("StorageLayoutMeasure", parent);
        staging.gameObject.SetActive(false);
        var canvasGroup = staging.gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        try
        {
            var clone = UnityEngine.Object.Instantiate(prefab, staging, false);
            foreach (var behaviour in clone.GetComponentsInChildren<Behaviour>(true))
                if (behaviour.TryCast<LayoutGroup>() == null && behaviour.TryCast<ContentSizeFitter>() == null && behaviour.TryCast<LayoutElement>() == null)
                    behaviour.enabled = false;
            var root = clone.transform.Cast<RectTransform>();
            root.localScale = Vector3.one;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            for (var index = 0; index < grids.Length; index++)
            {
                var view = clone._presetGridViews[index];
                if (view == null) return null;
                var grid = grids[index];
                var dimensions = ItemViewFactory.GetCellPixelSize(new IntVec2(grid.GridWidth, grid.GridHeight));
                var rect = view.transform.Cast<RectTransform>();
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, dimensions.X);
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, dimensions.Y);
                var element = view.GetComponent<LayoutElement>() ?? view.gameObject.AddComponent<LayoutElement>();
                element.minWidth = element.preferredWidth = dimensions.X;
                element.minHeight = element.preferredHeight = dimensions.Y;
                element.flexibleWidth = element.flexibleHeight = 0f;
                view.gameObject.SetActive(grid.GridWidth > 0 && grid.GridHeight > 0);
            }
            clone.gameObject.SetActive(true);
            staging.gameObject.SetActive(true);
            // Resolve nested layout groups/content fitters before reading corners.
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
            LayoutRebuilder.ForceRebuildLayoutImmediate(root);
            var corners = new CornerBuffer(4);
            var result = new List<Pocket>();
            for (var index = 0; index < grids.Length; index++)
            {
                var grid = grids[index];
                if (grid.GridWidth <= 0 || grid.GridHeight <= 0) continue;
                var bounds = LocalBounds(clone._presetGridViews[index].transform.Cast<RectTransform>(), root, corners);
                if (bounds.width <= 0f || bounds.height <= 0f) return null;
                // Overlapping uninitialized transforms are not a valid rig layout.
                if (result.Any(pocket => IntersectionArea(pocket.Bounds, bounds) > 4f)) return null;
                result.Add(new Pocket(bounds, grid.GridWidth, grid.GridHeight));
            }
            return result.ToArray();
        }
        finally
        {
            staging.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(staging.gameObject);
        }
    }

    private static float IntersectionArea(Rect a, Rect b) =>
        Mathf.Max(0f, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin))
        * Mathf.Max(0f, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));

    private static Pocket[] BuildGeneratedLayout(InventoryGrid[] grids)
    {
        // Containers without an authored rig layout normally have one rectangle.
        // A vertical list also preserves every pocket for custom multi-grid items.
        var result = new List<Pocket>();
        var top = 0f;
        foreach (var grid in grids)
        {
            if (grid.GridWidth <= 0 || grid.GridHeight <= 0) continue;
            var dimensions = ItemViewFactory.GetCellPixelSize(new IntVec2(grid.GridWidth, grid.GridHeight));
            result.Add(new Pocket(new Rect(0f, top - dimensions.Y, dimensions.X, dimensions.Y), grid.GridWidth, grid.GridHeight));
            top -= dimensions.Y + 6f;
        }
        return result.ToArray();
    }

    public override void UpdateGeometry()
    {
        var mesh = FleaMesh.Begin();
        DrawGeometry(mesh);
        mesh.Submit(canvasRenderer);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void DrawGeometry(FleaMesh vh)
    {
        if (!HasStorage) return;
        var area = GetPixelAdjustedRect();
        if (area.width < 2f || area.height < 2f) return;
        var minX = _pockets.Min(p => p.Bounds.xMin);
        var minY = _pockets.Min(p => p.Bounds.yMin);
        var maxX = _pockets.Max(p => p.Bounds.xMax);
        var maxY = _pockets.Max(p => p.Bounds.yMax);
        var width = maxX - minX;
        var height = maxY - minY;
        if (width <= 0f || height <= 0f) return;
        var scale = Mathf.Min(1f, Mathf.Min(area.width / width, area.height / height));
        var origin = new Vector2(area.xMin + (area.width - width * scale) / 2f, area.yMax - height * scale);
        foreach (var pocket in _pockets)
        {
            var rect = new Rect(origin.x + (pocket.Bounds.xMin - minX) * scale,
                origin.y + (pocket.Bounds.yMin - minY) * scale,
                pocket.Bounds.width * scale, pocket.Bounds.height * scale);
            Quad(vh, rect, new Color(0.055f, 0.060f, 0.058f, 0.82f));
            var line = new Color(0.27f, 0.28f, 0.26f, 0.65f);
            var inner = new Color(0.20f, 0.21f, 0.20f, 0.48f);
            Quad(vh, new Rect(rect.xMin, rect.yMin, rect.width, 1f), line);
            Quad(vh, new Rect(rect.xMin, rect.yMax - 1f, rect.width, 1f), line);
            Quad(vh, new Rect(rect.xMin, rect.yMin, 1f, rect.height), line);
            Quad(vh, new Rect(rect.xMax - 1f, rect.yMin, 1f, rect.height), line);
            for (var column = 1; column < pocket.Columns; column++)
                Quad(vh, new Rect(rect.xMin + rect.width * column / pocket.Columns, rect.yMin, 1f, rect.height), inner);
            for (var row = 1; row < pocket.Rows; row++)
                Quad(vh, new Rect(rect.xMin, rect.yMin + rect.height * row / pocket.Rows, rect.width, 1f), inner);
        }
    }

    private static void Quad(FleaMesh vh, Rect rect, Color color)
    {
        var start = vh.VertexCount;
        vh.AddVert(new Vector3(rect.xMin, rect.yMin), color, Vector2.zero);
        vh.AddVert(new Vector3(rect.xMax, rect.yMin), color, Vector2.right);
        vh.AddVert(new Vector3(rect.xMax, rect.yMax), color, Vector2.one);
        vh.AddVert(new Vector3(rect.xMin, rect.yMax), color, Vector2.up);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }
}
