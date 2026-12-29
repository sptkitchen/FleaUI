using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.HandBook;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.Insurance;
using EFT.UI.Ragfair;
using SPTushonka.Reflection.Il2Cpp;
using UnityEngine;

namespace FleaUI.Client;

internal sealed class FleaUIController : IDisposable
{
    private const string WeaponPartsCategoryId = "5b5f71a686f77447ed5636ab";
    private const string BarterCategoryId = "5b47574386f77428ca22b33e";
    private const string InfoItemsCategoryId = "5b47574386f77428ca22b341";
    private const string EquipmentCategoryId = "5b47574386f77428ca22b33f";
    private const string WeaponsCategoryId = "5b5f78dc86f77409407a7f8e";
    private const string MapsCategoryId = "5b47574386f77428ca22b343";
    private const string AmmoPacksCategoryId = "5b47574386f77428ca22b33c";
    private const string PistolsCategoryId = "5b5f792486f77447ed5636b3";
    private const string SubmachineGunsCategoryId = "5b5f796a86f774093f2ed3c0";
    private const string ShotgunsCategoryId = "5b5f794b86f77409407a7f92";
    private const string CarbinesCategoryId = "5b5f78e986f77447ed5636b1";
    private const string AssaultRiflesCategoryId = "5b5f78fc86f77409407a7f90";
    private const string MachineGunsCategoryId = "5b5f79a486f77409407a7f94";
    private const string MarksmanRiflesCategoryId = "5b5f791486f774093f2ed3be";
    private const string SniperRiflesCategoryId = "5b5f798886f77447ed5636b5";
    private const string GrenadeLaunchersCategoryId = "5b5f79d186f774093f2ed3c2";
    private const string SpecialWeaponsCategoryId = "5b5f79eb86f77447ed5636b7";
    private const string ThrowablesCategoryId = "5b5f7a2386f774093f2ed3c4";
    private const string MeleeWeaponsCategoryId = "5b5f7a0886f77409407a7f96";
    private const string BackpacksCategoryId = "5b5f6f6c86f774093f2ecf0b";
    private const string EyewearCategoryId = "5b47574386f77428ca22b331";
    private const string ContainersCategoryId = "5b5f6fa186f77409407a7eb7";
    private const string BodyArmorCategoryId = "5b5f701386f774093f2ecf0f";
    private const string SecuredContainersCategoryId = "5b5f6fd286f774093f2ecf0d";
    private const string FaceCoverCategoryId = "5b47574386f77428ca22b32f";
    private const string TacticalRigsCategoryId = "5b5f6f8786f77447ed563642";
    private const string ArmoredRigsCategoryId = "6ae9d5780fc1f93a280be353";
    private const string HeadphonesCategoryId = "5b5f6f3c86f774094242ef87";
    private const string EquipmentComponentsCategoryId = "5b5f704686f77447ec5d76d7";
    private const string HelmetsCategoryId = "5b47574386f77428ca22b330";
    private const string HeadwearCategoryId = "6ae9cc935376091df20b76f5";
    private const string HelmetComponentsCategoryId = "6ae9ccf8741d6092a70efdda";
    private const string ArmorPlatesCategoryId = "6ae9cd795376091df20b76f7";
    private const string AmmunitionCategoryId = "5b47574386f77428ca22b346";
    private const string WeaponPartMagazinesId = "5b5f754a86f774094242f19b";
    private const string WeaponPartReceiversId = "5b5f764186f77447ec5d7714";
    private const string WeaponPartGasSystemsId = "5b5f760586f774093e6cb509";
    private const string WeaponPartChargingHandlesId = "5b5f751486f77447ec5d770c";
    private const string WeaponPartAuxiliaryId = "5b5f74cc86f77447ec5d770a";
    private const string WeaponPartMagwellsId = "5b5f759686f774094242f19d";
    private const string WeaponPartBarrelsId = "5b5f75c686f774094242f19f";
    private const string WeaponPartMuzzleDevicesId = "5b5f724186f77447ed5636ad";
    private const string WeaponPartMuzzleBrakesId = "5b5f724c86f774093f2ecf15";
    private const string WeaponPartSuppressorsId = "5b5f731a86f774093e6cb4f9";
    private const string WeaponPartMuzzleAdaptersId = "5b5f72f786f77447ec5d7702";
    private const string WeaponPartStocksId = "5b5f757486f774093e6cb507";
    private const string WeaponPartPistolGripsId = "5b5f761f86f774094242f1a1";
    private const string WeaponPartForegripsId = "5b5f71de86f774093f2ecf13";
    private const string WeaponPartHandguardsId = "5b5f75e486f77447ec5d7712";
    private const string WeaponPartSightsId = "5b5f73ec86f774093e6cb4fd";
    private const string WeaponPartIronSightsId = "5b5f746686f77447ec5d7708";
    private const string WeaponPartCollimatorsId = "5b5f742686f774093e6cb4ff";
    private const string WeaponPartCompactCollimatorsId = "5b5f744786f774094242f197";
    private const string WeaponPartAssaultScopesId = "5b5f740a86f77447ec5d7706";
    private const string WeaponPartOpticsId = "5b5f748386f774093e6cb501";
    private const string WeaponPartSpecialSightsId = "5b5f749986f774094242f199";
    private const string WeaponPartLightLaserId = "5b5f736886f774094242f193";
    private const string WeaponPartLasersId = "5b5f73c486f77447ec5d7704";
    private const string WeaponPartComboDevicesId = "5b5f737886f774093e6cb4fb";
    private const string WeaponPartFlashlightsId = "5b5f73ab86f774094242f195";
    private const string WeaponPartBipodsId = "5b5f71c186f77409407a7ec0";
    private const string WeaponPartLaunchersId = "5b5f752e86f774093e6cb505";
    private const string WeaponPartMountsId = "5b5f755f86f77447ec5d770e";
    private static readonly HashSet<string> HelmetMountedHeadphones = new(StringComparer.Ordinal)
    {
        "5a16b9fffcdbcb0176308b34",
        "66b5f69ea7f72d197e70bcdb",
        "66b5f6a28ca68c6461709ed8",
    };
    private static readonly HashSet<string> HybridSightTemplateIds = new(StringComparer.Ordinal)
    {
        // Leupold Mark 4 HAMR and both EOTech HHS-1 variants. EFT places
        // regular prism/variable optics in the same handbook branches, so the
        // branch alone cannot be used as a hybrid-sight signal.
        "544a3a774bdc2d3a388b4567",
        "5c07dd120db834001c39092d",
        "5c0a2cec0db834001b7ce47d",
    };
    private static readonly HashSet<string> YellowSignalFlareTemplateIds = new(StringComparer.Ordinal)
    {
        "624c09e49b98e019a3315b66",
        "66d9f3047b82b9a9aa055d81",
    };
    private readonly RagfairScreen _screen;
    private readonly Profile _profile;
    private readonly InventoryController _inventoryController;
    private readonly IEftSession _session;
    private readonly RagFair _ragfair;
    private readonly Handbook _handbook;
    private readonly CatalogDataService _data = new();
    private readonly HashSet<string> _pendingQuickAdds = new(StringComparer.Ordinal);
    private readonly SemaphoreSlim _catalogLoadGate = new(1, 1);
    // Keep the preview fallback deliberately small. Detail-page requests must not
    // contend with a burst of background catalog preset lookups.
    private readonly SemaphoreSlim _catalogPreviewGate = new(2, 2);
    private FleaUIRoot? _view;
    private bool _disposed;
    private int _loadGeneration;
    private int _purchaseGeneration;
    private int _planPurchaseGeneration;
    private bool _catalogExamineInProgress;
    private readonly Dictionary<string, Offer> _catalogOfferCache = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Item> _catalogStatsFallbacks = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Task<Offer?>> _catalogOfferRequests = new(StringComparer.Ordinal);
    private readonly SessionCart _cart;
    private string _cartCurrencyFilter = string.Empty;
    private readonly Dictionary<string, CartRequest> _activeBuildCartRequests = new(StringComparer.Ordinal);
    private string _activeBuildCartName = string.Empty;
    private bool _cartOpenedFromBuild;
    private string _searchContextKey = string.Empty;
    private string _filterSearchSourceId = string.Empty;
    private string _filterSearchTemplateId = string.Empty;
    private readonly Dictionary<string, List<Item>> _barterStashIndex = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _barterAvailabilityCache = new(StringComparer.Ordinal);
    private float _barterIndexBuiltAt = -100f;
    private readonly Dictionary<string, Queue<PendingCartPurchase>> _pendingCartPurchases = new(StringComparer.Ordinal);
    private readonly Stack<ItemNavigationTarget> _itemHistory = new();
    private ItemNavigationTarget? _currentItem;

    public FleaUIController(
        RagfairScreen screen,
        Profile profile,
        InventoryController inventoryController,
        IEftSession session,
        RagfairSearch? entrySearch)
    {
        _screen = screen;
        _profile = profile;
        _inventoryController = inventoryController;
        _session = session;
        _ragfair = session.RagFair;
        _cart = FleaUIRegistry.CartFor(session.Pointer, profile.Id);
        _handbook = Singleton<Handbook>.Instance;
    }

    public RagfairScreen Screen => _screen;
    public InventoryController InventoryController => _inventoryController;
    public IEftSession Session => _session;
    public RagFair Ragfair => _ragfair;
    public ItemUiContext ItemUiContext => ItemUiContext.Instance;
    public InsuranceCompany InsuranceCompany => _session.InsuranceCompany;

