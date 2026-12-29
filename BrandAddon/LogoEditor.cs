using BepInEx.Unity.IL2CPP.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using System.Text.Json;
using static UnityEngine.Object;
using System.Text.Json.Serialization;
using UnityEngine;
using UnityEngine.UI;

namespace FleaUI.Brands;

public sealed partial class Plugin
{
    private ConfigEntry<float> _catalogScale = null!;
    private ConfigEntry<float> _detailScale = null!;
    private ConfigEntry<bool> _compactLogos = null!;
    private ConfigEntry<bool> _balanceMass = null!;
    private ConfigEntry<LogoRenderMode> _renderMode = null!;
    private ConfigEntry<bool> _openEditor = null!;
    private ConfigEntry<KeyboardShortcut> _editorKey = null!;
    private readonly Dictionary<string, byte[]> _sourceBytes = new(StringComparer.Ordinal);
    private Dictionary<string, LogoOverride> _overrides = new(StringComparer.Ordinal);
    private Dictionary<string, string> _brandNames = new(StringComparer.Ordinal);
    private string[] _brandOrder = Array.Empty<string>();
    private string _overridesPath = string.Empty;
    private string _editorSearch = string.Empty;
    private string _selectedBrand = "trijicon";
    private string _editorMessage = string.Empty;
    private int _editorPage;
    private bool _editorDirty;
    private bool _editorVisible;
    private bool _zoomOriginal;
    private GameObject? _editorBlocker;
    private GUISkin? _editorSkin;
    private static readonly string[] RussianModes = { "По профилю", "Цветной", "Сплошная заливка", "С деталями", "Тёмные элементы", "Светлые элементы" };
    private static readonly string[] EnglishModes = { "Auto", "Color", "Silhouette", "Details", "Dark areas", "Light areas" };
    private static string[] ModeLabels => Client.AlternativeLocale.IsRussian ? RussianModes : EnglishModes;
    private readonly JsonSerializerOptions _overrideJson = new()
    {
        WriteIndented = true, IncludeFields = true, PropertyNameCaseInsensitive = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    private void InitializeLogoEditor(string directory)
    {
        _overridesPath = Path.Combine(directory, "logo-overrides.json");
        try
        {
            var namesPath = Path.Combine(directory, "brands.json");
            if (File.Exists(namesPath)) _brandNames = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(namesPath), _overrideJson) ?? _brandNames;
        }
        catch (Exception e) { Log.LogWarning("Brand names unavailable: " + e.Message); }
        LoadOverrides();
        _catalogScale = Config.Bind("Display", "CatalogLogoScale", 1f, new ConfigDescription("Overall catalog logo size. Individual sizes are adjustable in the logo editor.\nОбщий размер логотипов в каталоге. Размер отдельной марки задаётся в редакторе.", new AcceptableValueRange<float>(.5f, 2f)));
        _detailScale = Config.Bind("Display", "DetailLogoScale", 2f, new ConfigDescription("Logo size in the opened item. 2 doubles the previous size.\nРазмер логотипа в окне предмета. При 2 размер удваивается.", new AcceptableValueRange<float>(.5f, 4f)));
        _compactLogos = Config.Bind("Display", "CompactLogos", true, "Hide only reviewed tiny slogans; preserve the manufacturer's main emblem. Original files are unchanged.\nУбрать мелкие слоганы у проверенных марок. Исходные файлы сохраняются.");
        _balanceMass = Config.Bind("Display", "BalanceVisualMass", false, "Optionally reduce dense symbols. Off prioritizes readable logo size.\nУменьшить плотные символы для визуального баланса.");
        _renderMode = Config.Bind("Display", "MonochromeMode", LogoRenderMode.Auto, "Auto uses each manufacturer's reviewed mask. Silhouette fills all opaque pixels; Details retains internal shading.\nAuto использует профиль марки. Silhouette заполняет силуэт, Details сохраняет внутренние тени.");
        _openEditor = Config.Bind("Logo editor", "OpenEditor", false, "Open the manufacturer gallery while the FleaUI catalog is visible.\nОткрыть редактор логотипов в каталоге FleaUI.");
        _editorKey = Config.Bind("Logo editor", "Shortcut", new KeyboardShortcut(KeyCode.F8, KeyCode.LeftControl), "Toggle the logo gallery (default: left Ctrl + F8).\nПоказать или скрыть редактор. По умолчанию левый Ctrl + F8.");
        _catalogScale.SettingChanged += OnDisplaySettingChanged;
        _detailScale.SettingChanged += OnDisplaySettingChanged;
        _balanceMass.SettingChanged += OnDisplaySettingChanged;
        _compactLogos.SettingChanged += OnLogoPixelsSettingChanged;
        _renderMode.SettingChanged += OnLogoPixelsSettingChanged;
    }

