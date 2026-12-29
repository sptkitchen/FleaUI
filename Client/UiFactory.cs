using System;
using System.Collections.Generic;
using System.Linq;
using Comfort.Common;
using EFT.UI;
using EFT.UI.Ragfair;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FleaUI.Client;

internal static class UiFactory
{
    public const string Rubles = "5449016a4bdc2d6f028b456f";
    public const string Dollars = "5696686a4bdc2da3298b456a";
    public const string Euros = "569668774bdc2da2298b4568";
    public const string GpCoins = "5d235b4d86f7742e017bc88a";
    public const string Barter = "BARTER";
    private static NativeImageStyle? _nativeTabBase;
    private static NativeImageStyle? _nativeTabSelected;
    public static Color Background { get; private set; } = new(0f, 0f, 0f, 0f);
    public static Color Panel { get; private set; } = new(0.039f, 0.055f, 0.055f, 0.72f);
    public static Color PanelAlt { get; private set; } = new(0.027f, 0.039f, 0.039f, 0.68f);
    public static Color PanelDeep { get; private set; } = new(0.027f, 0.039f, 0.039f, 0.82f);
    public static Color Border { get; private set; } = new(0.61f, 0.62f, 0.57f, 0.28f);
    public static Color BorderStrong { get; private set; } = new(0.73f, 0.72f, 0.64f, 0.42f);
    public static Color Text { get; private set; } = new(0.79f, 0.79f, 0.74f, 1f);
    public static Color Muted { get; private set; } = new(0.47f, 0.49f, 0.46f, 1f);
    public static Color Accent { get; private set; } = new(0.66f, 0.54f, 0.24f, 1f);
    public static Color Selected { get; private set; } = new(0.78f, 0.77f, 0.67f, 0.97f);

