using SPTushonka.Reflection.Il2Cpp;
using System;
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
using static FleaUI.Client.AlternativeLocale;

namespace FleaUI.Client;

internal sealed class BuildCartView
{
    private static readonly Dictionary<string, Sprite> CartSpriteCache = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Task<Sprite>> CartSpriteRequests = new(StringComparer.Ordinal);
    private readonly FleaUIController _controller;
    private readonly TMP_FontAsset _font;
    private readonly RectTransform _root;
    private readonly TextMeshProUGUI _title;
    private readonly RectTransform _lines;
    private readonly RectTransform _summary, _page, _body, _filters, _suggestions, _aside, _summaryViewport, _foot;
    private float _listHeight = 629;
    private readonly TMP_Text _back;
    private readonly ScrollRect _scroll;
    private readonly RawImage _brass, _canvas;
    private readonly Image _all;
    private readonly List<Graphic> _accented = new();
    private IReadOnlyList<CatalogEntry> _catalog = Array.Empty<CatalogEntry>();
    private readonly TextMeshProUGUI _total;
    private readonly Button _purchase;
    private readonly Button _clear;
    private readonly Action _onBack;
    private readonly HashSet<string> _selectedKeys = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Button> _currencyButtons = new(StringComparer.Ordinal);
    private PurchasePlan? _plan;
    private string _cartName = string.Empty;
    private bool _isBuildCart;
    private int _iconGeneration;

    public BuildCartView(RectTransform root, FleaUIController controller, TMP_FontAsset font, Action onBack)
    {
        _root = root;
        _controller = controller;
        _font = font;
        _onBack = onBack;

        _canvas = FinishPanel(root, Finish.Canvas);
        _canvas.color = Surface;
        _page = PageLayout(root);
        _title = Label(_page, font, "", 42, 12, 976, 57, 32, Ink, true);
        _clear = UiFactory.Button("Clear", _page, font, Select("Очистить", "Clear"), ClearCart, Tile, 15);
        Place(_clear.transform.Cast<RectTransform>(), 1463, 24, 95, 35);
        _filters = Box(_page, "PaymentFilters", 1110, 24, 344, 35);
        CreateCurrencyButton(_filters, Select("Все", "All"), "", 0, .16f);
        CreateCurrencyButton(_filters, "₽", UiFactory.Rubles, .18f, .29f);
        CreateCurrencyButton(_filters, "$", UiFactory.Dollars, .31f, .42f);
        CreateCurrencyButton(_filters, "€", UiFactory.Euros, .44f, .55f);
        CreateCurrencyButton(_filters, "GP", UiFactory.GpCoins, .57f, .71f);
        CreateCurrencyButton(_filters, Select("Обмен", "Trade"), UiFactory.Barter, .73f, 1);
        _body = Box(_page, "CartBody", 42, 88, 1040, 654);
        Paint(_body, PanelTone(.09f));
        Frame(_body);
        Fill(_body, 0, 0, 1040, 53, Tile);
        _all = CreateMark(_body, 16, ToggleAll);
        Label(_body, font, Select("Предмет и продавец", "Item and seller"), 59, 0, 470, 53, 14, Soft);
        Label(_body, font, Select("За штуку", "Unit price"), 580, 0, 123, 53, 14, Soft);
        Label(_body, font, Select("Количество", "Quantity"), 711, 0, 138, 53, 14, Soft);
        Label(_body, font, Select("Сумма", "Amount"), 861, 0, 136, 53, 14, Soft);
        Fill(_body, 0, 52, 1040, 1, Line);
        var list = ListArea(_body, 0, 53, 1040, 601);
        _lines = list.content;
        _scroll = list.scroll;
        _scroll.GetComponent<SmoothWheelScroll>().Step = 100;
        _suggestions = Box(_page, "More", 42, 500, 1040, 190);

        var aside = _aside = Box(_page, "CartSummary", 1102, 88, 456, 654);
        Paint(aside, PanelTone(.11f));
        Frame(aside);
        Fill(aside, 0, 0, 456, 61, Tile);
        Label(aside, font, Select("ПОКУПКА", "PURCHASE"), 23, 0, 403, 61, 18, Ink, true);
        Fill(aside, 0, 60, 456, 1, Line);
        var summaryList = ListArea(aside, 23, 72, 416, 412);
        _summary = summaryList.content;
        _summaryViewport = summaryList.scroll.GetComponent<RectTransform>();
        _foot = Box(aside, "CartCheckout", 0, 494, 456, 188);
        Paint(_foot, PanelTone(.075f));
        Fill(_foot, 0, 0, 456, 1, Line);
        Label(_foot, font, Select("Итого", "Total"), 23, 2, 83, 56, 16, Ink, true);
        _total = Label(_foot, font, "", 106, 2, 327, 56, 24, Gold, true, TextAlignmentOptions.MidlineRight);
        _total.enableAutoSizing = true;
        _total.fontSizeMin = 13;
        _total.fontSizeMax = 24;
        _total.enableWordWrapping = true;
        _purchase = UiFactory.Button("Purchase", _foot, font, "", Purchase, Tile, 16);
        var purchaseRect = _purchase.transform.Cast<RectTransform>();
        Place(purchaseRect, 23, 61, 410, 47);
        _brass = FinishPanel(purchaseRect, Finish.Brass);
        _brass.transform.SetAsFirstSibling();
        _purchase.targetGraphic = _brass;
        _purchase.GetComponentInChildren<TMP_Text>().fontStyle = FontStyles.Bold;
        var back = UiFactory.Button("Back", _foot, font, "", onBack, Tile, 15);
        Place(back.transform.Cast<RectTransform>(), 23, 120, 410, 47);
        Frame(back.transform.Cast<RectTransform>());
        _back = back.GetComponentInChildren<TMP_Text>();
    }