    public HashSet<string> GetFavoriteTemplateIds()
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        var items = _profile.WishlistManager?.UserItems;
        if (items is null) return result;
        foreach (var pair in items)
        {
            if (pair.Value is EWishlistGroup.Other or EWishlistGroup.Trading or EWishlistGroup.Equipment)
                result.Add(pair.Key.ToString());
        }
        return result;
    }

    public Item CreateDisplayItem(string templateId) =>
        Singleton<ItemFactory>.Instance.GetPresetItem(templateId);

    // Metadata and sorting only read these objects. Interactive previews and
    // context menus must still use their own item through CreateDisplayItem.
    public Item GetCatalogStatsItem(string templateId)
    {
        var handbookItem = _handbook.StructuredItems[templateId]?.Data.Item;
        if (handbookItem is not null) return handbookItem;
        if (!_catalogStatsFallbacks.TryGetValue(templateId, out var item))
        {
            item = CreateDisplayItem(templateId);
            _catalogStatsFallbacks[templateId] = item;
        }
        return item;
    }

    // The string overload checks only the profile encyclopedia. The item overload
    // also honors ExaminedByDefault, quest items, and the native controller override.
    // Reuse handbook metadata so cached cards do not create another preview item.
    public bool IsCatalogItemExamined(string templateId) =>
        InventoryController.Examined(GetCatalogStatsItem(templateId));

    // Keep the catalog's required-item filter for Back, but do not require a
    // cart listing (or an item opened from it) to accept that item in barter.
    private Task<IReadOnlyList<Offer>> LoadItemOffersAsync(string templateId) =>
        _data.LoadOffersAsync(_session, _ragfair, templateId,
            ignoreNeededSearch: _view?.CartVisible == true || _itemHistory.Any(target => target.ReturnToCart));

    public async Task OpenTemplateAsync(string templateId)
    {
        if (_disposed || string.IsNullOrWhiteSpace(templateId)) return;
        var generation = ++_loadGeneration;
        var offers = await LoadItemOffersAsync(templateId);
        if (_disposed || generation != _loadGeneration || !FleaUIRegistry.AlternativeEnabled) return;
        var first = SelectPreferredOffer(offers, null);
        CatalogEntry entry;
        if (first is not null)
        {
            entry = BuildEntryFromOffer(first);
        }
        else
        {
            entry = new CatalogEntry
            {
                TemplateId = templateId,
                Name = GetItemName(templateId),
                ShortName = GetItemShortName(templateId),
            };
            PopulateMetadata(entry);
        }
        await OpenSelectedAsync(entry, first?.Id);
    }

    public void ExamineCatalogItem(CatalogEntry entry, Action<bool> completed)
    {
        if (_disposed || _catalogExamineInProgress || string.IsNullOrWhiteSpace(entry.CheapestOfferId))
        {
            completed(IsCatalogItemExamined(entry.TemplateId));
            return;
        }

        if (IsCatalogItemExamined(entry.TemplateId))
        {
            completed(true);
            return;
        }

        // ExamineOperation is serialized with the concrete item id. A generated
        // preview clone has no matching server-side item and leaves EFT's private
        // "examining" flag stuck forever when FakeExecute fails. Always resolve the
        // actual ragfair offer item before entering the native examine workflow.
        ResolveCatalogItem(entry, (offerItem, _) =>
        {
            if (_disposed)
            {
                completed(false);
                return;
            }

            _catalogExamineInProgress = true;
            ItemUiContext.Examine(offerItem, () =>
            {
                _catalogExamineInProgress = false;
                completed(IsCatalogItemExamined(entry.TemplateId));
            });
        }, () => completed(false));
    }

    public void Start()
    {
        var rootObject = new GameObject("FleaUIRoot", Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>(), Il2CppInterop.Runtime.Il2CppType.Of<CanvasGroup>());
        // The native list is below the EFT toolbar and may be masked by other mods.
        rootObject.transform.SetParent(_screen.transform, false);
        var rect = rootObject.transform.Cast<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rootObject.transform.SetAsLastSibling();
        _view = rootObject.AddComponent<FleaUIRoot>();
        _view.Initialize(this);
        _view.SetCartCount(_cart.LineCount);

        _ragfair.OnFilterRuleChanged += OnFilterRuleChanged;
        _ragfair.OnFindById += OnFindById;
        _ragfair.OnYourOfferSold += OnYourOfferSold;
        _inventoryController.OnProfileUpdate += InvalidateWallet;
        _inventoryController.AddItemEvent += WalletItemAdded;
        _inventoryController.RemoveItemEvent += WalletItemRemoved;
        _inventoryController.RefreshItemEvent += WalletItemChanged;
        if (_profile.WishlistManager is not null)
        {
            _profile.WishlistManager.OnAddInWishlist += OnWishlistChanged;
            _profile.WishlistManager.OnRemoveFromWishlist += OnWishlistChanged;
            _profile.WishlistManager.OnChangeGroup += OnWishlistChanged;
        }
        ApplyMode();
    }

    public void ApplyMode()
    {
        if (_disposed)
        {
            return;
        }

        if (!FleaUIRegistry.AlternativeEnabled)
        {
            _loadGeneration++;
            ResetNativeOfferList();
            SetNativeHeaderVisible(true);
            _view?.gameObject.SetActive(false);
            _screen._offersListContainer.gameObject.SetActive(true);
            _screen.SelectAllOffersTab();
            return;
        }

        ResetNativeOfferList(clearSelection: false);
        _screen._offersListContainer.gameObject.SetActive(true);
        SetNativeHeaderVisible(false);
        _view?.gameObject.SetActive(true);
        SynchronizeSearchContext();
        if (TryGetBuildSearch(out var buildSearch))
        {
            OpenBuildCartAsync(buildSearch).HandleExceptions();
        }
        else
        {
            ResetItemNavigation();
            _view?.ShowBrowse();
            RefreshCatalogAsync().HandleExceptions();
        }
    }

    public void OnOriginalTabSelected(EViewListType type)
    {
        if (_disposed || !FleaUIRegistry.AlternativeEnabled)
        {
            return;
        }

        var alternativeTab = type == EViewListType.AllOffers || type == EViewListType.WeaponBuild;
        _loadGeneration++;
        SetNativeHeaderVisible(!alternativeTab);
        _screen._offersListContainer.gameObject.SetActive(true);
        _view?.gameObject.SetActive(alternativeTab);
        if (alternativeTab)
        {
            if (type == EViewListType.WeaponBuild && TryGetBuildSearch(out var buildSearch))
            {
                OpenBuildCartAsync(buildSearch).HandleExceptions();
            }
            else
            {
                ResetItemNavigation();
                _view?.ShowBrowse();
                RefreshCatalogAsync().HandleExceptions();
            }
        }
    }

    public void OpenBrowse()
    {
        SetNativeHeaderVisible(false);
        ResetItemNavigation();
        _view?.ShowBrowse();
        RefreshCatalogAsync().HandleExceptions();
    }

    internal void ShowCatalogTab(bool favorites)
    {
        if (_disposed || _view == null) return;
        bool reload = HasAlternativeSearchContext || _cartOpenedFromBuild;
        if (reload) ClearAlternativeSearchContext();
        ResetItemNavigation();
        _view.ShowBrowse();
        _view.ChooseTopTab(favorites, reload);
        if (reload) RefreshCatalogAsync().HandleExceptions();
    }

    internal bool BackInsideMarket(bool closeAtRoot = false)
    {
        if (_disposed || !FleaUIRegistry.AlternativeEnabled || _view == null ||
            !_view.gameObject.activeInHierarchy) return false;
        var ui = ItemUiContext;
        if (ui.MessageWindowActive || ui.ScrolledMessageWindowActive ||
            ui._windows is { Count: > 0 } || ui.ContextMenu?.gameObject.activeInHierarchy == true ||
            ui._addOfferWindow?.gameObject.activeInHierarchy == true ||
            _screen._renewOfferWindow?.gameObject.activeInHierarchy == true ||
            _screen._handoverMoneyWindow?.gameObject.activeInHierarchy == true ||
            _screen._handoverItemsWindow?.gameObject.activeInHierarchy == true ||
            _screen._filterWindow?.gameObject.activeInHierarchy == true) return false;
        if (_view.DismissFilter()) return true;
        if (_currentItem != null) BackFromSelected();
        else if (_view.CartVisible) BackFromCart();
        else if (IsDirectSearch) CloseTradingScreen();
        else if (HasAlternativeSearchContext) ShowCatalogTab(false);
        else if (closeAtRoot) CloseTradingScreen();
        else return false;
        return true;
    }

    private bool IsDirectSearch => !string.IsNullOrWhiteSpace(_ragfair.FilterRule.FilterSearchId)
        || _ragfair.FilterRule.OfferId > 0;

    internal string BackHint()
    {
        if (_itemHistory.TryPeek(out var previous))
        {
            if (previous.ReturnToCart) return AlternativeLocale.Select("В корзину", "Back to cart");
            if (previous.Entry is { } item) return item.Name;
            return AlternativeLocale.Select("К списку товаров", "Back to results");
        }
        if (_cartOpenedFromBuild) return AlternativeLocale.Select("К редактору оружия", "Back to weapon build");
        if (_currentItem == null && !IsDirectSearch && HasAlternativeSearchContext)
            return AlternativeLocale.Select("К каталогу", "Back to catalog");
        return AlternativeLocale.Select("Закрыть барахолку", "Close flea market");
    }

    internal void OpenItemCategory()
    {
        if (_disposed || _view == null || _currentItem?.Entry is not { } entry) return;
        // Linked, required, slot and build searches may only have a partial catalog.
        // A direct template lookup already fetched all siblings via /alternative-flea/catalog.
        var reload = _cartOpenedFromBuild || !string.IsNullOrEmpty(_ragfair.FilterRule.LinkedSearchId)
            || !string.IsNullOrEmpty(_ragfair.FilterRule.NeededSearchId) || !_view.HasCatalogItem(entry.TemplateId);
        if (HasAlternativeSearchContext || _cartOpenedFromBuild) ClearAlternativeSearchContext();
        else ResetItemNavigation();
        _view.ResetLocalFiltersForSearch();
        _view.ShowBrowse();
        if (reload) RefreshCatalogAsync(entry).HandleExceptions();
        else _view.OpenCategory(entry);
    }

    public void BackFromSelected()
    {
        if (_disposed || _view is null) return;
        _loadGeneration++;
        if (!_itemHistory.TryPop(out var previous))
        {
            // A direct EFT search did not visit a catalog. Exit via the trading
            // screen so EFT restores the inventory, handbook or other caller.
            CloseTradingScreen();
            return;
        }

        if (previous.ReturnToCart)
        {
            _currentItem = null;
            if (_cartOpenedFromBuild) RefreshBuildCartAsync(restoreView: true).HandleExceptions();
            else if (_cart.LineCount == 0) BackFromCart();
            else OpenSessionCartAsync(restore: true).HandleExceptions();
            return;
        }
        if (previous.Entry is null)
        {
            _currentItem = null;
            _view.ShowBrowse();
            return;
        }

        _currentItem = previous;
        OpenSelectedAsync(previous.Entry, previous.PreferredOfferId, recordHistory: false).HandleExceptions();
    }

    private void ResetItemNavigation()
    {
        _loadGeneration++;
        _itemHistory.Clear();
        _currentItem = null;
    }

    public void BackFromCart()
    {
        _loadGeneration++;
        if (_cartOpenedFromBuild)
        {
            // A build purchase opens Ragfair as a child screen. Use the same exit
            // path as EFT's upper-right Back button so the weapon build screen is
            // restored instead of constructing an unrelated flea catalog beneath it.
            CloseTradingScreen();
            return;
        }

        BackFromSelected();
    }

    public void OpenWishList()
    {
        _loadGeneration++;
        SetNativeHeaderVisible(true);
        _view?.gameObject.SetActive(false);
        _screen._offersListContainer.gameObject.SetActive(true);
        _screen._wishListToggle.SpawnedObject.isOn = true;
    }

    public void OpenMyOffers()
    {
        _loadGeneration++;
        SetNativeHeaderVisible(true);
        _view?.gameObject.SetActive(false);
        _screen._offersListContainer.gameObject.SetActive(true);
        _screen._myOffersToggle.SpawnedObject.isOn = true;
    }

    public void OpenAddOffer() => _screen.AddOffer().AsManaged().HandleExceptions();

    public void OpenFilters()
    {
        if (_screen._filterButton is not null)
        {
            _screen._filterButton.onClick.Invoke();
        }
    }

    public void CloseTradingScreen()
    {
        _loadGeneration++;
        if (IsDirectSearch && !_cartOpenedFromBuild) ClearAlternativeSearchContext();
        // RagfairScreen is not guaranteed to be a Transform child of TradingScreen.
        // When it is hosted in a separate screen container GetComponentInParent()
        // returns null and closing RagfairScreen alone leaves the empty trading shell
        // visible. Resolve the active native screen and invoke its real Back event.
        var tradingScreen = FindTradingScreen();
        if (tradingScreen?._exitButton is not null)
        {
            tradingScreen._exitButton.OnClick.Invoke();
            return;
        }

        _screen.Close();
    }

    private TradingScreen? FindTradingScreen() =>
        _screen.GetComponentInParent<TradingScreen>(true)
        ?? Resources.FindObjectsOfTypeAll<TradingScreen>().FirstOrDefault(t =>
            t != null && t.gameObject.activeInHierarchy && t._ragfairScreen == _screen);

    // Hide the native header without changing toggle state or exposing buttons
    // which EFT had already hidden before the alternative view opened.
    private readonly HashSet<GameObject> _hiddenHeader = new();
    private void Suppress(GameObject? go)
    {
        if (go == null || !go.activeSelf || _view == null || _view.transform.IsChildOf(go.transform)) return;
        _hiddenHeader.Add(go);
        go.SetActive(false);
    }

    private void SetNativeHeaderVisible(bool visible)
    {
        if (_screen == null) return;
        if (visible)
        {
            foreach (var go in _hiddenHeader) if (go != null) go.SetActive(true);
            _hiddenHeader.Clear();
        }
        else
        {
            var trading = FindTradingScreen();
            Suppress(trading?._merchantsToggle?.SpawnedObject?.gameObject);
            Suppress(trading?._ragfairToggle?.SpawnedObject?.gameObject);
            Suppress(trading?._exitButton?.gameObject);
            Suppress(trading?._ragfairLockIcon);
            SuppressNativeBalances();
        }

        if (_screen._addOfferButton != null)
        {
            _screen._addOfferButton.gameObject.SetActive(visible);
        }

        if (_screen._filterButton != null)
        {
            _screen._filterButton.gameObject.SetActive(visible);
        }

        // UI Fixes keeps its own history. Only the original UI uses its button.
        var nativeHeader = _screen._addOfferButton != null ? _screen._addOfferButton.transform.parent : null;
        var nativeHistory = nativeHeader != null ? nativeHeader.Find("PreviousFilterButton") : null;
        if (nativeHistory != null)
            nativeHistory.gameObject.SetActive(visible && _ragfair.FilterRule.ViewListType == EViewListType.AllOffers);

        SetToggleVisible(_screen._allOffersToggle, visible);
        SetToggleVisible(_screen._wishListToggle, visible);
        SetToggleVisible(_screen._myOffersToggle, visible);
        if (_screen._myOffersCount != null)
        {
            _screen._myOffersCount.SetActive(visible);
        }

    }

    private void SuppressNativeBalances()
    {
        Suppress(_screen._moneyCountPanel?.gameObject);
        Suppress(_screen._myRagfairRating?.gameObject);
        Suppress(_screen._positiveReputation);
        Suppress(_screen._negativeReputation);
    }

    private static void SetToggleVisible(UIAnimatedToggleSpawner toggle, bool visible)
    {
        if (toggle != null && toggle.SpawnedObject != null)
        {
            toggle.SpawnedObject.gameObject.SetActive(visible);
        }
    }

    private void ResetNativeOfferList(bool clearSelection = true)
    {
        // SelectTab is a no-op for its current list. After switching UI mode it
        // must initialize the native list again, or close its old rendered rows.
        _screen._selectedTab?.Close();
        if (clearSelection) _screen._selectedTab = null;
    }

    public async Task RefreshCatalogAsync(CatalogEntry? categoryTarget = null)
    {
        if (_disposed || _view is null || !FleaUIRegistry.AlternativeEnabled)
        {
            return;
        }

        SynchronizeSearchContext();
        var generation = ++_loadGeneration;
        await _catalogLoadGate.WaitAsync();
        try
        {
            // Multiple EFT tab/filter callbacks can arrive in one frame. Only the
            // newest queued refresh is allowed to reach the companion endpoint.
            if (_disposed || _view is null || generation != _loadGeneration || !FleaUIRegistry.AlternativeEnabled)
            {
                return;
            }

            _view.SetLoading(AlternativeLocale.Select("Загрузка барахолки...", "Loading flea market..."));
            try
            {
                IReadOnlyList<CatalogEntry> entries;
                if (CatalogDataService.IsSlotSearch(_ragfair.FilterRule.LinkedSearchId))
                {
                    var slotOffers = await _data.LoadSlotOffersAsync(_session, _ragfair.FilterRule,
                        () => !_disposed && generation == _loadGeneration && FleaUIRegistry.AlternativeEnabled);
                    entries = slotOffers
                        .GroupBy(offer => offer.Item.TemplateId.ToString(), StringComparer.Ordinal)
                        .Select(group => BuildEntryFromOffer(SelectPreferredOffer(group.ToArray(), null)!))
                        .OrderBy(entry => entry.NormalizedPrice)
                        .ThenBy(entry => entry.TemplateId, StringComparer.Ordinal)
                        .ToArray();
                }
                else
                {
                    entries = await _data.LoadCatalogAsync(_ragfair);
                }
                Plugin.Log.LogDebug($"Aggregated flea catalog loaded: {entries.Count} unique item templates.");
                if (_disposed || generation != _loadGeneration)
                {
                    return;
                }

                foreach (var entry in entries)
                {
                    PopulateMetadata(entry);
                }

                // Ragfair IntIds are transient and may be reused after an offer refresh.
                // Never let a resolved item from the previous catalog generation leak
                // into a newly virtualized card.
                _catalogOfferCache.Clear();
                var templateId = ResolveFilterSearchTemplateId();
                _view.SetCatalog(entries, categoryTarget, prepareOnly: !string.IsNullOrWhiteSpace(templateId));
                UiFixesCompatibility.CompleteAlternativeSearch();

                if (!string.IsNullOrWhiteSpace(templateId))
                {
                    var direct = entries.FirstOrDefault(entry => entry.TemplateId == templateId);
                    if (direct is not null)
                    {
                        // The caller opened this item directly. Keep the data for
                        // "Similar" and "Catalog" without pushing a phantom list.
                        await OpenSelectedAsync(direct, recordHistory: false);
                    }
                    else
                    {
                        _view.SetCatalog(Array.Empty<CatalogEntry>());
                    }
                }
            }
            catch (Exception exception)
            {
                Plugin.Log.LogError($"Catalog request failed: {exception}");
                if (_disposed || generation != _loadGeneration || !FleaUIRegistry.AlternativeEnabled) return;
                UiFixesCompatibility.CompleteAlternativeSearch();
                _view.SetError(AlternativeLocale.Select("Не удалось загрузить каталог. Проверьте серверную часть FleaUI и журнал SPT.", "Could not load the catalog. Check the server companion and SPT log."));
            }
        }
        finally
        {
            _catalogLoadGate.Release();
        }
    }

    internal void RememberListing(CatalogEntry entry, string id)
    {
        if (_currentItem?.Entry == entry) _currentItem = new ItemNavigationTarget(entry, id);
    }

    public async Task OpenSelectedAsync(CatalogEntry entry, string? preferredOfferId = null, bool recordHistory = true)
    {
        if (_disposed || _view is null)
        {
            return;
        }

        var generation = ++_loadGeneration;
        if (recordHistory)
        {
            _itemHistory.Push(_currentItem ?? (_view.CartVisible
                ? ItemNavigationTarget.Cart() : ItemNavigationTarget.Browse()));
        }
        _currentItem = new ItemNavigationTarget(entry, preferredOfferId);
        _view.BeginSelectedTransition(entry);
        Plugin.Log.LogDebug($"Opening flea item: template={entry.TemplateId}, preferred={preferredOfferId}.");
        try
        {
            var offers = await LoadItemOffersAsync(entry.TemplateId);
            if (_disposed || generation != _loadGeneration || !FleaUIRegistry.AlternativeEnabled)
            {
                return;
            }
            Plugin.Log.LogDebug($"Offer page loaded: template={entry.TemplateId}, offers={offers.Count}.");

            // Keep real but currently locked offers visible. Selection/preview and
            // purchase availability are separate concerns: a trader item above the
            // player's loyalty level is still useful to inspect, but must never reach
            // the native purchase handler.
            var displayOffers = offers
                .OrderBy(offer => offer.MemberType == EMemberCategory.Trader ? 0 : 1)
                .ThenBy(offer => CanPurchaseOffer(offer) ? 0 : 1)
                .ThenBy(offer => offer.RequirementsCost)
                .ToArray();
            // Explicitly inspected listings may still be locked. Restore them for viewing only.
            var restored = !recordHistory && preferredOfferId != null
                ? displayOffers.FirstOrDefault(x => x.Id == preferredOfferId) : null;
            var selected = restored ?? SelectPreferredOffer(displayOffers, preferredOfferId ?? entry.CheapestOfferId);
            _currentItem = new ItemNavigationTarget(entry, selected?.Id ?? preferredOfferId);
            _view.ShowSelected(entry, displayOffers, selected, !recordHistory);
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError($"Offer request failed for {entry.TemplateId}: {exception}");
            if (_disposed || generation != _loadGeneration || !FleaUIRegistry.AlternativeEnabled) return;
            _view.SetError(AlternativeLocale.Select("Не удалось загрузить предложения выбранного предмета.", "Could not load offers for the selected item."));
        }
    }

    public async Task OpenBuildCartAsync(BuildItemSearchValue search)
    {
        if (_disposed || _view is null) return;
        var generation = ++_loadGeneration;
        _view.SetLoading(AlternativeLocale.Select("Подбор недостающих деталей...", "Finding missing parts..."));
        try
        {
            var multiplier = Math.Max(1, search.BuildCount);
            var requests = search.BuildItems
                .Where(pair => pair.Value > 0)
                .Select(pair => new CartRequest
                {
                    TemplateId = pair.Key,
                    Name = GetItemName(pair.Key),
                    Quantity = pair.Value * multiplier,
                })
                .ToArray();
            _cartOpenedFromBuild = true;
            _cartCurrencyFilter = string.Empty;
            // Preserve the same native state that EFT sets for its WeaponBuild tab.
            // The stock Back action uses the trading screen stack; this flag keeps
            // the ragfair search in build mode until that screen is actually closed.
            _screen._returnToBuilds = true;
            _activeBuildCartName = string.IsNullOrWhiteSpace(search.BuildName) ? AlternativeLocale.Select("Сборка оружия", "Weapon build") : search.BuildName;
            _activeBuildCartRequests.Clear();
            foreach (var request in requests) _activeBuildCartRequests[request.Key] = CloneCartRequest(request);
            var plan = await BuildPurchasePlanAsync(requests);
            if (_disposed || generation != _loadGeneration) return;
            _view.ShowBuildCart(_activeBuildCartName, plan, buildCart: true);
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError($"Build cart failed: {exception}");
            if (_disposed || generation != _loadGeneration || !FleaUIRegistry.AlternativeEnabled) return;
            _view.SetError(AlternativeLocale.Select("Не удалось подобрать предложения для деталей сборки.", "Could not find offers for the build parts."));
        }
    }

    public async Task OpenSessionCartAsync(bool restore = false)
    {
        if (_disposed || _view is null) return;
        if (_cart.LineCount == 0)
        {
            ItemUiContext.Instance.ShowMessageWindow(AlternativeLocale.Select("Корзина пуста.", "The cart is empty."), null, null, AlternativeLocale.Select("Барахолка", "Flea market"));
            return;
        }

        _cartOpenedFromBuild = false;
        if (!restore) _cartCurrencyFilter = string.Empty;
        var generation = ++_loadGeneration;
        _view.SetLoading(AlternativeLocale.Select("Обновление корзины...", "Updating cart..."));
        try
        {
            var plan = await BuildPurchasePlanAsync(_cart.Items, _cartCurrencyFilter);
            if (_disposed || generation != _loadGeneration) return;
            if (!restore && !_view.CartVisible)
                _itemHistory.Push(_currentItem ?? ItemNavigationTarget.Browse());
            _currentItem = null;
            _view.ShowBuildCart(string.Empty, plan, buildCart: false);
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError($"Session cart failed: {exception}");
            if (_disposed || generation != _loadGeneration || !FleaUIRegistry.AlternativeEnabled) return;
            _view.SetError(AlternativeLocale.Select("Не удалось обновить предложения корзины.", "Could not update cart offers."));
        }
    }

    internal void QuickAdd(CatalogEntry entry, RectTransform card)
    {
        int step = entry.SubcategoryId switch
        {
            "alternative-ammo-pistol" => 10,
            "alternative-ammo-shotgun" => 5,
            "alternative-ammo-intermediate" or "alternative-ammo-rifle" => 15,
            _ => 0
        };
        if (step > 0) _view?.OpenAmount(entry, card, step);
        else QuickAddToCartAsync(entry).HandleExceptions();
    }

    internal bool DismissAmount() => _view != null && _view.DismissAmount();
    internal Task<IReadOnlyList<Offer>> AmmoOffersAsync(string template) =>
        LoadItemOffersAsync(template);
    internal int CartQuantity(string template) => _cart.GetQuantity(template, "");
    internal bool InCart(string template, string offer) =>
        CartQuantity(template) > 0 || (!string.IsNullOrEmpty(offer) && _cart.GetQuantity(template, offer) > 0);

    private async Task QuickAddToCartAsync(CatalogEntry entry)
    {
        if (_disposed || !entry.HasAvailableOffer || !_pendingQuickAdds.Add(entry.TemplateId)) return;
        var generation = _loadGeneration;
        bool IsCurrent() => !_disposed && generation == _loadGeneration && FleaUIRegistry.AlternativeEnabled;
        void Notify(string message) => ItemUiContext.Instance.ShowMessageWindow(
            message, null, null, AlternativeLocale.Select("Корзина", "Cart"));
        try
        {
            // Revalidate the quoted listing by its canonical id. A stale card
            // must never silently add a different seller, preset or barter.
            var offers = await LoadItemOffersAsync(entry.TemplateId);
            if (!IsCurrent()) return;
            var offer = offers.FirstOrDefault(x => x.Id == entry.CheapestOfferId);
            if (offer is null || !CanPurchaseOffer(offer) || !MatchesCatalogPrice(entry, offer))
            {
                Notify(AlternativeLocale.Select("Лот изменился или недоступен. Откройте предмет, чтобы выбрать другое предложение.",
                    "This listing changed or is unavailable. Open the item to choose another offer."));
                return;
            }

            var count = GetOfferCartQuantity(offer);
            var limit = PurchaseLimit(offer);
            var quantity = IsIndivisibleOffer(offer) ? offer.CurrentItemCount : count + 1;
            if (quantity <= count || quantity > limit)
            {
                Notify(AlternativeLocale.Select("Достигнут лимит этого лота.", "Listing quantity limit reached."));
                return;
            }
            if (!IsFullDurability(offer))
            {
                var part = offer.Item.GetItemComponent<RepairableComponent>();
                var message = string.Format(AlternativeLocale.Select(
                    "{0} • Прочность {1:0.#}/{2:0.#}. Добавить в корзину?",
                    "{0} • Durability {1:0.#}/{2:0.#}. Add to cart?"), entry.Name, part.Durability, part.MaxDurability);
                if (!await ItemUiContext.Instance.ShowMessageWindow(out var _, message,
                        AlternativeLocale.Select("Корзина", "Cart")).AsManaged() || !IsCurrent()) return;
            }
            SetOfferCartQuantity(offer, entry.Name, quantity);
            if (_view?.CartVisible == true && !_cartOpenedFromBuild) await RefreshSessionCartAsync();
        }
        catch (Exception exception)
        {
            Plugin.Log.LogWarning($"Quick cart failed for {entry.TemplateId}: {exception.GetBaseException().Message}");
            if (IsCurrent()) Notify(AlternativeLocale.Select("Не удалось проверить лот.", "Could not verify the listing."));
        }
        finally
        {
            _pendingQuickAdds.Remove(entry.TemplateId);
        }
    }

    private static bool MatchesCatalogPrice(CatalogEntry entry, Offer offer)
    {
        // EFT exposes an integer rouble estimate while SPT can send a fractional
        // one. For currency sales compare the actual price in the displayed unit.
        if (UiFactory.TryGetOfferMoney(offer, out var price, out var currency))
            return !entry.Barter && currency == entry.Currency && Math.Abs(price - entry.Price) < 0.001d;
        return entry.Barter && Math.Abs(offer.RequirementsCost - entry.NormalizedPrice) < 1d;
    }

    public void AddToCart(string templateId, string name, int quantity)
    {
        _cart.Set(templateId, GetItemName(templateId), quantity);
        _view?.SetCartCount(_cart.LineCount);
    }

    public void SetOfferCartQuantity(Offer offer, string name, int quantity)
    {
        if (!CanPurchaseOffer(offer) || quantity <= 0 || quantity > PurchaseLimit(offer)) return;
        _cart.Set(
            offer.Item.TemplateId,
            string.IsNullOrWhiteSpace(name) ? GetItemName(offer.Item.TemplateId) : name,
            quantity,
            offer.Id);
        _view?.SetCartCount(_cart.LineCount);
    }

    public void RemoveOfferFromCart(Offer offer)
    {
        _cart.Remove(offer.Item.TemplateId, offer.Id);
        _view?.SetCartCount(_cart.LineCount);
    }

    public int GetOfferCartQuantity(Offer offer) =>
        _cart.GetQuantity(offer.Item.TemplateId, offer.Id);

    public void ClearSessionCart()
    {
        _cart.Clear();
        _view?.SetCartCount(0);
    }

    public void UpdateSessionCartLine(CartRequest request, int quantity)
    {
        _cart.Set(request.TemplateId, request.Name, quantity, request.PreferredOfferId);
        _view?.SetCartCount(_cart.LineCount);
    }

    public void RemoveSessionCartLine(CartRequest request)
    {
        _cart.Remove(request.TemplateId, request.PreferredOfferId);
        _view?.SetCartCount(_cart.LineCount);
    }

    public async Task RefreshSessionCartAsync()
    {
        if (_disposed || _view is null || !_view.CartVisible) return;
        if (_cart.LineCount == 0)
        {
            BackFromCart();
            return;
        }

        var generation = ++_loadGeneration;
        try
        {
            var plan = await BuildPurchasePlanAsync(_cart.Items, _cartCurrencyFilter);
            if (_disposed || generation != _loadGeneration || _view is null || !_view.CartVisible) return;
            _view.ShowBuildCart(string.Empty, plan, buildCart: false);
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError($"Session cart refresh failed: {exception}");
            if (!_disposed && generation == _loadGeneration && _view?.CartVisible == true)
            {
                ItemUiContext.Instance.ShowMessageWindow(
                    AlternativeLocale.Select("Не удалось обновить количество. Корзина сохранена, попробуйте ещё раз.", "Could not update the quantity. Your cart has been saved; please try again."),
                    null, null, AlternativeLocale.Select("Барахолка", "Flea market"));
            }
        }
    }

    public void UpdateBuildCartQuantity(CartRequest request, int quantity)
    {
        if (quantity < 1) return;
        if (!_activeBuildCartRequests.TryGetValue(request.Key, out var stored))
        {
            stored = CloneCartRequest(request);
            _activeBuildCartRequests[request.Key] = stored;
        }
        stored.Quantity = quantity;
        RefreshBuildCartAsync().HandleExceptions();
    }

    private async Task RefreshBuildCartAsync(bool restoreView = false)
    {
        if (_disposed || _view is null || !restoreView && !_view.CartVisible) return;
        // Always re-quote the complete original build, never the currently
        // rendered rows. This remains correct even when BuildName was empty.
        var requests = _activeBuildCartRequests.Values.Select(CloneCartRequest).ToArray();
        var generation = ++_loadGeneration;
        try
        {
            var plan = await BuildPurchasePlanAsync(requests, _cartCurrencyFilter);
            if (_disposed || generation != _loadGeneration || _view is null || !restoreView && !_view.CartVisible) return;
            _view.ShowBuildCart(_activeBuildCartName, plan, buildCart: true);
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError($"Build cart refresh failed: {exception}");
            if (!_disposed && generation == _loadGeneration && (_view?.CartVisible == true || restoreView))
            {
                ItemUiContext.Instance.ShowMessageWindow(
                    AlternativeLocale.Select("Не удалось пересчитать сборку. Корзина не закрыта и прежние позиции сохранены.", "Could not update the build quote. The cart remains open and its previous items are preserved."),
                    null, null, AlternativeLocale.Select("Барахолка", "Flea market"));
            }
        }
    }

    private static CartRequest CloneCartRequest(CartRequest request) => new()
    {
        TemplateId = request.TemplateId,
        Name = request.Name,
        Quantity = request.Quantity,
        PreferredOfferId = request.PreferredOfferId,
    };

    public async Task PurchasePlanAsync(PurchasePlan displayedPlan, Action<PurchasePlan> onUpdated)
    {
        if (_disposed || !displayedPlan.Complete) return;
        var generation = ++_planPurchaseGeneration;
        var refreshed = await BuildPurchasePlanAsync(displayedPlan.Requests, displayedPlan.CurrencyFilter);
        if (_disposed || generation != _planPurchaseGeneration) return;
        onUpdated(refreshed);
        if (!refreshed.Complete)
        {
            ItemUiContext.Instance.ShowMessageWindow(AlternativeLocale.Select("Часть предложений исчезла. Корзина обновлена, покупка не выполнена.", "Some offers are no longer available. The cart has been updated; no purchase was made."), null, null, AlternativeLocale.Select("Барахолка", "Flea market"));
            return;
        }

        if (!SameCostBreakdown(displayedPlan, refreshed))
        {
            var message =
                AlternativeLocale.Select("Предложения изменились.\n\n", "Offers have changed.\n\n") +
                $"{AlternativeLocale.Select("Старая стоимость", "Previous cost")}:\n{FormatPlanCost(displayedPlan)}\n\n" +
                $"{AlternativeLocale.Select("Новая стоимость", "New cost")}:\n{FormatPlanCost(refreshed)}\n\n" +
                AlternativeLocale.Select("Продолжить покупку?", "Continue with the purchase?");
            if (!await ItemUiContext.Instance.ShowMessageWindow(out var _, message, AlternativeLocale.Select("Барахолка", "Flea market")).AsManaged())
            {
                return;
            }
        }

        if (_disposed || generation != _planPurchaseGeneration) return;
        var costs = refreshed.CurrencyTotals;
        if (refreshed.Picks.Keys.SelectMany(o => o.Requirements)
            .Where(r => UiFactory.IsCurrencyTemplate(r.TemplateId))
            .GroupBy(r => r.TemplateId)
            .Any(g => g.Min(GetAvailableBarterRequirementCount) < costs.GetValueOrDefault(g.Key)))
        {
            ItemUiContext.Instance.ShowMessageWindow(AlternativeLocale.Select("Недостаточно средств.", "Insufficient funds."),
                null, null, AlternativeLocale.Select("Барахолка", "Flea market"));
            return;
        }
        if (refreshed.Picks.Any(pick => !CanPurchaseOffer(pick.Key)
            || NormalizePurchaseQuantity(pick.Key, pick.Value) != pick.Value))
        {
            ItemUiContext.Instance.ShowMessageWindow(AlternativeLocale.Select(
                "Условия покупки изменились. Обновите корзину.", "Purchase conditions changed. Refresh the cart."),
                null, null, AlternativeLocale.Select("Барахолка", "Flea market"));
            return;
        }
        RememberPendingCartPurchases(refreshed);
        var handoff = new Il2CppSystem.Collections.Generic.Dictionary<IExchangeable, int>();
        foreach (var pick in refreshed.Picks) handoff.Add(pick.Key, pick.Value);
        Plugin.Log.LogDebug($"Verified mass purchase handoff: {refreshed.Requests.Count} templates, {refreshed.FulfilledQuantity} items, {refreshed.OffersUsed} offers, cost={refreshed.TotalCost}.");
        _screen.OfferPurchaseHandler(false, handoff);
    }

    private static bool SameCostBreakdown(PurchasePlan left, PurchasePlan right)
    {
        return SameDictionary(left.CurrencyTotals, right.CurrencyTotals)
            && SameDictionary(left.BarterRequirements, right.BarterRequirements);
    }

    private static bool SameDictionary<T>(IReadOnlyDictionary<string, T> left, IReadOnlyDictionary<string, T> right)
    {
        if (left.Count != right.Count) return false;
        var comparer = EqualityComparer<T>.Default;
        return left.All(pair => right.TryGetValue(pair.Key, out var value) && comparer.Equals(pair.Value, value));
    }

    public void SetCartCurrencyFilter(string currencyFilter)
    {
        var valid = string.IsNullOrWhiteSpace(currencyFilter)
            || currencyFilter == UiFactory.Rubles
            || currencyFilter == UiFactory.Dollars
            || currencyFilter == UiFactory.Euros
            || currencyFilter == UiFactory.GpCoins
            || currencyFilter == UiFactory.Barter;
        if (!valid || string.Equals(_cartCurrencyFilter, currencyFilter, StringComparison.Ordinal)) return;
        _cartCurrencyFilter = currencyFilter;
        if (_cartOpenedFromBuild) RefreshBuildCartAsync().HandleExceptions();
        else RefreshSessionCartAsync().HandleExceptions();
    }

    private async Task<PurchasePlan> BuildPurchasePlanAsync(IReadOnlyList<CartRequest> requests, string currencyFilter = "")
    {
        var offersByTemplate = new Dictionary<string, IReadOnlyList<Offer>>(StringComparer.Ordinal);
        foreach (var templateId in requests.Select(request => request.TemplateId).Distinct(StringComparer.Ordinal))
        {
            var offers = await _data.LoadOffersAsync(_session, _ragfair, templateId, ignoreNeededSearch: true);
            offersByTemplate[templateId] = offers;
        }

        var availabilityCache = new Dictionary<string, int>(StringComparer.Ordinal);
        int Available(IExchangeRequirement requirement)
        {
            var key = $"{requirement.TemplateId}:{requirement.OnlyFunctional}:{requirement.IsSpawnedInSession}:{requirement.IsEncoded}";
            if (!availabilityCache.TryGetValue(key, out var count))
            {
                count = GetAvailableBarterRequirementCount(requirement);
                availabilityCache[key] = count;
            }
            return count;
        }

        return PurchasePlanner.Build(requests, offersByTemplate, CanPurchaseOffer, currencyFilter, Available);
    }

    private string GetItemName(string templateId)
    {
        var node = _handbook.StructuredItems[templateId];
        return node?.Data.Name.Localized() ?? templateId;
    }

    private bool TryGetBuildSearch(out BuildItemSearchValue search)
    {
        if (_ragfair.FilterRule.BuildItems is { Count: > 0 } active)
        {
            search = new BuildItemSearchValue
            {
                BuildName = _ragfair.FilterRule.BuildName,
                BuildItems = active,
                BuildCount = Math.Max(1, _ragfair.FilterRule.BuildCount),
            };
            return true;
        }

        search = null!;
        return false;
    }

    public void Purchase(Offer offer, int quantity = 1)
    {
        if (!CanPurchaseOfferQuantity(offer, quantity))
        {
            ShowUnavailableOfferMessage(offer);
            return;
        }

        quantity = NormalizePurchaseQuantity(offer, quantity);
        if (quantity <= 0)
        {
            ShowUnavailableOfferMessage(offer);
            return;
        }

        // Snapshot immutable identity now: virtualized rows are recycled, and an
        // earlier FindById callback may arrive after the player clicked another row.
        var request = PurchaseRequest.From(offer, quantity);
        var generation = ++_purchaseGeneration;
        Plugin.Log.LogDebug($"Purchase requested: offer={request.OfferId}, internal={request.InternalId}, item={request.TemplateId}, quantity={request.Quantity}, price={request.Price}.");

        _data.FindFreshOffer(_session, request.InternalId, fresh =>
        {
            if (_disposed || generation != _purchaseGeneration)
            {
                return;
            }

            if (request.Matches(fresh))
            {
                CompletePurchase(request, fresh!, generation);
                return;
            }

            // IntId is only a client lookup key. If it resolves to nothing or to a
            // different offer, reload this template and locate the canonical offer Id.
            Plugin.Log.LogWarning($"FindById did not return the requested offer. Requested={request.OfferId}/{request.InternalId}, returned={fresh?.Id ?? "<null>"}/{fresh?.IntId.ToString() ?? "<null>"}. Retrying by canonical offer id.");
            RefreshExactOfferForPurchaseAsync(request, generation).HandleExceptions();
        });
    }

    private async Task RefreshExactOfferForPurchaseAsync(PurchaseRequest request, int generation)
    {
        try
        {
            var offers = await LoadItemOffersAsync(request.TemplateId);
            if (_disposed || generation != _purchaseGeneration)
            {
                return;
            }

            var fresh = offers.FirstOrDefault(candidate => request.Matches(candidate));
            if (fresh is null)
            {
                RejectPurchase(AlternativeLocale.Select("Предложение уже недоступно. Список будет обновлён.", "This offer is no longer available. The list will be refreshed."));
                return;
            }

            CompletePurchase(request, fresh, generation);
        }
        catch (Exception exception)
        {
            Plugin.Log.LogError($"Purchase revalidation failed for {request.OfferId}: {exception}");
            if (!_disposed && generation == _purchaseGeneration)
            {
                RejectPurchase(AlternativeLocale.Select("Не удалось перепроверить выбранное предложение. Список будет обновлён.", "Could not revalidate the selected offer. The list will be refreshed."));
            }
        }
    }

    private void CompletePurchase(PurchaseRequest request, Offer fresh, int generation)
    {
        if (_disposed || generation != _purchaseGeneration)
        {
            return;
        }

        if (!request.Matches(fresh) || !CanPurchaseOfferQuantity(fresh, request.Quantity))
        {
            RejectPurchase(AlternativeLocale.Select("Предложение уже недоступно. Список будет обновлён.", "This offer is no longer available. The list will be refreshed."));
            return;
        }

        var normalizedQuantity = NormalizePurchaseQuantity(fresh, request.Quantity);
        if (normalizedQuantity != request.Quantity)
        {
            RejectPurchase(AlternativeLocale.Select("Выбранное количество больше недоступно. Список будет обновлён.", "The selected quantity is no longer available. The list will be refreshed."));
            return;
        }

        if (!request.HasSamePrice(fresh))
        {
            RejectPurchase(AlternativeLocale.Select("Цена выбранного предложения изменилась. Список будет обновлён.", "The selected offer's price has changed. The list will be refreshed."));
            return;
        }

        Plugin.Log.LogDebug($"Purchase handoff verified: offer={fresh.Id}, internal={fresh.IntId}, item={fresh.Item.TemplateId}, quantity={request.Quantity}, price={fresh.RequirementsCost}.");
        _screen.OfferPurchaseHandler(false, new Il2CppSystem.Collections.Generic.Dictionary<IExchangeable, int> { { fresh, request.Quantity } });
    }

    private void RejectPurchase(string message)
    {
        ItemUiContext.Instance.ShowMessageWindow(message, null, null, AlternativeLocale.Select("Барахолка", "Flea market"));
        _view?.ReloadSelected();
    }

    public void ShowUnavailableOfferMessage(Offer offer)
    {
        var message = !CanPurchaseOffer(offer)
            ? GetOfferBlockReason(offer)
            : !CanAffordBarterOffer(offer, 1)
                ? AlternativeLocale.Select("Для этого бартерного предложения не хватает предметов в схроне. Требования показаны рядом с ценой.", "There are not enough items in your stash for this barter offer. The requirements are shown beside the price.")
            : AlternativeLocale.Select("Предложение уже недоступно или закончилось. Список будет обновлён.", "This offer is no longer available or is sold out. The list will be refreshed.");
        ItemUiContext.Instance.ShowMessageWindow(message, null, null, AlternativeLocale.Select("Барахолка", "Flea market"));
    }

    public string GetOfferBlockReason(Offer offer)
    {
        if (offer.CurrentItemCount <= 0) return AlternativeLocale.Select("Предложение закончилось", "Sold out");
        if (offer.Expired) return AlternativeLocale.Select("Срок предложения истёк", "Offer expired");
        if (offer.MemberType != EMemberCategory.Trader && offer.User.Id.ToString() == _profile.Id)
            return AlternativeLocale.Select("Ваше предложение", "Your offer");
        if (offer.LimitsReached) return AlternativeLocale.Select("Лимит покупки исчерпан", "Purchase limit reached");
        var level = GetRequiredLevel(offer);
        if (level > 0) return string.Format(AlternativeLocale.Select("Доступно с {0} ур.", "Available at level {0}"), level);
        if (level < 0) return AlternativeLocale.Select("Торговля недоступна", "Trading unavailable");
        if (offer.MemberType != EMemberCategory.Trader && _ragfair.TraderOffersOnlyForced)
            return AlternativeLocale.Select("Доступны только торговцы", "Traders only");
        if (offer.MemberType == EMemberCategory.Trader && (!_profile.TradersInfo.TryGetValue(offer.User.Id, out var trader)
            || trader is null || !trader.Available))
            return AlternativeLocale.Select("Торговец недоступен", "Trader unavailable");
        if (offer.MemberType == EMemberCategory.Trader && offer.LoyaltyLevel > 0)
        {
            try
            {
                var current = _profile.GetTraderLoyalty(offer.User.Id.ToString());
                if (current < offer.LoyaltyLevel)
                    return string.Format(AlternativeLocale.Select("Нужен уровень лояльности {0}", "Loyalty level {0} required"), offer.LoyaltyLevel);
            }
            catch
            {
                return AlternativeLocale.Select("Не открыт уровень торговца", "Trader loyalty level not unlocked");
            }
        }
        if (offer.Locked)
            return offer.MemberType == EMemberCategory.Trader
                ? AlternativeLocale.Select("Нужно открыть квестом", "Quest unlock required")
                : AlternativeLocale.Select("Лот заблокирован сервером", "Offer locked by the server");
        if (offer.NotAvailable)
            return offer.MemberType == EMemberCategory.Trader
                ? AlternativeLocale.Select("Нет в ассортименте торговца", "Unavailable from this trader")
                : AlternativeLocale.Select("Лот уже выкуплен", "Offer already sold");
        if (!offer.AvailableTimePassed && offer.StartTime.Ticks > DateTime.UtcNow.Ticks)
            return AlternativeLocale.Select("Продажа ещё не началась", "Sale has not started");
        if (!offer.CanBeBought) return AlternativeLocale.Select("Покупка отключена сервером", "Purchasing disabled by the server");
        return AlternativeLocale.Select("Лот временно заблокирован", "Offer temporarily locked");
    }

    public string GetSellerName(Offer offer)
    {
        if (offer.MemberType == EMemberCategory.Trader
            && _profile.TradersInfo.TryGetValue(offer.User.Id, out var trader)
            && trader?.Settings is not null)
        {
            return trader.Settings.Nickname.Localized() ?? AlternativeLocale.Select("Торговец", "Trader");
        }

        var nickname = offer.User?.CorrectedNickname;
        if (string.IsNullOrWhiteSpace(nickname)) return AlternativeLocale.Select("Неизвестный продавец", "Unknown seller");
        return nickname!;
    }

    public bool CanPurchaseOfferQuantity(Offer offer, int quantity = 1) =>
        CanPurchaseOffer(offer) && quantity > 0 && quantity <= PurchaseLimit(offer) && CanAffordBarterOffer(offer, quantity);

    public int GetAffordableOfferQuantity(Offer offer)
    {
        if (!CanPurchaseOffer(offer)) return 0;
        var available = PurchaseLimit(offer);
        var requirements = offer.Requirements
            .Where(requirement => !UiFactory.IsCurrencyTemplate(requirement.TemplateId))
            .ToArray();
        foreach (var requirement in requirements)
        {
            var perUnit = Math.Max(1, requirement.IntCount);
            available = Math.Min(available, GetAvailableBarterRequirementCount(requirement) / perUnit);
        }
        if (IsIndivisibleOffer(offer) && available < offer.CurrentItemCount) return 0;
        return available;
    }

    private bool CanAffordBarterOffer(Offer offer, int quantity)
    {
        if (UiFactory.TryGetOfferMoney(offer, out _, out _)) return true;
        var grouped = offer.Requirements
            .Where(requirement => !UiFactory.IsCurrencyTemplate(requirement.TemplateId))
            .GroupBy(requirement => requirement.TemplateId, StringComparer.Ordinal);
        var any = false;
        foreach (var group in grouped)
        {
            any = true;
            var required = group.Sum(requirement => Math.Max(1, requirement.IntCount)) * Math.Max(1, quantity);
            // Use the strictest requirement variant for the shared physical pool.
            var available = group.Min(GetAvailableBarterRequirementCount);
            if (available < required) return false;
        }
        return any;
    }

    internal int GetAvailableBarterRequirementCount(IExchangeRequirement requirement)
    {
        EnsureBarterStashIndex();
        var cacheKey = $"{requirement.TemplateId}:{requirement.OnlyFunctional}:{requirement.IsSpawnedInSession}:{requirement.IsEncoded}";
        if (_barterAvailabilityCache.TryGetValue(cacheKey, out var cached)) return cached;
        var total = 0;
        if (_barterStashIndex.TryGetValue(requirement.TemplateId, out var candidates))
        {
            foreach (var item in candidates)
            {
                if (!HandoverExtensions.AvailableToHandover(item, requirement)) continue;
                total += Math.Max(1, item.StackObjectsCount);
            }
        }
        _barterAvailabilityCache[cacheKey] = total;
        return total;
    }

    internal bool WalletDirty { get; private set; } = true;
    private void InvalidateWallet() => WalletDirty = true;
    private void WalletItemAdded(AddItemEventArgs _) => InvalidateWallet();
    private void WalletItemRemoved(RemoveItemEventArgs _) => InvalidateWallet();
    private void WalletItemChanged(RefreshItemEventArgs _) => InvalidateWallet();

    internal void RefreshWallet()
    {
        // EFT can reactivate the native counters when a purchase updates the stash.
        if (!_disposed && _view != null && _view.gameObject.activeInHierarchy)
            SuppressNativeBalances();
        if (WalletDirty) _barterIndexBuiltAt = -100f;
        EnsureBarterStashIndex();
        WalletDirty = false;
    }

    internal long CurrencyAmount(string template) =>
        _barterStashIndex.TryGetValue(template, out var stacks)
            ? stacks.Sum(item => (long)Math.Max(0, item.StackObjectsCount)) : 0L;

    private void EnsureBarterStashIndex()
    {
        // Requirement rendering can call this several hundred times while a busy
        // offer page is bound. Rebuild at most once per second and then inspect only
        // items sharing the requested template.
        if (Time.unscaledTime - _barterIndexBuiltAt < 1f) return;
        _barterIndexBuiltAt = Time.unscaledTime;
        _barterStashIndex.Clear();
        _barterAvailabilityCache.Clear();
        var stash = _inventoryController.Inventory.Stash;
        if (stash is null) return;
        foreach (var item in _inventoryController.Inventory.AllRealPlayerItems)
        {
            if (item is null || !IsInsideStash(item, stash)) continue;
            var templateId = item.TemplateId.ToString();
            if (!_barterStashIndex.TryGetValue(templateId, out var items))
            {
                items = new List<Item>();
                _barterStashIndex[templateId] = items;
            }
            items.Add(item);
        }
    }

    private static bool IsInsideStash(Item item, Stash stash)
    {
        Item? current = item;
        var visited = new HashSet<Item>();
        for (var depth = 0; depth < 64 && current is not null; depth++)
        {
            if (!visited.Add(current)) return false;
            if (current.CurrentAddress?.Container?.ParentItem is not Item parent) return false;
            if (parent.Pointer == stash.Pointer) return true;
            if (parent.Pointer == current.Pointer) return false;
            current = parent;
        }
        return false;
    }

    public string FormatOfferRequirements(Offer offer, int quantity = 1)
    {
        if (UiFactory.TryGetOfferMoney(offer, out var unitPrice, out var currency))
            return UiFactory.FormatPrice(unitPrice * Math.Max(1, quantity), currency);

        var parts = offer.Requirements
            .Select(requirement =>
            {
                var required = Math.Max(1, requirement.IntCount) * Math.Max(1, quantity);
                if (UiFactory.IsCurrencyTemplate(requirement.TemplateId))
                    return UiFactory.FormatPrice(required, requirement.TemplateId);
                var owned = GetAvailableBarterRequirementCount(requirement);
                return $"{GetItemShortName(requirement.TemplateId)} ×{required}  [{owned}]";
            })
            .ToArray();
        return parts.Length == 0 ? AlternativeLocale.Select("БАРТЕР", "BARTER") : string.Join(" + ", parts);
    }

    public string FormatBarterRequirements(IReadOnlyDictionary<string, int> requirements)
    {
        return string.Join("\n", requirements.Select(pair =>
            $"{GetItemShortName(pair.Key)} ×{pair.Value}"));
    }

    public string FormatPlanCost(PurchasePlan plan)
    {
        var money = UiFactory.FormatPriceBreakdown(plan.CurrencyTotals);
        var barter = FormatBarterRequirements(plan.BarterRequirements);
        if (string.IsNullOrWhiteSpace(money)) return barter;
        if (string.IsNullOrWhiteSpace(barter)) return money;
        return money + "\n" + barter;
    }

    private string GetItemShortName(string templateId)
    {
        var node = _handbook.StructuredItems[templateId];
        return node?.Data.Item?.ShortName.Localized()
            ?? node?.Data.Name.Localized()
            ?? templateId;
    }

    private void OnFilterRuleChanged(RagFair.ESetFilterSource source, bool clear, bool updateCategories)
    {
        if (FleaUIRegistry.AlternativeEnabled && _view?.gameObject.activeInHierarchy == true)
        {
            SynchronizeSearchContext(clear && HasAlternativeSearchContext);
            if (TryGetBuildSearch(out var buildSearch))
                OpenBuildCartAsync(buildSearch).HandleExceptions();
            else
                RefreshCatalogAsync().HandleExceptions();
        }
    }

    private void SynchronizeSearchContext(bool force = false)
    {
        var rule = _ragfair.FilterRule;
        var key = string.Join("|", rule.FilterSearchId, rule.LinkedSearchId, rule.NeededSearchId,
            rule.OfferId.ToString(), rule.BuildName, rule.BuildCount.ToString(),
            rule.BuildItems is null ? string.Empty : string.Join(",", rule.BuildItems
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => pair.Key + ":" + pair.Value)));
        if (!force && string.Equals(key, _searchContextKey, StringComparison.Ordinal)) return;
        var initialBrowse = _searchContextKey.Length == 0 && !HasAlternativeSearchContext;
        _searchContextKey = key;
        if (initialBrowse) return;
        _filterSearchSourceId = string.Empty;
        _filterSearchTemplateId = string.Empty;
        ResetItemNavigation();
        _view?.ResetLocalFiltersForSearch();
        _view?.ShowBrowse();
    }

    private void OnFindById(Offer offer, object id, bool reset)
    {
        if (!FleaUIRegistry.AlternativeEnabled || offer is null)
        {
            return;
        }

        // A successful in-market offer lookup is authoritative and invalidates
        // any catalog/selection response still in flight.
        SynchronizeSearchContext();
        _filterSearchSourceId = _ragfair.FilterRule.FilterSearchId;
        _filterSearchTemplateId = offer.Item.TemplateId;
        var entry = BuildEntryFromOffer(offer);
        OpenSelectedAsync(entry, offer.Id, recordHistory: false).HandleExceptions();
    }

    private string ResolveFilterSearchTemplateId()
    {
        var searchId = _ragfair.FilterRule.FilterSearchId;
        if (!string.IsNullOrWhiteSpace(searchId))
        {
            if (string.Equals(searchId, _filterSearchSourceId, StringComparison.Ordinal)
                && !string.IsNullOrWhiteSpace(_filterSearchTemplateId))
                return _filterSearchTemplateId;
            if (_inventoryController.TryFindItem(searchId, out var inventoryItem) && inventoryItem is not null)
            {
                _filterSearchSourceId = searchId;
                _filterSearchTemplateId = inventoryItem.TemplateId;
                return _filterSearchTemplateId;
            }
            // EFT uses the template id directly when Filter by item originates
            // from a handbook/flea item rather than a concrete stash instance.
            if (_handbook.StructuredItems[searchId] is not null)
            {
                _filterSearchSourceId = searchId;
                _filterSearchTemplateId = searchId;
                return searchId;
            }
            // An offer-instance id is resolved by OnFindById. Do not mistake it
            // for a template and replace the catalog with an empty stale result.
            return string.Empty;
        }

        return string.Empty;
    }

    private void OnYourOfferSold(Offer offer, int count, string handbookId)
    {
        InvalidateWallet();
        if (_disposed || offer is null || count <= 0
            || !_pendingCartPurchases.TryGetValue(offer.Id, out var pending)) return;
        var changed = false;
        while (count > 0 && pending.Count > 0)
        {
            var allocation = pending.Peek();
            var applied = Math.Min(count, allocation.Remaining);
            changed |= _cart.ApplyPurchasedRequest(allocation.RequestKey, applied);
            // Consume the confirmation even if that row was manually removed;
            // it must not be attributed to another cart request instead.
            allocation.Remaining -= applied;
            count -= applied;
            if (allocation.Remaining <= 0) pending.Dequeue();
        }
        if (pending.Count == 0) _pendingCartPurchases.Remove(offer.Id);
        if (!changed) return;
        _view?.SetCartCount(_cart.LineCount);
        RefreshSessionCartAsync().HandleExceptions();
    }

    private void RememberPendingCartPurchases(PurchasePlan plan)
    {
        _pendingCartPurchases.Clear();
        if (_cartOpenedFromBuild) return;
        foreach (var line in plan.Lines)
        {
            if (!_cart.Contains(line.Request.Key)) continue;
            foreach (var pick in line.Picks)
            {
                if (pick.Value <= 0) continue;
                if (!_pendingCartPurchases.TryGetValue(pick.Key.Id, out var allocations))
                    _pendingCartPurchases[pick.Key.Id] = allocations = new Queue<PendingCartPurchase>();
                allocations.Enqueue(new PendingCartPurchase
                {
                    RequestKey = line.Request.Key,
                    Remaining = pick.Value,
                });
            }
        }
    }

    private void OnWishlistChanged(MongoID templateId, EWishlistGroup group) =>
        _view?.RefreshFavorites();

    private void PopulateMetadata(CatalogEntry entry)
    {
        var node = _handbook.StructuredItems[entry.TemplateId];
        if (node is null)
        {
            entry.Name = entry.TemplateId;
            return;
        }

        entry.Name = node.Data.Name.Localized();
        entry.ShortName = node.Data.Item?.ShortName.Localized() ?? entry.Name;
        var category = node.TopParent ?? node;
        entry.CategoryId = category.Data.Id;
        entry.CategoryName = category.Data.Name.Localized();
        entry.CategoryIcon = category.Data.Icon ?? string.Empty;
        var branch = node;
        while (branch.Parent is not null && branch.Parent != category)
        {
            branch = branch.Parent;
        }

        // Weapon parts have an extra organizational tier (critical components /
        // gear elements / functional mods) which is useful in the Handbook tree,
        // but wastes the Alternative horizontal navigation. Flatten it by one level.
        if (category.Data.Id == WeaponPartsCategoryId && branch != node)
        {
            var detailedBranch = node;
            while (detailedBranch.Parent is not null && detailedBranch.Parent != branch)
            {
                detailedBranch = detailedBranch.Parent;
            }
            if (detailedBranch.Parent == branch)
            {
                branch = detailedBranch;
            }
        }
        entry.SubcategoryId = branch.Data.Id;
        entry.SubcategoryName = branch.Data.Name.Localized();
        entry.SubcategoryIcon = branch.Data.Icon ?? string.Empty;
        if (category.Data.Id == InfoItemsCategoryId)
        {
            // Keep informational valuables inside the barter root, where players
            // naturally look for them, and free one left-column category slot.
            var barter = _handbook.StructuredItems[BarterCategoryId];
            entry.CategoryId = BarterCategoryId;
            entry.CategoryName = barter?.Data.Name.Localized() ?? AlternativeLocale.Select("Предметы для бартера", "Barter items");
            entry.CategoryIcon = barter?.Data.Icon ?? "/files/handbook/icon_barter.png";
            entry.SubcategoryId = InfoItemsCategoryId;
            entry.SubcategoryName = AlternativeLocale.Text("alternative-barter-info", "ИНФО ПРЕДМЕТЫ");
            entry.SubcategoryIcon = category.Data.Icon ?? "/files/handbook/icon_info.png";
        }
        var handbookPath = new HashSet<string>(StringComparer.Ordinal);
        for (var current = node; current is not null; current = current.Parent)
        {
            handbookPath.Add(current.Data.Id);
        }
        ApplyAlternativeClassification(entry, handbookPath);
    }

    private void ApplyAlternativeClassification(CatalogEntry entry, HashSet<string> handbookPath)
    {
        if (entry.CategoryId == MapsCategoryId)
        {
            // Map handbook branches contain one item each and add navigation
            // without adding any useful choice.
            entry.SubcategoryId = string.Empty;
            entry.SubcategoryName = string.Empty;
            entry.SubcategoryIcon = string.Empty;
            entry.LeafCategoryId = string.Empty;
            entry.LeafCategoryName = string.Empty;
            entry.LeafCategoryIcon = string.Empty;
            return;
        }

        if (entry.CategoryId == WeaponsCategoryId)
        {
            ClassifyWeapon(entry);
            try
            {
                if (GetCatalogStatsItem(entry.TemplateId)?.TryCast<Weapon>() is Weapon weapon)
                {
                    entry.WeaponCaliber = weapon.AmmoCaliber ?? string.Empty;
                    entry.WeaponCaliberName = FormatCaliber(entry.WeaponCaliber);
                }
            }
            catch (Exception exception)
            {
                // A malformed third-party template must not hide the entire catalog.
                Plugin.Log.LogDebug($"Weapon caliber unavailable for {entry.TemplateId}: {exception.GetBaseException().Message}");
            }
            return;
        }

        if (entry.CategoryId == AmmunitionCategoryId && YellowSignalFlareTemplateIds.Contains(entry.TemplateId))
        {
            entry.CategoryId = WeaponsCategoryId;
            entry.CategoryName = AlternativeLocale.Text(WeaponsCategoryId, "ОРУЖИЕ");
            entry.CategoryIcon = "/files/handbook/icon_weapons.png";
            SetWeaponGroup(entry, SpecialWeaponsCategoryId, "ОСОБЫЕ", "/files/handbook/icon_weapons_special.png");
            return;
        }

        if (entry.CategoryId == AmmunitionCategoryId && entry.SubcategoryId == AmmoPacksCategoryId)
        {
            entry.SubcategoryName = AlternativeLocale.Text(AmmoPacksCategoryId, "ПАЧКИ ПАТРОНОВ");
            entry.SubcategoryIcon = InterfaceIconLoader.Resolve(AmmoPacksCategoryId, entry.SubcategoryIcon);
            return;
        }

        if (entry.CategoryId != AmmunitionCategoryId
            && entry.CategoryId != EquipmentCategoryId
            && entry.CategoryId != WeaponPartsCategoryId)
        {
            return;
        }

        // SPT 5 separates these items in the handbook. Keep the grouping
        // independent of locale, installed plates and preview availability.
        if (entry.CategoryId == EquipmentCategoryId && GroupEquipmentBranch(entry)) return;

        Item item;
        try
        {
            item = GetCatalogStatsItem(entry.TemplateId);
        }
        catch (Exception exception)
        {
            Plugin.Log.LogDebug($"Alternative category unavailable for {entry.TemplateId}: {exception.GetBaseException().Message}");
            return;
        }

        if (entry.CategoryId == EquipmentCategoryId)
        {
            ClassifyEquipment(entry, item);
            return;
        }

        if (entry.CategoryId == WeaponPartsCategoryId)
        {
            ClassifyWeaponPart(entry, item, handbookPath);
            return;
        }

        if (entry.CategoryId != AmmunitionCategoryId || item?.TryCast<Ammo>() is not Ammo ammo) return;
        entry.SubcategoryIcon = string.Empty;
        entry.CardSubtitle = FormatCaliber(ammo.Caliber);
        entry.LeafCategoryId = ammo.Caliber ?? string.Empty;
        entry.LeafCategoryName = entry.CardSubtitle;
        switch (ClassifyAmmo(ammo.Caliber ?? string.Empty))
        {
            case AmmoClass.Pistol:
                entry.SubcategoryId = "alternative-ammo-pistol";
                entry.SubcategoryName = AlternativeLocale.Text(entry.SubcategoryId, "ПИСТОЛЕТНЫЕ");
                break;
            case AmmoClass.Intermediate:
                entry.SubcategoryId = "alternative-ammo-intermediate";
                entry.SubcategoryName = AlternativeLocale.Text(entry.SubcategoryId, "ПРОМЕЖУТОЧНЫЕ");
                break;
            case AmmoClass.Shotgun:
                entry.SubcategoryId = "alternative-ammo-shotgun";
                entry.SubcategoryName = AlternativeLocale.Text(entry.SubcategoryId, "РУЖЕЙНЫЕ");
                break;
            case AmmoClass.Special:
                // Grenade and signalling rounds stay discoverable under All,
                // but do not create a sixth top-level ammunition tab.
                entry.SubcategoryId = string.Empty;
                entry.SubcategoryName = string.Empty;
                entry.LeafCategoryId = string.Empty;
                entry.LeafCategoryName = string.Empty;
                break;
            default:
                entry.SubcategoryId = "alternative-ammo-rifle";
                entry.SubcategoryName = AlternativeLocale.Text(entry.SubcategoryId, "ВИНТОВОЧНЫЕ");
                break;
        }
        if (!string.IsNullOrWhiteSpace(entry.SubcategoryId))
            entry.SubcategoryIcon = InterfaceIconLoader.Resolve(entry.SubcategoryId, entry.SubcategoryIcon);
    }

    private static void ClassifyWeapon(CatalogEntry entry)
    {
        if (YellowSignalFlareTemplateIds.Contains(entry.TemplateId))
        {
            SetWeaponGroup(entry, SpecialWeaponsCategoryId, "ОСОБЫЕ", "/files/handbook/icon_weapons_special.png");
            return;
        }

        switch (entry.SubcategoryId)
        {
            case PistolsCategoryId:
                SetWeaponGroup(entry, PistolsCategoryId, "ПИСТОЛЕТЫ");
                break;
            case SubmachineGunsCategoryId:
                SetWeaponGroup(entry, SubmachineGunsCategoryId, "ПИСТОЛЕТЫ-ПУЛЕМЁТЫ");
                break;
            case ShotgunsCategoryId:
                SetWeaponGroup(entry, ShotgunsCategoryId, "ДРОБОВИКИ");
                break;
            case CarbinesCategoryId:
                SetWeaponGroup(entry, CarbinesCategoryId, "КАРАБИНЫ");
                break;
            case AssaultRiflesCategoryId:
                SetWeaponGroup(entry, AssaultRiflesCategoryId, "ШТУРМОВЫЕ");
                break;
            case MachineGunsCategoryId:
                SetWeaponGroup(entry, MachineGunsCategoryId, "ПУЛЕМЁТЫ");
                break;
            case MarksmanRiflesCategoryId:
                SetWeaponGroup(entry, MarksmanRiflesCategoryId, "МАРКСМАНСКИЕ");
                break;
            case SniperRiflesCategoryId:
                SetWeaponGroup(entry, SniperRiflesCategoryId, "СНАЙПЕРСКИЕ");
                break;
            case GrenadeLaunchersCategoryId:
                SetWeaponGroup(entry, GrenadeLaunchersCategoryId, "ГРАНАТОМЁТЫ");
                break;
            case ThrowablesCategoryId:
                SetWeaponGroup(entry, ThrowablesCategoryId, "МЕТАТЕЛЬНОЕ");
                break;
            case MeleeWeaponsCategoryId:
                SetWeaponGroup(entry, MeleeWeaponsCategoryId, "ХОЛОДНОЕ");
                break;
            case SpecialWeaponsCategoryId:
                SetWeaponGroup(entry, SpecialWeaponsCategoryId, "ОСОБЫЕ", "/files/handbook/icon_weapons_special.png");
                break;
        }
    }

    private static void SetWeaponGroup(CatalogEntry entry, string id, string name, string icon = "")
    {
        var fallback = string.IsNullOrWhiteSpace(icon) ? entry.SubcategoryIcon : icon;
        entry.SubcategoryId = id;
        entry.SubcategoryName = AlternativeLocale.Text(id, name);
        entry.SubcategoryIcon = InterfaceIconLoader.Resolve(id, fallback);
        entry.LeafCategoryId = string.Empty;
        entry.LeafCategoryName = string.Empty;
        entry.LeafCategoryIcon = string.Empty;
    }

    private static void ClassifyWeaponPart(CatalogEntry entry, Item item, HashSet<string> path)
    {
        entry.LeafCategoryId = string.Empty;
        entry.LeafCategoryName = string.Empty;
        entry.LeafCategoryIcon = string.Empty;
        var normalizedName = (entry.Name ?? string.Empty).ToLowerInvariant();

        // A few vanilla handbook entries live under Mounts despite being real
        // weapon parts. Resolve these before the handbook-path branches.
        if (LooksLikeMagazineWell(normalizedName))
        {
            SetWeaponPartGroup(entry, "alternative-parts-core", "ОСНОВА", "/files/handbook/icon_mod_reciever.png",
                "alternative-core-other", "ПРОЧИЕ ДЕТАЛИ", "/files/handbook/icon_mod_aux.png");
            return;
        }
        if (LooksLikeMisplacedHandguard(normalizedName))
        {
            SetWeaponPartGroup(entry, "alternative-parts-ergo", "ЭРГОНОМИКА", "/files/handbook/icon_mod_stock.png",
                "alternative-ergo-handguards", "ЦЕВЬЯ", "/files/handbook/icon_mod_handguard.png");
            return;
        }
        if (LooksLike(normalizedName, "np-133", "tula 12003", "тула 12003")
            && LooksLike(normalizedName, "stock adapter", "адаптер приклад", "переходник приклад"))
        {
            SetWeaponPartGroup(entry, "alternative-parts-ergo", "ЭРГОНОМИКА", "/files/handbook/icon_mod_stock.png",
                "alternative-ergo-stock-accessories", "АДАПТЕРЫ И НАКЛАДКИ", "/files/handbook/icon_mod_stock.png");
            return;
        }
        if (LooksLike(normalizedName, "компенсатор", "compensator") && path.Contains(WeaponPartMountsId))
        {
            SetWeaponPartGroup(entry, "alternative-parts-barrel", "СТВОЛ", "/files/handbook/icon_mod_barrel.png",
                "alternative-barrel-muzzle", "ДТК И ПЛАМЕГАСИТЕЛИ", "/files/handbook/icon_mod_muzzle.png");
            return;
        }

        if (path.Contains(WeaponPartMagazinesId))
        {
            var capacity = item?.TryCast<Magazine>() is Magazine magazine ? Math.Max(0, magazine.MaxCount) : 0;
            var leafId = capacity <= 10 ? "alternative-magazine-10"
                : capacity <= 30 ? "alternative-magazine-11-30"
                : capacity <= 50 ? "alternative-magazine-31-50"
                : "alternative-magazine-50-plus";
            var leafName = capacity <= 10 ? "≤10"
                : capacity <= 30 ? "11–30"
                : capacity <= 50 ? "31–50"
                : "50+";
            SetWeaponPartGroup(entry, "alternative-parts-magazines", "МАГАЗИНЫ", "/files/handbook/icon_mod_magazine.png",
                leafId, leafName, "/files/handbook/icon_mod_magazine.png");
            return;
        }

        if (path.Contains(WeaponPartReceiversId))
        {
            SetWeaponPartGroup(entry, "alternative-parts-core", "ОСНОВА", "/files/handbook/icon_mod_reciever.png",
                "alternative-core-receivers", "РЕСИВЕРЫ И ЗАТВОРЫ", "/files/handbook/icon_mod_reciever.png");
            return;
        }
        if (path.Contains(WeaponPartGasSystemsId))
        {
            SetWeaponPartGroup(entry, "alternative-parts-core", "ОСНОВА", "/files/handbook/icon_mod_reciever.png",
                "alternative-core-gas", "ГАЗОВАЯ СИСТЕМА", "/files/handbook/icon_mod_gasblock.png");
            return;
        }
        if (path.Contains(WeaponPartChargingHandlesId))
        {
            SetWeaponPartGroup(entry, "alternative-parts-core", "ОСНОВА", "/files/handbook/icon_mod_reciever.png",
                "alternative-core-charging", "РУКОЯТКИ ЗАРЯЖАНИЯ", "/files/handbook/icon_mod_charge.png");
            return;
        }
        if (path.Contains(WeaponPartAuxiliaryId) || path.Contains(WeaponPartMagwellsId))
        {
            SetWeaponPartGroup(entry, "alternative-parts-core", "ОСНОВА", "/files/handbook/icon_mod_reciever.png",
                "alternative-core-other", "ПРОЧИЕ ДЕТАЛИ", "/files/handbook/icon_mod_aux.png");
            return;
        }

        if (path.Contains(WeaponPartBarrelsId))
        {
            SetWeaponPartGroup(entry, "alternative-parts-barrel", "СТВОЛ", "/files/handbook/icon_mod_barrel.png",
                "alternative-barrel-barrels", "СТВОЛЫ", "/files/handbook/icon_mod_barrel.png");
            return;
        }
        if (path.Contains(WeaponPartMuzzleDevicesId))
        {
            var isActualAdapter = path.Contains(WeaponPartMuzzleAdaptersId) && HasAttachmentSlots(item);
            var (leafId, leafName, leafIcon) = path.Contains(WeaponPartSuppressorsId)
                ? ("alternative-barrel-suppressors", "ГЛУШИТЕЛИ", "/files/handbook/icon_mod_muzzle.png")
                : isActualAdapter
                    ? ("alternative-barrel-adapters", "ПЕРЕХОДНИКИ", "/files/handbook/icon_mod_mount.png")
                    : LooksLikeBarrelHardware(normalizedName)
                        ? ("alternative-barrel-hardware", "ДЕТАЛИ СТВОЛА", "/files/handbook/icon_mod_aux.png")
                        : ("alternative-barrel-muzzle", "ДТК И ПЛАМЕГАСИТЕЛИ", "/files/handbook/icon_mod_muzzle.png");
            SetWeaponPartGroup(entry, "alternative-parts-barrel", "СТВОЛ", "/files/handbook/icon_mod_barrel.png",
                leafId, leafName, leafIcon);
            return;
        }

        if (path.Contains(WeaponPartStocksId))
        {
            var (leafId, leafName) = LooksLikeStockChassis(normalizedName)
                ? ("alternative-ergo-chassis", "ЛОЖЕ")
                : LooksLikeStockAccessory(normalizedName)
                    ? ("alternative-ergo-stock-accessories", "АДАПТЕРЫ И НАКЛАДКИ")
                    : ("alternative-ergo-stocks", "ПРИКЛАДЫ");
            SetWeaponPartGroup(entry, "alternative-parts-ergo", "ЭРГОНОМИКА", "/files/handbook/icon_mod_stock.png",
                leafId, leafName, "/files/handbook/icon_mod_stock.png");
            return;
        }
        if (path.Contains(WeaponPartPistolGripsId))
        {
            SetWeaponPartGroup(entry, "alternative-parts-ergo", "ЭРГОНОМИКА", "/files/handbook/icon_mod_stock.png",
                "alternative-ergo-pistol-grips", "ПИСТОЛЕТНЫЕ РУКОЯТКИ", "/files/handbook/icon_mod_pistolgrip.png");
            return;
        }
        if (path.Contains(WeaponPartForegripsId))
        {
            SetWeaponPartGroup(entry, "alternative-parts-ergo", "ЭРГОНОМИКА", "/files/handbook/icon_mod_stock.png",
                "alternative-ergo-foregrips", "ПЕРЕДНИЕ РУКОЯТКИ", "/files/handbook/icon_mod_tactical.png");
            return;
        }
        if (path.Contains(WeaponPartHandguardsId))
        {
            if (LooksLikeHandguardRail(normalizedName))
            {
                SetWeaponPartGroup(entry, "alternative-parts-mounts", "КРЕПЛЕНИЯ", "/files/handbook/icon_mod_mount.png",
                    "alternative-mounts-rails", "ПЛАНКИ", "/files/handbook/icon_mod_mount.png");
                return;
            }
            SetWeaponPartGroup(entry, "alternative-parts-ergo", "ЭРГОНОМИКА", "/files/handbook/icon_mod_stock.png",
                "alternative-ergo-handguards", "ЦЕВЬЯ", "/files/handbook/icon_mod_handguard.png");
            return;
        }

        if (LooksLikeRangefinder(normalizedName))
        {
            SetWeaponPartGroup(entry, "alternative-parts-tactical", "ТАКТИКА", "/files/handbook/icon_mod_lightlaser.png",
                "alternative-tactical-rangefinders", "ДАЛЬНОМЕРЫ", "/files/handbook/icon_mod_sight.png");
            return;
        }
        if (path.Contains(WeaponPartSightsId))
        {
            var (leafId, leafName) = IsHybridSight(item, normalizedName)
                ? ("alternative-sights-hybrid", "ГИБРИДНЫЕ")
                : LooksLikeMagnifier(normalizedName)
                    ? ("alternative-sights-magnifiers", "УВЕЛИЧИТЕЛИ")
                    : path.Contains(WeaponPartIronSightsId) || LooksLikeMechanicalSight(normalizedName)
                        ? ("alternative-sights-iron", "МЕХАНИЧЕСКИЕ")
                        : path.Contains(WeaponPartSpecialSightsId)
                            ? ("alternative-sights-night", "НОЧНЫЕ И ТЕПЛОВИЗИОННЫЕ")
                            : path.Contains(WeaponPartCollimatorsId) || path.Contains(WeaponPartCompactCollimatorsId)
                                ? ("alternative-sights-collimator", "КОЛЛИМАТОРЫ")
                                : ("alternative-sights-optics", "ОПТИКА");
            SetWeaponPartGroup(entry, "alternative-parts-sights", "ПРИЦЕЛЫ", "/files/handbook/icon_mod_sight.png",
                leafId, leafName, "/files/handbook/icon_mod_sight.png");
            return;
        }

        if (path.Contains(WeaponPartLightLaserId))
        {
            var (leafId, leafName) = path.Contains(WeaponPartFlashlightsId)
                ? ("alternative-tactical-flashlights", "ФОНАРИ")
                : path.Contains(WeaponPartLasersId)
                    ? ("alternative-tactical-lasers", "ЛЦУ")
                    : ("alternative-tactical-combo", "КОМБИНИРОВАННЫЕ");
            SetWeaponPartGroup(entry, "alternative-parts-tactical", "ТАКТИКА", "/files/handbook/icon_mod_lightlaser.png",
                leafId, leafName, "/files/handbook/icon_mod_lightlaser.png");
            return;
        }
        if (path.Contains(WeaponPartBipodsId))
        {
            SetWeaponPartGroup(entry, "alternative-parts-tactical", "ТАКТИКА", "/files/handbook/icon_mod_lightlaser.png",
                "alternative-tactical-bipods", "СОШКИ", "/files/handbook/icon_mod_bipod.png");
            return;
        }
        if (path.Contains(WeaponPartLaunchersId))
        {
            SetWeaponPartGroup(entry, "alternative-parts-tactical", "ТАКТИКА", "/files/handbook/icon_mod_lightlaser.png",
                "alternative-tactical-launchers", "ПОДСТВОЛЬНЫЕ", "/files/handbook/icon_mod_launcher.png");
            return;
        }

        if (path.Contains(WeaponPartMountsId))
        {
            var (leafId, leafName) = LooksLike(normalizedName, "bipod adapter", "адаптер сош", "переходник сош")
                ? ("alternative-mounts-tactical", "ДЛЯ ТАКТИКИ")
                : LooksLikeNvgMount(normalizedName)
                ? ("alternative-mounts-nvg", "КРЕПЛЕНИЯ ПНВ")
                : LooksLikeSightMount(normalizedName) || LooksLike(normalizedName, "kiba arms short mount", "kiba arms коротк")
                    ? ("alternative-mounts-sights", "ДЛЯ ПРИЦЕЛОВ И ОПТИКИ")
                    : LooksLike(normalizedName, "фонар", "лцу", "тактич", "аксессуар", "laser", "tactical", "flashlight")
                        ? ("alternative-mounts-tactical", "ДЛЯ ТАКТИКИ")
                        : LooksLikeAccessoryRail(normalizedName)
                ? ("alternative-mounts-rails", "ПЛАНКИ")
                        : ("alternative-mounts-brackets", "КРОНШТЕЙНЫ И НАПРАВЛЯЮЩИЕ");
            SetWeaponPartGroup(entry, "alternative-parts-mounts", "КРЕПЛЕНИЯ", "/files/handbook/icon_mod_mount.png",
                leafId, leafName, "/files/handbook/icon_mod_mount.png");
            return;
        }

        // Modded components may live under custom handbook parents. Keep them in
        // the virtual model instead of leaking a ninth vanilla branch into the UI.
        SetWeaponPartGroup(entry, "alternative-parts-core", "ОСНОВА", "/files/handbook/icon_mod_reciever.png",
            "alternative-core-other", "ПРОЧИЕ ДЕТАЛИ", "/files/handbook/icon_mod_aux.png");
    }

    private static void SetWeaponPartGroup(CatalogEntry entry, string groupId, string groupName, string groupIcon,
        string leafId, string leafName, string leafIcon)
    {
        entry.SubcategoryId = groupId;
        entry.SubcategoryName = AlternativeLocale.Text(groupId, groupName);
        entry.SubcategoryIcon = InterfaceIconLoader.Resolve(groupId, groupIcon);
        entry.LeafCategoryId = leafId;
        entry.LeafCategoryName = AlternativeLocale.Text(leafId, leafName);
        entry.LeafCategoryIcon = InterfaceIconLoader.Resolve(leafId, leafIcon);
    }

    private static bool LooksLikeRangefinder(string name) =>
        LooksLike(name, "дальномер", "rangefinder", "raptar", "wilcox raid");

    private static bool LooksLikeMagnifier(string name) =>
        LooksLike(name, "увеличитель", "magnifier", "g33", "vmx-3t");

    private static bool HasAttachmentSlots(Item item) =>
        item?.TryCast<CompoundItem>() is CompoundItem compound && compound.AllSlots.Any();

    private static bool LooksLikeBarrelHardware(string name) =>
        LooksLike(name,
            "втулка предохран", "гайка ствол", "контргайк", "оковка цев", "протектор резьб", "протектор для дульного",
            "thread protector", "barrel nut", "lock nut", "handguard retainer", "muzzle protector");

    private static bool LooksLikeStockChassis(string name) =>
        LooksLike(name, "ложе", "chassis", "stock system");

    private static bool LooksLikeStockAccessory(string name) =>
        LooksLike(name,
            "адаптер", "переходник", "замок", "заглушка", "труба приклада", "удлинитель", "подщечник", "подщёчник",
            "щека для", "затыльник", "накладка", "end cap", "stock adapter", "stock hinge", "buffer tube", "receiver extension", "cheek rest",
            "cheek riser", "buttpad", "butt-pad", "recoil pad", "stock lock", "stock plug", "stock tube");

    private static bool LooksLikeHandguardRail(string name) =>
        (!name.StartsWith("цевье", StringComparison.OrdinalIgnoreCase)
         && !name.StartsWith("цевьё", StringComparison.OrdinalIgnoreCase)
         && LooksLike(name, "направляющ"))
        || (!name.StartsWith("handguard", StringComparison.OrdinalIgnoreCase)
            && LooksLike(name, "handguard guide rail", "rail for handguard"));

    private static bool LooksLikeMagazineWell(string name) =>
        LooksLike(name, "магазиноприемник", "магазиноприёмник", "magazine well", "magwell");

    private static bool LooksLikeMisplacedHandguard(string name) =>
        name.StartsWith("цевье", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("цевьё", StringComparison.OrdinalIgnoreCase)
        || LooksLike(name, "удлинитель цевья", "handguard extender");

    private static bool LooksLikeNvgMount(string name) =>
        LooksLike(name, "пнв", "pnv-", "night vision", "nvg mount", "norotos", "pvs-7", "pvs-14", "wilcox");

    private static bool LooksLikeSightMount(string name) =>
        LooksLike(name,
            "для оптик", "для прицел", "оптическ", "scope mount", "optic mount", "sight mount",
            "rmr", "aimpoint", "acro", "magmount", "flat-top", "alpha4", "era-tac",
            "кольцо", "полукольц", "ласточкин хвост", "dovetail mount", "standard spacer");

    private static bool LooksLikeAccessoryRail(string name) =>
        LooksLike(name,
            "планк", "боковая направляющ", "боковые направляющ", "нижняя направляющ",
            "короткая направляющ", "средняя направляющ", "длинная направляющ", "для цевья",
            "дюйм", "направляющая 70мм", "m-lok", "mlok", "keymod", "qars", " rail");

    private static bool IsHybridSight(Item item, string name) =>
        HybridSightTemplateIds.Contains(item.TemplateId)
        || LooksLike(name, "гибридный прицел", "гибридный прицельный", "hybrid sight", "hhs-1", "mark 4 hamr");

    private static bool LooksLikeMechanicalSight(string name) =>
        LooksLike(name,
            "механическ", "целик", "мушка", "откидной прицел", "выкидной прицел",
            "iron sight", "rear sight", "front sight", "flip-up sight", "flip-out sight",
            "flip-up rear", "flip-out rear", "flip-up front", "flip-out front");

    private static bool LooksLike(string source, params string[] fragments) =>
        fragments.Any(fragment => source.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0);

    private static bool GroupEquipmentBranch(CatalogEntry entry)
    {
        var icon = entry.SubcategoryIcon;
        switch (entry.SubcategoryId)
        {
            case HelmetsCategoryId:
                SetEquipmentGroup(entry, "alternative-equipment-helmets", "ГОЛОВА", icon,
                    "alternative-helmets-armored", "ШЛЕМЫ");
                return true;
            case HeadwearCategoryId:
                SetEquipmentGroup(entry, "alternative-equipment-helmets", "ГОЛОВА", icon,
                    "alternative-helmets-headwear", "ГОЛОВНЫЕ УБОРЫ");
                return true;
            case HelmetComponentsCategoryId:
                SetEquipmentGroup(entry, "alternative-equipment-components", "КОМПОНЕНТЫ", icon,
                    "alternative-components-helmets", "ЭЛЕМЕНТЫ ШЛЕМОВ");
                return true;
            case ArmorPlatesCategoryId:
                SetEquipmentGroup(entry, "alternative-equipment-components", "КОМПОНЕНТЫ", icon,
                    "alternative-components-plates", "БРОНЕПЛИТЫ");
                return true;
            case TacticalRigsCategoryId:
                SetEquipmentGroup(entry, "alternative-equipment-rigs", "РАЗГРУЗКИ", icon,
                    "alternative-rigs-unarmored", "РАЗГРУЗКИ");
                return true;
            case ArmoredRigsCategoryId:
                SetEquipmentGroup(entry, "alternative-equipment-rigs", "РАЗГРУЗКИ", icon,
                    "alternative-rigs-armored", "БРОНЕРАЗГРУЗКИ");
                return true;
            default:
                return false;
        }
    }

    private static void ClassifyEquipment(CatalogEntry entry, Item item)
    {
        var originalSubcategory = entry.SubcategoryId;
        var originalIcon = entry.SubcategoryIcon;
        entry.LeafCategoryId = string.Empty;
        entry.LeafCategoryName = string.Empty;

        switch (originalSubcategory)
        {
            case FaceCoverCategoryId:
                if (IsArmored(item))
                {
                    SetEquipmentGroup(entry, "alternative-equipment-face-armor", "ЛИЦЕВАЯ ЗАЩИТА", originalIcon,
                        "alternative-face-armor-masks", "МАСКИ");
                }
                else
                {
                    SetCosmetics(entry, "alternative-cosmetics-face", "БАЛАКЛАВЫ И МАСКИ", originalIcon);
                }
                return;
            case EyewearCategoryId:
                if (IsArmored(item))
                {
                    SetEquipmentGroup(entry, "alternative-equipment-face-armor", "ЛИЦЕВАЯ ЗАЩИТА", originalIcon,
                        "alternative-face-armor-eyewear", "БРОНЕОЧКИ");
                }
                else
                {
                    SetCosmetics(entry, "alternative-cosmetics-eyewear", "ОЧКИ", originalIcon);
                }
                return;
            case EquipmentComponentsCategoryId:
                if (item?.TryCast<ArmBand>() is ArmBand)
                {
                    SetCosmetics(entry, "alternative-cosmetics-armbands", "ПОВЯЗКИ", originalIcon);
                }
                else if (item?.TryCast<Visors>() is Visors && !IsArmored(item))
                {
                    SetCosmetics(entry, "alternative-cosmetics-covers", "ЧЕХЛЫ", originalIcon);
                }
                else
                {
                    // Modded components without a specific SPT 5 branch stay in All.
                    SetEquipmentGroup(entry, "alternative-equipment-components", "КОМПОНЕНТЫ", originalIcon);
                }
                return;
            case HeadphonesCategoryId:
                var mounted = HelmetMountedHeadphones.Contains(entry.TemplateId)
                    || entry.Name.IndexOf("для шлем", StringComparison.OrdinalIgnoreCase) >= 0
                    || entry.Name.IndexOf("helmet", StringComparison.OrdinalIgnoreCase) >= 0;
                SetEquipmentGroup(entry, "alternative-equipment-headphones", "НАУШНИКИ", originalIcon,
                    mounted ? "alternative-headphones-mounted" : "alternative-headphones-standalone",
                    mounted ? "НА ШЛЕМ" : "ОБЫЧНЫЕ");
                return;
            case ContainersCategoryId:
                var size = item.CalculateCellSize();
                var portable = size.X * size.Y <= 2;
                SetEquipmentGroup(entry, "alternative-equipment-containers", "КОНТЕЙНЕРЫ", originalIcon,
                    portable ? "alternative-containers-portable" : "alternative-containers-large",
                    portable ? "НОСИМЫЕ" : "КРУПНЫЕ");
                return;
            case SecuredContainersCategoryId:
                SetEquipmentGroup(entry, "alternative-equipment-containers", "КОНТЕЙНЕРЫ", originalIcon,
                    "alternative-containers-secured", "ЗАЩИЩЁННЫЕ");
                return;
            case BodyArmorCategoryId:
                SetEquipmentGroup(entry, "alternative-equipment-body-armor", "БРОНЕЖИЛЕТЫ", originalIcon);
                return;
            case BackpacksCategoryId:
                SetEquipmentGroup(entry, "alternative-equipment-backpacks", "РЮКЗАКИ", originalIcon);
                return;
        }
    }

    private static void SetCosmetics(CatalogEntry entry, string leafId, string leafName, string icon) =>
        SetEquipmentGroup(entry, "alternative-equipment-cosmetics", "КОСМЕТИКА", icon, leafId, leafName);

    private static void SetEquipmentGroup(
        CatalogEntry entry,
        string subcategoryId,
        string subcategoryName,
        string icon,
        string leafId = "",
        string leafName = "")
    {
        entry.SubcategoryId = subcategoryId;
        entry.SubcategoryName = AlternativeLocale.Text(subcategoryId, subcategoryName);
        entry.SubcategoryIcon = InterfaceIconLoader.Resolve(subcategoryId, icon);
        entry.LeafCategoryId = leafId;
        entry.LeafCategoryName = AlternativeLocale.Text(leafId, leafName);
        entry.LeafCategoryIcon = InterfaceIconLoader.Resolve(leafId, icon);
    }

    private static bool IsArmored(Item item) =>
        item.GetItemComponentsInChildren<CompositeArmorComponent>().Any(component => component.ArmorClass > 0)
        || item.TryGetItemComponent<ArmorHolderComponent>(out _);

    private static AmmoClass ClassifyAmmo(string caliber)
    {
        var value = (caliber ?? string.Empty).Replace("Caliber", string.Empty);
        if (value is "12g" or "20g" or "23x75") return AmmoClass.Shotgun;
        if (value is "26x75" or "30x29" or "40mmRU" or "40x46" or "20x1mm") return AmmoClass.Special;
        if (value is "1143x23ACP" or "127x33" or "46x30" or "57x28"
            or "762x25TT" or "9x18PM" or "9x19PARA" or "9x21" or "9x33R")
            return AmmoClass.Pistol;
        if (value is "366TKM" or "545x39" or "556x45NATO" or "762x35" or "762x39" or "9x39")
            return AmmoClass.Intermediate;
        return AmmoClass.Rifle;
    }

    private static string FormatCaliber(string caliber)
    {
        var value = (caliber ?? string.Empty).Replace("Caliber", string.Empty);
        return value switch
        {
            "1143x23ACP" => ".45 ACP",
            "127x33" => ".50 AE",
            "127x55" => "12.7x55",
            "127x99" => "12.7x99",
            "127x108" => "12.7x108",
            "12g" => AlternativeLocale.Text("caliber-12-gauge", "12 калибр"),
            "20g" => AlternativeLocale.Text("caliber-20-gauge", "20 калибр"),
            "23x75" => "23x75",
            "26x75" => "26x75",
            "30x29" => "30x29",
            "366TKM" => AlternativeLocale.Select(".366 ТКМ", ".366 TKM"),
            "545x39" => "5.45x39",
            "556x45NATO" => "5.56x45 NATO",
            "68x51" => "6.8x51",
            "762x25TT" => AlternativeLocale.Select("7.62x25 ТТ", "7.62x25 TT"),
            "762x35" => ".300 BLK",
            "762x39" => "7.62x39",
            "762x51" => "7.62x51",
            "762x54R" => "7.62x54R",
            "86x70" => ".338 LM",
            "9x18PM" => AlternativeLocale.Select("9x18 ПМ", "9x18 PM"),
            "9x19PARA" => "9x19",
            "9x21" => "9x21",
            "9x33R" => ".357 Magnum",
            "9x39" => "9x39",
            "40mmRU" => AlternativeLocale.Select("40 мм RU", "40 mm RU"),
            "40x46" => "40x46",
            "20x1mm" => AlternativeLocale.Select("20x1 мм", "20x1 mm"),
            _ => value,
        };
    }

    private enum AmmoClass
    {
        Pistol,
        Intermediate,
        Rifle,
        Shotgun,
        Special,
    }

    private CatalogEntry BuildEntryFromOffer(Offer offer)
    {
        var money = UiFactory.TryGetOfferMoney(offer, out var price, out var currency);
        var entry = new CatalogEntry
        {
            TemplateId = offer.Item.TemplateId,
            CheapestOfferId = offer.Id,
            CheapestOfferInternalId = offer.IntId,
            Price = money ? price : offer.RequirementsCost,
            Currency = money ? currency : "RUB_EQUIVALENT",
            NormalizedPrice = offer.RequirementsCost,
            FullDurability = IsFullDurability(offer),
            Available = CanPurchaseOffer(offer),
            RequiredLevel = GetRequiredLevel(offer),
            RequiredLoyalty = offer.MemberType == EMemberCategory.Trader
                && _profile.TradersInfo.TryGetValue(offer.User.Id, out var trader)
                && trader is { Available: true } && trader.LoyaltyLevel < offer.LoyaltyLevel ? offer.LoyaltyLevel : 0,
            Barter = !money,
        };
        PopulateMetadata(entry);
        return entry;
    }

    public void ResolveCatalogItem(CatalogEntry entry, Action<Item, bool> callback, Action? onFailed = null)
    {
        if (string.IsNullOrWhiteSpace(entry.CheapestOfferId))
        {
            onFailed?.Invoke();
            return;
        }

        var key = CatalogOfferKey(entry.TemplateId, entry.CheapestOfferId);
        if (_catalogOfferCache.TryGetValue(key, out var cached) && CatalogOfferMatches(entry, cached))
        {
            callback(cached.Item, CanPurchaseOffer(cached));
            return;
        }

        ResolveCatalogItemAsync(entry, key, callback, onFailed);
    }

    private async void ResolveCatalogItemAsync(CatalogEntry entry, string key, Action<Item, bool> callback, Action? onFailed)
    {
        try
        {
            if (!_catalogOfferRequests.TryGetValue(key, out var request))
            {
                request = LoadCatalogOfferAsync(entry.TemplateId, entry.CheapestOfferId);
                _catalogOfferRequests[key] = request;
            }

            var offer = await request;
            _catalogOfferRequests.Remove(key);
            if (_disposed || offer?.Item is null)
            {
                onFailed?.Invoke();
                return;
            }

            if (!string.Equals(offer.Item.TemplateId, entry.TemplateId, StringComparison.Ordinal))
            {
                Plugin.Log.LogWarning(
                    $"Rejected catalog preview with a mismatched template: expected {entry.TemplateId}, " +
                    $"received {offer.Item.TemplateId}/{offer.Id}/{offer.IntId}.");
                onFailed?.Invoke();
                return;
            }

            _catalogOfferCache[key] = offer;
            callback(offer.Item, CanPurchaseOffer(offer));
        }
        catch (Exception exception)
        {
            _catalogOfferRequests.Remove(key);
            Plugin.Log.LogWarning($"Catalog preview request failed for {entry.TemplateId}/{entry.CheapestOfferId}: {exception.GetBaseException().Message}");
            onFailed?.Invoke();
        }
    }

    private async Task<Offer?> LoadCatalogOfferAsync(string templateId, string canonicalOfferId)
    {
        // Offer.IntId is only a request-local lookup index and is reused across
        // templates. Loading the actual template page is the only safe way to
        // resolve a complete weapon preset for catalog rendering.
        await _catalogPreviewGate.WaitAsync();
        try
        {
            var offers = await _data.LoadOffersAsync(_session, _ragfair, templateId);
            return offers.FirstOrDefault(offer => string.Equals(offer.Id, canonicalOfferId, StringComparison.Ordinal))
                ?? SelectPreferredOffer(offers, null);
        }
        finally
        {
            _catalogPreviewGate.Release();
        }
    }

    private static bool CatalogOfferMatches(CatalogEntry entry, Offer offer)
    {
        return offer.Item is not null
            && string.Equals(offer.Item.TemplateId, entry.TemplateId, StringComparison.Ordinal);
    }

    private static string CatalogOfferKey(string templateId, string offerId) => templateId + "|" + offerId;

    public void ClearAlternativeSearchContext()
    {
        foreach (var type in new[] { EFilterType.OfferId, EFilterType.FilterSearch, EFilterType.LinkedSearch,
                     EFilterType.NeededSearch, EFilterType.BuildItems })
            _ragfair.CancellableFilters.RemoveFilter(type, sendCallback: false);
        var rule = _ragfair.FilterRule;
        rule.Page = 0;
        rule.OfferId = 0L;
        rule.HandbookId = string.Empty;
        rule.FilterSearchId = string.Empty;
        rule.LinkedSearchId = string.Empty;
        rule.NeededSearchId = string.Empty;
        rule.ClearBuildFilter();
        rule.ViewListType = EViewListType.AllOffers;
        _ragfair.ForceNextUpdate = true;
        _ragfair.ForceSetFilterRule(rule);
        _ragfair.SaveFilter(rule);
        UiFixesCompatibility.CompleteAlternativeSearch();
        _screen._returnToBuilds = false;
        _cartOpenedFromBuild = false;
        // A refresh after clearing the native rule must not reset the category
        // or favorites tab that was just chosen explicitly.
        _searchContextKey = string.Empty;
        ResetItemNavigation();
        _filterSearchSourceId = string.Empty;
        _filterSearchTemplateId = string.Empty;
    }

    public bool HasAlternativeSearchContext
    {
        get
        {
            var rule = _ragfair.FilterRule;
            return !string.IsNullOrWhiteSpace(rule.FilterSearchId)
                || !string.IsNullOrWhiteSpace(rule.LinkedSearchId)
                || !string.IsNullOrWhiteSpace(rule.NeededSearchId)
                || rule.OfferId > 0
                || rule.BuildItems is { Count: > 0 };
        }
    }

    private Offer? SelectPreferredOffer(IReadOnlyList<Offer> offers, string? preferredOfferId)
    {
        var available = offers.Where(CanPurchaseOffer).ToArray();
        var exact = available.FirstOrDefault(offer => !string.IsNullOrEmpty(preferredOfferId) && string.Equals(offer.Id, preferredOfferId, StringComparison.Ordinal));
        if (exact is not null)
        {
            return exact;
        }

        return available.OrderByDescending(IsFullDurability)
            .ThenBy(offer => offer.RequirementsCost)
            .ThenBy(offer => offer.Id, StringComparer.Ordinal).FirstOrDefault()
            ?? offers.FirstOrDefault(offer => !string.IsNullOrEmpty(preferredOfferId) && string.Equals(offer.Id, preferredOfferId, StringComparison.Ordinal))
            ?? offers.OrderBy(offer =>
            {
                var level = GetRequiredLevel(offer);
                return level > 0 ? level : int.MaxValue;
            })
                .ThenBy(offer => offer.RequirementsCost).FirstOrDefault();
    }

    internal static bool IsFullDurability(Offer offer)
    {
        var repairable = offer.Item.GetItemComponent<RepairableComponent>();
        return repairable is null || repairable.Durability + 0.001f >= repairable.MaxDurability;
    }

    internal static bool IsOfferValid(Offer offer) =>
        offer.CanBeBought && !offer.Locked && !offer.NotAvailable && !offer.Expired && !offer.LimitsReached
        && PurchaseLimit(offer) > 0 && HasValidPrice(offer)
        && (offer.AvailableTimePassed || offer.StartTime.Ticks <= DateTime.UtcNow.Ticks);

    // The rouble estimate is for sorting. An item exchange is priced in the
    // actual requirements, even when SPT cannot value them in roubles.
    private static bool HasValidPrice(Offer offer) =>
        offer.Requirements is not null && offer.Requirements.Any() && (offer.RequirementsCost > 0 ||
            (offer.RequirementsCost == 0 && offer.Requirements.All(r => r.IntCount > 0)
             && offer.Requirements.Any(r => !UiFactory.IsCurrencyTemplate(r.TemplateId))));

    internal static bool IsIndivisibleOffer(Offer offer) =>
        offer.SellInOnePiece && offer.MemberType != EMemberCategory.Trader;

    // Traders have independent loyalty/quest gates. For a player lot, combine
    // the global floor with EFT's per-category rule for this exact assembly.
    internal int GetRequiredLevel(Offer offer)
    {
        if (offer.MemberType == EMemberCategory.Trader) return 0;
        try
        {
            var settings = RagFair.Settings;
            var required = _profile.Info.Level < settings.minUserLevel ? settings.minUserLevel : 0;
            if (settings.RagfairMinUserLevelByCategory
                && _ragfair.IsItemOrChildLockedByLevelRecursive(offer.Item, out var level))
                return level > 0 ? Math.Max(required, level) : -1;
            return required;
        }
        catch (Exception exception)
        {
            Plugin.Log.LogWarning($"Cannot verify flea level for {offer.Id}: {exception.GetBaseException().Message}");
            return -1;
        }
    }

    internal bool CanPurchaseOffer(Offer offer)
    {
        if (!IsOfferValid(offer)) return false;
        if (offer.MemberType != EMemberCategory.Trader)
            return offer.User.Id.ToString() != _profile.Id && GetRequiredLevel(offer) == 0
                && !_ragfair.TraderOffersOnlyForced;

        return _profile.TradersInfo.TryGetValue(offer.User.Id, out var trader)
            && trader is { Available: true } && trader.LoyaltyLevel >= offer.LoyaltyLevel;
    }

    internal static int PurchaseLimit(Offer offer) => Math.Max(0, offer.BuyRestrictionMax > 0
        ? Math.Min(offer.CurrentItemCount, offer.BuyRestrictionMax - offer.BuyRestrictionCurrent)
        : offer.CurrentItemCount);

    internal static int NormalizePurchaseQuantity(Offer offer, int requested)
    {
        var available = PurchaseLimit(offer);
        if (available <= 0) return 0;
        if (IsIndivisibleOffer(offer)) return requested == available ? available : 0;
        return Math.Min(Math.Max(1, requested), available);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _loadGeneration++;
        _purchaseGeneration++;
        _planPurchaseGeneration++;
        _ragfair.OnFilterRuleChanged -= OnFilterRuleChanged;
        _ragfair.OnFindById -= OnFindById;
        _ragfair.OnYourOfferSold -= OnYourOfferSold;
        _inventoryController.OnProfileUpdate -= InvalidateWallet;
        _inventoryController.AddItemEvent -= WalletItemAdded;
        _inventoryController.RemoveItemEvent -= WalletItemRemoved;
        _inventoryController.RefreshItemEvent -= WalletItemChanged;
        if (_profile.WishlistManager is not null)
        {
            _profile.WishlistManager.OnAddInWishlist -= OnWishlistChanged;
            _profile.WishlistManager.OnRemoveFromWishlist -= OnWishlistChanged;
            _profile.WishlistManager.OnChangeGroup -= OnWishlistChanged;
        }
        if (_view != null)
        {
            _view.DisposeView();
            UnityEngine.Object.Destroy(_view.gameObject);
        }
        _view = null;

        if (_screen != null)
        {
            SetNativeHeaderVisible(true);
            if (_screen._offersListContainer != null)
                _screen._offersListContainer.gameObject.SetActive(true);
        }
    }

    private sealed class PurchaseRequest
    {
        public string OfferId { get; private set; } = string.Empty;
        public long InternalId { get; private set; }
        public string TemplateId { get; private set; } = string.Empty;
        public string ItemId { get; private set; } = string.Empty;
        public double Price { get; private set; }
        public int Quantity { get; private set; }
        public string RequirementSignature { get; private set; } = string.Empty;

        public static PurchaseRequest From(Offer offer, int quantity)
        {
            return new PurchaseRequest
            {
                OfferId = offer.Id ?? string.Empty,
                InternalId = offer.IntId,
                TemplateId = offer.Item.TemplateId.ToString(),
                ItemId = offer.Item.Id.ToString(),
                Price = offer.RequirementsCost,
                Quantity = quantity,
                RequirementSignature = BuildRequirementSignature(offer),
            };
        }

        public bool Matches(Offer? offer)
        {
            return offer is not null
                && string.Equals(OfferId, offer.Id, StringComparison.Ordinal)
                && string.Equals(TemplateId, offer.Item?.TemplateId.ToString(), StringComparison.Ordinal)
                && (string.IsNullOrEmpty(ItemId) || string.Equals(ItemId, offer.Item?.Id.ToString(), StringComparison.Ordinal));
        }

        public bool HasSamePrice(Offer offer) =>
            Math.Abs(Price - offer.RequirementsCost) < 0.001d
            && string.Equals(RequirementSignature, BuildRequirementSignature(offer), StringComparison.Ordinal);

        private static string BuildRequirementSignature(Offer offer) => string.Join("|", offer.Requirements
            .OrderBy(requirement => requirement.TemplateId, StringComparer.Ordinal)
            .Select(requirement => $"{requirement.TemplateId}:{requirement.IntCount}:{requirement.OnlyFunctional}:{requirement.IsSpawnedInSession}:{requirement.IsEncoded}"));
    }

    private sealed class PendingCartPurchase
    {
        public string RequestKey { get; set; } = string.Empty;
        public int Remaining { get; set; }
    }

    private sealed class ItemNavigationTarget
    {
        public CatalogEntry? Entry { get; }
        public string? PreferredOfferId { get; }
        public bool ReturnToCart { get; }

        public ItemNavigationTarget(CatalogEntry entry, string? preferredOfferId)
        {
            Entry = entry;
            PreferredOfferId = preferredOfferId;
        }

        private ItemNavigationTarget(bool returnToCart = false)
        {
            ReturnToCart = returnToCart;
        }

        public static ItemNavigationTarget Browse() => new();
        public static ItemNavigationTarget Cart() => new(returnToCart: true);
    }
}
