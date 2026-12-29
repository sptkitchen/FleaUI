using SPTushonka.Reflection.Il2Cpp;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using EFT.UI.Ragfair;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FleaUI.Client.V3Surface;

namespace FleaUI.Client;

internal sealed class FleaUIRoot : MonoBehaviour
{
    public FleaUIRoot(System.IntPtr ptr) : base(ptr) { }
    private const string AmmunitionCategoryId = "5b47574386f77428ca22b346";
    private const string WeaponPartsCategoryId = "5b5f71a686f77447ed5636ab";
    private const string EquipmentCategoryId = "5b47574386f77428ca22b33f";
    private const string WeaponsCategoryId = "5b5f78dc86f77409407a7f8e";
    private const string MedicationCategoryId = "5b47574386f77428ca22b344";
    private const string ProvisionsCategoryId = "5b47574386f77428ca22b340";
    private const string KeysCategoryId = "5b47574386f77428ca22b342";
    private const string BarterCategoryId = "5b47574386f77428ca22b33e";
    private const string MapsCategoryId = "5b47574386f77428ca22b343";
    private const string AmmoPacksCategoryId = "5b47574386f77428ca22b33c";
    private const string AllCategoryId = "alternative-all";
    private RectTransform _safe = null!, _browsePage = null!;
    private RawImage _browseCanvas = null!;
    private RectTransform _header = null!, _side = null!, _main = null!;
    private Image _sidePanel = null!, _headerPanel = null!, _marketLine = null!, _wishlistLine = null!;
    private TextMeshProUGUI _favoriteCount = null!, _marketTitle = null!, _wishlistTitle = null!, _rating = null!;
    private readonly Dictionary<string, TextMeshProUGUI> _balances = new();
    private readonly List<Image> _balanceLines = new();
    private RectTransform _reputation = null!, _sessionCart = null!;
    private EFT.UI.SimpleTooltip? _ratingTip, _backTip;
    private float _nextWalletRefresh;
    private float _lastRating = float.NaN;
    private string _lastCategory = WeaponsCategoryId;
    private Button _density = null!;
    private AmmoAmountPopup? _amount;
    private int _subPage, _themeRevision;
    private readonly List<Graphic> _selectedCategories = new();
    private const string FavoritesCategoryId = "alternative-favorites";
    private static readonly Dictionary<string, Sprite> AmmoSampleSpriteCache = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Task<Sprite>> AmmoSampleSpriteRequests = new(StringComparer.Ordinal);
    private static readonly CategoryTab[] WeaponPartTabs =
    {
        new("alternative-parts-core", "ОСНОВА", "/files/handbook/icon_mod_reciever.png"),
        new("alternative-parts-barrel", "СТВОЛ", "/files/handbook/icon_mod_barrel.png"),
        new("alternative-parts-ergo", "ЭРГОНОМИКА", "/files/handbook/icon_mod_stock.png"),
        new("alternative-parts-sights", "ПРИЦЕЛЫ", "/files/handbook/icon_mod_sight.png"),
        new("alternative-parts-tactical", "ТАКТИКА", "/files/handbook/icon_mod_lightlaser.png"),
        new("alternative-parts-mounts", "КРЕПЛЕНИЯ", "/files/handbook/icon_mod_mount.png"),
        new("alternative-parts-magazines", "МАГАЗИНЫ", "/files/handbook/icon_mod_magazine.png"),
    };
    private FleaUIController _controller = null!;
    private TMP_FontAsset _font = null!;
    private RectTransform _browse = null!;
    private RectTransform _selectedRoot = null!;
    private RectTransform _medicalRoot = null!;
    private RectTransform _cartRoot = null!;
    private RectTransform _categories = null!;
    private RectTransform _subcategories = null!;
    private RectTransform _leafCategories = null!;
    private RectTransform _advancedFilters = null!;
    private RectTransform _toolbar = null!;
    private RectTransform _searchRect = null!;
    private RectTransform _gridRoot = null!;
    private TextMeshProUGUI _favoritesHint = null!;
    private TextMeshProUGUI _status = null!;
    private TMP_InputField _search = null!;
    private Button _sortSelector = null!;
    private Button _sortDirection = null!;
    private RectTransform _sortDropdown = null!;
    private RectTransform _availabilityDropdown = null!;
    private RectTransform _caliberDropdown = null!;
    private TextMeshProUGUI _sortSelectorText = null!;
    private Button _availabilityToggle = null!;
    private Button _resetFilters = null!;
    private TextMeshProUGUI _availabilityToggleText = null!;
    private SortDirectionGraphic _sortDirectionIcon = null!;
    private VirtualCatalogGrid _grid = null!;
    private SelectedItemView _selected = null!;
    private RectTransform _v3Root = null!;
    private V3WeaponView? _v3;
    private SelectedItemView _medicalSelected = null!;
    private BuildCartView _cartView = null!;
    private TextMeshProUGUI _cartButtonText = null!;
    private IReadOnlyList<CatalogEntry> _catalog = Array.Empty<CatalogEntry>();
    private string _category = WeaponsCategoryId;
    private string _subcategory = string.Empty;
    private string _leafCategory = string.Empty;
    private int _leafPage;
    private string _query = string.Empty;
    private enum AvailabilityMode { Available, All, Unavailable }
    private AvailabilityMode _availability = AvailabilityMode.Available;
    private string _weaponCaliber = string.Empty;
    private CatalogSortMetric _sortMetric = CatalogSortMetric.Price;
    private bool _sortDescending;
    private IReadOnlyList<CatalogSortChoice> _sortChoices = Array.Empty<CatalogSortChoice>();
    private AdvancedFilterMode _advancedFilter = AdvancedFilterMode.All;
    private RectTransform _transitionRoot = null!;
    private CanvasGroup _transitionCanvas = null!;
    private TextMeshProUGUI _transitionTitle = null!;
    private TextMeshProUGUI _transitionPath = null!;
    private RectTransform _transitionLine = null!;
    private int _transitionGeneration;
    private float _transitionStartedAt;
    private Coroutine? _filterPreparation;
    private int _filterGeneration;
    private bool _filtersPending;
    private static readonly Dictionary<string, bool> ArmorSemanticCache = new(StringComparer.Ordinal);

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public void Initialize(FleaUIController controller)
    {
        _controller = controller;
        UiFactory.ApplyEftPalette(controller.Screen);
        _font = controller.Screen.GetComponentInChildren<TMP_Text>(true)?.font
            ?? throw new InvalidOperationException("EFT TMP font was not found on RagfairScreen.");
        // Cover the native toolbar, but leave the EFT footer and modal layer intact.
        ReadTheme();
        BuildHeader();
        var root = UiFactory.Rect("SafeContent", transform);
        UiFactory.Anchor(root, 0f, .045f, 1f, .934f);
        _safe = root;
        _themeRevision = Plugin.ThemeRevision;
        BuildBrowse(root);
        _selectedRoot = UiFactory.Rect("SelectedItem", root);
        UiFactory.Anchor(_selectedRoot, 0f, 0f, 1f, 1f);
        _selected = new SelectedItemView(_selectedRoot, controller, _font, controller.BackFromSelected);
        _selectedRoot.gameObject.SetActive(false);
        _v3Root = UiFactory.Rect("ItemPreviewV3", root);
        UiFactory.Stretch(_v3Root);
        _v3Root.gameObject.SetActive(false);

        // Medicine keeps condition/resource-sensitive real offers, but owns a
        // separate view instance so its layout can evolve independently.
        _medicalRoot = UiFactory.Rect("MedicalSelectedItem", root);
        UiFactory.Anchor(_medicalRoot, 0f, 0f, 1f, 1f);
        _medicalSelected = new SelectedItemView(_medicalRoot, controller, _font, controller.BackFromSelected);
        _medicalRoot.gameObject.SetActive(false);

        _cartRoot = UiFactory.Rect("BuildCart", root);
        UiFactory.Anchor(_cartRoot, 0f, 0f, 1f, 1f);
        _cartView = new BuildCartView(_cartRoot, controller, _font, controller.BackFromCart);
        _cartRoot.gameObject.SetActive(false);

        _status = UiFactory.TextLabel("Status", root, _font, string.Empty, 20f, TextAlignmentOptions.Center, UiFactory.Text);
        UiFactory.Anchor(_status.rectTransform, 0.28f, 0.44f, 0.86f, 0.56f);
        _status.gameObject.SetActive(false);
        BuildSelectedTransition(root);
        ResizeCatalog();
    }

    private void BuildHeader()
    {
        var bar = UiFactory.Rect("MarketHeader", transform);
        UiFactory.Anchor(bar, 0, .934f, 1, 1);
        _headerPanel = Paint(bar, PanelTone(.078f, 1), true);
        _header = Box(bar, "Navigation", 0, 0, 1560, 58);
        _header.anchorMin = _header.anchorMax = _header.pivot = new Vector2(.5f, .5f);
        var back = Box(_header, "Back", 20, 7, 94, 44);
        Click(Paint(back, Tile), () =>
        {
            HideBackHint();
            if (!_controller.DismissAmount()) _controller.BackInsideMarket(closeAtRoot: true);
        }, onHover: over =>
        {
            if (!over) { HideBackHint(); return; }
            _backTip = _controller.ItemUiContext?.Tooltip;
            _backTip?.Show(_controller.BackHint() + "  ·  Esc");
        });
        Label(back, _font, AlternativeLocale.Select("‹  Назад", "‹  Back"), 0, 0, 94, 44, 16, Ink, false, TextAlignmentOptions.Center);
        var market = Box(_header, "Market", 136, 0, 164, 58);
        Click(Paint(market, Color.clear), () => _controller.ShowCatalogTab(false));
        _marketTitle = Label(market, _font, AlternativeLocale.Select("БАРАХОЛКА", "FLEA MARKET"), 0, 0, 164, 58, 18, Accent, true, TextAlignmentOptions.Center);
        _marketLine = Fill(market, 5, 56, 154, 2, Accent);
        var favorites = Box(_header, "Wishlist", 314, 0, 194, 58);
        Click(Paint(favorites, Color.clear), () => _controller.ShowCatalogTab(true));
        _wishlistTitle = Label(favorites, _font, AlternativeLocale.Select("ИЗБРАННОЕ", "FAVORITES"), 10, 0, 127, 58, 17, Soft, true, TextAlignmentOptions.Center);
        _favoriteCount = Label(favorites, _font, "", 139, 0, 49, 58, 14, Soft, true, TextAlignmentOptions.Center);
        _wishlistLine = Fill(favorites, 5, 56, 184, 2, Accent);
        var reputation = _reputation = Box(_header, "Reputation", 0, 0, 160, 58);
        var hover = Paint(reputation, Color.clear, true);
        UiFactory.BindHover(reputation.gameObject, over =>
        {
            hover.color = over ? Tile : Color.clear;
            if (over) ShowReputation();
            else HideReputation();
        });
        Label(reputation, _font, AlternativeLocale.Select("Репутация", "Reputation"), 6, 0, 84, 58, 14, Soft, false, TextAlignmentOptions.MidlineRight);
        _rating = Label(reputation, _font, "", 98, 0, 60, 58, 17, Accent, true);
        _rating.enableAutoSizing = true;
        _rating.fontSizeMin = 10;
        _rating.fontSizeMax = 17;
        foreach (var currency in new[] { UiFactory.Rubles, UiFactory.Euros, UiFactory.Dollars, UiFactory.GpCoins })
        {
            _balanceLines.Add(Fill(_header, 0, 19, 1, 20, Line));
            var value = Label(_header, _font, "—", 0, 0, 120, 58, 16, currency == UiFactory.GpCoins ? Gold : Ink, true, TextAlignmentOptions.Center);
            value.enableAutoSizing = true;
            value.fontSizeMin = 10;
            value.fontSizeMax = 16;
            _balances.Add(currency, value);
        }
        var cart = _sessionCart = Box(_header, "SessionCart", 1374, 7, 166, 44);
        Frame(cart);
        Click(Paint(cart, Tile), () =>
        {
            if (!CartVisible) _controller.OpenSessionCartAsync().HandleExceptions();
        });
        AddHandbookIcon(cart, InterfaceIconLoader.Resolve("alternative-cart", ""), .065f, .23f, .205f, .77f);
        Label(cart, _font, AlternativeLocale.Select("КОРЗИНА", "CART"), 38, 0, 85, 44, 15, Ink, true, TextAlignmentOptions.Center);
        _cartButtonText = Label(cart, _font, "", 123, 0, 39, 44, 14, Gold, true, TextAlignmentOptions.Center);
        TintHeader();
    }

