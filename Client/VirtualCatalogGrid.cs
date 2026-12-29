using SPTushonka.Reflection.Il2Cpp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using EFT.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FleaUI.Client;

internal sealed class VirtualCatalogGrid : MonoBehaviour
{
    public VirtualCatalogGrid(System.IntPtr ptr) : base(ptr) { }
    private const int InitialPoolRows = 8;
    private const int SetupOperationsPerFrame = 2;
    private const double SetupBudgetMilliseconds = 2d;
    private const int ConcurrentSpriteRenders = 2;
    private const int MaxColumns = 7;
    private float RowHeight => _columns == 5 ? 228f : _columns == 6 ? 204f : 188f;
    private const float Gap = 9f;

    internal void RefreshBadges()
    {
        foreach (var row in _rows) row.RefreshBadges();
    }

    private readonly List<RowView> _rows = new();
    private IReadOnlyList<CatalogEntry> _items = Array.Empty<CatalogEntry>();
    private ScrollRect _scroll = null!;
    private RectTransform _content = null!;
    private FleaUIController _controller = null!;
    private TMP_FontAsset _font = null!;
    private Action<CatalogEntry> _onSelected = null!;
    private TextMeshProUGUI _empty = null!;
    private int _catalogRevision;
    private CatalogRowWindow _window;
    private bool _preparing;
    private readonly Stopwatch _setupTimer = new();
    private int _columns;
    private CatalogSortMetric _sortMetric = CatalogSortMetric.Price;
    private EItemAttributeId _sortAttribute = EItemAttributeId.Undefined;
    private static readonly Dictionary<string, Sprite> StableIconCache = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, float> StableIconScales = new(StringComparer.Ordinal);
    private static readonly HashSet<string> CompleteTemplatePreviews = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Task<Sprite>> StableIconRequests = new(StringComparer.Ordinal);
    private static int _activeSpriteRenders;