    internal void Resize()
    {
        FitPage(_page);
        var spare = SpareSpace(_page);
        _listHeight = 629 + spare.y;
        float y = 88 - spare.y / 2;
        Place(_body, 42, y, 1040, 53 + _listHeight);
        Place(_scroll.GetComponent<RectTransform>(), 0, 53, 1040, _listHeight);
        Place(_aside, 1102, y, 456, 682 + spare.y);
        Place(_summaryViewport, 23, 72, 416, 412 + spare.y);
        Place(_foot, 0, 494 + spare.y, 456, 188);
        _title.rectTransform.anchoredPosition = new Vector2(42, -12 + spare.y / 2);
        _filters.anchoredPosition = new Vector2(_filters.anchoredPosition.x, -24 + spare.y / 2);
        _clear.GetComponent<RectTransform>().anchoredPosition = new Vector2(1463, -24 + spare.y / 2);
        if (_suggestions.gameObject.activeSelf && _plan != null) SetListHeight(_lines.sizeDelta.y);
    }

    internal void RefreshTheme()
    {
        _canvas.color = Surface;
        _aside.GetComponent<Image>().color = PanelTone(.11f);
        _body.GetComponent<Image>().color = PanelTone(.09f);
        _foot.GetComponent<Image>().color = PanelTone(.075f);
        if (_plan == null) return;
        RefreshCurrencyButtons(_plan.CurrencyFilter);
        foreach (var graphic in _accented)
            if (graphic != null) graphic.color = Accent;
    }

