using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace FleaUI.Client;

/// <summary>One-pixel, muted frame shared by all FleaUI containers.</summary>
internal sealed class EftFrameGraphic : MaskableGraphic
{
    public EftFrameGraphic(System.IntPtr ptr) : base(ptr) { }
    public Image? Source { get; set; }
    public Color NormalColor { get; set; } = new(0.61f, 0.62f, 0.57f, 0.28f);
    public Color StrongColor { get; set; } = new(0.73f, 0.72f, 0.64f, 0.42f);
    private Color _lastSource;

    private void Update()
    {
        if (Source is null || Source.color == _lastSource) return;
        _lastSource = Source.color;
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
        var source = Source is null ? Color.black : Source.color;
        var luminance = source.r * 0.30f + source.g * 0.59f + source.b * 0.11f;
        var border = luminance > 0.42f ? StrongColor : NormalColor;
        var width = Mathf.Max(0.55f, 1f / Mathf.Max(1f, canvas?.scaleFactor ?? 1f));
        AddQuad(vh, new Rect(rect.xMin, rect.yMin, rect.width, width), border);
        AddQuad(vh, new Rect(rect.xMin, rect.yMax - width, rect.width, width), border);
        AddQuad(vh, new Rect(rect.xMin, rect.yMin + width, width, rect.height - width * 2f), border);
        AddQuad(vh, new Rect(rect.xMax - width, rect.yMin + width, width, rect.height - width * 2f), border);
    }

    private static void AddQuad(FleaMesh vh, Rect rect, Color tint)
    {
        var start = vh.VertexCount;
        vh.AddVert(new Vector3(rect.xMin, rect.yMin), tint, Vector2.zero);
        vh.AddVert(new Vector3(rect.xMax, rect.yMin), tint, Vector2.right);
        vh.AddVert(new Vector3(rect.xMax, rect.yMax), tint, Vector2.one);
        vh.AddVert(new Vector3(rect.xMin, rect.yMax), tint, Vector2.up);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }
}

/// <summary>Reusable EFT tab: straight base, one folded upper-right corner.</summary>
internal sealed class EftTabSurface : MaskableGraphic
{
    public EftTabSurface(System.IntPtr ptr) : base(ptr) { }
    public bool Selected { get; set; }
    private float _hover;
    private float _targetHover;

    public void SetHovered(bool hovered) => _targetHover = hovered ? 1f : 0f;

    private void Update()
    {
        var next = Mathf.MoveTowards(_hover, _targetHover, Time.unscaledDeltaTime * 9f);
        if (Mathf.Approximately(next, _hover)) return;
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
        var fold = Mathf.Min(9f, rect.height * 0.22f);
        var fill = Selected
            ? Color.Lerp(new Color(0.40f, 0.41f, 0.38f, 0.97f), new Color(0.47f, 0.47f, 0.43f, 0.98f), _hover)
            : Color.Lerp(UiFactory.PanelAlt, new Color(0.105f, 0.115f, 0.108f, 0.78f), _hover);
        var border = Selected ? UiFactory.BorderStrong : UiFactory.Border;
        var points = new[]
        {
            new Vector2(rect.xMin, rect.yMin),
            new Vector2(rect.xMax, rect.yMin),
            new Vector2(rect.xMax, rect.yMax - fold),
            new Vector2(rect.xMax - fold, rect.yMax),
            new Vector2(rect.xMin, rect.yMax),
        };
        var center = rect.center;
        var centerIndex = vh.VertexCount;
        vh.AddVert(center, fill, new Vector2(0.5f, 0.5f));
        for (var index = 0; index < points.Length; index++) vh.AddVert(points[index], fill, Vector2.zero);
        for (var index = 0; index < points.Length; index++)
            vh.AddTriangle(centerIndex, centerIndex + 1 + index, centerIndex + 1 + (index + 1) % points.Length);

        if (Selected)
        {
            // Native EFT selected tabs carry parallel diagonal bands which fade
            // diagonally toward the lower-left. Keep the bands narrow and close
            // together so wide tabs do not turn them into a few stretched bars.
            // Let the first band enter through the actual right edge. Starting at
            // xMax-fold left an visibly empty wedge on wide selected tabs.
            // Keep the stripe cluster on the right-hand side of the selected tab.
            // The previous origin put its final strokes near the middle on wide
            // buttons. A proportional shift behaves consistently at every UI scale.
            // The previous revision moved the cluster completely beyond shorter
            // tabs. Bring it roughly 150 local pixels back while retaining the
            // upper-right origin and the lower-left fade direction.
            var origin = rect.xMax - rect.yMax + rect.width * 0.36f - Mathf.Min(50f, rect.width * 0.25f);
            var bandCount = Mathf.Clamp(Mathf.CeilToInt((rect.width + rect.height) / 10f), 12, 30);
            for (var index = 0; index < bandCount; index++)
            {
                var distance = bandCount <= 1 ? 0f : index / (float)(bandCount - 1);
                // Start at the folded upper-right corner and lose opacity along
                // the diagonal path toward the lower-left, not along X alone.
                var alpha = 0.21f * Mathf.Pow(1f - distance, 1.15f);
                AddClippedDiagonal(vh, points, origin - index * 5.5f, 1.85f,
                    new Color(0.78f, 0.78f, 0.72f, alpha));
            }
        }

        var width = Mathf.Max(0.55f, 1f / Mathf.Max(1f, canvas?.scaleFactor ?? 1f));
        for (var index = 0; index < points.Length; index++)
            AddLine(vh, points[index], points[(index + 1) % points.Length], width, border);
    }

    private static void AddLine(FleaMesh vh, Vector2 from, Vector2 to, float width, Color tint)
    {
        var direction = (to - from).normalized;
        var normal = new Vector2(-direction.y, direction.x) * width * 0.5f;
        var start = vh.VertexCount;
        vh.AddVert(from - normal, tint, Vector2.zero);
        vh.AddVert(to - normal, tint, Vector2.right);
        vh.AddVert(to + normal, tint, Vector2.one);
        vh.AddVert(from + normal, tint, Vector2.up);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start + 2, start + 3, start);
    }

    private static void AddClippedDiagonal(FleaMesh vh, IReadOnlyList<Vector2> polygon, float constant, float width, Color tint)
    {
        // Clip against the actual five-sided tab, not its rectangular bounds.
        // This prevents strokes from appearing inside/outside the folded corner.
        var hits = new List<Vector2>(2);
        for (var index = 0; index < polygon.Count; index++)
        {
            var from = polygon[index];
            var to = polygon[(index + 1) % polygon.Count];
            var fromDistance = from.x - from.y - constant;
            var toDistance = to.x - to.y - constant;
            if (Mathf.Abs(fromDistance) < 0.001f)
            {
                AddUnique(hits, from);
            }
            if (fromDistance * toDistance > 0f || Mathf.Approximately(fromDistance, toDistance)) continue;
            var t = fromDistance / (fromDistance - toDistance);
            if (t >= 0f && t <= 1f) AddUnique(hits, Vector2.Lerp(from, to, t));
        }

        if (hits.Count < 2) return;
        var direction = (hits[1] - hits[0]).normalized;
        var inset = Mathf.Min(width, Vector2.Distance(hits[0], hits[1]) * 0.2f);
        AddLine(vh, hits[0] + direction * inset, hits[1] - direction * inset, width, tint);
    }

    private static void AddUnique(ICollection<Vector2> hits, Vector2 candidate)
    {
        foreach (var hit in hits)
        {
            if ((hit - candidate).sqrMagnitude < 0.01f) return;
        }
        hits.Add(candidate);
    }

}
