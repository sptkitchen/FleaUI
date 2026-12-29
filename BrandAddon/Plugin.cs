using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using EFT;
using System.Text.Json;
using TMPro;
using static UnityEngine.Object;
using UnityEngine;
using UnityEngine.UI;

namespace FleaUI.Brands;

[BepInPlugin(Id, "SPTKitchen-FleaUIBrands", "1.9.12")]
[BepInDependency(Client.Plugin.PluginGuid, ">=0.5.15 <0.6.0")]
public sealed partial class Plugin : BepInEx.Unity.IL2CPP.BasePlugin
{
    private const string Id = "com.sptkitchen.fleaui.brands";
    private static Plugin? _instance;
    private BrandEditorHost? _host;
    private ConfigEntry<bool> _enabled = null!;
    private ConfigEntry<bool> _normalized = null!;
    private ConfigEntry<float> _opacity = null!;
    private ConfigEntry<bool> _nameFallback = null!;
    private BrandNameResolver? _nameResolver;
    private readonly HashSet<string> _nameExclusions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> _nameCache = new(StringComparer.Ordinal);
    private string? _nameCacheCulture;
    private readonly Dictionary<string, Sprite> _logos = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Sprite> _normalizedLogos = new(StringComparer.Ordinal);
    private readonly Dictionary<string, float> _inkCoverage = new(StringComparer.Ordinal);
    private Dictionary<string, LogoStyleProfile> _profiles = new(StringComparer.Ordinal);
    private readonly HashSet<string> _contrastBrands = new(StringComparer.Ordinal);
    private Dictionary<string, string> _items = new(StringComparer.Ordinal);
    private readonly List<BrandBadge> _badges = new();