    public void Show(string name, PurchasePlan plan, bool buildCart, IReadOnlyList<CatalogEntry> catalog)
    {
        Resize();
        if (_plan == null || _isBuildCart != buildCart || name != _cartName)
        {
            _plan = null;
            _lines.anchoredPosition = _summary.anchoredPosition = Vector2.zero;
        }
        _catalog = catalog;
        var incoming = plan.Requests.Select(request => request.Key).ToHashSet(StringComparer.Ordinal);
        var previous = _plan?.Requests.Select(request => request.Key).ToHashSet(StringComparer.Ordinal);
        if (previous is null)
        {
            _selectedKeys.Clear();
            foreach (var key in incoming) _selectedKeys.Add(key);
        }
        else
        {
            // Keep explicit unchecked choices when the cart is refreshed. Remove
            // lines that were bought/deleted, and select only genuinely new lines.
            _selectedKeys.RemoveWhere(key => !incoming.Contains(key));
            foreach (var key in incoming.Where(key => !previous.Contains(key))) _selectedKeys.Add(key);
        }

        _plan = plan;
        _cartName = name;
        _isBuildCart = buildCart;
        RefreshCurrencyButtons(plan.CurrencyFilter);
        _title.text = buildCart ? Select("Сборка", "Build") + " · " + name : Select("Корзина", "Cart");
        _back.text = buildCart ? Select("‹   К РЕДАКТОРУ ОРУЖИЯ", "‹   BACK TO WEAPON BUILD")
            : Select("‹   НАЗАД", "‹   BACK");
        Place(_filters, buildCart ? 1214 : 1110, 24 - SpareSpace(_page).y / 2, 344, 35);
        _clear.gameObject.SetActive(!buildCart);
        RefreshSummary();
        _root.gameObject.SetActive(true);
    }