    // Similar items represent templates, never an individual seller. Share the
    // catalog's neutral sprite and in-flight work, not the seller thumbnail.
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    internal static async Task<Sprite?> TemplatePreviewAsync(FleaUIController controller, CatalogEntry entry, Func<bool> current)
    {
        string key = "hq-preview:template:" + entry.TemplateId;
        string listing = $"hq-preview:offer:{entry.CheapestOfferId}:{entry.TemplateId}";
        if (CompleteTemplatePreviews.Contains(key) && StableIconCache.TryGetValue(key, out var cached) && cached != null)
            return cached;
        if (StableIconCache.TryGetValue(listing, out var resolved) && resolved != null) return resolved;
        float scale = !string.IsNullOrEmpty(entry.WeaponCaliber) ? 1.035f : .98f;
        var disk = await PersistentSpriteCache.LoadAsync(key);
        if (disk != null)
        {
            StableIconCache[key] = disk;
            StableIconScales[key] = scale;
            CompleteTemplatePreviews.Add(key);
            return disk;
        }
        if (!current()) return null;
        if (StableIconRequests.TryGetValue(key, out var pending))
        {
            var ready = await pending;
            // A recycled catalog tile may have cancelled its queued render.
            if (ready != null || !current()) return ready;
        }
        if (CompleteTemplatePreviews.Contains(key) && StableIconCache.TryGetValue(key, out cached) && cached != null)
            return cached;
        Item? incomplete = null;
        var task = PreviewWorkScheduler.StartAsync(() =>
        {
            var preset = controller.CreateDisplayItem(entry.TemplateId);
            if (preset.TryCast<Weapon>() is Weapon gun && gun.MissingVitalParts.Any())
            {
                incomplete = preset;
                return Task.FromResult<Sprite>(null!);
            }
            return ItemViewFactory.GetItemSpriteAsync(preset,
                preset.TryCast<Weapon>() == null || preset.CalculateCellSize().X <= 4 ? 2 : 1).AsManaged();
        }, current);
        StableIconRequests[key] = task;
        Sprite? sprite;
        try { sprite = await task; }
        finally
        {
            if (StableIconRequests.TryGetValue(key, out var owner) && ReferenceEquals(task, owner))
                StableIconRequests.Remove(key);
        }
        if (incomplete != null && current())
        {
            if (StableIconCache.TryGetValue(listing, out resolved) && resolved != null) return resolved;
            sprite = entry.HasAvailableOffer ? await PersistentSpriteCache.LoadAsync(listing) : null;
            if (sprite == null && current())
            {
                Item? item = null;
                if (entry.HasAvailableOffer)
                {
                    var result = new TaskCompletionSource<Item?>();
                    controller.ResolveCatalogItem(entry, (value, _) => result.TrySetResult(value), () => result.TrySetResult(null));
                    item = await result.Task;
                }
                if (!current()) return null;
                sprite = await PreviewWorkScheduler.StartAsync(() =>
                    ItemViewFactory.GetItemSpriteAsync(item ?? incomplete, 1).AsManaged(), current);
                if (item == null) return sprite;
            }
            key = listing;
        }
        if (sprite != null)
        {
            StableIconCache[key] = sprite;
            StableIconScales[key] = scale;
            if (incomplete == null)
            {
                CompleteTemplatePreviews.Add(key);
                PersistentSpriteCache.Save(key, sprite);
            }
        }
        return sprite;
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public void Initialize(FleaUIController controller, TMP_FontAsset font, Action<CatalogEntry> onSelected)
    {
        _controller = controller;
        _font = font;
        _onSelected = onSelected;
        _columns = Mathf.Clamp(Plugin.ItemsPerRow.Value, 5, MaxColumns);
        var created = UiFactory.ScrollView("CatalogScroll", transform);
        _scroll = created.Scroll;
        _content = created.Content;
        UiFactory.Stretch(_scroll.transform.Cast<RectTransform>());
        _scroll.onValueChanged.AddListener(_ =>
        {
            PreviewWorkScheduler.DeferBackgroundWork();
            RefreshVisible();
        });
        for (var index = 0; index < InitialPoolRows; index++)
        {
            _rows.Add(new RowView(this, _content, _controller, _font, _onSelected));
        }
        _empty = UiFactory.TextLabel("EmptyCatalog", transform, font,
            AlternativeLocale.Text("ui-nothing-found",
                "НИЧЕГО НЕ НАЙДЕНО\n\nСбросьте фильтрацию или измените условия поиска."),
            18f, TextAlignmentOptions.Center, UiFactory.Muted);
        UiFactory.Anchor(_empty.rectTransform, 0.18f, 0.38f, 0.82f, 0.62f);
        _empty.gameObject.SetActive(false);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public void SetSortMetric(CatalogSortMetric metric, EItemAttributeId attribute)
    {
        _sortMetric = metric;
        _sortAttribute = attribute;
    }

    public void SetPreparing(bool preparing)
    {
        _preparing = preparing;
        _content.gameObject.SetActive(!preparing);
        _empty.text = preparing
            ? AlternativeLocale.Select("Подготовка каталога…", "Preparing catalog…")
            : AlternativeLocale.Text("ui-nothing-found");
        _empty.gameObject.SetActive(preparing || _items.Count == 0);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public void SetItems(IReadOnlyList<CatalogEntry> items, int? columns = null, int revealIndex = -1)
    {
        PreviewWorkScheduler.DeferBackgroundWork();
        _columns = Mathf.Clamp(columns ?? Plugin.ItemsPerRow.Value, 5, MaxColumns);
        _items = items;
        _catalogRevision++;
        _empty.gameObject.SetActive(items.Count == 0);
        var rowCount = Mathf.CeilToInt(items.Count / (float)_columns);
        _content.sizeDelta = new Vector2(0f, rowCount * RowHeight);
        _scroll.StopMovement();
        _content.anchoredPosition = new Vector2(0, CatalogRowWindow.RevealOffset(
            revealIndex, items.Count, _columns, _scroll.viewport.rect.height, RowHeight));
        RefreshVisible();
    }

    private void RefreshVisible()
    {
        if (_scroll is null || _preparing) return;
        _window = CatalogRowWindow.Calculate(_items.Count, _columns, _content.anchoredPosition.y,
            _scroll.viewport.rect.height, RowHeight);
        var previousCapacity = _rows.Count;
        while (_rows.Count < _window.Count)
        {
            _rows.Add(new RowView(this, _content, _controller, _font, _onSelected));
        }
        if (previousCapacity != _rows.Count)
            foreach (var row in _rows) row.Hide();

        // A data row always retains its pool slot while it remains in the
        // window. Crossing a row boundary binds only the newly entering row.
        foreach (var row in _rows)
            if (row.DataRow < _window.Start || row.DataRow >= _window.EndExclusive) row.Hide();
        for (var dataRow = _window.Start; dataRow < _window.EndExclusive; dataRow++)
        {
            _rows[CatalogRowWindow.SlotFor(dataRow, _rows.Count)]
                .Bind(dataRow, _columns, _items, _catalogRevision);
        }
    }

    private void LateUpdate()
    {
        if (_preparing || _scroll is null) return;
        RefreshVisible(); // Also accounts for viewport resize without scrolling.
        var pulse = 0.20f + (Mathf.Sin(Time.unscaledTime * 7f) * 0.5f + 0.5f) * 0.42f;
        foreach (var row in _rows) row.TickVisuals(pulse);
        _setupTimer.Restart();
        var operations = 0;
        // Visible rows win over the offscreen prefetch rows in both directions.
        RunRowWork(_window.FirstVisible, _window.VisibleEndExclusive, ref operations);
        RunRowWork(_window.VisibleEndExclusive, _window.EndExclusive, ref operations);
        RunRowWork(_window.Start, _window.FirstVisible, ref operations);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void RunRowWork(int start, int end, ref int operations)
    {
        for (var row = start; row < end && operations < SetupOperationsPerFrame; row++)
        {
            if (operations > 0 && _setupTimer.Elapsed.TotalMilliseconds >= SetupBudgetMilliseconds) return;
            _rows[CatalogRowWindow.SlotFor(row, _rows.Count)].RunPendingWork(ref operations, _setupTimer);
        }
    }

    private void OnDestroy()
    {
        foreach (var row in _rows) row.Dispose();
    }

    private void OnDisable()
    {
        foreach (var row in _rows) row.CancelContextRequest();
    }

    private sealed class RowView
    {
        private readonly RectTransform _root;
        private readonly VirtualCatalogGrid _host;
        private readonly CardView[] _cards;

        public void RefreshBadges()
        {
            if (DataRow < 0) return;
            foreach (var card in _cards) card.RefreshBadges();
        }
        private int _revision = -1;
        public int DataRow { get; private set; } = -1;

        public RowView(VirtualCatalogGrid host, RectTransform parent, FleaUIController controller, TMP_FontAsset font, Action<CatalogEntry> onSelected)
        {
            _root = UiFactory.Rect("VirtualCatalogRow", parent);
            _root.anchorMin = new Vector2(0f, 1f);
            _root.anchorMax = new Vector2(1f, 1f);
            _root.pivot = new Vector2(0.5f, 1f);
            _host = host;
            _cards = new CardView[MaxColumns];
            for (var column = 0; column < MaxColumns; column++)
            {
                var cardRoot = UiFactory.PanelRect($"Card_{column}", _root, UiFactory.Panel);
                _cards[column] = new CardView(host, cardRoot, controller, font, onSelected);
            }
            _root.gameObject.SetActive(false);
        }

        public void Bind(int rowIndex, int columns, IReadOnlyList<CatalogEntry> entries, int revision)
        {
            if (DataRow == rowIndex && _revision == revision) return;
            DataRow = rowIndex;
            _revision = revision;
            _root.sizeDelta = new Vector2(0f, _host.RowHeight);
            _root.anchoredPosition = new Vector2(0f, -rowIndex * _host.RowHeight);
            _root.gameObject.SetActive(true);
            for (var index = 0; index < _cards.Length; index++)
            {
                _cards[index].SetColumn(index, columns);
                var entryIndex = rowIndex * columns + index;
                _cards[index].Bind(index < columns && entryIndex < entries.Count ? entries[entryIndex] : null);
            }
        }

        public void Hide()
        {
            if (DataRow < 0) return;
            DataRow = -1;
            _root.gameObject.SetActive(false);
            foreach (var card in _cards) card.Bind(null);
        }

        public void RunPendingWork(ref int operations, Stopwatch timer)
        {
            foreach (var card in _cards)
            {
                if (operations >= SetupOperationsPerFrame || operations > 0 && timer.Elapsed.TotalMilliseconds >= SetupBudgetMilliseconds) return;
                if (card.RunPendingWork()) operations++;
            }
        }

        public void TickVisuals(float pulse)
        {
            if (DataRow < 0) return;
            foreach (var card in _cards) card.TickVisuals(pulse);
        }

        public void Dispose()
        {
            foreach (var card in _cards) card.Dispose();
        }

        public void CancelContextRequest()
        {
            foreach (var card in _cards) card.CancelContextRequest();
        }
    }

    private sealed class CardView
    {
        private readonly RectTransform _root;
        private readonly VirtualCatalogGrid _host;
        private readonly CatalogCardSurface _surface;
        private readonly RectTransform _iconHolder;
        private readonly TextMeshProUGUI _name;
        private readonly TextMeshProUGUI _details;
        private readonly TextMeshProUGUI _price;
        private readonly RectTransform _keyStatRoot;
        private readonly Image _keyStatIcon;
        private readonly TextMeshProUGUI _keyStatText;
        private readonly RectTransform _unavailableScrim;
        private readonly FleaUIController _controller;
        private readonly Action<CatalogEntry> _onSelected;
        private readonly RectTransform _clickSurface;
        private readonly Button _quickCart;
        private readonly Image _basketFrame;
        private readonly TextMeshProUGUI _lockLabel;
        private readonly Image _renderImage;
        private readonly CanvasGroup _renderGroup;
        private readonly Image _loadingLine;
        private CatalogEntry? _entry;
        private RagfairOfferItemView? _icon;
        private int _bindGeneration;
        private Item? _displayItem;
        private Action? _pendingWork;
        private Func<bool>? _workCanRun;
        private float _workReadyAt;
        private bool _fading;
        private float _fadeStarted;
        private bool _loading;
        private Vector2? _pendingContextPosition;
        private bool _pendingContextDoubleClick;
        private bool _contextReady;

        public CardView(VirtualCatalogGrid host, RectTransform root, FleaUIController controller, TMP_FontAsset font, Action<CatalogEntry> onSelected)
        {
            _host = host;
            _root = root;
            _controller = controller;
            _onSelected = onSelected;
            var oldBackground = root.GetComponent<Image>();
            if (oldBackground is not null)
            {
                oldBackground.color = Color.clear;
                oldBackground.raycastTarget = false;
            }
            var surfaceRoot = UiFactory.Rect("Surface", root);
            UiFactory.Stretch(surfaceRoot);
            surfaceRoot.SetAsFirstSibling();
            _surface = surfaceRoot.gameObject.AddComponent<CatalogCardSurface>();
            _surface.raycastTarget = false;
            _iconHolder = UiFactory.Rect("Icon", root);
            UiFactory.Anchor(_iconHolder, 0.018f, 0.018f, 0.982f, 0.982f);
            _iconHolder.gameObject.AddComponent<RectMask2D>();
            var renderRect = UiFactory.Rect("StableItemImage", _iconHolder);
            UiFactory.Anchor(renderRect, 0.025f, 0.035f, 0.975f, 0.965f);
            _renderImage = renderRect.gameObject.AddComponent<Image>();
            _renderImage.material = CatalogPreviewMaterial.Get();
            _renderImage.preserveAspect = true;
            _renderImage.raycastTarget = false;
            _renderGroup = renderRect.gameObject.AddComponent<CanvasGroup>();
            _renderGroup.alpha = 0f;
            var loadingRect = UiFactory.Rect("LoadingLine", _iconHolder);
            UiFactory.Anchor(loadingRect, 0.36f, 0.48f, 0.64f, 0.493f);
            _loadingLine = loadingRect.gameObject.AddComponent<Image>();
            _loadingLine.color = new Color(0.66f, 0.55f, 0.28f, 0.22f);
            _loadingLine.raycastTarget = false;
            _loadingLine.gameObject.SetActive(false);
            _name = UiFactory.TextLabel("Name", root, font, string.Empty, 15f, TextAlignmentOptions.BottomLeft);
            UiFactory.Anchor(_name.rectTransform, 0.04f, 0.115f, 0.96f, 0.305f);
            _name.overflowMode = TextOverflowModes.Ellipsis;
            _name.maxVisibleLines = 2;
            _details = UiFactory.TextLabel("Details", root, font, string.Empty, 12f, TextAlignmentOptions.TopLeft, UiFactory.Muted);
            _details.overflowMode = TextOverflowModes.Ellipsis;
            _details.gameObject.SetActive(false);
            _price = UiFactory.TextLabel("Price", root, font, string.Empty, 15f, TextAlignmentOptions.BottomLeft, new Color(0.88f, 0.84f, 0.70f));
            UiFactory.Anchor(_price.rectTransform, 0.04f, 0.025f, 0.96f, 0.12f);

            _keyStatRoot = UiFactory.Rect("KeyStat", root);
            UiFactory.Anchor(_keyStatRoot, .575f, .842f, .98f, .975f);
            var keyIconRect = UiFactory.Rect("Icon", _keyStatRoot);
            UiFactory.Anchor(keyIconRect, 0.06f, 0.16f, 0.30f, 0.84f);
            _keyStatIcon = keyIconRect.gameObject.AddComponent<Image>();
            _keyStatIcon.preserveAspect = true;
            _keyStatIcon.color = new Color(0.72f, 0.66f, 0.49f, 0.95f);
            _keyStatIcon.raycastTarget = false;
            _keyStatText = UiFactory.TextLabel("Value", _keyStatRoot, font, string.Empty, 13f, TextAlignmentOptions.Center, new Color(0.84f, 0.81f, 0.68f));
            UiFactory.Anchor(_keyStatText.rectTransform, 0.28f, 0.05f, 0.96f, 0.95f);
            _keyStatText.enableWordWrapping = false;
            _keyStatText.enableAutoSizing = true;
            _keyStatText.fontSizeMin = 9f;
            _keyStatText.fontSizeMax = 13f;
            _keyStatRoot.gameObject.SetActive(false);

            _unavailableScrim = UiFactory.PanelRect("UnavailableScrim", root, new Color(0.005f, 0.007f, 0.007f, 0.60f));
            UiFactory.Stretch(_unavailableScrim);
            _unavailableScrim.GetComponent<Image>().raycastTarget = false;
            _unavailableScrim.gameObject.SetActive(false);

            _clickSurface = UiFactory.Rect("ClickSurface", root);
            UiFactory.Stretch(_clickSurface);
            var hitImage = _clickSurface.gameObject.AddComponent<Image>();
            hitImage.color = new Color(0f, 0f, 0f, 0f);
            hitImage.raycastTarget = true;
            UiFactory.BindClick(_clickSurface.gameObject, HandlePointerClick);
            UiFactory.BindHover(_clickSurface.gameObject, _surface.SetHovered);
            _clickSurface.gameObject.AddComponent<EFT.UI.ButtonFeedback>();

            _quickCart = UiFactory.Button("QuickCart", _clickSurface, font, string.Empty, () =>
            {
                if (_entry is { HasAvailableOffer: true } current)
                    _controller.QuickAdd(current, _root);
            }, Color.clear, 16f);
            var quick = _quickCart.transform.Cast<RectTransform>();
            quick.anchorMin = quick.anchorMax = quick.pivot = Vector2.right;
            quick.anchoredPosition = new Vector2(-10, 11);
            quick.sizeDelta = new Vector2(31, 31);
            _basketFrame = _quickCart.GetComponent<Image>();
            V3Surface.Frame(quick);
            if (InterfaceIconLoader.TryLoad(InterfaceIconLoader.Resolve("alternative-cart", string.Empty), out var basket))
            {
                var iconRect = UiFactory.Rect("BasketIcon", _quickCart.transform);
                UiFactory.Anchor(iconRect, .21f, .21f, .79f, .79f);
                var icon = iconRect.gameObject.AddComponent<Image>();
                icon.sprite = basket;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.color = UiFactory.Text;
                _quickCart.targetGraphic = icon;
            }
            else _quickCart.GetComponentInChildren<TextMeshProUGUI>().text = "+";

            _lockLabel = UiFactory.TextLabel("Access", _clickSurface, font, string.Empty, 13f,
                TextAlignmentOptions.BottomRight, new Color(0.90f, 0.71f, 0.43f));
            UiFactory.Anchor(_lockLabel.rectTransform, .61f, .047f, .965f, .14f);
            _lockLabel.enableAutoSizing = true;
            _lockLabel.fontSizeMin = 9;
            _lockLabel.fontSizeMax = 13;
            _lockLabel.enableWordWrapping = false;
            _lockLabel.rectTransform.offsetMax = new Vector2(-14f, 0f);
            var padlock = V3Surface.Padlock(_lockLabel.transform, _lockLabel.color);
            padlock.anchorMin = padlock.anchorMax = new Vector2(1f, 0f);
            padlock.pivot = Vector2.zero;
            padlock.sizeDelta = new Vector2(10f, 12f);
            padlock.anchoredPosition = new Vector2(4f, 2f);
            _lockLabel.enableAutoSizing = true;
            _lockLabel.fontSizeMin = 9f;
            _lockLabel.fontSizeMax = 13f;
            _lockLabel.maxVisibleLines = 1;
        }

        public void Bind(CatalogEntry? entry)
        {
            var generation = ++_bindGeneration;
            _entry = entry;
            _pendingWork = null;
            _workCanRun = null;
            _displayItem = null;
            _contextReady = false;
            _pendingContextPosition = null;
            _root.gameObject.SetActive(entry is not null);
            BrandHooks.Bind(_root, entry?.TemplateId, 0);
            ReleaseIcon();
            ResetRenderedIcon();
            _surface.SetHovered(false);
            _keyStatRoot.gameObject.SetActive(false);
            if (entry is null)
            {
                return;
            }

            SetAvailability(entry.HasAvailableOffer);
            _quickCart.gameObject.SetActive(entry.HasAvailableOffer);
            RefreshBadges();
            _lockLabel.gameObject.SetActive(!entry.HasAvailableOffer);
            if (!entry.HasAvailableOffer)
                _lockLabel.text = entry.RequiredLevel > 0
                    ? AlternativeLocale.Select($"С {entry.RequiredLevel} УР.", $"LVL {entry.RequiredLevel}")
                    : entry.RequiredLoyalty > 0
                        ? AlternativeLocale.Select($"ЛОЯЛ. {entry.RequiredLoyalty}", $"LL {entry.RequiredLoyalty}")
                        : AlternativeLocale.Select("ЗАКРЫТО", "LOCKED");
            _name.text = string.IsNullOrWhiteSpace(entry.ShortName) ? entry.Name : entry.ShortName;
            _price.text = entry.Barter
                ? AlternativeLocale.Text("ui-barter", "БАРТЕР")
                : AlternativeLocale.Text("ui-price-from", "от") + " " + UiFactory.FormatPrice(entry.Price, entry.Currency);
            _details.text = entry.CardSubtitle;
            ApplyItemLayout();
            if (!TryShowCachedIcon("hq-preview:offer:" + entry.CheapestOfferId + ":" + entry.TemplateId, generation)
                && !TryShowCachedIcon("hq-preview:template:" + entry.TemplateId, generation))
                BeginLoading();
            ScheduleWork(() => InitializeItem(entry, generation), generation);
        }

        private bool TryShowCachedIcon(string cacheKey, int generation)
        {
            if (cacheKey.StartsWith("hq-preview:template:", StringComparison.Ordinal)
                && !CompleteTemplatePreviews.Contains(cacheKey)) return false;
            if (!StableIconCache.TryGetValue(cacheKey, out var sprite) || sprite == null
                || !StableIconScales.TryGetValue(cacheKey, out var scale)) return false;
            PresentSprite(sprite, scale, generation, animate: false);
            return true;
        }

        private bool IsCurrent(int generation) => generation == _bindGeneration && _entry is not null && _root != null;

        private void ScheduleWork(Action work, int generation, float delay = 0f, Func<bool>? canRun = null)
        {
            if (!IsCurrent(generation)) return;
            _pendingWork = work;
            _workCanRun = canRun;
            _workReadyAt = Time.unscaledTime + delay;
        }

        public bool RunPendingWork()
        {
            if (_pendingWork is null || Time.unscaledTime < _workReadyAt || _workCanRun?.Invoke() == false) return false;
            var work = _pendingWork;
            _pendingWork = null;
            _workCanRun = null;
            work();
            return true;
        }

        private void InitializeItem(CatalogEntry entry, int generation)
        {
            if (!IsCurrent(generation)) return;
            try
            {
                var item = _controller.CreateDisplayItem(entry.TemplateId);
                _displayItem = item;
                ApplyKeyStat(entry, item);
                // A local handbook preset is already sufficient for virtually every
                // catalog card. Fetch an offer only when EFT produced an incomplete
                // weapon base; doing this for every CompoundItem flooded ragfair with
                // dozens of /find requests while scrolling.
                _contextReady = !NeedsOfferPreset(item) || !entry.HasAvailableOffer;
                if (!_contextReady)
                {
                    ScheduleWork(() => ResolveIncompleteWeapon(entry, item, generation), generation, 0.18f);
                }
                else
                {
                    ScheduleWork(() => ShowItemIcon(item, generation, resolvedCompound: false), generation);
                }
                OpenPendingContextMenu();
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning($"Unable to create catalog icon for {entry.TemplateId}: {exception.GetBaseException().Message}");
                _loading = false;
                _loadingLine.gameObject.SetActive(false);
            }
        }

        private static bool NeedsOfferPreset(Item item) =>
            item.TryCast<Weapon>() is Weapon weapon && weapon.MissingVitalParts.Any();

        private void ResolveIncompleteWeapon(CatalogEntry entry, Item fallback, int generation)
        {
            var boundTemplate = entry.TemplateId;
            var boundOffer = entry.CheapestOfferId;
            _controller.ResolveCatalogItem(entry, (resolvedItem, _) =>
            {
                if (generation != _bindGeneration
                    || _entry?.TemplateId != boundTemplate
                    || _entry.CheapestOfferId != boundOffer
                    || !string.Equals(resolvedItem.TemplateId, boundTemplate, StringComparison.Ordinal)) return;
                ScheduleWork(() =>
                {
                    _displayItem = resolvedItem;
                    ReleaseIcon();
                    ApplyKeyStat(entry, resolvedItem);
                    SetAvailability(entry.HasAvailableOffer);
                    ShowItemIcon(resolvedItem, generation);
                }, generation);
            }, () =>
            {
                if (generation == _bindGeneration && _entry?.TemplateId == boundTemplate)
                {
                    ScheduleWork(() =>
                    {
                        SetAvailability(entry.HasAvailableOffer);
                        ShowItemIcon(fallback, generation, resolvedCompound: false);
                    }, generation);
                }
            });
        }

        public void RefreshBadges()
        {
            if (_entry is null) return;
            _surface.SetVerticesDirty();
            var inCart = _controller.InCart(_entry.TemplateId, _entry.CheapestOfferId);
            _basketFrame.color = inCart ? Color.Lerp(V3Surface.Tile, V3Surface.Accent, .24f) : V3Surface.Tile;
            if (_quickCart.targetGraphic != _basketFrame)
                _quickCart.targetGraphic.color = inCart ? V3Surface.Accent : V3Surface.Soft;
        }

        private void ApplyItemLayout()
        {
            var hasSubtitle = !string.IsNullOrWhiteSpace(_entry?.CardSubtitle);
            var available = _entry!.HasAvailableOffer;
            var right = available ? .74f : .95f;
            UiFactory.Anchor(_price.rectTransform, .055f, .047f, available ? .74f : .61f, .14f);
            _price.enableAutoSizing = true;
            _price.fontSizeMin = 10;
            _price.fontSizeMax = 14;
            _price.maxVisibleLines = 1;
            _price.fontStyle = FontStyles.Bold;
            _details.gameObject.SetActive(hasSubtitle);
            _details.alignment = TextAlignmentOptions.BottomLeft;
            if (hasSubtitle) UiFactory.Anchor(_details.rectTransform, .055f, .135f, right, .21f);
            UiFactory.Anchor(_name.rectTransform, .055f, hasSubtitle ? .205f : .14f, right, hasSubtitle ? .30f : .235f);
            UiFactory.Anchor(_iconHolder, .035f, hasSubtitle ? .31f : .245f, .965f, .805f);
            _name.alignment = TextAlignmentOptions.BottomLeft;
            _name.enableWordWrapping = false;
            _name.fontStyle = FontStyles.Bold;
            _name.enableAutoSizing = true;
            _name.fontSizeMin = 12;
            _name.fontSizeMax = 16;
        }

        private void ApplyKeyStat(CatalogEntry entry, Item item)
        {
            double? value;
            string text;
            EItemAttributeId attribute;
            if (_host._sortMetric == CatalogSortMetric.Price)
            {
                CatalogKeyStat.Resolve(entry, item);
                value = entry.KeyStatValue;
                text = entry.KeyStatText;
                attribute = entry.KeyStatAttribute;
            }
            else
            {
                value = CatalogDynamicSort.Resolve(entry, _controller, _host._sortMetric);
                text = FormatSortBadge(_host._sortMetric, value, item);
                attribute = _host._sortAttribute;
            }

            if (!value.HasValue || attribute == EItemAttributeId.Undefined)
            {
                _keyStatRoot.gameObject.SetActive(false);
                return;
            }

            _keyStatText.text = text;
            _keyStatIcon.sprite = EFTHardSettings.Instance.StaticIcons.GetAttributeIcon(Il2CppInterop.Runtime.IL2CPP.BoxValue(attribute)!.Cast<Il2CppSystem.Enum>());
            _keyStatIcon.gameObject.SetActive(_keyStatIcon.sprite is not null);
            _keyStatRoot.gameObject.SetActive(true);
        }

        private static string FormatSortBadge(CatalogSortMetric metric, double? value, Item item)
        {
            if (!value.HasValue) return string.Empty;
            return metric switch
            {
                CatalogSortMetric.MagazineCapacity or CatalogSortMetric.ArmorClass or
                    CatalogSortMetric.Penetration or CatalogSortMetric.Damage or
                    CatalogSortMetric.FireRate or CatalogSortMetric.SightingRange or
                    CatalogSortMetric.ContainerCapacity => Math.Round(value.Value).ToString("0"),
                CatalogSortMetric.InitialSpeed => item.TryCast<Mod>() is Mod
                    ? $"{value.Value:+0.##;-0.##;0}%"
                    : $"{value.Value:0} {AlternativeLocale.Select("м/с", "m/s")}",
                CatalogSortMetric.ArmorDamage => $"{value.Value:0}%",
                CatalogSortMetric.Energy or CatalogSortMetric.Hydration => $"{value.Value:+0;-0;0}",
                CatalogSortMetric.Ergonomics or CatalogSortMetric.Recoil or
                    CatalogSortMetric.Accuracy or CatalogSortMetric.LoadUnloadSpeed or
                    CatalogSortMetric.CheckSpeed or CatalogSortMetric.MovementPenalty or
                    CatalogSortMetric.TurnPenalty or CatalogSortMetric.ErgonomicsPenalty =>
                    value.Value.ToString("+0.##;-0.##;0"),
                _ => value.Value.ToString("0.##"),
            };
        }

        private void ShowItemIcon(Item item, int generation, bool resolvedCompound = true)
        {
            if (_entry is null || !string.Equals(item.TemplateId, _entry.TemplateId, StringComparison.Ordinal))
            {
                Plugin.Log.LogWarning($"Rejected mismatched catalog icon {item.TemplateId} for {_entry?.TemplateId ?? "<empty>"}.");
                return;
            }

            _displayItem = item;
            _contextReady = true;
            OpenPendingContextMenu();
            var cacheKey = GetIconCacheKey(_entry, item, resolvedCompound);
            StableIconScales[cacheKey] = GetDisplayScale(item);
            if (cacheKey.StartsWith("hq-preview:template:", StringComparison.Ordinal) && !NeedsOfferPreset(item))
                CompleteTemplatePreviews.Add(cacheKey);
            if (StableIconCache.TryGetValue(cacheKey, out var cached) && cached != null)
            {
                PresentSprite(cached, item, generation, animate: false);
                return;
            }
            LoadStableIconAsync(item, cacheKey, generation);
        }

        private async void LoadStableIconAsync(Item item, string cacheKey, int generation)
        {
            try
            {
                var cached = await PersistentSpriteCache.LoadAsync(cacheKey);
                if (cached != null)
                {
                    StableIconCache[cacheKey] = cached;
                    ScheduleWork(() => PresentSprite(cached, item, generation, animate: false), generation);
                    return;
                }
                ScheduleWork(() => RenderStableIconAsync(item, cacheKey, generation), generation);
            }
            catch (Exception exception)
            {
                Plugin.Log.LogDebug($"Cached catalog icon unavailable for {item.TemplateId}: {exception.GetBaseException().Message}");
                ScheduleWork(() => RenderStableIconAsync(item, cacheKey, generation), generation);
            }
        }

        private async void RenderStableIconAsync(Item item, string cacheKey, int generation)
        {
            if (!IsCurrent(generation)) return;
            if (StableIconCache.TryGetValue(cacheKey, out var cached) && cached != null)
            {
                PresentSprite(cached, item, generation, animate: false);
                return;
            }
            var ownsRequest = false;
            var renderStarted = false;
            Task<Sprite>? request = null;
            try
            {
                if (!StableIconRequests.TryGetValue(cacheKey, out request))
                {
                    if (_activeSpriteRenders >= ConcurrentSpriteRenders)
                    {
                        ScheduleWork(() => RenderStableIconAsync(item, cacheKey, generation), generation,
                            canRun: () => _activeSpriteRenders < ConcurrentSpriteRenders
                                || StableIconRequests.ContainsKey(cacheKey) || StableIconCache.ContainsKey(cacheKey));
                        return;
                    }
                    // Reserve the shared request before the scheduler starts the
                    // native camera. Recycled cards can cancel a queued start;
                    // at most two already-started renders can finish afterward.
                    request = PreviewWorkScheduler.StartAsync(
                        () =>
                        {
                            renderStarted = true;
                            return ItemViewFactory.GetItemSpriteAsync(item, GetRenderScaleFactor(item)).AsManaged();
                        },
                        () => IsCurrent(generation) && _host.isActiveAndEnabled && !_host._preparing);
                    StableIconRequests[cacheKey] = request;
                    _activeSpriteRenders++;
                    ownsRequest = true;
                }
                var sprite = await request;
                if (sprite == null)
                {
                    if (ownsRequest && renderStarted)
                    {
                        ScheduleWork(() => ShowFallback(generation), generation);
                        return;
                    }
                    // A shared request may have belonged to a recycled card.
                    // A current card can retry without retaining an empty icon.
                    ScheduleWork(() => RenderStableIconAsync(item, cacheKey, generation), generation, 0.05f);
                    return;
                }

                if (ownsRequest)
                {
                    StableIconCache[cacheKey] = sprite;
                    if (cacheKey.StartsWith("hq-preview:template:", StringComparison.Ordinal))
                        PersistentSpriteCache.Save(cacheKey, sprite);
                }
                ScheduleWork(() => PresentSprite(sprite, item, generation, animate: true), generation);
            }
            catch (Exception exception)
            {
                Plugin.Log.LogDebug($"Stable catalog icon unavailable for {item.TemplateId}: {exception.GetBaseException().Message}");
                ScheduleWork(() => ShowFallback(generation), generation);
            }
            finally
            {
                if (ownsRequest)
                {
                    if (StableIconRequests.TryGetValue(cacheKey, out var active) && ReferenceEquals(active, request))
                        StableIconRequests.Remove(cacheKey);
                    _activeSpriteRenders--;
                }
            }
        }

        private void PresentSprite(Sprite sprite, Item item, int generation, bool animate)
            => PresentSprite(sprite, GetDisplayScale(item), generation, animate);

        private static float GetDisplayScale(Item item) =>
            item.TryCast<Weapon>() != null ? 1.035f : item.TryCast<Ammo>() != null ? 0.96f : 0.98f;

        private void PresentSprite(Sprite sprite, float scale, int generation, bool animate)
        {
            if (!IsCurrent(generation)) return;
            _loading = false;
            _loadingLine.gameObject.SetActive(false);
            if (sprite.texture is not null)
            {
                sprite.texture.filterMode = FilterMode.Bilinear;
            }
            _renderImage.sprite = sprite;
            // Keep the cached sprite neutral. Examination belongs to this binding.
            _renderImage.color = _controller.IsCatalogItemExamined(_entry!.TemplateId)
                ? Color.white : Color.black;
            _renderImage.gameObject.SetActive(true);
            _renderImage.rectTransform.localScale = new Vector3(scale, scale, 1f);
            if (!animate)
            {
                _fading = false;
                _renderGroup.alpha = 1f;
                return;
            }
            _renderGroup.alpha = 0f;
            _fading = true;
            _fadeStarted = Time.unscaledTime;
        }

        public void TickVisuals(float pulse)
        {
            if (_entry is null) return;
            if (_loading)
                _loadingLine.color = new Color(0.66f, 0.55f, 0.28f, pulse);
            if (_fading)
            {
                var t = Mathf.Clamp01((Time.unscaledTime - _fadeStarted) / 0.14f);
                _renderGroup.alpha = 1f - (1f - t) * (1f - t);
                if (t >= 1f) _fading = false;
            }
        }

        private void BeginLoading()
        {
            _loading = true;
            _renderGroup.alpha = 0f;
            _loadingLine.gameObject.SetActive(true);
        }

        private void ShowFallback(int generation)
        {
            if (!IsCurrent(generation)) return;
            try
            {
                var fallback = ResourcesCache.Pop<Sprite>("What");
                if (fallback is not null && _entry is not null)
                {
                    if (_displayItem is not null) PresentSprite(fallback, _displayItem, generation, true);
                    return;
                }
            }
            catch (Exception exception)
            {
                Plugin.Log.LogDebug($"Catalog fallback icon unavailable: {exception.GetBaseException().Message}");
            }
            _loading = false;
            _loadingLine.gameObject.SetActive(false);
        }

        private static string GetIconCacheKey(CatalogEntry entry, Item? item, bool resolvedCompound)
        {
            return resolvedCompound && item?.TryCast<CompoundItem>() is CompoundItem && !string.IsNullOrWhiteSpace(entry.CheapestOfferId)
                ? $"hq-preview:offer:{entry.CheapestOfferId}:{entry.TemplateId}"
                : $"hq-preview:template:{entry.TemplateId}";
        }

        private static int GetRenderScaleFactor(Item item)
        {
            if (item.TryCast<Weapon>() is not Weapon)
            {
                return 2;
            }

            // A pistol is commonly only 2x1 inventory cells (127x64 pixels at
            // native 1x), while its catalog card is much larger. Render compact
            // presets at 2x; full-length rifles already have enough source pixels
            // and stay at 1x to avoid a large texture-memory penalty.
            var cells = item.CalculateCellSize();
            return cells.X <= 4 ? 2 : 1;
        }

        public void SetColumn(int column, int columns)
        {
            _root.anchorMin = new Vector2(column / (float)columns, 0f);
            _root.anchorMax = new Vector2((column + 1f) / columns, 1f);
            _root.offsetMin = new Vector2(Gap * 0.5f, Gap * 0.5f);
            _root.offsetMax = new Vector2(-Gap * 0.5f, -Gap * 0.5f);
        }

        private void ResetRenderedIcon()
        {
            _loading = false;
            _fading = false;
            _renderImage.sprite = null;
            _renderGroup.alpha = 0f;
            _loadingLine.gameObject.SetActive(false);
        }

        private void SetAvailability(bool available)
        {
            _surface.SetAvailable(available);
            _name.color = available ? UiFactory.Text : new Color(0.52f, 0.54f, 0.54f, 1f);
            _price.color = available
                ? V3Surface.Gold
                : new Color(0.48f, 0.50f, 0.50f, 1f);
            _keyStatText.color = available
                ? V3Surface.Soft
                : new Color(0.50f, 0.52f, 0.52f, 1f);
            _keyStatIcon.color = available
                ? V3Surface.Soft
                : new Color(0.48f, 0.50f, 0.50f, 0.95f);
            _unavailableScrim.gameObject.SetActive(!available);
            _unavailableScrim.SetAsLastSibling();
            _clickSurface.SetAsLastSibling();
        }

        private void HandlePointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                if (_entry is not null) _onSelected(_entry);
                return;
            }

            if (eventData.button == PointerEventData.InputButton.Right && _entry is not null)
            {
                _pendingContextPosition = eventData.position;
                _pendingContextDoubleClick = eventData.clickCount > 1;
                OpenPendingContextMenu();
                return;
            }

            if (eventData.button == PointerEventData.InputButton.Middle && _entry is not null)
            {
                var entry = _entry;
                if (_controller.IsCatalogItemExamined(entry.TemplateId)) return;
                var generation = _bindGeneration;
                _controller.ExamineCatalogItem(entry, success =>
                {
                    if (!success || generation != _bindGeneration || _entry?.TemplateId != entry.TemplateId) return;
                    _renderImage.color = Color.white;
                });
            }
        }

        private void OpenPendingContextMenu()
        {
            if (!_pendingContextPosition.HasValue || _displayItem is null || !_contextReady) return;
            var position = _pendingContextPosition.Value;
            _pendingContextPosition = null;
            try
            {
                if (_icon is null)
                {
                    // The hidden native view is needed only for EFT's context
                    // actions. Scrolling cached cards should not run its Show()
                    // path or ask its own renderer for a second, invisible icon.
                    _icon = ItemViewFactory.CreateFromPool<RagfairOfferItemView>("ragfair_offer_layout");
                    if (_icon is null) return;
                    _icon.Show(null, _displayItem, ItemRotation.Horizontal, expanded: true,
                        _controller.InventoryController, _controller.InventoryController,
                        _controller.ItemUiContext, _controller.InsuranceCompany);
                    _icon.transform.SetParent(_iconHolder, false);
                    UiFactory.Stretch(_icon.transform.Cast<RectTransform>());
                    _icon.gameObject.SetActive(true);
                    _icon.MainImage.color = new Color(1f, 1f, 1f, 0f);
                    _icon.ColorPanel.color = Color.clear;
                    _renderImage.transform.SetAsLastSibling();
                    _loadingLine.transform.SetAsLastSibling();
                    _clickSurface.SetAsLastSibling();
                }
                _icon.OnClick(PointerEventData.InputButton.Right, position, _pendingContextDoubleClick);
            }
            catch (Exception exception)
            {
                ReleaseIcon();
                Plugin.Log.LogWarning($"Unable to open catalog context menu: {exception.GetBaseException().Message}");
            }
        }

        public void Dispose()
        {
            _bindGeneration++;
            _pendingWork = null;
            _workCanRun = null;
            _entry = null;
            _displayItem = null;
            ReleaseIcon();
        }

        public void CancelContextRequest() => _pendingContextPosition = null;

        private void ReleaseIcon()
        {
            if (_icon is null)
            {
                return;
            }

            _icon.Kill();
            _icon = null;
        }
    }
}