    public static void ApplyEftPalette(RagfairScreen screen)
    {
        // Capture the real TradingScreen toggle layers (the same prefab used by the
        // selected БАРАХОЛКА header). Never sample Ragfair's filter targetGraphic:
        // in this build that is the gear glyph rather than a control background.
        var trading = screen.GetComponentInParent<TradingScreen>(true);
        var spawner = trading?._ragfairToggle;
        var toggle = spawner?.SpawnedObject ?? spawner?.SpawnableToggle?.Toggle;
        _nativeTabBase = NativeImageStyle.Capture(toggle?.targetGraphic?.TryCast<Image>());
        _nativeTabSelected = NativeImageStyle.Capture(toggle?.graphic?.TryCast<Image>());
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>());
        go.transform.SetParent(parent, false);
        return go.transform.Cast<RectTransform>();
    }

    public static RectTransform PanelRect(string name, Transform parent, Color color)
    {
        var rect = Rect(name, parent);
        if (color.r < 0.16f && color.g < 0.16f && color.b < 0.16f && color.a > 0.82f)
            color.a = 0.82f;
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        if (ShouldFrame(name, color))
        {
            AddFrame(rect, image);
        }
        return rect;
    }

    public static RectTransform ToolbarRect(string name, Transform parent)
    {
        var rect = PanelRect(name, parent, new Color(0.039f, 0.055f, 0.055f, 0.72f));
        return rect;
    }

    public static void AddFrame(RectTransform root, Image? source = null)
    {
        if (root.Find("__EftFrame") is not null) return;
        var frame = Rect("__EftFrame", root);
        Stretch(frame);
        var graphic = frame.gameObject.AddComponent<EftFrameGraphic>();
        graphic.Source = source ?? root.GetComponent<Image>();
        graphic.NormalColor = Border;
        graphic.StrongColor = BorderStrong;
        graphic.raycastTarget = false;
    }

    public static TextMeshProUGUI TextLabel(
        string name,
        Transform parent,
        TMP_FontAsset font,
        string value,
        float size = 18f,
        TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft,
        Color? color = null)
    {
        var rect = Rect(name, parent);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = size;
        text.color = color ?? Text;
        text.alignment = alignment;
        text.text = value;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        return text;
    }

    public static Button Button(
        string name,
        Transform parent,
        TMP_FontAsset font,
        string label,
        System.Action action,
        Color? color = null,
        float fontSize = 17f)
    {
        var rect = PanelRect(name, parent, color ?? PanelAlt);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colors.pressedColor = new Color(0.75f, 0.72f, 0.62f, 1f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(action);
        rect.gameObject.AddComponent<ButtonFeedback>();
        var text = TextLabel("Label", rect, font, label, fontSize, TextAlignmentOptions.Center);
        Stretch(text.rectTransform, 4f);
        return button;
    }

    public static Button FilterButton(string name, Transform parent, TMP_FontAsset font,
        string label, System.Action action, bool selected, float fontSize = 12f)
    {
        // Third-level filters deliberately have no native tab frame.
        var rect = Rect(name, parent);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = selected ? V3Surface.Tile : Color.clear;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        rect.gameObject.AddComponent<ButtonFeedback>();
        var text = TextLabel("Label", rect, font, label, fontSize, TextAlignmentOptions.Center, selected ? Text : Muted);
        Stretch(text.rectTransform, 4f);
        var line = Rect("FilterMarker", rect);
        Anchor(line, selected ? 0.06f : 0.995f, selected ? 0f : 0.25f, 1f, selected ? 0.04f : 0.75f);
        var marker = line.gameObject.AddComponent<Image>();
        marker.color = selected ? V3Surface.Accent : V3Surface.Line;
        marker.raycastTarget = false;
        return button;
    }

    // Keep pointer dispatch in EFT's native IL2CPP components. Unlike a full
    // EventTrigger on a card, these leave wheel and drag events to the parent.
    public static void BindClick(GameObject target, Action<PointerEventData> click) =>
        target.AddComponent<ClickTrigger>().Init(click);

    public static void BindHover(GameObject target, Action<bool> hover) =>
        target.AddComponent<HoverTrigger>().Init(_ => hover(true), _ => hover(false));

    public static Button TabButton(
        string name,
        Transform parent,
        TMP_FontAsset font,
        string label,
        System.Action action,
        bool selected,
        float fontSize = 17f)
    {
        var rect = Rect(name, parent);
        Graphic surface;
        if (_nativeTabBase is not null && (!selected || _nativeTabSelected is not null))
        {
            var background = rect.gameObject.AddComponent<Image>();
            _nativeTabBase.Apply(background);
            surface = background;
            if (selected && _nativeTabSelected is not null)
            {
                var overlayRect = Rect("NativeSelected", rect);
                Stretch(overlayRect);
                var overlay = overlayRect.gameObject.AddComponent<Image>();
                _nativeTabSelected.Apply(overlay);
                overlay.raycastTarget = false;
            }
        }
        else
        {
            var fallback = rect.gameObject.AddComponent<EftTabSurface>();
            fallback.Selected = selected;
            BindHover(rect.gameObject, fallback.SetHovered);
            surface = fallback;
        }
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = surface;
        button.onClick.AddListener(action);
        rect.gameObject.AddComponent<ButtonFeedback>();
        var text = TextLabel("Label", rect, font, label, fontSize, TextAlignmentOptions.Center,
            selected ? new Color(0.86f, 0.86f, 0.80f, 1f) : Text);
        Stretch(text.rectTransform, 4f);
        return button;
    }

    public static void PlayClickSound()
    {
        if (Singleton<GUISounds>.Instantiated)
        {
            Singleton<GUISounds>.Instance.PlayUISound(EUISoundType.ButtonClick);
        }
    }

    public static TMP_InputField InputField(string name, Transform parent, TMP_FontAsset font, string placeholder)
    {
        var root = PanelRect(name, parent, PanelAlt);
        var input = root.gameObject.AddComponent<TMP_InputField>();
        var text = TextLabel("Text", root, font, string.Empty, 17f, TextAlignmentOptions.MidlineLeft, Text);
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(12f, 2f);
        text.rectTransform.offsetMax = new Vector2(-12f, -2f);
        var hint = TextLabel("Placeholder", root, font, placeholder, 17f, TextAlignmentOptions.MidlineLeft, Muted);
        hint.fontStyle = FontStyles.Italic;
        hint.rectTransform.anchorMin = Vector2.zero;
        hint.rectTransform.anchorMax = Vector2.one;
        hint.rectTransform.offsetMin = new Vector2(12f, 2f);
        hint.rectTransform.offsetMax = new Vector2(-12f, -2f);
        input.textViewport = root;
        input.textComponent = text;
        input.placeholder = hint;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.customCaretColor = true;
        input.caretColor = new Color(0.88f, 0.84f, 0.70f, 1f);
        input.caretWidth = 2;
        input.caretBlinkRate = 0.72f;
        input.selectionColor = new Color(0.45f, 0.52f, 0.50f, 0.42f);
        return input;
    }

    private static bool ShouldFrame(string name, Color color)
    {
        if (color.a < 0.12f) return false;
        return !name.StartsWith("Card_", StringComparison.OrdinalIgnoreCase)
            && name.IndexOf("Fill", StringComparison.OrdinalIgnoreCase) < 0
            && name.IndexOf("Scrim", StringComparison.OrdinalIgnoreCase) < 0
            && name.IndexOf("Veil", StringComparison.OrdinalIgnoreCase) < 0
            && name.IndexOf("Handle", StringComparison.OrdinalIgnoreCase) < 0
            && name.IndexOf("Segment", StringComparison.OrdinalIgnoreCase) < 0
            && name.IndexOf("Rule", StringComparison.OrdinalIgnoreCase) < 0
            && name.IndexOf("Accent", StringComparison.OrdinalIgnoreCase) < 0;
    }

    private sealed class NativeImageStyle
    {
        private readonly Sprite _sprite;
        private readonly Color _color;
        private readonly Image.Type _type;
        private readonly Image.FillMethod _fillMethod;
        private readonly float _pixelsPerUnitMultiplier;
        private readonly Material? _material;

        private NativeImageStyle(Image source)
        {
            _sprite = source.sprite;
            _color = source.color;
            _type = source.type;
            _fillMethod = source.fillMethod;
            _pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
            _material = source.material;
        }

        public static NativeImageStyle? Capture(Image? source) =>
            source is null || source.sprite is null ? null : new NativeImageStyle(source);

        public void Apply(Image destination)
        {
            destination.sprite = _sprite;
            destination.color = _color;
            // EFT tab sprites are nine-sliced. A Simple image stretches the cut
            // corner and its bands along with the tab, which is especially visible
            // on the wider selected element.
            destination.type = _sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : _type;
            destination.fillMethod = _fillMethod;
            destination.pixelsPerUnitMultiplier = _pixelsPerUnitMultiplier;
            destination.material = _material;
            destination.preserveAspect = false;
        }
    }

    public static (ScrollRect Scroll, RectTransform Viewport, RectTransform Content) ScrollView(string name, Transform parent)
    {
        var root = Rect(name, parent);
        var scroll = root.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Elastic;
        scroll.inertia = true;
        scroll.elasticity = 0.075f;
        scroll.decelerationRate = 0.115f;
        var viewport = PanelRect("Viewport", root, new Color(0f, 0f, 0f, 0.01f));
        Stretch(viewport);
        viewport.offsetMax = new Vector2(-13f, 0f);
        var mask = viewport.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        var content = Rect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;

        scroll.viewport = viewport;
        scroll.content = content;

        var scrollbarRoot = PanelRect("Scrollbar", root, new Color(0.08f, 0.09f, 0.085f, 0.85f));
        scrollbarRoot.anchorMin = new Vector2(1f, 0f);
        scrollbarRoot.anchorMax = new Vector2(1f, 1f);
        scrollbarRoot.pivot = new Vector2(1f, 0.5f);
        scrollbarRoot.sizeDelta = new Vector2(7f, -4f);
        scrollbarRoot.anchoredPosition = new Vector2(-2f, 0f);
        var slidingArea = Rect("SlidingArea", scrollbarRoot);
        Stretch(slidingArea, 1f);
        var handle = PanelRect("Handle", slidingArea, new Color(0.56f, 0.55f, 0.49f, 0.88f));
        Stretch(handle);
        var scrollbar = scrollbarRoot.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handle.GetComponent<Image>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scroll.verticalScrollbarSpacing = 4f;
        root.gameObject.AddComponent<SmoothWheelScroll>().Initialize(scroll);
        return (scroll, viewport, content);
    }

    public static void Stretch(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    public static void Anchor(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public static string FormatPrice(double price, string currency)
    {
        var symbol = currency switch
        {
            Rubles => "₽",
            Dollars => "$",
            Euros => "€",
            GpCoins => "GP",
            _ => "₽",
        };
        return $"{Math.Round(price):N0} {symbol}".Replace(',', ' ');
    }

    public static bool TryGetOfferMoney(Offer offer, out double unitPrice, out string currency)
    {
        unitPrice = 0d;
        currency = "RUB_EQUIVALENT";
        if (offer.Requirements is null || offer.Requirements.Count() != 1) return false;
        var requirement = offer.Requirements[0];
        currency = requirement.TemplateId;
        if (currency != Rubles && currency != Dollars && currency != Euros && currency != GpCoins) return false;
        unitPrice = requirement.IntCount;
        return unitPrice > 0d;
    }

    public static bool IsCurrencyTemplate(string templateId) =>
        templateId == Rubles || templateId == Dollars || templateId == Euros || templateId == GpCoins;

    public static string FormatOfferPrice(Offer offer)
    {
        return TryGetOfferMoney(offer, out var amount, out var currency)
            ? FormatPrice(amount, currency)
            : "≈ " + FormatPrice(offer.RequirementsCost, "RUB_EQUIVALENT");
    }

    public static string FormatPriceBreakdown(IReadOnlyDictionary<string, double> totals)
    {
        var order = new[] { Rubles, Dollars, Euros, GpCoins, "RUB_EQUIVALENT" };
        var parts = order
            .Where(currency => totals.TryGetValue(currency, out var value) && value > 0d)
            .Select(currency => FormatPrice(totals[currency], currency));
        return string.Join("  +  ", parts);
    }
}
