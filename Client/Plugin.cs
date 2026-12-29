using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using SPTushonka.Reflection.Il2Cpp;

namespace FleaUI.Client;

public enum FleaMarketUiMode
{
    Original,
    Alternative,
}

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency("com.sptushonka.core", "5.0.0")]
public sealed class Plugin : BepInEx.Unity.IL2CPP.BasePlugin
{
    public const string PluginGuid = "com.sptkitchen.fleaui";
    public const string PluginName = "SPTKitchen-FleaUI";
    public const string PluginVersion = "0.5.15";

    internal static ConfigEntry<FleaMarketUiMode> UiMode { get; private set; } = null!;
    internal static ConfigEntry<int> ItemsPerRow { get; private set; } = null!;
    internal static ConfigEntry<float> PreviewBrightness { get; private set; } = null!;
    internal static ConfigEntry<int> ThemeHue { get; private set; } = null!;
    internal static ConfigEntry<int> ThemeSaturation { get; private set; } = null!;
    internal static ConfigEntry<int> SpotlightStrength { get; private set; } = null!;
    internal static int ThemeRevision { get; private set; }
    internal static ConfigEntry<int> SelectedItemSideMargin { get; private set; } = null!;
    internal new static BepInEx.Logging.ManualLogSource Log { get; private set; } = null!;

    private Harmony? _harmony;

    public override void Load()
    {
        Log = base.Log;
        SPTKitchen.LegacyConfig.Import(Config, Log, "com.kitchen.alternativefleamarket.client");
        ConfigEntry<int> Slider(string key, int initial, int max, string hint)
        {
            var value = Config.Bind("Flea V3", key, initial,
                new ConfigDescription(hint, new AcceptableValueRange<int>(0, max)));
            value.SettingChanged += (_, _) => ++ThemeRevision;
            return value;
        }
        ThemeHue = Slider("Hue", 195, 360, "Theme hue in degrees. Mint 165, cyan 195, blue 220.\nОттенок интерфейса V3 в градусах. 165 — мятный, 195 — голубой, 220 — синий.");
        ThemeSaturation = Slider("Saturation", 67, 100, "Background and accent saturation. Set to 0 for grayscale.\nНасыщенность фона и акцентов V3 в процентах. Ноль даёт нейтральный серый.");
        SpotlightStrength = Slider("Spotlight", 111, 140, "Brightness of the glow behind the preview. Leaves models and icons unchanged.\nЯркость подсветки за предметом в процентах. На модель и игровые иконки не влияет.");
        PreviewBrightness = Config.Bind("Flea Market", "Catalog Preview Brightness", 1.10f,
            new ConfigDescription("Brightness multiplier for catalog item images only. 1 restores native brightness. Reopen Flea Market after changing it.\nЯркость картинок в каталоге. При 1 используется исходная яркость. Откройте барахолку заново.",
                new AcceptableValueRange<float>(1f, 1.3f)));
        PreviewBrightness.SettingChanged += (_, _) => CatalogPreviewMaterial.Refresh();
        UiMode = Config.Bind(
            "Flea Market",
            "Flea Market UI Mode",
            FleaMarketUiMode.Alternative,
            "Original keeps EFT's flea market unchanged. Alternative enables the compact card-based interface.\nOriginal оставляет штатную барахолку. Alternative включает каталог с карточками.");
        UiMode.SettingChanged += (_, _) => FleaUIRegistry.ApplyConfiguredMode();
        ItemsPerRow = Config.Bind(
            "Flea Market",
            "Items Per Row",
            5,
            new ConfigDescription(
                "Number of item cards in an Alternative Browse row. Reopen Flea Market after changing it.\nЧисло карточек в ряду. Откройте барахолку заново.",
                new AcceptableValueList<int>(5, 6, 7)));
        SelectedItemSideMargin = Config.Bind(
            "Selected Item",
            "Side Margin",
            200,
            new ConfigDescription(
                "Safe empty margin on both sides of the Selected Item screen. Reopen the item after changing it.\nБоковые отступы в окне предмета. Откройте предмет заново.",
                new AcceptableValueRange<int>(60, 360)));

        MainThread.Install(this);
        ClassInjector.RegisterTypeInIl2Cpp<FleaUIRoot>();
        ClassInjector.RegisterTypeInIl2Cpp<CenteredMaxWidth>();
        ClassInjector.RegisterTypeInIl2Cpp<CatalogCardSurface>();
        ClassInjector.RegisterTypeInIl2Cpp<CatalogFooterFade>();
        ClassInjector.RegisterTypeInIl2Cpp<SortDirectionGraphic>();
        ClassInjector.RegisterTypeInIl2Cpp<EftFrameGraphic>();
        ClassInjector.RegisterTypeInIl2Cpp<EftTabSurface>();
        ClassInjector.RegisterTypeInIl2Cpp<SmoothWheelScroll>();
        ClassInjector.RegisterTypeInIl2Cpp<BallisticLineGraphic>();
        ClassInjector.RegisterTypeInIl2Cpp<ContainerSlotsPreview>();
        ClassInjector.RegisterTypeInIl2Cpp<PreviewActionButtonsLock>();
        ClassInjector.RegisterTypeInIl2Cpp<PreviewWorkScheduler>();
        ClassInjector.RegisterTypeInIl2Cpp<VirtualCatalogGrid>();
        ClassInjector.RegisterTypeInIl2Cpp<VirtualOfferList>();
        _harmony = new Harmony(PluginGuid);
        try
        {
            _harmony.PatchAll(typeof(Plugin).Assembly);
        }
        catch
        {
            _harmony.UnpatchSelf();
            throw;
        }
        Log.LogInfo($"FleaUI {PluginVersion} loaded for SPT 5.0.0.");
    }

    public override bool Unload()
    {
        try
        {
            FleaUIRegistry.Shutdown();
            return true;
        }
        finally
        {
            // Unity can destroy UI children before the plugin. Even if their
            // cleanup fails, release preview waiters and remove our patches.
            try
            {
                PreviewWorkScheduler.Shutdown();
                CatalogPreviewMaterial.Shutdown();
                V3Surface.Release();
            }
            finally
            {
                _harmony?.UnpatchSelf();
            }
        }
    }
}