    private static float SafeScale(float scale) => float.IsNaN(scale) || float.IsInfinity(scale) ? 1 : Mathf.Clamp(scale, .4f, 4f);

    private string EffectiveMask(string brand)
    {
        _overrides.TryGetValue(brand, out var individual);
        return LogoStyleMath.ResolveMask(_normalized.Value, _renderMode.Value, individual?.Mode ?? LogoRenderMode.Auto,
            _profiles.TryGetValue(brand, out var profile) ? profile.Mask : "Alpha");
    }

    private bool IsCompact(string brand) => _overrides.TryGetValue(brand, out var individual) && individual.Compact.HasValue ? individual.Compact.Value : _compactLogos.Value;

    private void RebuildBrand(string brand)
    {
        if (!_sourceBytes.TryGetValue(brand, out var bytes)) return;
        var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!ImageConversion.LoadImage(source, bytes, false)) throw new InvalidDataException("Invalid logo " + brand);
            CreateNormalizedLogo(brand, source);
        }
        finally { Destroy(source); }
    }

    private void RebuildAllLogos()
    {
        foreach (var brand in _sourceBytes.Keys) RebuildBrand(brand);
    }

    private void OnLogoPixelsSettingChanged(object? sender, EventArgs args) { RebuildAllLogos(); Refresh(); }

    private void LoadOverrides()
    {
        try
        {
            _overrides = File.Exists(_overridesPath)
                ? JsonSerializer.Deserialize<Dictionary<string, LogoOverride>>(File.ReadAllText(_overridesPath), _overrideJson) ?? new Dictionary<string, LogoOverride>()
                : new Dictionary<string, LogoOverride>();
            _editorDirty = false;
        }
        catch (Exception e) { Log.LogWarning("Saved logo overrides could not be read: " + e.Message); _editorMessage = Client.AlternativeLocale.Select("Не удалось прочитать настройки. Исходный файл сохранён.", "Could not read settings. Your file was preserved."); }
    }

    private void SaveOverrides()
    {
        if (!_editorDirty) return;
        try
        {
            var temporary = _overridesPath + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(_overrides, _overrideJson));
            if (File.Exists(_overridesPath)) File.Replace(temporary, _overridesPath, _overridesPath + ".bak");
            else File.Move(temporary, _overridesPath);
            _editorDirty = false;
            _editorMessage = Client.AlternativeLocale.Select("Индивидуальные настройки сохранены.", "Logo settings saved.");
        }
        catch (Exception e) { Log.LogError("Logo preferences not saved: " + e); _editorMessage = Client.AlternativeLocale.Select("Не удалось сохранить настройки: ", "Could not save settings. ") + e.Message; }
    }

    private GUI.WindowFunction? _editorWindow, _zoomWindow;
    internal void Update()
    {
        if (_openEditor == null) return;
        var fleaVisible = _badges.Exists(b => b != null && b.Host != null && b.Host.gameObject.activeInHierarchy);
        if (fleaVisible && _editorKey.Value.IsDown()) _openEditor.Value = !_openEditor.Value;
        if (!fleaVisible && _openEditor.Value) { SaveOverrides(); _openEditor.Value = false; }
        _editorVisible = fleaVisible && _openEditor.Value;
        if (_editorVisible && _editorBlocker == null)
        {
            _editorBlocker = new GameObject("BrandEditorInputBlocker", Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>(), Il2CppInterop.Runtime.Il2CppType.Of<Canvas>(), Il2CppInterop.Runtime.Il2CppType.Of<GraphicRaycaster>());
            var canvas = _editorBlocker.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32760;
            var screen = new GameObject("Backdrop", Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>(), Il2CppInterop.Runtime.Il2CppType.Of<CanvasRenderer>(), Il2CppInterop.Runtime.Il2CppType.Of<Image>());
            var rect = screen.transform.Cast<RectTransform>(); rect.SetParent(_editorBlocker.transform, false);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            screen.GetComponent<Image>().color = new Color(0, 0, 0, .70f);
            screen.GetComponent<Image>().raycastTarget = true;
        }
        if (_editorBlocker != null) _editorBlocker.SetActive(_editorVisible);
    }

    internal void OnGUI()
    {
        if (!_editorVisible) return;
        var matrix = GUI.matrix;
        var depth = GUI.depth;
        var skin = GUI.skin;
        try
        {
            if (_editorSkin == null)
            {
                _editorSkin = Instantiate(GUI.skin);
                _editorSkin.label.fontSize = _editorSkin.button.fontSize = _editorSkin.toggle.fontSize = _editorSkin.textField.fontSize = 14;
                _editorSkin.window.fontSize = 16;
            }
            GUI.skin = _editorSkin;
            var scale = Mathf.Min(1.3f, Mathf.Min(Screen.width / 1200f, Screen.height / 920f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1)); GUI.depth = -10000;
            var window = new Rect((Screen.width / scale - 1160) / 2, (Screen.height / scale - 860) / 2, 1160, 860);
            GUI.Window(87413018, window, _editorWindow ??= new Action<int>(DrawLogoEditor), Client.AlternativeLocale.Select("ЛОГОТИПЫ ПРОИЗВОДИТЕЛЕЙ — индивидуальная настройка", "MANUFACTURER LOGOS · Custom settings"));
            if (_zoomOriginal && _openEditor.Value)
                GUI.Window(87413019, new Rect((Screen.width / scale - 520) / 2, (Screen.height / scale - 330) / 2, 520, 330),
                    _zoomWindow ??= new Action<int>(id => { GUILayout.Label(BrandLabel(_selectedBrand)); var area = GUILayoutUtility.GetRect(480, 240, GUILayout.Height(240)); DrawLogo(_selectedBrand, area, true); if (GUILayout.Button(Client.AlternativeLocale.Select("Закрыть увеличенный исходник", "Close enlarged artwork"))) _zoomOriginal = false; }), Client.AlternativeLocale.Select("Полный исходный знак", "Original logo"));
        }
        finally { GUI.matrix = matrix; GUI.depth = depth; GUI.skin = skin; }
    }

    private void DrawLogoEditor(int windowId)
    {
        if (_logos.Count == 0)
        {
            GUILayout.Label(Client.AlternativeLocale.Select(
                "Сейчас на карточках показаны названия производителей. Для замены названия добавьте свой PNG в FleaUI.Brands/Assets и перезапустите игру.",
                "Cards currently show manufacturer names. Add a PNG to FleaUI.Brands/Assets and restart the game to replace a name."));
            GUILayout.Label(Client.AlternativeLocale.Select(
                "Имя файла должно совпадать с ключом в brands.json. Например, colt.png.",
                "Use the key from brands.json as the file name. For example, colt.png."));
            if (GUILayout.Button(Client.AlternativeLocale.Select("Закрыть", "Close"))) _openEditor.Value = false;
            return;
        }
        if (_brandOrder.Length != _logos.Count) _brandOrder = _logos.Keys.OrderBy(BrandLabel, StringComparer.OrdinalIgnoreCase).ToArray();
        GUILayout.BeginHorizontal();
        GUILayout.Label(Client.AlternativeLocale.Select("Поиск", "Search"), GUILayout.Width(56));
        var search = GUILayout.TextField(_editorSearch, GUILayout.Width(270));
        if (search != _editorSearch) { _editorSearch = search; _editorPage = 0; }
        var monochrome = GUILayout.Toggle(_normalized.Value, Client.AlternativeLocale.Select("Монохром", "Monochrome"), GUILayout.Width(130));
        if (monochrome != _normalized.Value) _normalized.Value = monochrome;
        var compact = GUILayout.Toggle(_compactLogos.Value, Client.AlternativeLocale.Select("Убирать мелкие слоганы", "Hide small slogans"), GUILayout.Width(220));
        if (compact != _compactLogos.Value) _compactLogos.Value = compact;
        GUILayout.FlexibleSpace();
        if (GUILayout.Button(Client.AlternativeLocale.Select("Сохранить", "Save"), GUILayout.Width(100))) SaveOverrides();
        if (GUILayout.Button(Client.AlternativeLocale.Select("Закрыть", "Close"), GUILayout.Width(90))) { SaveOverrides(); _openEditor.Value = false; }
        GUILayout.EndHorizontal();
        GUILayout.Label(Client.AlternativeLocale.Select("Общий способ: «По профилю» учитывает внутренние буквы. «Заливка» окрашивает весь силуэт.", "Auto uses the brand profile to preserve lettering. Silhouette fills the entire outline."));
        var global = GUILayout.SelectionGrid((int)_renderMode.Value, ModeLabels, 6);
        if (global != (int)_renderMode.Value) _renderMode.Value = (LogoRenderMode)global;
        GUILayout.Space(8);
        var filtered = _brandOrder.Where(id => (BrandLabel(id) + " " + id).IndexOf(_editorSearch, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
        var pages = Math.Max(1, (filtered.Length + 15) / 16); _editorPage = Mathf.Clamp(_editorPage, 0, pages - 1);
        GUILayout.BeginHorizontal();
        GUILayout.BeginVertical(GUILayout.Width(760));
        GUILayout.Label(Client.AlternativeLocale.Select("Обзор марок · увеличенные изображения", "Manufacturers · enlarged previews"));
        for (var row = 0; row < 4; row++)
        {
            GUILayout.BeginHorizontal();
            for (var col = 0; col < 4; col++)
            {
                var index = _editorPage * 16 + row * 4 + col;
                if (index >= filtered.Length) { GUILayout.Space(188); continue; }
                var brand = filtered[index];
                var tile = GUILayoutUtility.GetRect(184, 120, GUILayout.Width(184), GUILayout.Height(120));
                var old = GUI.backgroundColor; if (brand == _selectedBrand) GUI.backgroundColor = new Color(.75f, .68f, .39f);
                if (GUI.Button(tile, GUIContent.none)) { _selectedBrand = brand; _editorMessage = string.Empty; }
                GUI.backgroundColor = old;
                DrawLogo(brand, new Rect(tile.x + 10, tile.y + 10, tile.width - 20, 76));
                GUI.Label(new Rect(tile.x + 6, tile.y + 86, tile.width - 12, 34), BrandLabel(brand), new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, alignment = TextAnchor.MiddleCenter });
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.BeginHorizontal();
        GUI.enabled = _editorPage > 0; if (GUILayout.Button(Client.AlternativeLocale.Select("← Назад", "← Previous"))) _editorPage--; GUI.enabled = true;
        GUILayout.Label(Client.AlternativeLocale.Select($"{_editorPage + 1} / {pages} · найдено {filtered.Length}", $"{_editorPage + 1} / {pages} · {filtered.Length} found"), GUILayout.Width(230));
        GUI.enabled = _editorPage < pages - 1; if (GUILayout.Button(Client.AlternativeLocale.Select("Далее →", "Next →"))) _editorPage++; GUI.enabled = true;
        GUILayout.EndHorizontal();
        GUILayout.EndVertical();
        GUILayout.BeginVertical(GUILayout.Width(365));
        DrawSelectedLogoControls();
        GUILayout.EndVertical();
        GUILayout.EndHorizontal();
        GUILayout.Space(10);
        GUILayout.Label((_editorDirty ? Client.AlternativeLocale.Select("Есть несохранённые изменения. ", "Unsaved changes. ") : "") + _editorMessage);
        GUILayout.Label(Client.AlternativeLocale.Select("Изменения видны сразу. Закрытие сохраняет их. Цветные исходники остаются нетронутыми.", "Changes appear immediately and are saved when you close the editor. Original files stay intact."));
    }

    private string BrandLabel(string brand) => _brandNames.TryGetValue(brand, out var name) ? name : brand;

    private void DrawSelectedLogoControls()
    {
        var brand = _selectedBrand; if (!_logos.ContainsKey(brand)) return;
        _overrides.TryGetValue(brand, out var saved); var settings = saved ?? new LogoOverride();
        GUILayout.Label(BrandLabel(brand));
        GUILayout.Label(Client.AlternativeLocale.Select("Исходник · нажмите для увеличения", "Original · click to enlarge"));
        var originalRect = GUILayoutUtility.GetRect(340, 70, GUILayout.Height(70));
        if (GUI.Button(originalRect, GUIContent.none)) _zoomOriginal = true;
        DrawLogo(brand, originalRect, true);
        GUILayout.Label(Client.AlternativeLocale.Select("Вид марки (первый пункт — общий выбор)", "Logo style (first option uses the global setting)"));
        var mode = GUILayout.SelectionGrid((int)settings.Mode, ModeLabels, 2);
        var scale = EditorScale(Client.AlternativeLocale.Select("Размер на карточке", "Catalog size"), settings.Scale, .4f, 3f);
        var detail = EditorScale(Client.AlternativeLocale.Select("Размер в открытом предмете", "Item preview size"), settings.DetailScale, .5f, 2f);
        var compact = GUILayout.Toggle(settings.Compact ?? _compactLogos.Value, Client.AlternativeLocale.Select("Упрощённый вариант этой марки", "Simplified version of this logo"));
        if (mode != (int)settings.Mode || Mathf.Abs(scale - settings.Scale) > .005f || Mathf.Abs(detail - settings.DetailScale) > .005f || compact != (settings.Compact ?? _compactLogos.Value))
        {
            var pixelsChanged = mode != (int)settings.Mode || compact != IsCompact(brand);
            settings.Mode = (LogoRenderMode)mode; settings.Scale = scale; settings.DetailScale = detail; settings.Compact = compact;
            _overrides[brand] = settings; _editorDirty = true;
            if (pixelsChanged) RebuildBrand(brand);
            Refresh();
        }
        GUILayout.Label(Client.AlternativeLocale.Select("Карточка · размер 1:1", "Catalog card · actual size"));
        var cardRect = GUILayoutUtility.GetRect(340, 70, GUILayout.Height(70));
        if (_normalizedLogos.TryGetValue(brand, out var sprite))
        {
            _profiles.TryGetValue(brand, out var profile);
            var a = SafeScale(profile?.Scale ?? 1) * settings.Scale * _catalogScale.Value;
            DrawLogo(brand, new Rect(cardRect.x + 12, cardRect.y + 10, Mathf.Min(183, 96 * a), Mathf.Min(50, 34 * a)));
        }
        GUILayout.Label(Client.AlternativeLocale.Select("Открытый предмет", "Item preview"));
        var detailRect = GUILayoutUtility.GetRect(340, 105, GUILayout.Height(105));
        DrawLogo(brand, new Rect(detailRect.x + 12, detailRect.y + 5, Mathf.Min(320, 112 * _detailScale.Value * settings.DetailScale), Mathf.Min(96, 46 * _detailScale.Value * settings.DetailScale)));
        if (GUILayout.Button(Client.AlternativeLocale.Select("Сбросить только эту марку", "Reset this brand only"))) { _overrides.Remove(brand); _editorDirty = true; RebuildBrand(brand); Refresh(); }
    }

    private static float EditorScale(string label, float value, float minimum, float maximum)
    {
        GUILayout.Label($"{label}: {value * 100:0}%");
        return Mathf.Round(GUILayout.HorizontalSlider(value, minimum, maximum) * 100) / 100;
    }

    private void DrawLogo(string brand, Rect area, bool original = false)
    {
        if (!(original ? _logos : _normalizedLogos).TryGetValue(brand, out var sprite) || sprite == null) return;
        var source = sprite.rect;
        var fit = Mathf.Min(area.width / source.width, area.height / source.height);
        var target = new Rect(area.x, area.y + (area.height - source.height * fit) / 2, source.width * fit, source.height * fit);
        var old = GUI.color;
        GUI.color = new Color(.045f, .06f, .052f, 1);
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        if ((original || EffectiveMask(brand) == "Color") && _contrastBrands.Contains(brand))
        {
            GUI.color = new Color(.78f, .79f, .73f, .94f);
            GUI.DrawTexture(target, Texture2D.whiteTexture);
        }
        GUI.color = original || EffectiveMask(brand) == "Color" ? Color.white : new Color(168f / 255, 172f / 255, 168f / 255, _opacity.Value);
        GUI.DrawTextureWithTexCoords(target, sprite.texture, new Rect(source.x / sprite.texture.width, source.y / sprite.texture.height, source.width / sprite.texture.width, source.height / sprite.texture.height), true);
        GUI.color = old;
    }

    private void DisposeLogoEditor()
    {
        SaveOverrides();
        if (_editorBlocker != null) Destroy(_editorBlocker);
        if (_editorSkin != null) Destroy(_editorSkin);
        if (_catalogScale != null) _catalogScale.SettingChanged -= OnDisplaySettingChanged;
        if (_detailScale != null) _detailScale.SettingChanged -= OnDisplaySettingChanged;
        if (_balanceMass != null) _balanceMass.SettingChanged -= OnDisplaySettingChanged;
        if (_compactLogos != null) _compactLogos.SettingChanged -= OnLogoPixelsSettingChanged;
        if (_renderMode != null) _renderMode.SettingChanged -= OnLogoPixelsSettingChanged;
        _sourceBytes.Clear();
    }
}
