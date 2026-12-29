using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace FleaUI.Client;

// Coordinates are in the 1600-wide reference space, measured from the top left.
// Decoration is baked once for the whole session, never while rebinding rows.
internal static class V3Surface
{
    internal static readonly Color Ink = Rgb(0xe8e7d9), Soft = Rgb(0xacbab9),
        Gold = Rgb(0xeaca89), Rust = Rgb(0xe89b75), Line = Rgb(0xb0ccce, .2f),
        Tile = Rgb(0x90b4b8, .095f), Dark = Rgb(0x090f11, .52f);
    internal static Color Accent { get; private set; }
    internal static Color Light { get; private set; }
    internal static Color Surface { get; private set; }
    internal static Color PanelTone(float brightness = .115f, float opacity = .84f) =>
        new(Surface.r * brightness, Surface.g * brightness, Surface.b * brightness, opacity);
    internal static void ReadTheme()
    {
        float hue = Plugin.ThemeHue.Value / 360f, saturation = Plugin.ThemeSaturation.Value / 100f;
        Accent = Color.HSVToRGB(hue, saturation * .68f, .88f);
        Light = Color.HSVToRGB(hue, saturation, Plugin.SpotlightStrength.Value / 140f);
        Surface = Color.HSVToRGB(hue, saturation * .70f, 1);
    }
    internal static Color Rgb(int rgb, float a = 1) =>
        new((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, a);

    internal static RectTransform PageLayout(RectTransform host)
    {
        var page = UiFactory.Rect("Layout", host);
        page.anchorMin = page.anchorMax = page.pivot = new Vector2(.5f, .5f);
        page.anchoredPosition = Vector2.zero;
        page.sizeDelta = new Vector2(1600, 784);
        FitPage(page);
        return page;
    }

    // Reserve the same breathing room on the catalogue, item, ammo and cart
    // pages before distributing any extra width or height to their panels.
    internal const float LayoutWidth = 1604f;
    private const float LayoutHeight = 804f;

    internal static void FitPage(RectTransform? page)
    {
        if (page == null) return;
        var size = page.parent.Cast<RectTransform>().rect.size;
        if (size.x <= 0 || size.y <= 0) return;
        var s = Mathf.Min(size.x / LayoutWidth, size.y / LayoutHeight);
        page.localScale = new Vector3(s, s, 1);
    }

    internal static Vector2 SpareSpace(RectTransform page)
    {
        var size = page.parent.Cast<RectTransform>().rect.size / Mathf.Max(.001f, page.localScale.x);
        return new Vector2(Mathf.Max(0, size.x - LayoutWidth), Mathf.Max(0, size.y - LayoutHeight));
    }

    internal static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = UiFactory.Rect(name, parent);
        Place(rect, x, y, w, h);
        return rect;
    }

    internal static void Place(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
    }

    internal static Image Paint(RectTransform rect, Color color, bool input = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = input;
        return image;
    }

    internal static Image Fill(Transform p, float x, float y, float w, float h, Color c) =>
        Paint(Box(p, "Fill", x, y, w, h), c);

    // Both EFT fonts need the same small padlock, independent of glyph coverage.
    internal static RectTransform Padlock(Transform parent, Color color)
    {
        var root = Box(parent, "Padlock", 0, 0, 10, 12);
        Part("Body", 0f, 0f, 1f, .6f);
        Part("Left", .15f, .6f, .32f, 1f);
        Part("Top", .30f, .86f, .70f, 1f);
        Part("Right", .68f, .6f, .85f, 1f);
        return root;

        void Part(string name, float left, float bottom, float right, float top)
        {
            var part = UiFactory.Rect(name, root);
            UiFactory.Anchor(part, left, bottom, right, top);
            Paint(part, color);
        }
    }

    internal static void Frame(RectTransform rect, Color? color = null)
    {
        var border = UiFactory.Rect("Edge", rect);
        UiFactory.Stretch(border);
        var frame = border.gameObject.AddComponent<EftFrameGraphic>();
        frame.NormalColor = frame.StrongColor = color ?? Line;
        frame.raycastTarget = false;
    }

