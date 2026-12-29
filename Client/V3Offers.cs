using System;
using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.InventoryLogic;
using EFT.UI.Ragfair;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FleaUI.Client.V3Surface;
using static FleaUI.Client.AlternativeLocale;

namespace FleaUI.Client;

internal sealed partial class V3WeaponView
{
    private sealed record Listing(Offer Offer, bool Locked, bool Money, float Top, float Height, string Magazine);
    private readonly List<Listing> _listings = new();
    private readonly List<Row> _rows = new();
    private readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);
    private RectTransform _content = null!, _step = null!, _offersPanel = null!;
    private TextMeshProUGUI _heading = null!, _total = null!, _warning = null!, _cartAction = null!, _buyText = null!, _quantity = null!;
    private TextMeshProUGUI _empty = null!, _lockedTitle = null!;
    private RawImage _purchaseGold = null!;
    private Image _cartHit = null!, _buyHit = null!;
    private float _offset;
    private RectTransform _offerScroll = null!, _checkout = null!;
    private float ViewHeight = 464;

    private void ResizeOffers(Vector2 spare)
    {
        ViewHeight = 464 + spare.y;
        Place(_offersPanel, 1102 + spare.x / 2, 56 - spare.y / 2, 456, 714 + spare.y);
        Place(_offerScroll, 15, 63, 439, ViewHeight);
        Place(_checkout, 0, 63 + ViewHeight, 456, 187);
        while (_rows.Count < Mathf.CeilToInt(ViewHeight / 66) + 2) _rows.Add(new Row(this));
        if (Active) RefreshRows();
    }
    private int Count(Offer offer)
    {
        if (FleaUIController.IsIndivisibleOffer(offer)) return Math.Max(1, offer.CurrentItemCount);
        var value = _counts.TryGetValue(offer.Id, out var n) ? n : _controller.GetOfferCartQuantity(offer);
        return Math.Clamp(value, 1, Math.Max(1, FleaUIController.PurchaseLimit(offer)));
    }

    private void BuildOffers()
    {
        var right = _offersPanel = Box(_page, "Offers", 1102, 56, 456, 686);
        Paint(right, PanelTone(.13f, .8f), true);
        _heading = Text(right, "", 23, 0, 360, 62, 18, Ink, true);
        _heading.characterSpacing = 3;
        Button(right, "↻", 394, 9, 47, 43, Reload, false, 23);
        Fill(right, 0, 62, 456, 1, Line);
        var (scroll, content) = ListArea(right, 15, 63, 439, ViewHeight);
        _offerScroll = scroll.GetComponent<RectTransform>();
        _content = content;
        _empty = Text(right, Select("Нет предложений", "No listings"), 22, 185, 412, 70, 18, Soft, false, TextAlignmentOptions.Center);
        _lockedTitle = Text(content, Select("НЕДОСТУПНЫЕ", "UNAVAILABLE"), 15, 0, 390, 34, 12, Soft);
        _lockedTitle.characterSpacing = 12;
        scroll.onValueChanged.AddListener(_ => RefreshRows(scrolling: true));
        var foot = _checkout = Box(right, "Checkout", 0, 527, 456, 187);
        Paint(foot, PanelTone(.085f), true);
        Fill(foot, 0, 0, 456, 1, Line);
        Text(foot, Select("Итого", "Total"), 23, 5, 75, 43, 17);
        _total = Text(foot, "", 210, 4, 223, 43, 24, Gold, true, TextAlignmentOptions.MidlineRight);
        _step = Box(foot, "Quantity", 99, 8, 120, 32);
        Button(_step, "−", 0, 0, 32, 32, () => Step(-1));
        _quantity = Text(_step, "", 33, 0, 54, 32, 15, Ink, false, TextAlignmentOptions.Center);
        Button(_step, "+", 88, 0, 32, 32, () => Step(1));
        _warning = Text(foot, "", 23, 39, 410, 20, 13, Rust);
        var cart = Box(foot, "Add", 23, 62, 410, 46);
        _cartHit = Paint(cart, Tile);
        Frame(cart);
        Basket(cart, 104, 13);
        _cartAction = Text(cart, "", 120, 0, 186, 46, 16, Ink, true, TextAlignmentOptions.Center);
        Click(_cartHit, ChangeCart);
        var buy = Box(foot, "Buy", 23, 119, 410, 46);
        _buyHit = Paint(buy, Tile);
        _purchaseGold = FinishPanel(buy, Finish.Brass);
        _buyText = Text(buy, "", 8, 0, 394, 46, 16, Dark, true, TextAlignmentOptions.Center);
        Click(_buyHit, Buy);
        Frame(right);
    }

    // Same trader, unlock level and exchange can still buy different loads.
    // Compare the actual offers once, never change their IDs, order or limits.
    private Dictionary<string, string> MagazineDifferences(IReadOnlyList<Offer> offers)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var groups = offers.Where(o => o.MemberType == EMemberCategory.Trader &&
                o.Item.TryCast<Weapon>() != null && !UiFactory.TryGetOfferMoney(o, out _, out _))
            .GroupBy(o => (Trader: o.User.Id.ToString(), o.LoyaltyLevel, Price: string.Join("|", o.Requirements
                .GroupBy(r => r.TemplateId).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => $"{g.Key}={g.Sum(r => (long)r.IntCount)}"))));
        foreach (var group in groups)
        {
            if (group.Count() < 2) continue;
            var labels = new List<(string Id, string Text)>();
            foreach (var offer in group)
            {
                if (!_controller.InventoryController.Examined(offer.Item)) continue;
                var mag = offer.Item.TryCast<Weapon>()?.GetCurrentMagazine();
                string text = Select("Без магазина", "No magazine");
                if (mag != null)
                {
                    text = Select("Пустой магазин", "Empty magazine");
                    if (mag.Cartridges is { Count: > 0 } slot)
                    {
                        var rounds = new Dictionary<string, int>(StringComparer.Ordinal);
                        foreach (var stack in slot.Items)
                        {
                            string? title = _controller.InventoryController.Examined(stack) ? stack.ShortName.Localized() : null;
                            string name = string.IsNullOrWhiteSpace(title) ? Select("Неизвестно", "Unknown") : title;
                            rounds.TryGetValue(name, out int n);
                            rounds[name] = n + stack.StackObjectsCount;
                        }
                        text = string.Join("  ·  ", rounds.Select(pair => $"{pair.Value} × {pair.Key}"));
                    }
                }
                labels.Add((offer.Id, text));
            }
            if (labels.Count > 1 && labels.Any(label => label.Text != labels[0].Text))
                foreach (var label in labels) result[label.Id] = label.Text;
        }
        return result;
    }

    private void BindOffers(IReadOnlyList<Offer> offers, Offer? selected)
    {
        _listings.Clear();
        _heading.text = Select("ПРЕДЛОЖЕНИЯ", "OFFERS") + "    " + offers.Count;
        _empty.gameObject.SetActive(offers.Count == 0);
        _lockedTitle.gameObject.SetActive(false);
        float y = 9;
        var loads = MagazineDifferences(offers);
        // Variable-height rows keep every barter component in view, even on modded listings.
        foreach (var group in offers.GroupBy(x => !_controller.CanPurchaseOffer(x)).OrderBy(g => g.Key))
        {
            if (group.Key)
            {
                _lockedTitle.gameObject.SetActive(true);
                Place(_lockedTitle.rectTransform, 15, y, 390, 34);
                y += 34;
            }
            foreach (var offer in group)
            {
                bool money = UiFactory.TryGetOfferMoney(offer, out _, out _);
                int parts = money ? 0 : offer.Requirements.Select(r => r.TemplateId).Distinct().Count();
                string load = loads.GetValueOrDefault(offer.Id, "");
                float h = 66 + (parts + 1) / 2 * 45 + (load.Length > 0 ? 23 : 0);
                _listings.Add(new Listing(offer, group.Key, money, y, h, load));
                y += h;
            }
        }
        _content.sizeDelta = new Vector2(0, y + 9);
        float offset = _offset;
        var pick = _listings.FirstOrDefault(x => x.Offer.Id == selected?.Id);
        if (pick != null && !_restoreScroll && pick.Top + pick.Height > ViewHeight)
            offset = Math.Max(0, pick.Top - 25);
        _content.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, Math.Max(0, y + 9 - ViewHeight)));
        SelectListing(pick?.Offer ?? _listings.FirstOrDefault()?.Offer, true);
    }

    internal void RefreshOfferBalances()
    {
        if (!Active || _ammo != null || _listings.Count == 0) return;
        UpdateFooter();
        RefreshRows(balancesChanged: true);
    }

    private void RefreshRows(bool scrolling = false, bool balancesChanged = false)
    {
        if (!Active || _ammo != null) return;
        var top = _content.anchoredPosition.y;
        // Seek to the first visible listing without scanning the preceding pages.
        int first = 0, end = _listings.Count;
        while (first < end)
        {
            int middle = (first + end) / 2;
            var row = _listings[middle];
            if (row.Top + row.Height < top) first = middle + 1;
            else end = middle;
        }
        for (int i = first; i < _listings.Count; i++)
        {
            var listing = _listings[i];
            if (listing.Top > top + ViewHeight) break;
            _rows[i % _rows.Count].Bind(listing, scrolling, balancesChanged);
        }
        foreach (var row in _rows) row.HideOutside(top);
    }

    private void Step(int delta)
    {
        if (_selected is not { } offer || !_controller.CanPurchaseOffer(offer)) return;
        int n = Math.Clamp(Count(offer) + delta, 1, Math.Max(1, FleaUIController.PurchaseLimit(offer)));
        _counts[offer.Id] = n;
        if (_controller.GetOfferCartQuantity(offer) > 0) _controller.SetOfferCartQuantity(offer, _entry.Name, n);
        UpdateFooter();
        RefreshRows();
    }

    private void ChangeCart()
    {
        if (_selected is not { } offer) return;
        if (_controller.GetOfferCartQuantity(offer) > 0) _controller.RemoveOfferFromCart(offer);
        else if (_controller.CanPurchaseOffer(offer)) _controller.SetOfferCartQuantity(offer, _entry.Name, Count(offer));
        UpdateFooter();
        RefreshRows();
    }

    private void Buy()
    {
        if (_selected is not { } offer) return;
        int count = Count(offer);
        if (Payment(offer, count) == PaymentState.Ready) _controller.Purchase(offer, count);
        else UpdateFooter();
    }

    private enum PaymentState { Locked, MissingFunds, MissingItems, Ready }

    private PaymentState Payment(Offer offer, int count)
    {
        if (!_controller.CanPurchaseOffer(offer) || count < 1 || count > FleaUIController.PurchaseLimit(offer))
            return PaymentState.Locked;
        if (!_controller.CanPurchaseOfferQuantity(offer, count)) return PaymentState.MissingItems;
        return offer.Requirements.Where(r => UiFactory.IsCurrencyTemplate(r.TemplateId))
            .GroupBy(r => r.TemplateId)
            .All(g => g.Min(_controller.GetAvailableBarterRequirementCount) >= g.Sum(r => (long)r.IntCount) * count)
            ? PaymentState.Ready : PaymentState.MissingFunds;
    }

    private static string Notice(PaymentState state, string summary) => state switch
    {
        PaymentState.MissingItems => Select("Не хватает предметов", "Missing items"),
        PaymentState.MissingFunds => Select("Недостаточно средств", "Insufficient funds"),
        _ => summary
    };

    private void UpdateFooter()
    {
        var offer = _selected;
        int count = offer == null ? 1 : Count(offer);
        bool inCart = offer != null && _controller.GetOfferCartQuantity(offer) > 0;
        var state = offer == null ? PaymentState.Locked : Payment(offer, count);
        bool available = state != PaymentState.Locked;
        bool canBuy = state == PaymentState.Ready;
        bool barter = offer != null && !UiFactory.TryGetOfferMoney(offer, out _, out _);
        _total.text = offer == null ? "—" : barter ? Select("Обмен", "Trade") : _controller.FormatOfferRequirements(offer, count);
        _warning.text = offer == null ? "" : !available ? _controller.GetOfferBlockReason(offer) : Notice(state, "");
        _warning.color = available ? Rust : Soft;
        _total.color = available ? Gold : Soft;
        _step.gameObject.SetActive(available && !FleaUIController.IsIndivisibleOffer(offer!)
            && FleaUIController.PurchaseLimit(offer!) > 1);
        _quantity.text = count.ToString();
        _cartAction.text = inCart ? Select("УБРАТЬ ИЗ КОРЗИНЫ", "REMOVE FROM CART") : Select("В КОРЗИНУ", "ADD TO CART");
        _cartAction.color = inCart ? Accent : available ? Ink : Soft;
        _cartHit.raycastTarget = available || inCart;
        _cartHit.color = available || inCart ? Tile : Dark;
        _purchaseGold.enabled = canBuy;
        _buyHit.raycastTarget = canBuy;
        _buyText.color = canBuy ? Rgb(0x2d2415) : Rgb(0x9ca5a2);
        _buyText.text = barter ? Select("ОБМЕНЯТЬ", "TRADE") : Select("КУПИТЬ СЕЙЧАС", "BUY NOW");
    }

    private sealed class Row
    {
        private readonly V3WeaponView _v;
        private readonly RectTransform _rect, _selectedMark, _lock;
        private readonly CanvasGroup _opacity;
        private static readonly Color Closed = Rgb(0x9ca5a7);
        private static readonly Color Ready = Rgb(0x90d6b3);
        private readonly TextMeshProUGUI _seller, _price, _status, _inCart;
        private TextMeshProUGUI? _magazine;
        private readonly Image _hit, _icon, _divider;
        private readonly Image _bar;
        private readonly RawImage _highlight;
        private readonly EftFrameGraphic _edge;
        private readonly List<(RectTransform panel, Image icon, TextMeshProUGUI title, TextMeshProUGUI number)> _parts = new();
        private Listing? _bound;
        private int _n;
        private PaymentState _state;
        private string _summary = "";

        internal Row(V3WeaponView v)
        {
            _v = v;
            _rect = Box(v._content, "Listing", 0, 0, 416, 66);
            _opacity = _rect.gameObject.AddComponent<CanvasGroup>();
            _hit = Paint(_rect, Color.clear);
            _selectedMark = UiFactory.Rect("Current", _rect);
            UiFactory.Stretch(_selectedMark);
            _highlight = FinishPanel(_selectedMark, Finish.Selection);
            Frame(_selectedMark);
            _edge = _selectedMark.GetComponentInChildren<EftFrameGraphic>(true);
            _bar = Fill(_selectedMark, 0, 0, 3, 66, Accent);
            UiFactory.Anchor(_bar.rectTransform, 0, 0, .007f, 1);
            _divider = Fill(_rect, 10, 65, 406, 1, Rgb(0xacbab9, .14f));
            _icon = Icon(_rect, 12, 8, 90, 50);
            _seller = v.Text(_rect, "", 114, 7, 170, 25, 16, Ink, true);
            _price = v.Text(_rect, "", 280, 6, 124, 32, 17, Ink, true, TextAlignmentOptions.MidlineRight);
            _status = v.Text(_rect, "", 114, 33, 289, 22, 14, Soft);
            _lock = Padlock(_rect, Ink);
            _inCart = v.Text(_rect, Select("В корзине", "In cart"), 13, 47, 90, 17, 12, Accent, true, TextAlignmentOptions.Center);
            UiFactory.BindClick(_rect.gameObject, e =>
            {
                if (_bound is not { } l) return;
                if (e.button == UnityEngine.EventSystems.PointerEventData.InputButton.Left && v._selected?.Id != l.Offer.Id)
                {
                    UiFactory.PlayClickSound();
                    v.SelectListing(l.Offer);
                }
                else if (e.button == UnityEngine.EventSystems.PointerEventData.InputButton.Right) v.Context(l.Offer.Item, e.position);
            });
            UiFactory.BindHover(_rect.gameObject, over => _hit.color = over ? Tile : Color.clear);
            _rect.gameObject.SetActive(false);
        }

        internal void Tint()
        {
            var tint = _state == PaymentState.Locked ? Closed : Accent;
            _bar.color = _highlight.color = _inCart.color = tint;
            var edge = tint;
            edge.a = .53f;
            _edge.NormalColor = _edge.StrongColor = edge;
            _edge.SetVerticesDirty();
            if (_bound == null) return;
            _price.color = _state switch
            {
                PaymentState.Locked => Closed,
                PaymentState.Ready => Ready,
                _ => Ink
            };
            foreach (var tile in _parts)
                if (tile.number.color != Rust) tile.number.color = tint;
        }

        internal void HideOutside(float y)
        {
            if (_bound != null && (_bound.Top > y + _v.ViewHeight || _bound.Top + _bound.Height < y)) Hide();
        }

        internal void Hide()
        {
            _bound = null;
            _rect.gameObject.SetActive(false);
            _icon.sprite = null;
            _icon.enabled = false;
        }

        internal void Bind(Listing l, bool scrolling, bool balancesChanged)
        {
            if (scrolling && ReferenceEquals(l, _bound)) return;
            var offer = l.Offer;
            bool selected = offer.Id == _v._selected?.Id;
            bool changed = !ReferenceEquals(l, _bound);
            bool inCart = _v._controller.GetOfferCartQuantity(offer) > 0;
            if (changed)
            {
                _bound = l;
                _rect.gameObject.SetActive(true);
                Place(_rect, 0, l.Top, 416, l.Height);
                Place(_divider.rectTransform, 10, l.Height - 1, 406, 1);
                _hit.color = Color.clear;
                _hit.raycastTarget = true;
                _seller.text = _v._controller.GetSellerName(offer);
                _price.text = l.Money ? UiFactory.FormatOfferPrice(offer) : Select("Бартер", "Barter");
                if (l.Magazine.Length > 0)
                {
                    _magazine ??= _v.Text(_rect, "", 114, 55, 289, 21, 14, Ink);
                    _magazine.text = l.Magazine;
                }
                if (_magazine != null) _magazine.gameObject.SetActive(l.Magazine.Length > 0);
                bool weapon = offer.Item.TryCast<Weapon>() != null;
                float left = weapon ? 114 : 14;
                Place(_seller.rectTransform, left, 7, 280 - left, 25);
                Place(_lock, left, 38, 10, 12);
                Place(_inCart.rectTransform, weapon ? 13 : 312, weapon ? 47 : 36, 90, 17);
                _summary = weapon ? Variant(Slots(offer.Item)) + "  ·  " + Condition(offer.Item)
                    : Details(offer.Item, offer.CurrentItemCount);
                _icon.enabled = false;
                if (weapon) _v.LoadImage(_icon, offer.Item, () => ReferenceEquals(_bound, l));
            }
            if (_selectedMark.gameObject.activeSelf != selected) _selectedMark.gameObject.SetActive(selected);
            if (_inCart.gameObject.activeSelf != inCart) _inCart.gameObject.SetActive(inCart);
            int n = _v.Count(offer);
            if (!changed && !balancesChanged && n == _n && (l.Locked || !offer.Expired)) return;
            _n = n;
            _state = l.Locked ? PaymentState.Locked : _v.Payment(offer, n);
            bool locked = _state == PaymentState.Locked;
            _opacity.alpha = locked ? .68f : 1f;
            _seller.color = locked ? Closed : Ink;
            if (_magazine != null) _magazine.color = _seller.color;
            _lock.gameObject.SetActive(locked);
            bool hasImage = offer.Item.TryCast<Weapon>() != null;
            float inset = locked ? 17 : 0;
            Place(_status.rectTransform, (hasImage ? 114 : 14) + inset, 33, (hasImage ? 289 : 292) - inset, 22);
            _status.text = locked ? _v._controller.GetOfferBlockReason(offer) : Notice(_state, _summary);
            _status.color = locked ? Ink : _state == PaymentState.Ready ? Soft : Rust;
            int index = 0;
            if (!l.Money)
            {
                foreach (var group in offer.Requirements.GroupBy(x => x.TemplateId))
                {
                    string id = group.Key;
                    if (index >= _parts.Count)
                    {
                        var slot = index;
                        var panel = Box(_rect, "Trade", 10 + slot % 2 * 201, 60 + slot / 2 * 45, 196, 40);
                        var hit = Paint(panel, Dark);
                        Frame(panel);
                        Click(hit, () =>
                        {
                            var template = _bound?.Offer.Requirements.Select(r => r.TemplateId).Distinct().ElementAtOrDefault(slot);
                            if (template != null) _v._controller.OpenTemplateAsync(template).HandleExceptions();
                        });
                        _parts.Add((panel, Icon(panel, 4, 3, 34, 34), _v.Text(panel, "", 42, 0, 91, 40, 13),
                            _v.Text(panel, "", 134, 0, 56, 40, 14, Accent, true, TextAlignmentOptions.MidlineRight)));
                    }
                    var tile = _parts[index];
                    if (changed) Place(tile.panel, 10 + index % 2 * 201,
                        (l.Magazine.Length > 0 ? 83 : 60) + index / 2 * 45, 196, 40);
                    ++index;
                    tile.panel.gameObject.SetActive(true);
                    var item = _v._controller.GetCatalogStatsItem(id);
                    int owned = group.Min(_v._controller.GetAvailableBarterRequirementCount);
                    long required = group.Sum(x => (long)Math.Max(1, x.IntCount)) * n;
                    tile.title.text = item.ShortName.Localized();
                    tile.title.color = locked ? Closed : Ink;
                    tile.number.text = $"{owned} / {required}";
                    tile.number.color = locked ? Closed : owned >= required ? Accent : Rust;
                    if (changed) _v.LoadImage(tile.icon, item, () => ReferenceEquals(_bound, l));
                }
            }
            for (; index < _parts.Count; index++) _parts[index].panel.gameObject.SetActive(false);
            Tint();
        }

        private static string Details(Item item, int count)
        {
            var parts = new List<string>();
            var armor = item.GetItemComponentsInChildren<CompositeArmorComponent>().Select(a => a.ArmorClass).DefaultIfEmpty(0).Max();
            if (armor > 0) parts.Add(Select("Класс ", "Class ") + armor);
            if (item.TryCast<CompoundItem>() is CompoundItem compound)
            {
                var plates = compound.Slots.Where(s => s.ID.Contains("plate", StringComparison.OrdinalIgnoreCase)).ToArray();
                if (plates.Length > 0)
                    parts.Add(Select("Плиты ", "Plates ") + $"{plates.Count(s => s.ContainedItem != null)}/{plates.Length}");
            }
            if (item.GetItemComponent<MedKitComponent>() is { MaxHpResource: > 0 } kit)
                parts.Add($"{kit.HpResource:0.#} / {kit.MaxHpResource}");
            else if (Condition(item) is { Length: > 0 } condition) parts.Add(condition);
            if (parts.Count == 0 || count > 1) parts.Add(Select("В наличии ", "In stock: ") + count);
            return string.Join("  ·  ", parts);
        }
    }
}