    private static void ClearChildren(RectTransform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; --i)
        {
            var obj = parent.GetChild(i).gameObject;
            obj.SetActive(false);
            UnityEngine.Object.Destroy(obj);
        }
    }

    private Image CreateMark(RectTransform parent, int y, Action onClick)
    {
        var box = Box(parent, "Check", 20, y, 21, 21);
        var bg = Paint(box, Tile);
        Click(bg, onClick);
        Frame(box);
        Label(box, _font, "✓", 0, 0, 21, 21, 17, Rgb(0x102124), true, TextAlignmentOptions.Center);
        return bg;
    }

    private void Mark(Image bg, bool selected)
    {
        bg.color = selected ? Accent : Tile;
        bg.GetComponentInChildren<TMP_Text>(true).enabled = selected;
        if (selected) _accented.Add(bg);
    }

    private void ToggleAll()
    {
        if (_plan == null) return;
        if (_selectedKeys.Count == _plan.Requests.Count) _selectedKeys.Clear();
        else foreach (var request in _plan.Requests) _selectedKeys.Add(request.Key);
        RefreshSummary();
    }

    private void RebuildLines(IReadOnlyList<PurchasePlanLine> lines)
    {
        ReleaseIcons();
        ClearChildren(_lines);
        _accented.Clear();
        Mark(_all, lines.Count > 0 && _selectedKeys.Count == lines.Count);
        int y = 0;
        foreach (var line in lines)
        {
            var key = line.Request.Key;
            var row = Box(_lines, "CartLine", 0, y, 1033, 100);
            bool selected = _selectedKeys.Contains(key);
            var mark = CreateMark(row, 39, () =>
            {
                if (!_selectedKeys.Add(key)) _selectedKeys.Remove(key);
                RefreshSummary();
            });
            Mark(mark, selected);
            CreateItemIcon(row, line);
            var name = Label(row, _font, line.Request.Name, 176, 9, 386, 47, 16, selected ? Ink : Soft, true);
            name.enableWordWrapping = true;
            name.maxVisibleLines = 2;
            Label(row, _font, BuildSellerText(line), 176, 54, 390, 25, 13,
                line.Fulfilled == line.Request.Quantity ? Soft : Rust);
            var unit = line.Picks.Count == 1 && UiFactory.TryGetOfferMoney(line.Picks.Keys.First(), out var price, out var currency)
                ? UiFactory.FormatPrice(price, currency)
                : line.DisplayedBarterRequirements.Count > 0 ? Select("Бартер", "Barter")
                : line.Picks.Count > 1 ? Select("Разные цены", "Multiple prices") : "—";
            Label(row, _font, unit, 580, 0, 121, 100, 14, Soft);
            CreateQuantityControls(row, line, !_isBuildCart);
            var total = Label(row, _font, BuildLinePriceText(line), 861, 3, 121, 94, 15,
                line.Failure == PurchasePlanFailure.None ? Ink : Rust, true);
            total.enableWordWrapping = true;
            total.enableAutoSizing = true;
            total.fontSizeMin = 10;
            total.fontSizeMax = 15;
            int extra = Requirements(row, line.DisplayedBarterRequirements, 59, 88, 4);
            Fill(row, 0, 99 + extra, 1033, 1, Line);
            y += 100 + extra;
        }
        _lines.sizeDelta = new Vector2(0, y);
        ShowSuggestions(lines, y);
    }

    private void SetListHeight(float viewport)
    {
        _body.sizeDelta = new Vector2(1040, 53 + viewport);
        _scroll.GetComponent<RectTransform>().sizeDelta = new Vector2(1040, viewport);
        Place(_suggestions, 42, 151 + viewport - SpareSpace(_page).y / 2, 1040, 190);
    }

    private void ShowSuggestions(IReadOnlyList<PurchasePlanLine> lines, int y)
    {
        ClearChildren(_suggestions);
        var space = !_isBuildCart && y <= 400 && _catalog.Count > 0;
        var candidates = space ? _catalog.Where(c => c.HasAvailableOffer &&
            !lines.Any(l => l.Request.TemplateId == c.TemplateId)).Take(3).ToArray() : Array.Empty<CatalogEntry>();
        _suggestions.gameObject.SetActive(candidates.Length > 0);
        float viewport = candidates.Length == 0 ? _listHeight : y;
        SetListHeight(viewport);
        _lines.anchoredPosition = new Vector2(0, Mathf.Clamp(_lines.anchoredPosition.y, 0, Mathf.Max(0, y - viewport)));
        if (candidates.Length == 0) return;
        Label(_suggestions, _font, Select("Ещё в каталоге", "More from the catalog"), 0, 0, 500, 47, 18, Ink, true);
        for (int i = 0; i < candidates.Length; i++)
        {
            var entry = candidates[i];
            var tile = Box(_suggestions, "Related", i * 350, 49, 340, 131);
            Click(Paint(tile, Tile), () => _controller.OpenSelectedAsync(entry).HandleExceptions());
            Frame(tile);
            var image = Fill(tile, 12, 6, 70, 65, Color.white);
            image.enabled = false;
            image.preserveAspect = true;
            SuggestionImage(entry, image, _iconGeneration).HandleExceptions();
            Label(tile, _font, string.IsNullOrEmpty(entry.ShortName) ? entry.Name : entry.ShortName, 89, 11, 236, 27, 16, Ink, true);
            Label(tile, _font, entry.Barter ? Select("Обмен", "Trade") : UiFactory.FormatPrice(entry.Price, entry.Currency),
                89, 39, 236, 25, 14, Soft);
            var add = Box(tile, "Add", 12, 84, 316, 34);
            Frame(add);
            Click(Paint(add, Dark), () => _controller.QuickAdd(entry, tile));
            Label(add, _font, Select("+  В корзину", "+  Add to cart"), 0, 0, 316, 34, 15, Ink, false, TextAlignmentOptions.Center);
        }
    }

    private async Task SuggestionImage(CatalogEntry entry, Image image, int generation)
    {
        bool Live() => generation == _iconGeneration && image != null;
        var sprite = await VirtualCatalogGrid.TemplatePreviewAsync(_controller, entry, Live);
        if (!Live() || sprite == null) return;
        image.sprite = sprite;
        image.color = _controller.IsCatalogItemExamined(entry.TemplateId) ? Color.white : Color.black;
        image.enabled = true;
    }

    private void CreateQuantityControls(RectTransform row, PurchasePlanLine line, bool isSessionCart)
    {
        var request = line.Request;
        var offer = line.Picks.Keys.FirstOrDefault();
        var exactOffer = !string.IsNullOrWhiteSpace(request.PreferredOfferId);
        // Template rows may be fulfilled by several sellers. Do not use the first
        // picked offer as a global stock cap; the refreshed plan will find the next
        // offer or disable further increments when supply is exhausted.
        var maximum = exactOffer && offer is not null
            ? Math.Max(1, FleaUIController.PurchaseLimit(offer))
            : request.Quantity + 1;
        var fixedStack = exactOffer && offer is not null && FleaUIController.IsIndivisibleOffer(offer);

        var minus = UiFactory.Button("QuantityMinus", row, _font, "−", () => ChangeQuantity(request, request.Quantity - 1), UiFactory.PanelAlt, 18f);
        Place(minus.transform.Cast<RectTransform>(), 711, 30, 40, 40);
        minus.interactable = !fixedStack && request.Quantity > 1;

        var quantity = UiFactory.TextLabel("Quantity", row, _font, request.Quantity.ToString(), 15f,
            TextAlignmentOptions.Center, UiFactory.Text);
        Place(quantity.rectTransform, 751, 30, 56, 40);

        var plus = UiFactory.Button("QuantityPlus", row, _font, "+", () => ChangeQuantity(request, request.Quantity + 1), UiFactory.PanelAlt, 16f);
        Place(plus.transform.Cast<RectTransform>(), 807, 30, 40, 40);
        plus.interactable = !fixedStack && line.Fulfilled == request.Quantity && request.Quantity < maximum;

        if (isSessionCart)
        {
            var remove = UiFactory.Button("Remove", row, _font, "×", () => RemoveLine(request),
                new Color(0.16f, 0.09f, 0.075f, 1f), 18f);
            Place(remove.transform.Cast<RectTransform>(), 987, 30, 36, 40);
        }
    }

    private void ChangeQuantity(CartRequest request, int quantity)
    {
        if (quantity < 1) return;
        if (!_isBuildCart)
        {
            _controller.UpdateSessionCartLine(request, quantity);
            _controller.RefreshSessionCartAsync().HandleExceptions();
            return;
        }

        _controller.UpdateBuildCartQuantity(request, quantity);
    }

    private void RemoveLine(CartRequest request)
    {
        _selectedKeys.Remove(request.Key);
        _controller.RemoveSessionCartLine(request);
        _controller.RefreshSessionCartAsync().HandleExceptions();
    }

    private void CreateItemIcon(RectTransform row, PurchasePlanLine line)
    {
        var holder = UiFactory.Rect("Icon", row);
        Place(holder, 57, 8, 105, 84);
        Click(Paint(holder, Color.clear), () => _controller.OpenTemplateAsync(line.Request.TemplateId).HandleExceptions());
        holder.gameObject.AddComponent<RectMask2D>();
        try
        {
            var item = line.Picks.Keys.FirstOrDefault()?.Item
                ?? _controller.CreateDisplayItem(line.Request.TemplateId);
            var imageRect = UiFactory.Rect("FittedItem", holder);
            UiFactory.Stretch(imageRect);
            var image = imageRect.gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = false;
            var cacheKey = item.TryCast<CompoundItem>() is CompoundItem
                ? $"cart-offer:{item.Id}:{item.TemplateId}"
                : $"cart-template:{item.TemplateId}";
            RenderFittedIconAsync(item, image, cacheKey, _iconGeneration).HandleExceptions();
        }
        catch (Exception exception)
        {
            Plugin.Log.LogWarning($"Unable to create cart icon for {line.Request.TemplateId}: {exception.GetBaseException().Message}");
        }
    }

    private int Requirements(RectTransform parent, IReadOnlyList<BarterRequirementDisplay> requirements, int x, int y, int columns)
    {
        for (int i = 0; i < requirements.Count; i++)
        {
            var r = requirements[i];
            var tile = Box(parent, "Requirement", x + i % columns * 203, y + i / columns * 46, 197, 40);
            Frame(tile);
            Click(Paint(tile, Dark), () => _controller.OpenTemplateAsync(r.TemplateId).HandleExceptions());
            string title = r.TemplateId;
            try
            {
                var item = _controller.GetCatalogStatsItem(r.TemplateId);
                title = item.ShortName.Localized();
                var image = Fill(tile, 4, 3, 35, 34, Color.white);
                image.enabled = false;
                image.preserveAspect = true;
                RenderFittedIconAsync(item, image, "cart-requirement:" + r.TemplateId, _iconGeneration).HandleExceptions();
            }
            catch (Exception ex) { Plugin.Log.LogDebug($"Cart requirement {r.TemplateId}: {ex.Message}"); }
            Label(tile, _font, title, 44, 0, 83, 40, 13, Ink);
            var count = Label(tile, _font, $"{r.Available} / {r.Required}", 129, 0, 62, 40, 14,
                r.Satisfied ? Accent : Rust, true, TextAlignmentOptions.MidlineRight);
            count.enableAutoSizing = true;
            count.fontSizeMin = 10;
            count.fontSizeMax = 14;
            if (r.Satisfied) _accented.Add(count);
        }
        return 46 * ((requirements.Count + columns - 1) / columns);
    }

    private async Task RenderFittedIconAsync(Item item, Image image, string cacheKey, int generation)
    {
        try
        {
            if (!CartSpriteCache.TryGetValue(cacheKey, out var sprite) || sprite == null)
            {
                sprite = item.TryCast<CompoundItem>() is not CompoundItem ? await PersistentSpriteCache.LoadAsync(cacheKey) : null;
                if (sprite != null)
                {
                    CartSpriteCache[cacheKey] = sprite;
                }
                else
                {
                    if (image == null || generation != _iconGeneration) return;
                    if (!CartSpriteRequests.TryGetValue(cacheKey, out var request))
                    {
                        request = PreviewWorkScheduler.StartAsync(() => ItemViewFactory.GetItemSpriteAsync(item, 1).AsManaged());
                        CartSpriteRequests[cacheKey] = request;
                    }
                    sprite = await request;
                    CartSpriteRequests.Remove(cacheKey);
                    if (sprite != null)
                    {
                        CartSpriteCache[cacheKey] = sprite;
                        if (item.TryCast<CompoundItem>() is not CompoundItem) PersistentSpriteCache.Save(cacheKey, sprite);
                    }
                }
            }

            if (sprite == null || image == null || generation != _iconGeneration) return;
            if (sprite.texture != null) sprite.texture.filterMode = FilterMode.Bilinear;
            image.sprite = sprite;
            image.color = _controller.IsCatalogItemExamined(item.TemplateId) ? Color.white : Color.black;
            image.enabled = true;
        }
        catch (Exception exception)
        {
            CartSpriteRequests.Remove(cacheKey);
            Plugin.Log.LogDebug($"Unable to render fitted cart icon {item.TemplateId}: {exception.GetBaseException().Message}");
        }
    }

    private string BuildSellerText(PurchasePlanLine line)
    {
        if (line.Fulfilled != line.Request.Quantity)
        {
            return line.Failure switch
            {
                PurchasePlanFailure.InsufficientBarterItems => AlternativeLocale.Select("Недостаточно предметов для обмена", "Not enough barter items"),
                PurchasePlanFailure.CurrencyUnavailable => AlternativeLocale.Select("Нет предложений в выбранной валюте", "No offers in the selected currency"),
                PurchasePlanFailure.PreferredOfferUnavailable => AlternativeLocale.Select("Выбранный лот уже недоступен", "The selected offer is no longer available"),
                PurchasePlanFailure.InsufficientStock => AlternativeLocale.Select("Недостаточно товара в предложениях", "Insufficient offer stock"),
                _ => AlternativeLocale.Text("ammo-no-offers", "Нет доступных предложений"),
            };
        }
        var sellers = line.Picks.Keys.Select(_controller.GetSellerName).Where(name => !string.IsNullOrWhiteSpace(name)).Distinct().ToArray();
        if (sellers.Length == 0) return AlternativeLocale.Select("Продавец не указан", "Seller not specified");
        var seller = AlternativeLocale.Text("ui-seller", "Продавец");
        return sellers.Length == 1 ? $"{seller}: {sellers[0]}" : $"{AlternativeLocale.Select("Продавцы", "Sellers")}: {sellers[0]}  +{sellers.Length - 1}";
    }

    private PurchasePlan BuildSelectedPlan()
    {
        if (_plan is null) return new PurchasePlan();
        var requests = _plan.Requests.Where(request => _selectedKeys.Contains(request.Key)).ToArray();
        return _plan.SelectRequests(requests);
    }

    private void RefreshSummary()
    {
        var selected = BuildSelectedPlan();
        if (_plan is not null)
        {
            // The checked rows must display the same stock/payment allocation as
            // the purchase summary after unchecked rows release their reserves.
            var selectedLines = selected.Lines.ToDictionary(line => line.Request.Key, StringComparer.Ordinal);
            RebuildLines(_plan.Lines.Select(line => selectedLines.TryGetValue(line.Request.Key, out var quoted)
                ? quoted : line).ToArray());
        }
        ClearChildren(_summary);
        int y = 0;
        void Value(string title, string number, Color color)
        {
            Label(_summary, _font, title, 0, y, 191, 33, 15, Ink);
            var amount = Label(_summary, _font, number, 193, y, 213, 33, 16, color, true, TextAlignmentOptions.MidlineRight);
            if (color == Accent) _accented.Add(amount);
            y += 34;
        }
        Value(Select("Выбрано позиций", "Selected"), $"{selected.Requests.Count} / {_plan?.Requests.Count ?? 0}", Ink);
        Value(Select("Предметов", "Items"), selected.RequestedQuantity.ToString(), Ink);
        var money = selected.CurrencyTotals;
        bool funded = true;
        foreach (var pair in money)
        {
            var requirements = selected.Picks.Keys.SelectMany(o => o.Requirements).Where(r => r.TemplateId == pair.Key).ToArray();
            if (requirements.Length == 0) continue;
            var balance = requirements.Min(_controller.GetAvailableBarterRequirementCount);
            funded &= balance >= pair.Value;
            Fill(_summary, 0, y + 9, 406, 1, Line);
            y += 19;
            Value(Select("На счёте", "Balance"), UiFactory.FormatPrice(balance, pair.Key), Ink);
            Value(Select("К списанию", "Payment"), "− " + UiFactory.FormatPrice(pair.Value, pair.Key), Ink);
            Value(Select("Останется", "Remaining"), UiFactory.FormatPrice(balance - pair.Value, pair.Key),
                balance >= pair.Value ? Accent : Rust);
        }
        var barter = selected.Lines.SelectMany(l => l.DisplayedBarterRequirements).GroupBy(r => r.TemplateId)
            .Select(g => new BarterRequirementDisplay
            {
                TemplateId = g.Key, Required = g.Sum(r => r.Required), Available = g.Max(r => r.Available)
            }).ToArray();
        if (barter.Length > 0)
        {
            Label(_summary, _font, Select("ДЛЯ ОБМЕНА · В СХРОНЕ / НУЖНО", "TRADE · IN STASH / REQUIRED"), 0, y, 404, 35, 13, Ink, true);
            y += 37;
            y += Requirements(_summary, barter, 0, y, 2);
            if (barter.Any(r => !r.Satisfied))
            {
                Label(_summary, _font, Select("Для обмена нужны ещё предметы.", "More items needed for trade."), 0, y, 403, 34, 15, Rust);
                y += 34;
            }
        }
        _summary.sizeDelta = new Vector2(0, y);
        _summary.anchoredPosition = new Vector2(0, Mathf.Clamp(_summary.anchoredPosition.y, 0, Mathf.Max(0, y - 384)));
        var total = UiFactory.FormatPriceBreakdown(money);
        if (barter.Length > 0) total += (total.Length > 0 ? " + " : "") + Select("Обмен", "Trade");
        _total.text = string.IsNullOrEmpty(total) ? "—" : total;
        _purchase.interactable = selected.Complete && funded;
        _brass.color = _purchase.interactable ? Color.white : new Color(1, 1, 1, .42f);
        _purchase.GetComponentInChildren<TMP_Text>().color = _purchase.interactable ? Rgb(0x302318) : Soft;
        _purchase.GetComponentInChildren<TMP_Text>().text = selected.Requests.Count == 0
            ? AlternativeLocale.Select("ВЫБЕРИТЕ ТОВАРЫ", "SELECT ITEMS")
            : selected.Complete && !funded ? Select("НЕДОСТАТОЧНО СРЕДСТВ", "INSUFFICIENT FUNDS")
            : selected.Complete
                ? AlternativeLocale.Select("КУПИТЬ ВЫБРАННОЕ", "BUY SELECTED")
                : selected.Lines.Any(line => line.Failure == PurchasePlanFailure.InsufficientBarterItems)
                    ? AlternativeLocale.Select("НЕ ХВАТАЕТ ПРЕДМЕТОВ", "NOT ENOUGH ITEMS")
                    : AlternativeLocale.Select("НЕ ВСЕ ТОВАРЫ ДОСТУПНЫ", "SOME ITEMS UNAVAILABLE");
    }

    private void Purchase()
    {
        var selected = BuildSelectedPlan();
        if (!selected.Complete) return;
        var displayedPlan = _plan;
        _purchase.interactable = false;
        _controller.PurchasePlanAsync(selected, updated =>
        {
            // Revalidation covers only checked lines. Keep the full cart visible;
            // successful native purchases are removed by OnYourOfferSold.
            if (_plan is null || !ReferenceEquals(_plan, displayedPlan)) return;
            _plan = _plan.WithRefreshedOffers(updated);
            RefreshSummary();
        }).HandleExceptions();
    }

    private void ClearCart()
    {
        _controller.ClearSessionCart();
        _selectedKeys.Clear();
        ReleaseIcons();
        _onBack();
    }

    private void CreateCurrencyButton(RectTransform parent, string label, string currency, float left, float right)
    {
        var button = UiFactory.Button("Currency_" + (string.IsNullOrEmpty(currency) ? "Any" : currency), parent, _font,
            label, () => SelectCurrency(currency), UiFactory.Panel, 12f);
        UiFactory.Anchor(button.transform.Cast<RectTransform>(), left, 0, right, 1);
        _currencyButtons[currency] = button;
    }

    private string FormatLineCost(PurchasePlanLine line)
    {
        var money = UiFactory.FormatPriceBreakdown(line.CurrencyTotals);
        var barter = line.DisplayedBarterRequirements.Count > 0;
        var barterText = AlternativeLocale.Select("ОБМЕН", "BARTER");
        if (string.IsNullOrWhiteSpace(money)) return barter ? barterText : "—";
        return barter ? money + "\n" + barterText : money;
    }

    private string BuildLinePriceText(PurchasePlanLine line)
    {
        if (line.Fulfilled == line.Request.Quantity) return FormatLineCost(line);
        return line.Failure switch
        {
            PurchasePlanFailure.InsufficientBarterItems => AlternativeLocale.Select("НЕ ХВАТАЕТ\nПРЕДМЕТОВ", "NOT ENOUGH\nBARTER ITEMS"),
            PurchasePlanFailure.CurrencyUnavailable => AlternativeLocale.Select("НЕТ ПРЕДЛОЖЕНИЙ\nВ ЭТОЙ ВАЛЮТЕ", "NO OFFERS IN\nTHIS CURRENCY"),
            PurchasePlanFailure.PreferredOfferUnavailable => AlternativeLocale.Select("ЛОТ БОЛЬШЕ\nНЕДОСТУПЕН", "OFFER NO LONGER\nAVAILABLE"),
            PurchasePlanFailure.InsufficientStock => AlternativeLocale.Select("НЕ ХВАТАЕТ\nТОВАРА", "NOT ENOUGH\nSTOCK"),
            _ => AlternativeLocale.Select("НЕТ ПРЕДЛОЖЕНИЙ", "NO OFFERS"),
        };
    }

    private void SelectCurrency(string currency)
    {
        if (_plan is not null && string.Equals(_plan.CurrencyFilter, currency, StringComparison.Ordinal)) return;
        RefreshCurrencyButtons(currency);
        _controller.SetCartCurrencyFilter(currency);
    }

    private void RefreshCurrencyButtons(string selectedCurrency)
    {
        foreach (var pair in _currencyButtons)
        {
            var selected = string.Equals(pair.Key, selectedCurrency, StringComparison.Ordinal);
            pair.Value.GetComponent<Image>().color = selected ? Color.Lerp(Tile, Accent, .16f) : Dark;
            pair.Value.GetComponentInChildren<TMP_Text>().color = selected ? Accent : Soft;
        }
    }

    private void ReleaseIcons()
    {
        _iconGeneration++;
    }

    public void Close()
    {
        ReleaseIcons();
    }
}
