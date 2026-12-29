using UnityEngine;
using UnityEngine.UI;

namespace FleaUI.Client;

internal sealed class CatalogCardSurface : MaskableGraphic
{
    public CatalogCardSurface(System.IntPtr ptr) : base(ptr) { }
    private float _hover;
    private float _targetHover;
    private bool _available = true;

    public void SetHovered(bool hovered)
    {
        _targetHover = hovered ? 1f : 0f;
    }

    public void SetAvailable(bool available)
    {
        if (_available == available) return;
        _available = available;
        SetVerticesDirty();
    }

    private void Update()
    {
        var next = Mathf.MoveTowards(_hover, _targetHover, Time.unscaledDeltaTime * 8f);
        if (Mathf.Approximately(next, _hover))
        {
            return;
        }

        _hover = next;
        SetVerticesDirty();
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
        var rect = GetPixelAdjustedRect();
        var amount = (_available ? .105f : .04f) + .105f * _hover;
        var top = Color.Lerp(V3Surface.Rgb(0x0b1215, .82f), V3Surface.Accent, amount);
        var bottom = Color.Lerp(V3Surface.Rgb(0x080d0f, .76f), V3Surface.Accent, amount * .45f);
        AddGradientQuad(vh, rect, bottom, bottom, top, Color.Lerp(top, bottom, .28f));
        var border = Color.Lerp(V3Surface.Line, V3Surface.Accent, _hover);
        AddBorder(vh, rect, border, 1f);
    }

    private static void AddGradientQuad(FleaMesh vh, Rect rect, Color bottomLeft, Color bottomRight, Color topLeft, Color topRight)
    {
        var start = vh.VertexCount;
        vh.AddVert(new Vector3(rect.xMin, rect.yMin), bottomLeft, Vector2.zero);
        vh.AddVert(new Vector3(rect.xMax, rect.yMin), bottomRight, Vector2.right);
        vh.AddVert(new Vector3(rect.xMax, rect.yMax), topRight, Vector2.one);
        vh.AddVert(new Vector3(rect.xMin, rect.yMax), topLeft, Vector2.up);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }

    private static void AddBorder(FleaMesh vh, Rect rect, Color color, float width)
    {
        AddSolidQuad(vh, new Rect(rect.xMin, rect.yMin, rect.width, width), color);
        AddSolidQuad(vh, new Rect(rect.xMin, rect.yMax - width, rect.width, width), color);
        AddSolidQuad(vh, new Rect(rect.xMin, rect.yMin + width, width, rect.height - width * 2f), color);
        AddSolidQuad(vh, new Rect(rect.xMax - width, rect.yMin + width, width, rect.height - width * 2f), color);
    }

    private static void AddSolidQuad(FleaMesh vh, Rect rect, Color color)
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

/// <summary>
/// A soft, non-linear footer shade.  The old footer was an opaque rectangle;
/// this one protects the labels while letting the item image remain visible.
/// </summary>
internal sealed class CatalogFooterFade : MaskableGraphic
{
    public CatalogFooterFade(System.IntPtr ptr) : base(ptr) { }
    public override void UpdateGeometry()
    {
        var mesh = FleaMesh.Begin();
        DrawGeometry(mesh);
        mesh.Submit(canvasRenderer);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void DrawGeometry(FleaMesh vh)
    {
        var rect = GetPixelAdjustedRect();
        var bottom = new Color(0.006f, 0.010f, 0.010f, 0.82f);
        var middle = new Color(0.008f, 0.013f, 0.013f, 0.58f);
        var top = new Color(0.010f, 0.016f, 0.016f, 0f);
        AddBand(vh, rect, 0f, 0.48f, bottom, middle);
        AddBand(vh, rect, 0.48f, 1f, middle, top);
    }

    private static void AddBand(FleaMesh vh, Rect rect, float from, float to, Color fromColor, Color toColor)
    {
        var y0 = Mathf.Lerp(rect.yMin, rect.yMax, from);
        var y1 = Mathf.Lerp(rect.yMin, rect.yMax, to);
        var start = vh.VertexCount;
        vh.AddVert(new Vector3(rect.xMin, y0), fromColor, Vector2.zero);
        vh.AddVert(new Vector3(rect.xMax, y0), fromColor, Vector2.right);
        vh.AddVert(new Vector3(rect.xMax, y1), toColor, Vector2.one);
        vh.AddVert(new Vector3(rect.xMin, y1), toColor, Vector2.up);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }
}

internal sealed class SortDirectionGraphic : MaskableGraphic
{
    public SortDirectionGraphic(System.IntPtr ptr) : base(ptr) { }
    private bool _descending;

    public bool Descending
    {
        get => _descending;
        set
        {
            if (_descending == value) return;
            _descending = value;
            SetVerticesDirty();
        }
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
        var rect = GetPixelAdjustedRect();
        var centerX = rect.center.x;
        var low = rect.yMin + rect.height * 0.24f;
        var high = rect.yMax - rect.height * 0.24f;
        var tipY = _descending ? low : high;
        var baseY = _descending ? high : low;
        var half = rect.width * 0.34f;
        vh.AddVert(new Vector3(centerX, tipY), color, Vector2.zero);
        vh.AddVert(new Vector3(centerX - half, baseY), color, Vector2.zero);
        vh.AddVert(new Vector3(centerX + half, baseY), color, Vector2.zero);
        vh.AddTriangle(0, 1, 2);
    }
}