    private void LayoutWallet()
    {
        float right = _header.rect.width - 186;
        Place(_sessionCart, right, 7, 166, 44);
        right -= 10;
        // Grow only the balances that need it. Keep the four fields together
        // next to the cart even on ultra-wide displays.
        int i = _balanceLines.Count;
        foreach (var value in _balances.Values.Reverse())
        {
            float width = Mathf.Clamp(Mathf.Ceil(value.preferredWidth) + 32, 78, 162);
            right -= width;
            Place(_balanceLines[--i].rectTransform, right, 19, 1, 20);
            Place(value.rectTransform, right + 7, 0, width - 14, 58);
        }
        Place(_reputation, right - 166, 0, 160, 58);
    }

    private void ShowReputation()
    {
        var flea = _controller.Ragfair;
        var tooltip = _controller.ItemUiContext?.Tooltip;
        var tiers = RagFair.Settings?.maxActiveOfferCount;
        if (tooltip == null || tiers == null) return;
        float rating = flea.MyRating, next = float.PositiveInfinity;
        int limit = flea.MaxOffersCount, used = flea.MyOffersCount, nextLimit = limit;
        // Use the profile-aware EFT calculation, including special editions
        // and any custom thresholds supplied by the active server.
        foreach (var tier in tiers)
        {
            if (tier == null || tier.from <= rating || tier.from >= next || tier.to <= tier.from) continue;
            int slots = flea.GetMaxOffersCount(tier.from);
            if (slots <= limit) continue;
            next = tier.from;
            nextLimit = slots;
        }
        int free = Math.Max(0, limit - used);
        var text = AlternativeLocale.Select(
            $"Репутация на барахолке  {rating:0.00}\nАктивные лоты  {used} из {limit}   ·   Свободно  {free}",
            $"Flea market reputation  {rating:0.00}\nActive offers  {used} of {limit}   ·   Free slots  {free}");
        text += float.IsFinite(next)
            ? AlternativeLocale.Select($"\nПри репутации {next:0.00} лимит вырастет до {nextLimit}.",
                $"\nAt {next:0.00} reputation the limit rises to {nextLimit}.")
            : AlternativeLocale.Select("\nДостигнут максимальный лимит лотов.", "\nMaximum offer limit reached.");
        _ratingTip = tooltip;
        tooltip.Show(text);
    }

    private void HideReputation()
    {
        if (_ratingTip != null) _ratingTip.Close();
        _ratingTip = null;
    }

    private void HideBackHint()
    {
        if (_backTip != null) _backTip.Close();
        _backTip = null;
    }

    private void TintHeader()
    {
        var favorites = _category == FavoritesCategoryId;
        _headerPanel.color = PanelTone(.078f, 1);
        _marketLine.enabled = !favorites;
        _wishlistLine.enabled = favorites;
        _marketLine.color = _wishlistLine.color = _rating.color = Accent;
        _marketTitle.color = favorites ? Soft : Accent;
        _wishlistTitle.color = _favoriteCount.color = favorites ? Accent : Soft;
    }

    private void UpdateWallet()
    {
        if (Time.unscaledTime < _nextWalletRefresh) return;
        var first = _nextWalletRefresh == 0;
        _nextWalletRefresh = Time.unscaledTime + .4f;
        var rating = _controller.Ragfair.MyRating;
        if (_lastRating != rating)
        {
            _lastRating = rating;
            _rating.text = rating.ToString("0.00");
        }
        if (!first && !_controller.WalletDirty) return;
        _controller.RefreshWallet();
        _v3?.RefreshOfferBalances();
        foreach (var entry in _balances)
            entry.Value.text = UiFactory.FormatPrice(_controller.CurrencyAmount(entry.Key), entry.Key);
        LayoutWallet();
    }

    internal void ChooseTopTab(bool favorites, bool reload)
    {
        DismissAmount();
        if (!reload && !favorites && _category != FavoritesCategoryId) return;
        if (!reload && favorites && _category != FavoritesCategoryId) _lastCategory = _category;
        ResetLocalFiltersForSearch();
        _category = favorites ? FavoritesCategoryId : reload ? WeaponsCategoryId : _lastCategory;
        if (!reload)
        {
            BuildCategories();
            ApplyFilters();
        }
        TintHeader();
    }

    internal bool DismissFilter()
    {
        if (!_browse.gameObject.activeSelf || !(_sortDropdown.gameObject.activeSelf ||
            _availabilityDropdown.gameObject.activeSelf || _caliberDropdown.gameObject.activeSelf)) return false;
        CloseFilterDropdowns();
        return true;
    }