    public override void Load()
    {
        SPTKitchen.LegacyConfig.Import(Config, Log, "com.kitchen.alternativefleamarket.brands");
        _instance = this;
        Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<BrandBadge>();
        _enabled = Config.Bind("Display", "Enabled", true, "Show manufacturer logos. Changes apply immediately.\nПоказать логотипы производителей. Изменения применяются сразу.");
        _enabled.SettingChanged += OnDisplaySettingChanged;
        _normalized = Config.Bind("Display", "NormalizedStyle", true,
            "Monochrome logos with balanced size and no backing. Off restores original colored logos. Applies immediately.\nМонохромные логотипы без подложки с выровненным размером. Отключите для показа цветных оригиналов.");
        _opacity = Config.Bind("Display", "NormalizedOpacity", 1f,
            new ConfigDescription("Opacity of monochrome logos.\nНепрозрачность монохромных логотипов.", new AcceptableValueRange<float>(.35f, 1f)));
        _normalized.SettingChanged += OnDisplaySettingChanged;
        _opacity.SettingChanged += OnDisplaySettingChanged;
        _nameFallback = Config.Bind("Display", "NameFallback", true,
            "Recognize an explicit manufacturer in new item names when no reviewed template mapping exists. Ambiguous names stay unbranded. Reopen flea after changing.\nОпределять производителя по названию нового предмета без готовой привязки. Неоднозначные совпадения игнорируются. Откройте барахолку заново.");
        try
        {
            var directory = Path.GetDirectoryName(typeof(Plugin).Assembly.Location)!;
            InitializeLogoEditor(directory);
            var profilePath = Path.Combine(directory, "logo-styles.json");
            if (File.Exists(profilePath))
                _profiles = JsonSerializer.Deserialize<Dictionary<string, LogoStyleProfile>>(File.ReadAllText(profilePath), _overrideJson)
                    ?? new Dictionary<string, LogoStyleProfile>();
            var contrastPath = Path.Combine(directory, "contrast-brands.json");
            if (File.Exists(contrastPath))
                foreach (var brand in JsonSerializer.Deserialize<string[]>(File.ReadAllText(contrastPath), _overrideJson) ?? Array.Empty<string>())
                    _contrastBrands.Add(brand);
            _items = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(Path.Combine(directory, "items.json")), _overrideJson)
                ?? new Dictionary<string, string>();
            // A broken optional alias file must not disable the reviewed ID mappings.
            try
            {
                foreach (var template in JsonSerializer.Deserialize<string[]>(File.ReadAllText(Path.Combine(directory, "name-fallback-exclusions.json")), _overrideJson) ?? Array.Empty<string>())
                    _nameExclusions.Add(template);
                var rules = JsonSerializer.Deserialize<Dictionary<string, BrandNameRule>>(File.ReadAllText(Path.Combine(directory, "brand-name-rules.json")), _overrideJson);
                if (rules != null) _nameResolver = new BrandNameResolver(rules);
            }
            catch (Exception exception) { Log.LogWarning($"Name fallback disabled; ID mappings retained: {exception.Message}"); }
            var assetDirectory = Path.Combine(directory, "Assets");
            foreach (var file in Directory.Exists(assetDirectory) ? Directory.GetFiles(assetDirectory, "*.png") : Array.Empty<string>())
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    var bytes = File.ReadAllBytes(file);
                    _sourceBytes[Path.GetFileNameWithoutExtension(file)] = bytes;
                    if (!ImageConversion.LoadImage(texture, bytes, false)) throw new InvalidDataException("Invalid PNG");
                    texture.name = "FleaBrand:" + Path.GetFileNameWithoutExtension(file);
                    texture.filterMode = FilterMode.Bilinear;
                    texture.wrapMode = TextureWrapMode.Clamp;
                    _logos.Add(Path.GetFileNameWithoutExtension(file), Sprite.Create(texture,
                        new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100f));
                    CreateNormalizedLogo(Path.GetFileNameWithoutExtension(file), texture);
                    texture.Apply(false, true);
                }
                catch (Exception error)
                {
                    var brand = Path.GetFileNameWithoutExtension(file);
                    if (_logos.Remove(brand, out var sprite)) Destroy(sprite);
                    _sourceBytes.Remove(brand);
                    Destroy(texture);
                    Log.LogWarning($"Skipping logo {brand}: {error.Message}");
                }
            }
            _host = AddComponent<BrandEditorHost>();
            _host.Owner = this;
            Client.BrandHooks.Bound += SafeBind;
            Log.LogInfo($"FleaUI.Brands loaded: {_logos.Count} logos, {_items.Count} item mappings.");
        }
        catch (Exception exception)
        {
            Client.BrandHooks.Bound -= SafeBind;
            Log.LogError($"FleaUI.Brands disabled. FleaUI remains available: {exception}");
        }
    }

    private void CreateNormalizedLogo(string brand, Texture2D original)
    {
        _profiles.TryGetValue(brand, out var profile);
        var mask = EffectiveMask(brand);
        Color32[] pixels = original.GetPixels32();
        var imageWidth = original.width; var imageHeight = original.height;
        var compact = IsCompact(brand) && profile != null;
        var minX = imageWidth; var minY = imageHeight; var maxX = -1; var maxY = -1;
        for (var y = 0; y < imageHeight; y++)
        for (var x = 0; x < imageWidth; x++)
        {
            var index = y * imageWidth + x;
            var p = pixels[index];
            var alpha = mask == "Color" ? p.a : LogoStyleMath.Ink(p.r, p.g, p.b, p.a, mask, profile?.InkThreshold ?? 0f);
            if (compact && profile != null)
            {
                var crop = profile.CompactCrop;
                var u = (x + .5f) / imageWidth; var v = 1 - (y + .5f) / imageHeight;
                if (crop != null && crop.Length == 4 && (u < crop[0] || u >= crop[0] + crop[2] || v < crop[1] || v >= crop[1] + crop[3])) alpha = 0;
                foreach (var area in profile.CompactExclusions)
                    if (area.Length == 4 && (x + .5f) / imageWidth >= area[0] && (x + .5f) / imageWidth < area[0] + area[2]
                        && 1 - (y + .5f) / imageHeight >= area[1] && 1 - (y + .5f) / imageHeight < area[1] + area[3]) alpha = 0;
            }
            var shade = LogoStyleMath.Shade(p.r, p.g, p.b, mask, profile?.ShadeFloor ?? .35f);
            pixels[index] = mask == "Color" ? new Color32(p.r, p.g, p.b, alpha) : new Color32(shade, shade, shade, alpha);
            if (alpha <= 4) continue;
            minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
            minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
        }
        if (maxX < minX || maxY < minY)
        {
            if (_normalizedLogos.TryGetValue(brand, out var emptyPrevious)) { Destroy(emptyPrevious.texture); Destroy(emptyPrevious); }
            _normalizedLogos.Remove(brand); _inkCoverage.Remove(brand);
            if (_editorVisible) _editorMessage = Client.AlternativeLocale.Select("Этот способ убирает весь знак. Выберите «По профилю» или другой тип элементов.", "This style hides the entire logo. Try Auto or select another style.");
            return;
        }
        var width = maxX - minX + 1; var height = maxY - minY + 1;
        var cropped = new Color32[width * height];
        double ink = 0;
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var p = pixels[(y + minY) * imageWidth + x + minX];
            cropped[y * width + x] = p;
            ink += p.a / 255d * p.r / 255d;
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        { name = "FleaBrandMuted:" + brand, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        texture.SetPixels32(cropped);
        texture.Apply(false, true);
        if (_normalizedLogos.TryGetValue(brand, out var previous)) { Destroy(previous.texture); Destroy(previous); }
        _normalizedLogos[brand] = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), 100f);
        _inkCoverage[brand] = (float)(ink / (width * height));
    }

    private static void SafeBind(RectTransform root, string? template, int kind)
    {
        try { _instance?.Bind(root, template, kind); }
        catch (Exception exception) { _instance?.Log.LogWarning($"Brand badge skipped: {exception.Message}"); }
    }

    private void Bind(RectTransform root, string? template, int kind)
    {
        if (root == null) return;
        var existing = root.Find("ManufacturerBadge");
        var badge = existing == null ? null : existing.GetComponent<BrandBadge>();
        var brand = template == null ? null : ResolveBrand(template);
        if (badge == null && brand == null) return;
        if (badge == null)
        {
            var go = new GameObject("ManufacturerBadge", Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>(), Il2CppInterop.Runtime.Il2CppType.Of<BrandBadge>());
            var rect = go.transform.Cast<RectTransform>();
            rect.SetParent(root, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = kind == 1 ? new Vector2(8f, -7f) : new Vector2(9f, -9f);
            badge = go.GetComponent<BrandBadge>();
            badge.Host = root;
            badge.Relayout = LayoutBadge;
            var backing = new GameObject("ContrastBacking", Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>(), Il2CppInterop.Runtime.Il2CppType.Of<CanvasRenderer>(), Il2CppInterop.Runtime.Il2CppType.Of<Image>());
            var backingRect = backing.transform.Cast<RectTransform>();
            backingRect.SetParent(rect, false);
            backingRect.anchorMin = Vector2.zero;
            backingRect.anchorMax = Vector2.one;
            backingRect.offsetMin = new Vector2(-3f, -2f);
            backingRect.offsetMax = new Vector2(3f, 2f);
            badge.Backing = backing.GetComponent<Image>();
            badge.Backing.color = new Color(.78f, .79f, .73f, .94f);
            badge.Backing.raycastTarget = false;
            // Backing must render behind the logo, so the logo gets a child image.
            var logo = new GameObject("Logo", Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>(), Il2CppInterop.Runtime.Il2CppType.Of<CanvasRenderer>(), Il2CppInterop.Runtime.Il2CppType.Of<Image>());
            var logoRect = logo.transform.Cast<RectTransform>();
            logoRect.SetParent(rect, false);
            logoRect.anchorMin = Vector2.zero; logoRect.anchorMax = Vector2.one;
            logoRect.offsetMin = logoRect.offsetMax = Vector2.zero;
            badge.Image = logo.GetComponent<Image>();
            badge.Image.preserveAspect = true;
            badge.Image.raycastTarget = false;
            _badges.RemoveAll(value => value == null);
            _badges.Add(badge);
        }
        badge.Brand = brand;
        badge.Kind = kind;
        ApplyBadge(badge);
    }

    private string? ResolveBrand(string template)
    {
        if (_items.TryGetValue(template, out var reviewed)) return reviewed;
        if (!_nameFallback.Value || _nameResolver == null || _nameExclusions.Contains(template)) return null;
        var locales = LocalizationManager.Instance;
        if (locales == null) return null;
        if (_nameCacheCulture != locales.Culture)
        {
            _nameCache.Clear();
            _nameCacheCulture = locales.Culture;
        }
        if (_nameCache.TryGetValue(template, out var cached)) return cached;
        var key = template + " Name";
        // Prefer the full English title, keeping the fallback stable when the UI is translated.
        var english = locales.LocalizedValue(key, "en");
        var title = english != key && !string.IsNullOrWhiteSpace(english) ? english : locales.LocalizedValue(key);
        // Do not cache a miss before a late-loaded mod locale is available.
        if (title == key || string.IsNullOrWhiteSpace(title)) return null;
        var brand = _nameResolver.Resolve(title);
        _nameCache[template] = brand;
        return brand;
    }

    private void ApplyBadge(BrandBadge badge)
    {
        var brand = badge.Brand;
        if (!_enabled.Value || brand == null)
        {
            badge.gameObject.SetActive(false);
            return;
        }
        var hasName = _brandNames.TryGetValue(brand, out var name);
        var normalized = EffectiveMask(brand) != "Color";
        if (!_normalizedLogos.TryGetValue(brand, out var sprite))
        {
            if (!hasName)
            {
                badge.gameObject.SetActive(false);
                return;
            }
            if (badge.Label == null)
            {
                var font = badge.Host.GetComponentInChildren<TMP_Text>(true)?.font
                    ?? badge.Host.GetComponentInParent<Client.FleaUIRoot>(true)?.GetComponentInChildren<TMP_Text>(true)?.font;
                if (font == null)
                {
                    badge.gameObject.SetActive(false);
                    return;
                }
                var label = Client.UiFactory.TextLabel("BrandName", badge.transform, font, "");
                Client.UiFactory.Stretch(label.rectTransform);
                label.enableAutoSizing = true;
                label.richText = false;
                label.overflowMode = TextOverflowModes.Ellipsis;
                badge.Label = label;
            }
            badge.Label.text = name!;
            badge.Label.fontSizeMin = badge.Kind == 2 ? 14f : 9f;
            badge.Label.fontSizeMax = badge.Kind == 2 ? 32f : 15f;
            badge.Label.color = new Color(.78f, .8f, .79f, _opacity.Value);
        }
        if (badge.Label != null) badge.Label.enabled = sprite == null;
        badge.Image.enabled = sprite != null;
        badge.Normalized = normalized;
        badge.Backing.enabled = sprite != null && !normalized && (_contrastBrands.Contains(brand) || brand == "ferro" || brand == "sig"
            || brand == "geissele" || brand == "mysteryranch"
            || brand == "kalashnikov" || brand == "sako" || brand == "reptilia"
            || brand == "remington" || brand == "beretta" || brand == "lobaev"
            || brand == "arsarma" || brand == "hazard4" || brand == "meprolight"
            || brand == "huxwrx" || brand == "chiappa" || brand == "thunderbeast" || brand == "aseutra");
        badge.Image.sprite = sprite;
        badge.Image.color = normalized ? new Color(168f / 255f, 172f / 255f, 168f / 255f, _opacity.Value) : Color.white;
        LayoutBadge(badge);
        badge.gameObject.SetActive(true);
        badge.transform.SetAsLastSibling();
    }

    private void LayoutBadge(BrandBadge badge)
    {
        if (badge.LayingOut || badge.Image == null || badge.Host == null) return;
        badge.LayingOut = true;
        try
        {
            var rect = badge.transform.Cast<RectTransform>();
            var card = badge.Kind == 0;
            var factor = card ? Mathf.Clamp(badge.Host.rect.width / 260f, .70f, 1f) : 1f;
            var inset = badge.Kind == 1 ? new Vector2(8, 7) : new Vector2(12, 12) * factor;
            _profiles.TryGetValue(badge.Brand ?? string.Empty, out var profile);
            _overrides.TryGetValue(badge.Brand ?? string.Empty, out var individual);
            var adjustment = SafeScale(profile?.Scale ?? 1f) * SafeScale(individual?.Scale ?? 1f);
            var max = badge.Kind == 2 ? new Vector2(112, badge.Normalized ? 40 : 46) * (_detailScale.Value * SafeScale(individual?.DetailScale ?? 1f))
                : badge.Kind == 1 ? new Vector2(70, 17)
                : new Vector2(96, 34) * (factor * _catalogScale.Value * adjustment);
            if (card) max.y = Mathf.Min(max.y, Mathf.Max(0, badge.Host.rect.height * .19f - inset.y));
            if (badge.Kind == 2)
            {
                max.x = Mathf.Min(max.x, Mathf.Max(0, badge.Host.rect.width * .45f - inset.x));
                max.y = Mathf.Min(max.y, Mathf.Max(0, badge.Host.rect.height - 2 * inset.y));
            }
            rect.pivot = new Vector2(0, 1);
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(card ? .47f : 0, 1);
            if (card)
            {
                rect.offsetMin = new Vector2(inset.x, -inset.y - max.y);
                rect.offsetMax = new Vector2(0, -inset.y);
                max.x = Mathf.Min(max.x, Mathf.Max(0, rect.rect.width));
            }
            else { rect.anchoredPosition = new Vector2(inset.x, -inset.y); rect.sizeDelta = max; }
            if (badge.Image.sprite == null) return;
            var logo = badge.Image.transform.Cast<RectTransform>();
            var source = badge.Image.sprite.rect.size;
            _inkCoverage.TryGetValue(badge.Brand ?? string.Empty, out var coverage);
            float width, height;
            if (_balanceMass.Value) LogoStyleMath.Fit(source.x, source.y, coverage, max.x, max.y, 1f, out width, out height);
            else { var scale = Mathf.Max(0, Mathf.Min(max.x / source.x, max.y / source.y)); width = source.x * scale; height = source.y * scale; }
            logo.anchorMin = logo.anchorMax = logo.pivot = new Vector2(0, .5f);
            logo.anchoredPosition = Vector2.zero;
            logo.sizeDelta = new Vector2(width, height);
        }
        finally { badge.LayingOut = false; }
    }

    private void OnDisplaySettingChanged(object? sender, EventArgs args)
    {
        if (ReferenceEquals(sender, _normalized)) RebuildAllLogos();
        Refresh();
    }

    private void Refresh()
    {
        _badges.RemoveAll(badge => badge == null);
        foreach (var badge in _badges) ApplyBadge(badge);
    }

    public override bool Unload()
    {
        if (_host != null) Destroy(_host);
        DisposeLogoEditor();
        if (_enabled != null) _enabled.SettingChanged -= OnDisplaySettingChanged;
        if (_normalized != null) _normalized.SettingChanged -= OnDisplaySettingChanged;
        if (_opacity != null) _opacity.SettingChanged -= OnDisplaySettingChanged;
        Client.BrandHooks.Bound -= SafeBind;
        foreach (var badge in _badges) if (badge != null) Destroy(badge.gameObject);
        foreach (var sprite in _logos.Values) { Destroy(sprite.texture); Destroy(sprite); }
        foreach (var sprite in _normalizedLogos.Values) { Destroy(sprite.texture); Destroy(sprite); }
        _logos.Clear();
        _normalizedLogos.Clear();
        _instance = null;
        return true;
    }
}

internal sealed class BrandBadge : MonoBehaviour
{
    public BrandBadge(System.IntPtr ptr) : base(ptr) { }
    internal Image Image = null!;
    internal Image Backing = null!;
    internal TextMeshProUGUI? Label;
    internal string? Brand;
    internal int Kind;
    internal bool Normalized;
    internal bool LayingOut;
    internal RectTransform Host = null!;
    internal Action<BrandBadge>? Relayout;
    private void OnRectTransformDimensionsChange() => Relayout?.Invoke(this);
}

internal sealed class BrandEditorHost : MonoBehaviour
{
    public BrandEditorHost(IntPtr ptr) : base(ptr) { }
    internal Plugin? Owner;
    private void Update() => Owner?.Update();
    private void OnGUI() => Owner?.OnGUI();
}