    internal static TextMeshProUGUI Label(Transform p, TMP_FontAsset font, string value,
        float x, float y, float w, float h, float size, Color color, bool bold = false,
        TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
    {
        var t = UiFactory.TextLabel("Label", p, font, value, size, align, color);
        Place(t.rectTransform, x, y, w, h);
        t.richText = false;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Ellipsis;
        if (bold) t.fontStyle = FontStyles.Bold;
        return t;
    }

    internal static void Click(Image hit, Action action, Action<Vector2>? context = null, Action<bool>? onHover = null)
    {
        hit.raycastTarget = true;
        UiFactory.BindClick(hit.gameObject, e =>
        {
            if (e.button == PointerEventData.InputButton.Right) context?.Invoke(e.position);
            if (e.button != PointerEventData.InputButton.Left) return;
            UiFactory.PlayClickSound();
            action();
        });
        var highlight = UiFactory.Rect("Hover", hit.transform);
        UiFactory.Stretch(highlight);
        var glow = Paint(highlight, Rgb(0xe1e7eb, .10f));
        glow.enabled = false;
        UiFactory.BindHover(hit.gameObject, over =>
        {
            glow.enabled = over;
            onHover?.Invoke(over);
        });
    }

    internal static (ScrollRect scroll, RectTransform content) ListArea(Transform p, float x, float y, float w, float h)
    {
        var (scroll, viewport, content) = UiFactory.ScrollView("List", p);
        Place(scroll.transform.Cast<RectTransform>(), x, y, w, h);
        viewport.offsetMax = new Vector2(-7, 0);
        scroll.movementType = ScrollRect.MovementType.Clamped;
        var bar = scroll.verticalScrollbar;
        bar.GetComponent<Image>().color = Color.clear;
        bar.handleRect.GetComponent<Image>().color = Rgb(0x9cbeb8, .34f);
        bar.GetComponent<RectTransform>().sizeDelta = new Vector2(3, -2);
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return (scroll, content);
    }

    internal enum Finish { Canvas, Spotlight, Brass, Selection }
    private static readonly Texture2D?[] Textures = new Texture2D[4];
    internal static RawImage FinishPanel(RectTransform host, Finish kind)
    {
        var r = UiFactory.Rect("Surface", host);
        UiFactory.Stretch(r);
        var image = r.gameObject.AddComponent<RawImage>();
        image.raycastTarget = false;
        if (Textures[(int)kind] == null) Textures[(int)kind] = Bake(kind);
        image.texture = Textures[(int)kind];
        if (kind == Finish.Selection) image.color = Accent;
        return image;
    }

    internal static void Release()
    {
        for (int i = 0; i < Textures.Length; ++i)
        {
            if (Textures[i] != null) UnityEngine.Object.Destroy(Textures[i]);
            Textures[i] = null;
        }
    }

    private static Texture2D Bake(Finish kind)
    {
        var (w, h) = kind switch
        {
            Finish.Spotlight => (1040, 382), Finish.Canvas => (800, 378),
            Finish.Brass => (820, 92), _ => (256, 1)
        };
        var pixels = new byte[w * h * 4];
        var rnd = new System.Random(271);
        static byte Byte(float value) => (byte)Math.Clamp((int)(value + .5f), 0, 255);
        for (var y = 0; y < h; ++y)
        for (var x = 0; x < w; ++x)
        {
            float u = (float)x / w, v = 1 - (float)y / h;
            float dx = u - .50f, dy = v - .36f;
            float noise = ((float)rnd.NextDouble() - .5f);
            float r, g, b, a = 255;
            if (kind == Finish.Spotlight)
            {
                float glow = MathF.Exp(-dx * dx * 19f - dy * dy * 6.4f);
                float top = MathF.Exp(-dx * dx * 27 - v * v * 2050f);
                int p = (x + y) % 31, q = (x - y + 403) % 31;
                float pattern = p == 0 || q == 0 ? -16 : p == 1 || q == 1 ? 8 : 0;
                float z = noise * 6 + glow * pattern + top * 34;
                r = g = b = 28 + 127 * glow + z;
                a = 255 * Math.Min(1, .32f + glow + top);
            }
            else if (kind == Finish.Canvas)
            {
                float light = MathF.Exp(-dx * dx * 9f - v * v * 4f);
                float n = noise * 4f + (x % 19 == 0 || y % 19 == 0 ? 1 : 0);
                r = g = b = 17 + 53 * light + n;
                a = 242;
            }
            else if (kind == Finish.Brass)
            {
                float n = noise * 32 - v * 26 + MathF.Sin(u * 7) * 5;
                r = 242 + n; g = 208 + n; b = 140 + n;
                if (x + h - y < 21 || w - x < 3 + noise * 6 + 4 * MathF.Sin(y * .14f)) a = 0;
            }
            else
            {
                r = g = b = 255;
                a = 58 - u * 45;
            }
            int i = (y * w + x) * 4;
            pixels[i] = Byte(r); pixels[i + 1] = Byte(g); pixels[i + 2] = Byte(b); pixels[i + 3] = Byte(a);
        }
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            name = $"FleaV3_{kind}", filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        texture.LoadRawTextureData(pixels);
        texture.Apply(false, true);
        return texture;
    }
}