    private void BuildBrowse(RectTransform root)
    {
        _browse = UiFactory.Rect("BrowseBody", root);
        UiFactory.Anchor(_browse, 0f, 0f, 1f, 1f);
        _browseCanvas = FinishPanel(_browse, Finish.Canvas);
        _browseCanvas.color = Surface;
        _browsePage = PageLayout(_browse);
        var left = _side = Box(_browsePage, "CategoriesColumn", 42, 12, 264, 760);
        _sidePanel = Paint(left, PanelTone(.085f));
        Frame(left);
        _resetFilters = UiFactory.Button("ResetAndRefresh", left, _font,
            AlternativeLocale.Select("Сбросить", "Reset"), ResetFilters, Tile, 16);
        UpdateResetPresentation();
        Place(_resetFilters.transform.Cast<RectTransform>(), 13, 12, 190, 43);
        var refresh = UiFactory.Button("RefreshCatalog", left, _font, "↻",
            () => _controller.RefreshCatalogAsync().HandleExceptions(), Tile, 21);
        Place(refresh.transform.Cast<RectTransform>(), 211, 12, 40, 43);
        _categories = Box(left, "CategoryButtons", 13, 69, 238, 570);
        var addOffer = UiFactory.Button("AddOffer", left, _font, AlternativeLocale.Select("+   Выставить лот", "+   Add offer"),
            _controller.OpenAddOffer, Tile, 16);
        Place(addOffer.transform.Cast<RectTransform>(), 13, -59, 238, 46);
        addOffer.GetComponent<RectTransform>().anchorMin = addOffer.GetComponent<RectTransform>().anchorMax = Vector2.zero;
        Frame(addOffer.transform.Cast<RectTransform>());
        var main = _main = Box(_browsePage, "CatalogMain", 322, 12, 1236, 760);
        _subcategories = UiFactory.PanelRect("Subcategories", main, Color.clear);
        UiFactory.Anchor(_subcategories, 0f, 0.92f, 1f, 1f);
        _subcategories.gameObject.AddComponent<RectMask2D>();
        _leafCategories = UiFactory.Rect("LeafCategories", main);
        UiFactory.Anchor(_leafCategories, 0f, 0.875f, 1f, 0.912f);
        _leafCategories.gameObject.AddComponent<RectMask2D>();
        _leafCategories.gameObject.SetActive(false);
        _toolbar = UiFactory.ToolbarRect("CatalogToolbar", main);
        UiFactory.Anchor(_toolbar, 0f, 0.852f, 1f, 0.908f);
        _search = UiFactory.InputField("Search", _toolbar, _font,
            AlternativeLocale.Select("Поиск по названию или калибру", "Search by name or caliber"));
        _searchRect = _search.transform.Cast<RectTransform>();
        UiFactory.Anchor(_searchRect, 0.008f, 0.12f, 0.29f, 0.88f);
        _search.onValueChanged.AddListener(value =>
        {
            CloseFilterDropdowns();
            _query = value ?? string.Empty;
            ApplyFilters();
            UpdateResetPresentation();
        });
        _advancedFilters = UiFactory.Rect("AdvancedFilters", _toolbar);
        UiFactory.Anchor(_advancedFilters, 0.30f, 0.12f, 0.495f, 0.88f);
        _availabilityToggle = UiFactory.Button(
            "ToggleUnavailable",
            _toolbar,
            _font,
            AlternativeLocale.Select("ДОСТУПНЫЕ ▾", "AVAILABLE ▾"),
            ToggleUnavailable,
            UiFactory.Selected,
            10.5f);
        UiFactory.Anchor(_availabilityToggle.transform.Cast<RectTransform>(), 0.505f, 0.12f, 0.635f, 0.88f);
        _availabilityToggleText = _availabilityToggle.GetComponentInChildren<TextMeshProUGUI>();
        _availabilityToggleText.enableAutoSizing = true;
        _availabilityToggleText.fontSizeMin = 8f;
        _availabilityToggleText.fontSizeMax = 14f;
        _availabilityToggleText.enableWordWrapping = false;
        _sortSelector = UiFactory.Button("SortSelector", _toolbar, _font,
            AlternativeLocale.Select("ЦЕНА", "PRICE"),
            ToggleSortDropdown, UiFactory.PanelAlt, 11.5f);
        UiFactory.Anchor(_sortSelector.transform.Cast<RectTransform>(), 0.645f, 0.12f, 0.78f, 0.88f);
        _sortSelectorText = _sortSelector.GetComponentInChildren<TextMeshProUGUI>();
        _sortSelectorText.enableAutoSizing = true;
        _sortSelectorText.fontSizeMin = 8f;
        _sortSelectorText.fontSizeMax = 14f;
        _sortSelectorText.enableWordWrapping = false;

        _sortDirection = UiFactory.Button("SortDirection", _toolbar, _font, string.Empty,
            ToggleSortDirection, UiFactory.PanelAlt, 1f);
        UiFactory.Anchor(_sortDirection.transform.Cast<RectTransform>(), 0.79f, 0.12f, 0.83f, 0.88f);
        _density = UiFactory.Button("CardColumns", _toolbar, _font, "", () =>
        {
            CloseFilterDropdowns();
            Plugin.ItemsPerRow.Value = Plugin.ItemsPerRow.Value >= 7 ? 5 : Plugin.ItemsPerRow.Value + 1;
            ApplyFilters();
        }, Tile, 13);
        UiFactory.Anchor(_density.transform.Cast<RectTransform>(), .84f, .12f, .992f, .88f);
        var directionRect = UiFactory.Rect("Direction", _sortDirection.transform);
        UiFactory.Anchor(directionRect, 0.30f, 0.24f, 0.70f, 0.76f);
        _sortDirectionIcon = directionRect.gameObject.AddComponent<SortDirectionGraphic>();
        _sortDirectionIcon.raycastTarget = false;

        _sortDropdown = UiFactory.PanelRect("SortDropdown", _toolbar, new Color(0.022f, 0.029f, 0.028f, 0.985f));
        _sortDropdown.anchorMin = new Vector2(0.56f, 0f);
        _sortDropdown.anchorMax = new Vector2(0.78f, 0f);
        _sortDropdown.pivot = new Vector2(0.5f, 1f);
        _sortDropdown.anchoredPosition = new Vector2(0f, -4f);
        _sortDropdown.sizeDelta = Vector2.zero;
        _sortDropdown.gameObject.SetActive(false);
        _availabilityDropdown = CreateFilterDropdown("AvailabilityDropdown", 0.505f, 0.665f);
        _caliberDropdown = CreateFilterDropdown("CaliberDropdown", 0.30f, 0.70f);
        UpdateSortPresentation();
        UpdateAvailabilityFilterPresentation();
        _gridRoot = UiFactory.Rect("Grid", main);
        UiFactory.Anchor(_gridRoot, 0f, 0f, 1f, 0.848f);
        _grid = _gridRoot.gameObject.AddComponent<VirtualCatalogGrid>();
        _grid.Initialize(_controller, _font, entry => _controller.OpenSelectedAsync(entry).HandleExceptions());
        _favoritesHint = UiFactory.TextLabel("FavoritesHint", main, _font,
            AlternativeLocale.Text("favorites-hint",
                "Добавьте предметы в избранное «Прочее», «Бартер» или «Снаряжение» — и они появятся здесь."),
            12.5f, TextAlignmentOptions.MidlineLeft, UiFactory.Muted);
        UiFactory.Anchor(_favoritesHint.rectTransform, 0.012f, 0.875f, 0.988f, 0.912f);
        _favoritesHint.gameObject.SetActive(false);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public void SetCatalog(IReadOnlyList<CatalogEntry> catalog, CatalogEntry? target = null, bool prepareOnly = false)
    {
        DismissAmount();
        _catalog = catalog.Where(entry => !string.IsNullOrEmpty(entry.Name)).ToArray();
        if (prepareOnly) return;
        _v3?.Close();
        _status.gameObject.SetActive(false);
        _browse.gameObject.SetActive(true);
        _selectedRoot.gameObject.SetActive(false);
        _medicalRoot.gameObject.SetActive(false);
        _cartRoot.gameObject.SetActive(false);
        if (target != null)
        {
            OpenCategory(target);
            return;
        }
        BuildCategories();
        ApplyFilters();
    }

    internal bool HasCatalogItem(string template) => _catalog.Any(item => item.TemplateId == template);

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    internal void OpenCategory(CatalogEntry target)
    {
        var item = _catalog.FirstOrDefault(e => e.TemplateId == target.TemplateId) ?? target;
        _category = string.IsNullOrEmpty(item.CategoryId) ? AllCategoryId : item.CategoryId;
        // Select the family (e.g. Magazines), not an individual capacity or caliber.
        _subcategory = item.SubcategoryId == item.TemplateId ? string.Empty : item.SubcategoryId;
        _lastCategory = _category;
        if (!item.HasAvailableOffer)
        {
            _availability = AvailabilityMode.All;
            UpdateAvailabilityFilterPresentation();
        }
        BuildCategories(revealSelection: true);
        ApplyFilters(item.TemplateId);
    }

    private void BuildCategories(bool revealSelection = false)
    {
        _favoriteCount.text = _controller.GetFavoriteTemplateIds().Count.ToString();
        _selectedCategories.Clear();
        DestroyChildren(_categories);
        var categories = _catalog
            .Where(entry => !string.IsNullOrEmpty(entry.CategoryId))
            .GroupBy(entry => entry.CategoryId)
            .Select(group => new CategoryTab(group.Key, group.First().CategoryName, group.First().CategoryIcon, group.Count()))
            .Where(category => MainCategoryOrder(category.Id) < 100)
            .OrderBy(category => MainCategoryOrder(category.Id))
            .ToList();
        categories.Insert(0, new CategoryTab(AllCategoryId, AlternativeLocale.Select("Все предметы", "All items"), "", _catalog.Count));
        if (_category != FavoritesCategoryId && categories.All(category => category.Id != _category))
            _category = AllCategoryId;
        TintHeader();

        for (var index = 0; index < categories.Count; index++)
        {
            var category = categories[index];
            var button = UiFactory.Button($"Category_{category.Id}", _categories, _font, category.Name, () =>
            {
                _category = category.Id;
                _subPage = 0;
                _subcategory = string.Empty;
                _leafCategory = string.Empty;
                _leafPage = 0;
                _advancedFilter = AdvancedFilterMode.All;
                _weaponCaliber = string.Empty;
                CloseFilterDropdowns();
                BuildCategories();
                ApplyFilters();
            }, Tile, 16f);
            var active = category.Id == _category;
            var rect = button.transform.Cast<RectTransform>();
            const float h = 54f;
            Place(rect, 0, index * h, 238, h - 3);
            button.GetComponent<Image>().color = Color.clear;
            var hover = Paint(Box(rect, "Highlight", 0, 0, 238, h - 3), Tile);
            hover.enabled = false;
            UiFactory.BindHover(rect.gameObject, over => hover.enabled = over);
            var title = button.GetComponentInChildren<TextMeshProUGUI>();
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.enableAutoSizing = true;
            title.fontSizeMin = 12;
            title.fontSizeMax = 16;
            title.enableWordWrapping = false;
            title.overflowMode = TextOverflowModes.Ellipsis;
            if (category.Id == AllCategoryId) AddGridIcon(rect, 14, 16);
            else AddHandbookIcon(rect, InterfaceIconLoader.Resolve(category.Id, category.Icon), .035f, .20f, .155f, .80f);
            UiFactory.Anchor(title.rectTransform, .185f, .02f, .81f, .98f);
            title.enableWordWrapping = true;
            title.maxVisibleLines = 2;
            var count = Label(rect, _font, category.Count.ToString(), 193, 0, 37, h - 3, 12, Soft, true, TextAlignmentOptions.MidlineRight);
            if (active)
            {
                var shade = FinishPanel(rect, Finish.Selection);
                shade.transform.SetAsFirstSibling();
                _selectedCategories.Add(shade);
                _selectedCategories.Add(Fill(rect, 0, 0, 2, h - 3, Accent));
                _selectedCategories.Add(title);
                _selectedCategories.Add(count);
                foreach (var graphic in _selectedCategories) graphic.color = Accent;
            }
        }
        BuildSubcategories(revealSelection);
    }

    internal static void AddGridIcon(RectTransform parent, float x, float y)
    {
        for (int i = 0; i < 9; i++)
            Fill(parent, x + i % 3 * 7, y + i / 3 * 7, 5, 5, Soft);
    }

    private void BuildSubcategories(bool revealSelection = false)
    {
        CloseFilterDropdowns();
        _selectedCategories.RemoveAll(g => g == null || g.transform.IsChildOf(_subcategories));
        DestroyChildren(_subcategories);
        if (_category is MapsCategoryId or AllCategoryId or FavoritesCategoryId)
        {
            _subcategories.gameObject.SetActive(false);
            _subcategory = string.Empty;
            _leafCategory = string.Empty;
            _leafPage = 0;
            BuildLeafCategories();
            BuildAdvancedFilters();
            RefreshSortChoices();
            return;
        }

        _subcategories.gameObject.SetActive(true);
        var weaponParts = string.Equals(_category, WeaponPartsCategoryId, StringComparison.Ordinal);
        var subcategories = weaponParts
            ? WeaponPartTabs.Select(definition => new CategoryTab(
                definition.Id,
                AlternativeLocale.Text(definition.Id, definition.Name),
                InterfaceIconLoader.Resolve(definition.Id, definition.Icon),
                _catalog.Count(entry => entry.CategoryId == _category && entry.SubcategoryId == definition.Id))).ToList()
            : _catalog
                .Where(entry => entry.CategoryId == _category && !string.IsNullOrEmpty(entry.SubcategoryId))
                .GroupBy(entry => entry.SubcategoryId)
                .Select(group => new CategoryTab(group.Key, group.First().SubcategoryName,
                    InterfaceIconLoader.Resolve(group.Key, group.First().SubcategoryIcon), group.Count()))
                .OrderBy(group => SubcategoryOrder(_category, group.Id))
                .ThenBy(group => group.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        subcategories.Insert(0, new CategoryTab(string.Empty, AlternativeLocale.Text("common-all", "ВСЕ"),
            weaponParts ? InterfaceIconLoader.Resolve("alternative-parts-all", "/files/handbook/icon_mods.png") : string.Empty,
            subcategories.Sum(group => group.Count)));
        if (subcategories.All(group => group.Id != _subcategory)) _subcategory = string.Empty;
        const int pageSize = 8;
        if (revealSelection) _subPage = subcategories.FindIndex(tab => tab.Id == _subcategory) / pageSize;
        var pages = (subcategories.Count + pageSize - 1) / pageSize;
        _subPage = Mathf.Clamp(_subPage, 0, pages - 1);
        var page = subcategories.Skip(_subPage * pageSize).Take(pageSize).ToArray();
        var areaWidth = Math.Max(1236f, _subcategories.rect.width);
        if (pages > 1)
        {
            void Arrow(float x, int sign)
            {
                var arrow = UiFactory.Button("SubPage", _subcategories, _font, sign < 0 ? "‹" : "›", () =>
                {
                    _subPage = (_subPage + sign + pages) % pages;
                    BuildSubcategories();
                }, Tile, 22);
                Place(arrow.transform.Cast<RectTransform>(), x, 1, 36, 48);
            }
            Arrow(0, -1);
            Arrow(areaWidth - 36, 1);
        }
        float start = pages > 1 ? 42 : 0;
        var width = Mathf.Min(234, (areaWidth - start * 2) / page.Length);
        for (var index = 0; index < page.Length; index++)
        {
            var sub = page[index];
            var selected = sub.Id == _subcategory;
            var rect = Box(_subcategories, "Sub_" + sub.Id, start + index * width, 1, width - 4, 48);
            Click(Paint(rect, selected ? Tile : Color.clear), () =>
            {
                _subcategory = sub.Id;
                _leafCategory = string.Empty;
                _leafPage = 0;
                _advancedFilter = AdvancedFilterMode.All;
                BuildSubcategories();
                ApplyFilters();
            });
            if (string.IsNullOrEmpty(sub.Icon) && sub.Id == "") AddGridIcon(rect, (width - 23) * .5f, 4);
            else AddHandbookIcon(rect, sub.Icon, .2f, .475f, .80f, .96f);
            var text = Label(rect, _font, sub.Name, 3, 23, width - 10, 23, 14, selected ? Accent : Ink, selected, TextAlignmentOptions.Center);
            text.enableAutoSizing = true;
            text.fontSizeMin = 10;
            text.fontSizeMax = 14;
            if (!selected) continue;
            _selectedCategories.Add(text);
            _selectedCategories.Add(Fill(rect, 0, 46, width - 4, 2, Accent));
        }
        BuildLeafCategories();
        BuildAdvancedFilters();
        RefreshSortChoices();
    }

    private void BuildLeafCategories()
    {
        CloseFilterDropdowns();
        DestroyChildren(_leafCategories);
        if ((_category == WeaponPartsCategoryId || _category == EquipmentCategoryId)
            && string.IsNullOrEmpty(_subcategory))
        {
            _leafCategories.gameObject.SetActive(false);
            _leafCategory = string.Empty;
            _leafPage = 0;
            UpdateBrowseVerticalLayout(false);
            return;
        }
        var leaves = _catalog
            .Where(entry => entry.CategoryId == _category)
            .Where(entry => string.IsNullOrEmpty(_subcategory) || entry.SubcategoryId == _subcategory)
            .Where(entry => !string.IsNullOrWhiteSpace(entry.LeafCategoryId))
            .GroupBy(entry => entry.LeafCategoryId)
            .Select(group => new
            {
                Id = group.Key,
                Name = group.First().LeafCategoryName,
                Count = group.Count(),
                SampleTemplateId = group.First().TemplateId,
                Icon = InterfaceIconLoader.Resolve(group.Key, group.First().LeafCategoryIcon),
            })
            .OrderBy(group => LeafCategoryOrder(group.Id))
            .ThenBy(group => group.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray();

        var visible = leaves.Length > 0;
        _leafCategories.gameObject.SetActive(visible);
        UpdateBrowseVerticalLayout(visible);
        if (!visible)
        {
            _leafCategory = string.Empty;
            _leafPage = 0;
            return;
        }

        if (leaves.All(leaf => leaf.Id != _leafCategory)) _leafCategory = string.Empty;
        var availableWidth = _leafCategories.rect.width;
        if (availableWidth < 600f) availableWidth = 1236f;
        var denseAmmoLeaves = string.Equals(_category, AmmunitionCategoryId, StringComparison.Ordinal)
            && (_subcategory == "alternative-ammo-pistol" || _subcategory == "alternative-ammo-rifle");
        var pageSize = denseAmmoLeaves ? 9 : 7;
        var pageCount = Math.Max(1, Mathf.CeilToInt(leaves.Length / (float)pageSize));
        _leafPage = Mathf.Clamp(_leafPage, 0, pageCount - 1);
        var hasPages = pageCount > 1;
        var cursor = 6f;
        if (hasPages)
        {
            var previous = UiFactory.FilterButton("LeafPrevious", _leafCategories, _font, "‹", () =>
            {
                _leafPage = (_leafPage + pageCount - 1) % pageCount;
                BuildLeafCategories();
            }, false, 18f);
            PlaceFixed(previous.transform.Cast<RectTransform>(), cursor, 34f, 0.08f, 0.92f);
            cursor += 40f;
        }

        var allSelected = string.IsNullOrEmpty(_leafCategory);
        var all = UiFactory.FilterButton("LeafAll", _leafCategories, _font,
            AlternativeLocale.Text("common-all", "ВСЕ"), () =>
        {
            _leafCategory = string.Empty;
            BuildLeafCategories();
            ApplyFilters();
        }, allSelected, 12f);
        PlaceFixed(all.transform.Cast<RectTransform>(), cursor, 92f, 0.08f, 0.92f);
        cursor += 98f;
        all.GetComponentInChildren<TMP_Text>().color = allSelected
            ? new Color(0.86f, 0.86f, 0.80f, 1f)
            : UiFactory.Text;

        var page = leaves.Skip(_leafPage * pageSize).Take(pageSize).ToArray();
        for (var index = 0; index < page.Length; index++)
        {
            var leaf = page[index];
            var selected = leaf.Id == _leafCategory;
            var button = UiFactory.FilterButton("Leaf_" + leaf.Id, _leafCategories, _font, leaf.Name, () =>
            {
                _leafCategory = leaf.Id;
                BuildLeafCategories();
                ApplyFilters();
            }, selected, 12f);
            var remainingForNext = hasPages ? 40f : 6f;
            var leafWidth = Mathf.Min((availableWidth - cursor - remainingForNext) / (page.Length - index) - 6f,
                denseAmmoLeaves ? 168f : 176f);
            PlaceFixed(button.transform.Cast<RectTransform>(), cursor, leafWidth, 0.08f, 0.92f);
            cursor += leafWidth + 6f;
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            text.color = selected ? new Color(0.86f, 0.86f, 0.80f, 1f) : UiFactory.Text;
            text.enableAutoSizing = true;
            text.fontSizeMin = 10f;
            text.fontSizeMax = 12f;
            text.enableWordWrapping = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            if (string.Equals(_category, AmmunitionCategoryId, StringComparison.Ordinal))
            {
                UiFactory.Anchor(text.rectTransform, 0.28f, 0.04f, 0.98f, 0.96f);
                AddAmmoSampleIcon(button.transform, leaf.SampleTemplateId, selected);
            }
            else if (!string.IsNullOrEmpty(leaf.Icon))
            {
                UiFactory.Anchor(text.rectTransform, 0.27f, 0.04f, 0.98f, 0.96f);
                AddHandbookIcon(button.transform, leaf.Icon, 0.055f, 0.24f, 0.22f, 0.76f);
            }
        }
        if (hasPages)
        {
            var next = UiFactory.FilterButton("LeafNext", _leafCategories, _font, "›", () =>
            {
                _leafPage = (_leafPage + 1) % pageCount;
                BuildLeafCategories();
            }, false, 18f);
            PlaceFixed(next.transform.Cast<RectTransform>(), cursor, 34f, 0.08f, 0.92f);
        }
    }

    private static int LeafCategoryOrder(string id)
    {
        switch (id)
        {
            case "alternative-core-receivers": return 10;
            case "alternative-core-gas": return 20;
            case "alternative-core-charging": return 30;
            case "alternative-core-other": return 40;
            case "alternative-barrel-barrels": return 10;
            case "alternative-barrel-muzzle": return 20;
            case "alternative-barrel-suppressors": return 30;
            case "alternative-barrel-adapters": return 40;
            case "alternative-barrel-hardware": return 50;
            case "alternative-ergo-stocks": return 10;
            case "alternative-ergo-stock-accessories": return 20;
            case "alternative-ergo-chassis": return 30;
            case "alternative-ergo-pistol-grips": return 40;
            case "alternative-ergo-foregrips": return 50;
            case "alternative-ergo-handguards": return 60;
            case "alternative-sights-collimator": return 10;
            case "alternative-sights-optics": return 20;
            case "alternative-sights-hybrid": return 30;
            case "alternative-sights-iron": return 40;
            case "alternative-sights-night": return 50;
            case "alternative-sights-magnifiers": return 60;
            case "alternative-tactical-flashlights": return 10;
            case "alternative-tactical-lasers": return 20;
            case "alternative-tactical-combo": return 30;
            case "alternative-tactical-bipods": return 40;
            case "alternative-tactical-launchers": return 50;
            case "alternative-tactical-rangefinders": return 60;
            case "alternative-mounts-rails": return 10;
            case "alternative-mounts-sights": return 20;
            case "alternative-mounts-tactical": return 30;
            case "alternative-mounts-nvg": return 40;
            case "alternative-mounts-brackets": return 50;
            case "alternative-helmets-armored":
            case "alternative-components-helmets":
            case "alternative-rigs-unarmored": return 10;
            case "alternative-helmets-headwear":
            case "alternative-components-plates":
            case "alternative-rigs-armored": return 20;
            default: return 100;
        }
    }

    private static int MainCategoryOrder(string id)
    {
        if (id == WeaponsCategoryId) return 10;
        if (id == WeaponPartsCategoryId) return 20;
        // Ammunition remains a separate root because it has its own requested
        // pistol/intermediate/rifle/shotgun navigation.
        if (id == AmmunitionCategoryId) return 30;
        if (id == EquipmentCategoryId) return 40;
        if (id == MedicationCategoryId) return 50;
        if (id == ProvisionsCategoryId) return 60;
        if (id == KeysCategoryId) return 70;
        if (id == BarterCategoryId) return 80;
        if (id == MapsCategoryId) return 90;
        return 100;
    }

    private static int SubcategoryOrder(string categoryId, string id)
    {
        if (categoryId == EquipmentCategoryId)
        {
            return id switch
            {
                "alternative-equipment-helmets" => 10,
                "alternative-equipment-rigs" => 20,
                "alternative-equipment-body-armor" => 30,
                "alternative-equipment-components" => 40,
                "alternative-equipment-headphones" => 50,
                "alternative-equipment-face-armor" => 60,
                "alternative-equipment-backpacks" => 70,
                "alternative-equipment-containers" => 80,
                "alternative-equipment-cosmetics" => 90,
                _ => 100,
            };
        }

        if (categoryId == AmmunitionCategoryId)
        {
            return id switch
            {
                "alternative-ammo-pistol" => 10,
                "alternative-ammo-intermediate" => 20,
                "alternative-ammo-rifle" => 30,
                "alternative-ammo-shotgun" => 40,
                AmmoPacksCategoryId => 50,
                _ => 100,
            };
        }

        if (categoryId == WeaponsCategoryId)
        {
            return id switch
            {
                "5b5f792486f77447ed5636b3" => 10,
                "5b5f796a86f774093f2ed3c0" => 20,
                "5b5f794b86f77409407a7f92" => 30,
                "5b5f78e986f77447ed5636b1" => 40,
                "5b5f78fc86f77409407a7f90" => 50,
                "5b5f79a486f77409407a7f94" => 60,
                "5b5f791486f774093f2ed3be" => 70,
                "5b5f798886f77447ed5636b5" => 80,
                "5b5f79d186f774093f2ed3c2" => 90,
                "5b5f7a2386f774093f2ed3c4" => 100,
                "5b5f7a0886f77409407a7f96" => 110,
                "5b5f79eb86f77447ed5636b7" => 120,
                _ => 130,
            };
        }

        return 100;
    }

    private static void PlaceFixed(RectTransform rect, float left, float width, float bottom, float top)
    {
        rect.anchorMin = new Vector2(0f, bottom);
        rect.anchorMax = new Vector2(0f, top);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(left, 0f);
        rect.sizeDelta = new Vector2(width, 0f);
    }

    private sealed class CategoryTab
    {
        public CategoryTab(string id, string name, string icon, int count = 0)
        {
            Id = id;
            Name = name;
            Icon = icon;
            Count = count;
        }

        public string Id { get; }
        public string Name { get; }
        public string Icon { get; }
        public int Count { get; }
    }

    private async void AddAmmoSampleIcon(Transform parent, string templateId, bool selected)
    {
        var imageRect = UiFactory.Rect("AmmoSample", parent);
        UiFactory.Anchor(imageRect, 0.025f, 0.12f, 0.265f, 0.88f);
        var image = imageRect.gameObject.AddComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.color = Color.white;
        try
        {
            if (!AmmoSampleSpriteCache.TryGetValue(templateId, out var sprite) || sprite == null)
            {
                sprite = await PersistentSpriteCache.LoadAsync("ammo-sample:" + templateId);
                if (sprite != null)
                {
                    AmmoSampleSpriteCache[templateId] = sprite;
                }
                else
                {
                    if (image == null) return;
                    if (!AmmoSampleSpriteRequests.TryGetValue(templateId, out var request))
                    {
                        request = PreviewWorkScheduler.StartAsync(() =>
                        {
                            var item = _controller.CreateDisplayItem(templateId);
                            return ItemViewFactory.GetItemSpriteAsync(item, 2).AsManaged();
                        }, () => this != null && gameObject.activeInHierarchy);
                        AmmoSampleSpriteRequests[templateId] = request;
                    }
                    sprite = await request;
                    AmmoSampleSpriteRequests.Remove(templateId);
                    if (sprite != null)
                    {
                        AmmoSampleSpriteCache[templateId] = sprite;
                        PersistentSpriteCache.Save("ammo-sample:" + templateId, sprite);
                    }
                }
            }
            // Unity objects use their own destroyed-object null semantics. The tab
            // may have been rebuilt while its shared render request was running.
            if (image == null || sprite == null) return;
            image.sprite = sprite;
            if (sprite.texture != null) sprite.texture.filterMode = FilterMode.Bilinear;
        }
        catch (Exception exception)
        {
            AmmoSampleSpriteRequests.Remove(templateId);
            if (image != null) UnityEngine.Object.Destroy(image.gameObject);
            Plugin.Log.LogDebug($"Unable to render caliber sample {templateId}: {exception.GetBaseException().Message}");
        }
    }

    private void UpdateBrowseVerticalLayout(bool leafVisible)
    {
        if (!_subcategories.gameObject.activeSelf)
        {
            UiFactory.Anchor(_toolbar, 0f, 0.912f, 1f, 0.982f);
            var mapsHintVisible = _favoritesHint != null && _favoritesHint.gameObject.activeSelf;
            UiFactory.Anchor(_gridRoot, 0f, 0f, 1f, mapsHintVisible ? 0.875f : 0.902f);
            return;
        }

        var bottom = leafVisible ? 0.817f : 0.858f;
        var top = leafVisible ? 0.859f : 0.900f;
        UiFactory.Anchor(_toolbar, 0f, bottom - 0.006f, 1f, top + 0.008f);
        var hintVisible = _favoritesHint != null && _favoritesHint.gameObject.activeSelf;
        UiFactory.Anchor(_gridRoot, 0f, 0f, 1f, leafVisible ? 0.807f : hintVisible ? 0.805f : 0.848f);
    }

    private void ApplyFilters(string? revealTemplate = null)
    {
        UpdateResetPresentation();
        PreviewWorkScheduler.DeferBackgroundWork();
        var generation = ++_filterGeneration;
        if (_filterPreparation is not null) StopCoroutine(_filterPreparation);
        _filterPreparation = null;
        _filtersPending = false;
        var favoriteMode = string.Equals(_category, FavoritesCategoryId, StringComparison.Ordinal);
        var favoritesFallback = false;
        IEnumerable<CatalogEntry> source = _catalog;
        if (favoriteMode)
        {
            var favoriteIds = _controller.GetFavoriteTemplateIds();
            var favorites = _catalog.Where(entry => favoriteIds.Contains(entry.TemplateId)).ToArray();
            favoritesFallback = favorites.Length == 0;
            source = favoritesFallback
                ? _catalog
                    .Where(entry => entry.HasAvailableOffer)
                    .Where(entry => entry.CategoryId is EquipmentCategoryId or WeaponsCategoryId)
                    .OrderBy(entry => StablePreviewOrder(entry.TemplateId))
                    .Take(6)
                : favorites;
        }

        _favoritesHint.gameObject.SetActive(favoriteMode && favoritesFallback);
        UpdateBrowseVerticalLayout(_leafCategories.gameObject.activeSelf);

        var matching = source
            .Where(entry => favoriteMode || _category == AllCategoryId || string.IsNullOrEmpty(_category) || entry.CategoryId == _category)
            .Where(entry => string.IsNullOrEmpty(_subcategory) || entry.SubcategoryId == _subcategory)
            .Where(entry => string.IsNullOrEmpty(_leafCategory) || entry.LeafCategoryId == _leafCategory)
            .Where(entry => string.IsNullOrEmpty(_weaponCaliber) || entry.WeaponCaliber == _weaponCaliber)
            .Where(entry => string.IsNullOrWhiteSpace(_query) || entry.Name.IndexOf(_query, StringComparison.OrdinalIgnoreCase) >= 0
                || entry.ShortName.IndexOf(_query, StringComparison.OrdinalIgnoreCase) >= 0
                || entry.WeaponCaliberName.IndexOf(_query, StringComparison.OrdinalIgnoreCase) >= 0)
            .ToArray();

        if (_availability != AvailabilityMode.All)
        {
            matching = matching.Where(entry => entry.HasAvailableOffer == (_availability == AvailabilityMode.Available)).ToArray();
        }

        if (_advancedFilter != AdvancedFilterMode.All)
        {
            ResolveSemanticFlags(matching);
            matching = matching
                .Where(entry => _advancedFilter == AdvancedFilterMode.Armored
                    ? entry.IsArmoredSemantic
                    : !entry.IsArmoredSemantic)
                .ToArray();
        }

        var metric = _sortMetric;
        if (matching.Any(entry => !CatalogDynamicSort.TryGetCached(entry, metric, out _)))
        {
            _filtersPending = true;
            _grid.SetPreparing(true);
            _filterPreparation = StartCoroutine(PrepareSortValues(matching, metric, generation, revealTemplate).ToIl2Cpp());
            return;
        }
        PublishFilteredItems(matching, metric, generation, revealTemplate);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private IEnumerator PrepareSortValues(CatalogEntry[] matching, CatalogSortMetric metric, int generation, string? revealTemplate)
    {
        // Let the tab/selection paint before preparing uncached characteristics.
        // Unity item APIs stay on the main thread; a cold category is spread
        // over frames instead of being constructed inside an OrderBy comparer.
        yield return null;
        var budget = System.Diagnostics.Stopwatch.StartNew();
        var prepared = 0;
        foreach (var entry in matching)
        {
            if (generation != _filterGeneration) yield break;
            if (CatalogDynamicSort.TryGetCached(entry, metric, out _)) continue;
            CatalogDynamicSort.Resolve(entry, _controller, metric);
            if (++prepared >= 4 || budget.Elapsed.TotalMilliseconds >= 2d)
            {
                yield return null;
                budget.Restart();
                prepared = 0;
            }
        }
        if (generation != _filterGeneration) yield break;
        _filterPreparation = null;
        PublishFilteredItems(matching, metric, generation, revealTemplate);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void PublishFilteredItems(CatalogEntry[] matching, CatalogSortMetric metric, int generation, string? revealTemplate)
    {
        if (generation != _filterGeneration) return;
        var values = matching.Select(entry =>
        {
            CatalogDynamicSort.TryGetCached(entry, metric, out var value);
            return new { Entry = entry, Value = value };
        });
        var filtered = _sortDescending
            ? values.OrderBy(value => value.Value.HasValue ? 0 : 1)
                .ThenByDescending(value => value.Value ?? double.MinValue)
                .ThenBy(value => value.Entry.NormalizedPrice)
            : values.OrderBy(value => value.Value.HasValue ? 0 : 1)
                .ThenBy(value => value.Value ?? double.MaxValue)
                .ThenBy(value => value.Entry.NormalizedPrice);
        var visibleItems = filtered.Select(value => value.Entry).ToArray();
        var activeSort = _sortChoices.FirstOrDefault(choice => choice.Metric == metric);
        _filtersPending = false;
        _grid.SetPreparing(false);
        _grid.SetSortMetric(metric, activeSort.Attribute);
        var weapons = _category == WeaponsCategoryId ||
            (visibleItems.Length > 0 && visibleItems.All(entry => entry.CategoryId == WeaponsCategoryId));
        var columns = weapons ? 5 : Plugin.ItemsPerRow.Value;
        _density.interactable = !weapons;
        _density.GetComponentInChildren<TMP_Text>().text = columns + AlternativeLocale.Select(" в ряд", " per row");
        var revealIndex = revealTemplate == null ? -1 : Array.FindIndex(visibleItems, e => e.TemplateId == revealTemplate);
        _grid.SetItems(visibleItems, columns, revealIndex);
    }

    private void OnEnable()
    {
        _nextWalletRefresh = 0;
        if (_main != null) ResizeCatalog();
        if (_filtersPending && _grid is not null) ApplyFilters();
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    internal void OpenAmount(CatalogEntry entry, RectTransform card, int step)
    {
        CloseFilterDropdowns();
        (_amount ??= new AmmoAmountPopup(_safe, _controller, _font)).Show(entry, card, step);
    }

    internal bool DismissAmount() => _amount?.Close() == true;

    private void OnDisable()
    {
        HideBackHint();
        HideReputation();
        DismissAmount();
        CloseFilterDropdowns();
        ++_filterGeneration;
        if (_filterPreparation is not null) StopCoroutine(_filterPreparation);
        _filterPreparation = null;
    }

    private void SuspendFilterPreparation()
    {
        CloseFilterDropdowns();
        if (_filterPreparation is null) return;
        ++_filterGeneration;
        StopCoroutine(_filterPreparation);
        _filterPreparation = null;
        // ShowBrowse resumes pending work from the cached values already prepared.
    }

    private static uint StablePreviewOrder(string value)
    {
        unchecked
        {
            var hash = 2166136261u;
            foreach (var character in value)
            {
                hash ^= character;
                hash *= 16777619u;
            }
            return hash;
        }
    }

    public void RefreshFavorites()
    {
        _v3?.RefreshFavorite();
        _grid.RefreshBadges();
        if (_favoriteCount != null) _favoriteCount.text = _controller.GetFavoriteTemplateIds().Count.ToString();
        if (!string.Equals(_category, FavoritesCategoryId, StringComparison.Ordinal)) return;
        BuildCategories();
        ApplyFilters();
    }

    private void RefreshSortChoices()
    {
        if (_sortDropdown is null) return;
        _sortChoices = GetSortChoices();
        if (_sortChoices.All(choice => choice.Metric != _sortMetric))
        {
            _sortMetric = CatalogSortMetric.Price;
            _sortDescending = false;
        }
        BuildSortDropdown();
        UpdateSortPresentation();
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private IReadOnlyList<CatalogSortChoice> GetSortChoices()
    {
        var choices = new List<CatalogSortChoice>();
        void Add(CatalogSortMetric metric, string label, EItemAttributeId attribute)
        {
            if (choices.All(choice => choice.Metric != metric))
                choices.Add(new CatalogSortChoice(metric, label, attribute));
        }

        Add(CatalogSortMetric.Price, AlternativeLocale.Select("ЦЕНА", "PRICE"), EItemAttributeId.MoneySum);
        if (string.Equals(_category, WeaponPartsCategoryId, StringComparison.Ordinal))
        {
            var group = _subcategory;
            if (string.IsNullOrEmpty(group) || group == "alternative-parts-core")
            {
                Add(CatalogSortMetric.Ergonomics, AlternativeLocale.Select("ЭРГОНОМИКА", "ERGONOMICS"), EItemAttributeId.Ergonomics);
                Add(CatalogSortMetric.Recoil, AlternativeLocale.Select("ОТДАЧА", "RECOIL"), EItemAttributeId.Recoil);
                Add(CatalogSortMetric.Accuracy, AlternativeLocale.Select("ТОЧНОСТЬ", "ACCURACY"), EItemAttributeId.Accuracy);
                Add(CatalogSortMetric.DurabilityBurn, AlternativeLocale.Select("ИЗНОС", "WEAR"), EItemAttributeId.DurabilityBurn);
                Add(CatalogSortMetric.Heat, AlternativeLocale.Select("НАГРЕВ", "HEAT"), EItemAttributeId.HeatFactor);
                Add(CatalogSortMetric.Cooling, AlternativeLocale.Select("ОХЛАЖДЕНИЕ", "COOLING"), EItemAttributeId.CoolFactor);
            }
            if (string.IsNullOrEmpty(group) || group == "alternative-parts-barrel")
            {
                Add(CatalogSortMetric.Ergonomics, AlternativeLocale.Select("ЭРГОНОМИКА", "ERGONOMICS"), EItemAttributeId.Ergonomics);
                Add(CatalogSortMetric.Recoil, AlternativeLocale.Select("ОТДАЧА", "RECOIL"), EItemAttributeId.Recoil);
                Add(CatalogSortMetric.Accuracy, AlternativeLocale.Select("ТОЧНОСТЬ", "ACCURACY"), EItemAttributeId.Accuracy);
                Add(CatalogSortMetric.InitialSpeed, AlternativeLocale.Select("СКОРОСТЬ", "VELOCITY"), EItemAttributeId.Velocity);
                Add(CatalogSortMetric.DurabilityBurn, AlternativeLocale.Select("ИЗНОС", "WEAR"), EItemAttributeId.DurabilityBurn);
                Add(CatalogSortMetric.Heat, AlternativeLocale.Select("НАГРЕВ", "HEAT"), EItemAttributeId.HeatFactor);
                Add(CatalogSortMetric.Cooling, AlternativeLocale.Select("ОХЛАЖДЕНИЕ", "COOLING"), EItemAttributeId.CoolFactor);
                Add(CatalogSortMetric.Loudness, AlternativeLocale.Select("ГРОМКОСТЬ", "LOUDNESS"), EItemAttributeId.Loudness);
            }
            if (string.IsNullOrEmpty(group) || group == "alternative-parts-ergo")
            {
                Add(CatalogSortMetric.Ergonomics, AlternativeLocale.Select("ЭРГОНОМИКА", "ERGONOMICS"), EItemAttributeId.Ergonomics);
                Add(CatalogSortMetric.Recoil, AlternativeLocale.Select("ОТДАЧА", "RECOIL"), EItemAttributeId.Recoil);
                Add(CatalogSortMetric.Accuracy, AlternativeLocale.Select("ТОЧНОСТЬ", "ACCURACY"), EItemAttributeId.Accuracy);
            }
            if (string.IsNullOrEmpty(group) || group == "alternative-parts-sights")
            {
                Add(CatalogSortMetric.SightingRange, AlternativeLocale.Select("ДАЛЬНОСТЬ", "SIGHTING RANGE"), EItemAttributeId.SightingRange);
                Add(CatalogSortMetric.Ergonomics, AlternativeLocale.Select("ЭРГОНОМИКА", "ERGONOMICS"), EItemAttributeId.Ergonomics);
                Add(CatalogSortMetric.Accuracy, AlternativeLocale.Select("ТОЧНОСТЬ", "ACCURACY"), EItemAttributeId.Accuracy);
            }
            if (string.IsNullOrEmpty(group) || group == "alternative-parts-tactical")
                Add(CatalogSortMetric.Ergonomics, AlternativeLocale.Select("ЭРГОНОМИКА", "ERGONOMICS"), EItemAttributeId.Ergonomics);
            if (string.IsNullOrEmpty(group) || group == "alternative-parts-mounts")
                Add(CatalogSortMetric.Ergonomics, AlternativeLocale.Select("ЭРГОНОМИКА", "ERGONOMICS"), EItemAttributeId.Ergonomics);
            if (string.IsNullOrEmpty(group) || group == "alternative-parts-magazines")
            {
                Add(CatalogSortMetric.MagazineCapacity, AlternativeLocale.Select("ВМЕСТИМОСТЬ", "CAPACITY"), EItemAttributeId.MaxCount);
                Add(CatalogSortMetric.Ergonomics, AlternativeLocale.Select("ЭРГОНОМИКА", "ERGONOMICS"), EItemAttributeId.Ergonomics);
                Add(CatalogSortMetric.LoadUnloadSpeed, AlternativeLocale.Select("ЗАРЯЖАНИЕ", "LOAD / UNLOAD"), EItemAttributeId.LoadUnloadSpeed);
                Add(CatalogSortMetric.CheckSpeed, AlternativeLocale.Select("ПРОВЕРКА", "CHECK SPEED"), EItemAttributeId.CheckTimeSpeed);
            }
            return choices;
        }

        if (string.Equals(_category, WeaponsCategoryId, StringComparison.Ordinal))
        {
            Add(CatalogSortMetric.Ergonomics, AlternativeLocale.Select("ЭРГОНОМИКА", "ERGONOMICS"), EItemAttributeId.Ergonomics);
            Add(CatalogSortMetric.Accuracy, AlternativeLocale.Select("ТОЧНОСТЬ", "ACCURACY"), EItemAttributeId.CenterOfImpact);
            Add(CatalogSortMetric.VerticalRecoil, AlternativeLocale.Select("ВЕРТ. ОТДАЧА", "VERT. RECOIL"), EItemAttributeId.RecoilUp);
            Add(CatalogSortMetric.HorizontalRecoil, AlternativeLocale.Select("ГОРИЗ. ОТДАЧА", "HORIZ. RECOIL"), EItemAttributeId.RecoilBack);
            Add(CatalogSortMetric.FireRate, AlternativeLocale.Select("СКОРОСТРЕЛЬНОСТЬ", "FIRE RATE"), EItemAttributeId.FireRate);
            return choices;
        }

        if (string.Equals(_category, AmmunitionCategoryId, StringComparison.Ordinal))
        {
            Add(CatalogSortMetric.Penetration, AlternativeLocale.Select("ПРОБИТИЕ", "PENETRATION"), EItemAttributeId.AmmoPenetrationPower);
            Add(CatalogSortMetric.Damage, AlternativeLocale.Select("УРОН", "DAMAGE"), EItemAttributeId.MaxAmmoDamage);
            Add(CatalogSortMetric.ArmorDamage, AlternativeLocale.Select("УРОН БРОНЕ", "ARMOR DAMAGE"), EItemAttributeId.ArmorClass);
            Add(CatalogSortMetric.DurabilityBurn, AlternativeLocale.Select("ИЗНОС", "WEAR"), EItemAttributeId.DurabilityBurn);
            Add(CatalogSortMetric.Heat, AlternativeLocale.Select("НАГРЕВ", "HEAT"), EItemAttributeId.HeatFactor);
            Add(CatalogSortMetric.InitialSpeed, AlternativeLocale.Select("НАЧ. СКОРОСТЬ", "MUZZLE VELOCITY"), EItemAttributeId.BulletSpeed);
            return choices;
        }

        if (string.Equals(_category, EquipmentCategoryId, StringComparison.Ordinal))
        {
            Add(CatalogSortMetric.ArmorClass, AlternativeLocale.Select("КЛАСС БРОНИ", "ARMOR CLASS"), EItemAttributeId.ArmorClass);
            Add(CatalogSortMetric.ContainerCapacity, AlternativeLocale.Select("ОБЪЁМ", "CAPACITY"), EItemAttributeId.ContainerSize);
            Add(CatalogSortMetric.MovementPenalty, AlternativeLocale.Select("ШТРАФ ДВИЖЕНИЯ", "MOVEMENT PENALTY"), EItemAttributeId.ChangeMovementSpeed);
            Add(CatalogSortMetric.TurnPenalty, AlternativeLocale.Select("ШТРАФ ПОВОРОТА", "TURN PENALTY"), EItemAttributeId.ChangeTurningSpeed);
            Add(CatalogSortMetric.ErgonomicsPenalty, AlternativeLocale.Select("ШТРАФ ЭРГОНОМИКИ", "ERGONOMICS PENALTY"), EItemAttributeId.Ergonomics);
            return choices;
        }

        var categoryName = _catalog.FirstOrDefault(entry => entry.CategoryId == _category)?.CategoryName
            ?.ToLowerInvariant() ?? string.Empty;
        if (categoryName.Contains("провиз") || categoryName.Contains("еда") || categoryName.Contains("food"))
        {
            Add(CatalogSortMetric.Energy, AlternativeLocale.Select("ЭНЕРГИЯ", "ENERGY"), EItemAttributeId.FoodResource);
            Add(CatalogSortMetric.Hydration, AlternativeLocale.Select("ГИДРАЦИЯ", "HYDRATION"), EItemAttributeId.FoodResource);
            Add(CatalogSortMetric.Resource, AlternativeLocale.Select("РЕСУРС", "RESOURCE"), EItemAttributeId.Resource);
        }
        else if (categoryName.Contains("медицин") || categoryName.Contains("медика") || categoryName.Contains("medical"))
        {
            Add(CatalogSortMetric.Resource, AlternativeLocale.Select("РЕСУРС", "RESOURCE"), EItemAttributeId.HpResource);
        }
        return choices;
    }

    private void BuildSortDropdown()
    {
        DestroyChildren(_sortDropdown);
        const float rowHeight = 30f;
        _sortDropdown.sizeDelta = new Vector2(0f, 8f + _sortChoices.Count * rowHeight);
        for (var index = 0; index < _sortChoices.Count; index++)
        {
            var choice = _sortChoices[index];
            var selected = choice.Metric == _sortMetric;
            var button = UiFactory.Button("Sort_" + choice.Metric, _sortDropdown, _font, choice.Label, () =>
            {
                _sortMetric = choice.Metric;
                _sortDescending = choice.Metric != CatalogSortMetric.Price;
                _sortDropdown.gameObject.SetActive(false);
                BuildSortDropdown();
                UpdateSortPresentation();
                ApplyFilters();
            }, selected ? new Color(0.40f, 0.41f, 0.38f, 0.99f) : UiFactory.PanelDeep, 10.5f);
            var rect = button.transform.Cast<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -4f - index * rowHeight);
            rect.sizeDelta = new Vector2(-8f, rowHeight - 2f);
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.rectTransform.offsetMin = new Vector2(10f, 2f);
            text.rectTransform.offsetMax = new Vector2(-6f, -2f);
            text.color = selected ? new Color(0.88f, 0.88f, 0.82f, 1f) : UiFactory.Text;
        }
    }

    private void ToggleSortDirection()
    {
        CloseFilterDropdowns();
        _sortDescending = !_sortDescending;
        UpdateSortPresentation();
        ApplyFilters();
    }

    private void ToggleSortDropdown()
    {
        var visible = !_sortDropdown.gameObject.activeSelf;
        CloseFilterDropdowns();
        _sortDropdown.gameObject.SetActive(visible);
        if (visible)
        {
            _toolbar.SetAsLastSibling();
            _sortDropdown.SetAsLastSibling();
        }
        UpdateSortPresentation();
    }

    private static string AvailabilityLabel(AvailabilityMode mode) => mode switch
    {
        AvailabilityMode.All => AlternativeLocale.Select("ВСЕ", "ALL"),
        AvailabilityMode.Available => AlternativeLocale.Select("ДОСТУПНЫЕ", "AVAILABLE"),
        _ => AlternativeLocale.Select("НЕДОСТУПНЫЕ", "UNAVAILABLE"),
    };

    private RectTransform CreateFilterDropdown(string name, float left, float right)
    {
        var panel = UiFactory.PanelRect(name, _toolbar, UiFactory.PanelDeep);
        panel.GetComponent<Image>().color = new Color(0.022f, 0.029f, 0.028f, 0.985f);
        panel.anchorMin = new Vector2(left, 0f);
        panel.anchorMax = new Vector2(right, 0f);
        panel.pivot = new Vector2(0.5f, 1f);
        panel.anchoredPosition = new Vector2(0f, -4f);
        panel.sizeDelta = Vector2.zero;
        panel.gameObject.SetActive(false);
        return panel;
    }

    private void CloseFilterDropdowns()
    {
        if (_sortDropdown != null) _sortDropdown.gameObject.SetActive(false);
        if (_availabilityDropdown != null) _availabilityDropdown.gameObject.SetActive(false);
        if (_caliberDropdown != null) _caliberDropdown.gameObject.SetActive(false);
        UpdateSortPresentation();
    }

    private void ShowFilterDropdown(RectTransform dropdown)
    {
        _toolbar.SetAsLastSibling();
        dropdown.SetAsLastSibling();
        dropdown.gameObject.SetActive(true);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void AddDropdownChoice(RectTransform parent, string name, string label, int index,
        Action action, bool selected, int columns = 1)
    {
        var button = UiFactory.Button(name, parent, _font, label, () => action(),
            selected ? new Color(0.40f, 0.41f, 0.38f, 0.99f) : UiFactory.PanelDeep, 11f);
        var rect = button.transform.Cast<RectTransform>();
        var column = index % columns;
        rect.anchorMin = new Vector2(column / (float)columns, 1f);
        rect.anchorMax = new Vector2((column + 1f) / columns, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -4f - index / columns * 32f);
        rect.sizeDelta = new Vector2(-8f, 30f);
        var text = button.GetComponentInChildren<TextMeshProUGUI>();
        text.enableAutoSizing = true;
        text.fontSizeMin = 8f;
        text.fontSizeMax = 11f;
        text.enableWordWrapping = false;
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private List<KeyValuePair<string, string>> WeaponCaliberChoices() => _catalog
        .Where(entry => entry.CategoryId == WeaponsCategoryId)
        .Where(entry => string.IsNullOrEmpty(_subcategory) || entry.SubcategoryId == _subcategory)
        .Where(entry => !string.IsNullOrEmpty(entry.WeaponCaliber))
        .GroupBy(entry => entry.WeaponCaliber, StringComparer.Ordinal)
        .Select(group => new KeyValuePair<string, string>(group.Key, group.First().WeaponCaliberName))
        .OrderBy(choice => choice.Value, StringComparer.CurrentCultureIgnoreCase)
        .ToList();

    private void BuildWeaponCaliberFilter()
    {
        var choices = WeaponCaliberChoices();
        if (choices.All(choice => choice.Key != _weaponCaliber)) _weaponCaliber = string.Empty;
        if (choices.Count == 0) return;
        UiFactory.Anchor(_searchRect, 0.008f, 0.12f, 0.29f, 0.88f);
        var selectedName = choices.FirstOrDefault(choice => choice.Key == _weaponCaliber).Value;
        var caption = AlternativeLocale.Select("Калибр: ", "Caliber: ")
            + (string.IsNullOrEmpty(_weaponCaliber) ? AlternativeLocale.Select("Все", "All") : selectedName) + " ▾";
        var button = UiFactory.Button("WeaponCaliber", _advancedFilters, _font, caption,
            ToggleCaliberDropdown, string.IsNullOrEmpty(_weaponCaliber) ? UiFactory.PanelAlt : UiFactory.Selected, 11f);
        UiFactory.Stretch(button.transform.Cast<RectTransform>());
        var label = button.GetComponentInChildren<TextMeshProUGUI>();
        label.color = string.IsNullOrEmpty(_weaponCaliber) ? UiFactory.Text : Color.black;
        label.enableAutoSizing = true;
        label.fontSizeMin = 8f;
        label.fontSizeMax = 11f;
        label.enableWordWrapping = false;
    }

    private void ToggleCaliberDropdown()
    {
        var visible = !_caliberDropdown.gameObject.activeSelf;
        CloseFilterDropdowns();
        if (!visible) return;
        DestroyChildren(_caliberDropdown);
        var choices = WeaponCaliberChoices();
        choices.Insert(0, new KeyValuePair<string, string>(string.Empty, AlternativeLocale.Select("Все калибры", "All calibers")));
        var height = 8f + Mathf.Ceil(choices.Count / 2f) * 32f;
        _caliberDropdown.sizeDelta = new Vector2(0f, Mathf.Min(264f, height));
        var list = UiFactory.ScrollView("CaliberChoices", _caliberDropdown);
        UiFactory.Stretch(list.Scroll.transform.Cast<RectTransform>(), 2f);
        list.Content.sizeDelta = new Vector2(0f, height);
        list.Scroll.verticalNormalizedPosition = 1f;
        for (var index = 0; index < choices.Count; index++)
        {
            var choice = choices[index];
            AddDropdownChoice(list.Content, "Caliber_" + index, choice.Value, index, () =>
            {
                _weaponCaliber = choice.Key;
                CloseFilterDropdowns();
                BuildAdvancedFilters();
                ApplyFilters();
            }, choice.Key == _weaponCaliber, columns: 2);
        }
        ShowFilterDropdown(_caliberDropdown);
    }

    private void ToggleUnavailable()
    {
        var visible = !_availabilityDropdown.gameObject.activeSelf;
        CloseFilterDropdowns();
        if (!visible) return;
        DestroyChildren(_availabilityDropdown);
        var choices = new[] { AvailabilityMode.All, AvailabilityMode.Available, AvailabilityMode.Unavailable };
        _availabilityDropdown.sizeDelta = new Vector2(0f, 8f + choices.Length * 32f);
        for (var index = 0; index < choices.Length; index++)
        {
            var choice = choices[index];
            AddDropdownChoice(_availabilityDropdown, "Availability_" + choice, AvailabilityLabel(choice), index, () =>
            {
                _availability = choice;
                CloseFilterDropdowns();
                UpdateAvailabilityFilterPresentation();
                ApplyFilters();
            }, choice == _availability);
        }
        ShowFilterDropdown(_availabilityDropdown);
    }

    private void UpdateAvailabilityFilterPresentation()
    {
        if (_availabilityToggle is null || _availabilityToggleText is null) return;
        _availabilityToggle.GetComponent<Image>().color = _availability == AvailabilityMode.Available ? UiFactory.PanelAlt : UiFactory.Selected;
        _availabilityToggleText.text = AvailabilityLabel(_availability) + " ▾";
        _availabilityToggleText.color = _availability == AvailabilityMode.Available ? UiFactory.Text : Color.black;
    }

    private void UpdateSortPresentation()
    {
        if (_sortSelector is null || _sortDirection is null) return;
        var selected = _sortChoices.FirstOrDefault(choice => choice.Metric == _sortMetric);
        var label = string.IsNullOrWhiteSpace(selected.Label) ? AlternativeLocale.Select("ЦЕНА", "PRICE") : selected.Label;
        _sortSelectorText.text = label;
        _sortSelector.GetComponent<Image>().color = _sortDropdown.gameObject.activeSelf ? UiFactory.Selected : UiFactory.PanelAlt;
        _sortSelectorText.color = _sortDropdown.gameObject.activeSelf ? Color.black : UiFactory.Text;
        _sortDirection.GetComponent<Image>().color = UiFactory.PanelAlt;
        _sortDirectionIcon.color = UiFactory.Text;
        _sortDirectionIcon.Descending = _sortDescending;
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public void ShowSelected(CatalogEntry entry, IReadOnlyList<Offer> offers, Offer? selected, bool restore = false)
    {
        SuspendFilterPreparation();
        _status.gameObject.SetActive(false);
        _browse.gameObject.SetActive(false);
        HideDetailViews();
        Item? displayItem = selected?.Item;
        if (displayItem is null)
        {
            try
            {
                displayItem = _controller.CreateDisplayItem(entry.TemplateId);
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning($"Unable to create offerless detail item {entry.TemplateId}: {exception.GetBaseException().Message}");
            }
        }

        if (displayItem != null)
        {
            try
            {
                _selected.Close();
                _v3Root.gameObject.SetActive(true);
                _v3 ??= new V3WeaponView(_v3Root, _controller, _font, this);
                _v3.Show(entry, offers, selected, _catalog, restore);
                CompleteSelectedTransition(0.12f);
                return;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError($"V3 preview failed for {entry.TemplateId}, returning to native detail: {ex}");
                _v3?.Close();
                _v3Root.gameObject.SetActive(false);
            }
        }
        if (displayItem?.TryCast<Meds>() is Meds)
        {
            _medicalRoot.gameObject.SetActive(true);
            _medicalSelected.Show(entry, offers, selected);
        }
        else
        {
            _selectedRoot.gameObject.SetActive(true);
            _selected.Show(entry, offers, selected);
        }
        CompleteSelectedTransition(displayItem?.TryCast<Ammo>() is Ammo ? 0.32f : 0.12f);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public void ShowBuildCart(string name, PurchasePlan plan, bool buildCart)
    {
        SuspendFilterPreparation();
        _status.gameObject.SetActive(false);
        _browse.gameObject.SetActive(false);
        HideDetailViews();
        _cartRoot.gameObject.SetActive(true);
        _cartView.Show(name, plan, buildCart, _catalog);
    }

    public void SetCartCount(int count)
    {
        _grid.RefreshBadges();
        _cartButtonText.text = count > 0 ? count.ToString() : string.Empty;
        _selected.SetCartCount(count);
        _medicalSelected.SetCartCount(count);
    }

    public bool CartVisible => _cartRoot.gameObject.activeSelf;

    public void ShowBrowse()
    {
        _selected.Close();
        _medicalSelected.Close();
        _status.gameObject.SetActive(false);
        HideDetailViews();
        _browse.gameObject.SetActive(true);
        HideSelectedTransition();
        if (_filtersPending && _filterPreparation is null) ApplyFilters();
    }

    public void ReloadSelected()
    {
        if (_v3Root.gameObject.activeSelf) _v3?.Reload();
        else if (_selectedRoot.gameObject.activeSelf) _selected.Reload();
        else if (_medicalRoot.gameObject.activeSelf) _medicalSelected.Reload();
        else _controller.RefreshCatalogAsync().HandleExceptions();
    }

    public void SetLoading(string text)
    {
        _status.text = text;
        _status.color = UiFactory.Text;
        _status.gameObject.SetActive(true);
    }

    public void SetError(string text)
    {
        HideSelectedTransition();
        _status.text = text;
        _status.color = new Color(0.85f, 0.45f, 0.35f);
        _status.gameObject.SetActive(true);
    }

    public void ResetLocalFiltersForSearch()
    {
        ++_filterGeneration;
        if (_filterPreparation is not null) StopCoroutine(_filterPreparation);
        _filterPreparation = null;
        _filtersPending = false;
        _grid.SetPreparing(false);
        _category = _controller.HasAlternativeSearchContext ? AllCategoryId : WeaponsCategoryId;
        _subPage = 0;
        _subcategory = string.Empty;
        _leafCategory = string.Empty;
        _leafPage = 0;
        _sortMetric = CatalogSortMetric.Price;
        _sortDescending = false;
        ClearConstraints();
        RefreshSortChoices();
        HideSelectedTransition();
    }

    private void ClearConstraints()
    {
        _advancedFilter = AdvancedFilterMode.All;
        _availability = AvailabilityMode.Available;
        _weaponCaliber = _query = string.Empty;
        _search.SetTextWithoutNotify(string.Empty);
        CloseFilterDropdowns();
        UpdateAvailabilityFilterPresentation();
        UpdateResetPresentation();
    }

    private void ResetFilters()
    {
        bool reload = _controller.HasAlternativeSearchContext;
        if (reload) _controller.ClearAlternativeSearchContext();
        ClearConstraints();
        if (reload)
        {
            _controller.RefreshCatalogAsync().HandleExceptions();
        }
        else
        {
            BuildAdvancedFilters();
            ApplyFilters();
        }
    }

    private void UpdateResetPresentation()
    {
        if (_resetFilters is null) return;
        var active = _controller.HasAlternativeSearchContext ||
            _advancedFilter != AdvancedFilterMode.All || !string.IsNullOrWhiteSpace(_query)
            || !string.IsNullOrEmpty(_weaponCaliber) || _availability != AvailabilityMode.Available;
        _resetFilters.interactable = active;
        _resetFilters.GetComponent<Image>().color = active
            ? new Color(0.28f, 0.105f, 0.075f, 0.92f)
            : UiFactory.Panel;
        _resetFilters.GetComponentInChildren<TMP_Text>().color = active
            ? new Color(0.92f, 0.76f, 0.64f, 1f)
            : UiFactory.Muted;
    }

    public void DisposeView()
    {
        _v3?.Close();
        _selected.Close();
        _medicalSelected.Close();
        _cartView.Close();
    }

    private void HideDetailViews()
    {
        DismissAmount();
        _v3?.Close();
        _cartView.Close();
        _selectedRoot.gameObject.SetActive(false);
        _medicalRoot.gameObject.SetActive(false);
        _cartRoot.gameObject.SetActive(false);
    }

    private void ResizeCatalog()
    {
        if (_main == null || _header == null) return;
        var bar = _header.parent.Cast<RectTransform>().rect.size;
        if (bar.x <= 0 || bar.y <= 0) return;
        float s = Math.Min(bar.x / LayoutWidth, bar.y / 58);
        _header.sizeDelta = new Vector2(bar.x / s - (LayoutWidth - 1560), 58);
        _header.localScale = new Vector3(s, s, 1);
        LayoutWallet();
        FitPage(_browsePage);
        var spare = SpareSpace(_browsePage);
        float left = spare.x * .5f, top = spare.y * .5f;
        bool widthChanged = Mathf.Abs(_main.rect.width - 1236 - spare.x) > .5f;
        Place(_side, 42 - left, 12 - top, 264, 760 + spare.y);
        Place(_main, 322 - left, 12 - top, 1236 + spare.x, 760 + spare.y);
        if (widthChanged && _catalog.Count > 0) BuildSubcategories();
    }

    private void OnRectTransformDimensionsChange()
    {
        DismissAmount();
        ResizeCatalog();
        _v3?.Resize();
        _cartView?.Resize();
    }

    private void LateUpdate()
    {
        if (_main == null) return;
        UpdateWallet();
        _v3?.TrackModel();
        if (_themeRevision == Plugin.ThemeRevision) return;
        _themeRevision = Plugin.ThemeRevision;
        ReadTheme();
        _browseCanvas.color = Surface;
        _sidePanel.color = PanelTone(.085f);
        TintHeader();
        foreach (var graphic in _selectedCategories)
            if (graphic != null) graphic.color = Accent;
        if (_leafCategories.gameObject.activeSelf)
            foreach (var image in _leafCategories.GetComponentsInChildren<Image>())
                if (image.name == "FilterMarker" && image.color.a > .8f) image.color = Accent;
        _grid.RefreshBadges();
        _cartView?.RefreshTheme();
        _v3?.RefreshTheme();
    }

    private static void DestroyChildren(RectTransform parent)
    {
        for (var index = parent.childCount - 1; index >= 0; index--)
        {
            var child = parent.GetChild(index);
            if (child.name == "__EftFrame") continue;
            child.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(child.gameObject);
        }
    }

    private static async void AddHandbookIcon(Transform parent, string iconPath, float left, float bottom, float right, float top)
    {
        if (string.IsNullOrWhiteSpace(iconPath))
        {
            return;
        }

        var imageRect = UiFactory.Rect("HandbookIcon", parent);
        UiFactory.Anchor(imageRect, left, bottom, right, top);
        var image = imageRect.gameObject.AddComponent<Image>();
        image.gameObject.SetActive(false);
        var custom = InterfaceIconLoader.IsCustom(iconPath);
        image.color = custom ? Color.white : UiFactory.Text;
        image.preserveAspect = true;
        image.raycastTarget = false;
        if (custom)
        {
            var customSprite = await InterfaceIconLoader.LoadAsync(iconPath);
            if (image == null) return;
            if (customSprite != null)
            {
                image.sprite = customSprite;
                image.gameObject.SetActive(true);
            }
            else
            {
                UnityEngine.Object.Destroy(image.gameObject);
            }
            return;
        }
        if (RagFair.IconsLoader is null)
        {
            UnityEngine.Object.Destroy(image.gameObject);
            return;
        }
        RagFair.IconsLoader.GetIcon(iconPath, sprite =>
        {
            if (image == null || sprite == null) return;
            image.sprite = sprite;
            image.gameObject.SetActive(true);
        });
    }

    private void BuildAdvancedFilters()
    {
        if (_advancedFilters is null) return;
        DestroyChildren(_advancedFilters);
        UiFactory.Anchor(_searchRect, 0.008f, 0.12f, 0.495f, 0.88f);
        _caliberDropdown.gameObject.SetActive(false);
        if (_category == WeaponsCategoryId)
        {
            _advancedFilter = AdvancedFilterMode.All;
            BuildWeaponCaliberFilter();
            return;
        }
        _weaponCaliber = string.Empty;
        var context = GetAdvancedFilterContext();
        if (context is null)
        {
            _advancedFilter = AdvancedFilterMode.All;
            return;
        }

        var candidates = _catalog
            .Where(entry => entry.CategoryId == _category)
            .Where(entry => string.IsNullOrEmpty(_subcategory) || entry.SubcategoryId == _subcategory)
            .ToArray();
        ResolveSemanticFlags(candidates);
        if (!candidates.Any(entry => entry.IsArmoredSemantic) || !candidates.Any(entry => !entry.IsArmoredSemantic))
        {
            _advancedFilter = AdvancedFilterMode.All;
            return;
        }

        UiFactory.Anchor(_searchRect, 0.008f, 0.12f, 0.29f, 0.88f);
        var choices = new[]
        {
            (AdvancedFilterMode.All, AlternativeLocale.Text("common-all", "ВСЕ")),
            (AdvancedFilterMode.Armored, context.Value.Armored),
            (AdvancedFilterMode.Unarmored, context.Value.Unarmored),
        };
        for (var index = 0; index < choices.Length; index++)
        {
            var choice = choices[index];
            var button = UiFactory.Button("Advanced_" + choice.Item1, _advancedFilters, _font, choice.Item2, () =>
            {
                _advancedFilter = choice.Item1;
                BuildAdvancedFilters();
                ApplyFilters();
            }, choice.Item1 == _advancedFilter ? UiFactory.Selected : UiFactory.PanelAlt, 10f);
            UiFactory.Anchor(button.transform.Cast<RectTransform>(), index / 3f, 0f, (index + 1f) / 3f, 1f);
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            text.enableAutoSizing = true;
            text.fontSizeMin = 7f;
            text.fontSizeMax = 10f;
            text.color = choice.Item1 == _advancedFilter ? Color.black : UiFactory.Text;
        }
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private (string Armored, string Unarmored)? GetAdvancedFilterContext()
    {
        if (string.IsNullOrEmpty(_subcategory)) return null;
        var name = _catalog.FirstOrDefault(entry => entry.SubcategoryId == _subcategory)?.SubcategoryName ?? string.Empty;
        var normalized = name.ToLowerInvariant();
        if (normalized.Contains("маск") || normalized.Contains("балаклав") || normalized.Contains("face cover"))
            return (AlternativeLocale.Select("БРОНЯ", "ARMORED"), AlternativeLocale.Select("ОБЫЧНЫЕ", "UNARMORED"));
        return null;
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void ResolveSemanticFlags(IEnumerable<CatalogEntry> entries)
    {
        foreach (var entry in entries.Where(entry => !entry.SemanticResolved))
        {
            entry.SemanticResolved = true;
            try
            {
                if (!ArmorSemanticCache.TryGetValue(entry.TemplateId, out var armored))
                {
                    var item = _controller.GetCatalogStatsItem(entry.TemplateId);
                    armored = item.GetItemComponentsInChildren<CompositeArmorComponent>()
                        .Any(component => component.ArmorClass > 0)
                        || item.TryGetItemComponent<ArmorHolderComponent>(out _);
                    ArmorSemanticCache[entry.TemplateId] = armored;
                }
                entry.IsArmoredSemantic = armored;
            }
            catch (Exception exception)
            {
                Plugin.Log.LogDebug($"Semantic catalog flags unavailable for {entry.TemplateId}: {exception.GetBaseException().Message}");
            }
        }
    }

    private void BuildSelectedTransition(RectTransform root)
    {
        _transitionRoot = UiFactory.Rect("SelectedTransition", root);
        UiFactory.Anchor(_transitionRoot, 0.225f, 0f, 0.982f, 1f);
        var backdrop = _transitionRoot.gameObject.AddComponent<CatalogCardSurface>();
        backdrop.raycastTarget = true;
        _transitionCanvas = _transitionRoot.gameObject.AddComponent<CanvasGroup>();
        _transitionTitle = UiFactory.TextLabel("Title", _transitionRoot, _font, string.Empty, 27f,
            TextAlignmentOptions.Bottom, UiFactory.Text);
        UiFactory.Anchor(_transitionTitle.rectTransform, 0.12f, 0.49f, 0.88f, 0.58f);
        _transitionPath = UiFactory.TextLabel("Path", _transitionRoot, _font, string.Empty, 13f,
            TextAlignmentOptions.Top, UiFactory.Muted);
        UiFactory.Anchor(_transitionPath.rectTransform, 0.12f, 0.42f, 0.88f, 0.49f);
        _transitionLine = UiFactory.PanelRect("Accent", _transitionRoot, new Color(0.68f, 0.55f, 0.25f, 0.92f));
        _transitionLine.anchorMin = new Vector2(0.5f, 0.405f);
        _transitionLine.anchorMax = new Vector2(0.5f, 0.409f);
        _transitionLine.pivot = new Vector2(0.5f, 0.5f);
        _transitionLine.sizeDelta = new Vector2(0f, 0f);
        _transitionRoot.gameObject.SetActive(false);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public void BeginSelectedTransition(CatalogEntry entry)
    {
        var generation = ++_transitionGeneration;
        _status.gameObject.SetActive(false);
        _transitionTitle.text = string.IsNullOrWhiteSpace(entry.ShortName) ? entry.Name : entry.ShortName;
        _transitionPath.text = string.Join("  ›  ", new[] { entry.CategoryName, entry.SubcategoryName }.Where(value => !string.IsNullOrWhiteSpace(value)));
        _transitionCanvas.alpha = 0f;
        _transitionStartedAt = Time.unscaledTime;
        _transitionLine.sizeDelta = new Vector2(0f, 0f);
        _transitionRoot.gameObject.SetActive(true);
        _transitionRoot.SetAsLastSibling();
        StartCoroutine(AnimateSelectedTransition(generation).ToIl2Cpp());
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private IEnumerator AnimateSelectedTransition(int generation)
    {
        var elapsed = 0f;
        while (generation == _transitionGeneration && _transitionRoot.gameObject.activeSelf)
        {
            elapsed += Time.unscaledDeltaTime;
            _transitionCanvas.alpha = Mathf.Clamp01(elapsed / 0.16f);
            var wave = 0.25f + (Mathf.Sin(elapsed * 3.8f) * 0.5f + 0.5f) * 0.32f;
            _transitionLine.sizeDelta = new Vector2(_transitionRoot.rect.width * wave, 0f);
            yield return null;
        }
    }

    private void CompleteSelectedTransition(float minimumVisibleDuration)
    {
        var generation = ++_transitionGeneration;
        if (_transitionRoot.gameObject.activeSelf) StartCoroutine(FadeSelectedTransition(generation, minimumVisibleDuration).ToIl2Cpp());
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private IEnumerator FadeSelectedTransition(int generation, float minimumVisibleDuration)
    {
        while (Time.unscaledTime - _transitionStartedAt < minimumVisibleDuration && generation == _transitionGeneration)
        {
            yield return null;
        }

        var start = _transitionCanvas.alpha;
        var elapsed = 0f;
        while (elapsed < 0.18f && generation == _transitionGeneration)
        {
            elapsed += Time.unscaledDeltaTime;
            _transitionCanvas.alpha = Mathf.Lerp(start, 0f, elapsed / 0.18f);
            yield return null;
        }
        if (generation == _transitionGeneration) HideSelectedTransition();
    }

    private void HideSelectedTransition()
    {
        _transitionGeneration++;
        if (_transitionRoot is not null) _transitionRoot.gameObject.SetActive(false);
    }

    private enum AdvancedFilterMode
    {
        All,
        Armored,
        Unarmored,
    }
}
