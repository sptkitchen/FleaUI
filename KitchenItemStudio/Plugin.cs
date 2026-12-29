using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;

namespace KitchenItemStudio;

public enum PreviewLighting
{
    Original,
    Studio,
    ColdRim,
    HighContrast,
    ThemeRim,
    NeutralStudio,
}

public enum PreviewAntialiasing { Native, Balanced, High }

internal enum Surface { FleaMarket, Inspection, Handbook, BuildEditor, Modding }

[BepInPlugin(Id, "SPTKitchen-KitchenItemStudio", "0.1.4")]
[BepInDependency(FleaId, BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BasePlugin
{
    private const string Id = "com.sptkitchen.kitchenitemstudio";
    private const string FleaId = "com.sptkitchen.fleaui";
    private const string Studio = "2. Studio";
    private const string Materials = "4. Materials";
    private static readonly Dictionary<Surface, ConfigEntry<bool>> Screens = new();
    private static ConfigEntry<bool> _enabled = null!;
    private static bool _legacyFlea;
    internal static bool Active(Surface screen) => _enabled.Value && Screens[screen].Value &&
        !(screen == Surface.FleaMarket && _legacyFlea);

    internal new static BepInEx.Logging.ManualLogSource Log { get; private set; } = null!;
    internal static ConfigEntry<int> ThemeHue { get; private set; } = null!;
    internal static ConfigEntry<int> ThemeSaturation { get; private set; } = null!;
    internal static ConfigEntry<int> ModelLight { get; private set; } = null!;
    internal static ConfigEntry<PreviewLighting> Lighting { get; private set; } = null!;
    internal static ConfigEntry<PreviewAntialiasing> ModelAA { get; private set; } = null!;
    internal static ConfigEntry<int> Contrast { get; private set; } = null!;
    internal static ConfigEntry<int> KeyPower { get; private set; } = null!;
    internal static ConfigEntry<int> Whites { get; private set; } = null!;
    internal static ConfigEntry<int> Highlights { get; private set; } = null!;
    internal static ConfigEntry<int> ColorPower { get; private set; } = null!;
    internal static ConfigEntry<int> ColorAzimuth { get; private set; } = null!;
    internal static ConfigEntry<int> ColorElevation { get; private set; } = null!;
    internal static ConfigEntry<int> ColorFocus { get; private set; } = null!;
    internal static ConfigEntry<int> Contact { get; private set; } = null!;
    internal static ConfigEntry<int> Shadows { get; private set; } = null!;
    internal static ConfigEntry<int> Gloss { get; private set; } = null!;
    internal static ConfigEntry<int> Reflection { get; private set; } = null!;
    internal static int Revision { get; private set; }
    private Harmony? _harmony;
    private StudioPulse? _pulse;
    private ConfigFile? _theme;

    private static void Changed(object? sender, EventArgs args) => ++Revision;

    public override void Load()
    {
        Log = base.Log;
        SPTKitchen.LegacyConfig.Import(Config, Log, "com.kitchen.itemstudio", renameScreen: true);
        ConfigEntry<int> Slider(string key, int initial, int max, string hint, int min = 0, string section = Studio)
        {
            return Config.Bind(section, key, initial,
                new ConfigDescription(hint, new AcceptableValueRange<int>(min, max)));
        }
        _enabled = Config.Bind("1. Screens", "Enabled", true, "Enable studio lighting. Turn off to compare with the original lighting.\nОбщий переключатель. Отключите для сравнения со штатным освещением.");
        void Screen(Surface surface, string name, string hint) =>
            Screens[surface] = Config.Bind("1. Screens", name, true, hint);
        Screen(Surface.FleaMarket, "FleaUI", "Large 3D preview in FleaUI.\nБольшое 3D-превью на барахолке V3.");
        Screen(Surface.Inspection, "Inspection", "Item inspection outside raids.\nОкна осмотра предметов вне рейда.");
        Screen(Surface.Handbook, "Handbook", "Handbook preview.\nПросмотр в справочнике.");
        Screen(Surface.BuildEditor, "Build Editor", "Weapon build editor.\nРедактор сборок оружия.");
        Screen(Surface.Modding, "Modding", "Weapon modding screen.\nУстановка модификаций на оружие.");
        if (IL2CPPChainloader.Instance.Plugins.TryGetValue(FleaId, out var flea))
        {
            _legacyFlea = flea.Metadata.Version < new SemanticVersioning.Version(0, 5, 10);
            if (flea.Instance is BasePlugin plugin) _theme = plugin.Config;
        }
        if (_theme != null && _theme.TryGetEntry<int>("Flea V3", "Hue", out var hue)
            && _theme.TryGetEntry<int>("Flea V3", "Saturation", out var saturation))
        {
            ThemeHue = hue;
            ThemeSaturation = saturation;
            hue.SettingChanged += Changed;
            saturation.SettingChanged += Changed;
        }
        else
        {
            _theme = null;
            ThemeHue = Slider("Hue", 195, 360, "Accent light hue in degrees.\nОттенок цветного света в градусах.");
            ThemeSaturation = Slider("Saturation", 67, 100, "Accent light saturation in percent.\nНасыщенность цветного света в процентах.");
        }
        Lighting = Config.Bind(Studio, "Lighting Preset", PreviewLighting.HighContrast,
            "Original uses game lighting. Studio softens shadows. ColdRim adds cool edges. HighContrast combines a top light and a colored beam. ThemeRim matches the background. NeutralStudio corrects white highlights.\nOriginal — свет EFT. Studio — мягкий студийный. ColdRim — холодный контур. HighContrast — верхний свет и цветной луч. ThemeRim — контровой свет в цвет фона. NeutralStudio — нейтральный белый свет с коррекцией бликов.");
        Whites = Slider("Neutral Whites", 80, 100,
            "Restore white highlights in HighContrast and NeutralStudio for inspection, handbook and flea previews. Set to 0 to disable.\nHighContrast и NeutralStudio. Возвращает белый цвет светлым участкам модели в осмотре, справочнике и на барахолке. 0 — без коррекции белого.");
        Highlights = Slider("Highlight Boost", 70, 100,
            "Brighten highlights while preserving their hue in inspection, handbook and flea previews. Set to 0 to disable. Requires a studio preset.\nЯркость бликов с сохранением их оттенка. 0 — без усиления. Работает в осмотре, справочнике и на барахолке со всеми схемами студийного света, кроме Original.");
        ModelLight = Slider("Model Light", 100, 200, "Model lighting intensity. 100% uses the preset brightness.\nСвет и яркость 3D-модели. 100% — базовая яркость выбранной схемы.");
        ModelAA = Config.Bind(Studio, "Model AA", PreviewAntialiasing.High,
            "Anti-aliasing for inspection, handbook and flea previews. Native uses game resolution. Balanced scales up to 1.5× per axis and High up to 2×, increasing GPU load.\nСглаживание при осмотре, в справочнике и на барахолке. Native — как в EFT. Balanced — до 1,5×, High — до 2× по каждой оси. Более высокое качество увеличивает нагрузку на видеокарту.");
        const string contrast = "3. HighContrast";
        Contrast = Slider("Contrast", 145, 200,
            "Light and shadow contrast. The default balance is 100. Higher values deepen shadows and brighten highlights.\nКонтраст света и тени. 100 — исходный баланс. Выше — глубже тени и ярче блики. Для прежней схемы также поставьте Color Power на 0.", 0, contrast);
        KeyPower = Slider("Key Power", 90, 200,
            "Overhead key light intensity in percent. Independent of the colored light.\nСила основного верхнего света в процентах. Не меняет яркость цветного источника.", 0, contrast);
        ColorPower = Slider("Color Power", 70, 200,
            "Colored light power in percent. Set to 0 to disable. Uses Hue and Saturation.\nМощность цветного света в процентах. 0 — выключить. Оттенок и насыщенность берутся из Hue и Saturation.", 0, contrast);
        ColorAzimuth = Slider("Color Azimuth", -180, 180,
            "Light position around the model in degrees. Front 0, left −90, right 90, back ±180.\nПоворот вокруг модели в градусах. 0 — спереди, −90 — слева, 90 — справа, ±180 — сзади.", -180, contrast);
        ColorElevation = Slider("Color Elevation", -32, 90,
            "Light elevation in degrees. Below −90, center 0, above 90.\nВысота источника в градусах. −90 — снизу, 0 — по центру, 90 — сверху.", -90, contrast);
        ColorFocus = Slider("Color Focus", 25, 100,
            "Beam focus from wide and soft at 0 to narrow and sharp at 100.\nФокус светового пятна. 0 — широкий луч с мягким краем, 100 — узкий луч с резким краем.", 0, contrast);
        Contact = Slider("Contact Shading", 30, 100, "Depth shading at seams in inspection, handbook and flea previews. Set to 0 to disable.\nЗатемнение стыков по глубине в осмотре, справочнике и на барахолке. 0 отключает дополнительную обработку глубины.", 0, Materials);
        Shadows = Slider("Key Shadows", 38, 100, "Key shadow strength. Depends on game shadow settings. Set to 0 to disable.\nСила теней от основного света. Зависит от настроек теней игры. 0 — выключить.", 0, Materials);
        Gloss = Slider("Gloss Boost", 20, 50, "Boost material gloss and highlights in percent. Set to 0 for original values.\nУсиление штатного глянца и бликов в процентах. 0 — исходные параметры.", 0, Materials);
        Reflection = Slider("Studio Reflections", 60, 150, "Reflection intensity on supported materials. Set to 0 for the original reflection map.\nЯркость отражения студийных панелей в совместимых материалах. 0 — штатная карта отражений.", 0, Materials);
        Config.SettingChanged += Changed;
        _harmony = new Harmony(Id);
        try
        {
            ClassInjector.RegisterTypeInIl2Cpp<PreviewLightRig>();
            ClassInjector.RegisterTypeInIl2Cpp<PreviewWhites>();
            _pulse = AddComponent<StudioPulse>();
            _harmony.PatchAll(typeof(Plugin).Assembly);
            Log.LogInfo($"KitchenItemStudio loaded. Flea theme linked: {_theme != null}, legacy preview skipped: {_legacyFlea}.");
        }
        catch
        {
            Unload();
            throw;
        }
    }

    public override bool Unload()
    {
        Config.SettingChanged -= Changed;
        if (_theme != null)
        {
            ThemeHue.SettingChanged -= Changed;
            ThemeSaturation.SettingChanged -= Changed;
        }
        _harmony?.UnpatchSelf();
        if (_pulse != null) UnityEngine.Object.Destroy(_pulse);
        PreviewHosts.Clear();
        PreviewWhites.Shutdown();
        StudioMaterials.Shutdown();
        return true;
    }
}
