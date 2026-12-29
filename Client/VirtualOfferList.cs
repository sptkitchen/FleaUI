using SPTushonka.Reflection.Il2Cpp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EFT;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using EFT.UI.Ragfair;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FleaUI.Client;

internal sealed class VirtualOfferList : MonoBehaviour
{
    public VirtualOfferList(System.IntPtr ptr) : base(ptr) { }
    private const int PoolSize = 10;
    private const float RowHeight = 118f;
    private static readonly Dictionary<string, Sprite> OfferSpriteCache = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, Task<Sprite>> OfferSpriteRequests = new(StringComparer.Ordinal);
    private readonly List<OfferRow> _rows = new();
    private readonly Dictionary<string, int> _cartQuantities = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _selectedQuantities = new(StringComparer.Ordinal);
    private IReadOnlyList<Offer> _offers = Array.Empty<Offer>();
    private FleaUIController _controller = null!;
    private ScrollRect _scroll = null!;
    private RectTransform _content = null!;
    private int _first = -1;
    private Offer? _selected;

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public void Initialize(
        FleaUIController controller,
        TMP_FontAsset font,
        Action<Offer> onSelect,
        Action<Offer, int> onBuy,
        Action<Offer, int> onCart,
        Action<Offer> onRemoveCart)
    {
        _controller = controller;
        var created = UiFactory.ScrollView("OffersScroll", transform);
        _scroll = created.Scroll;
        _content = created.Content;
        UiFactory.Stretch(_scroll.transform.Cast<RectTransform>());
        _scroll.onValueChanged.AddListener(_ => Refresh());
        for (var index = 0; index < PoolSize; index++)
        {
            _rows.Add(new OfferRow(
                _content,
                controller,
                font,
                onSelect,
                onBuy,
                onCart,
                onRemoveCart,
                OnQuantityChanged));
        }
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public void SetOffers(IReadOnlyList<Offer> offers, Offer? selected)
    {
        _offers = offers;
        _selected = selected;
        _cartQuantities.Clear();
        foreach (var offer in offers)
        {
            var cartQuantity = _controller.GetOfferCartQuantity(offer);
            if (cartQuantity > 0)
            {
                _cartQuantities[offer.Id] = cartQuantity;
                _selectedQuantities[offer.Id] = cartQuantity;
            }
            else if (!_selectedQuantities.ContainsKey(offer.Id))
            {
                _selectedQuantities[offer.Id] = DefaultQuantity(offer);
            }
        }
        _content.sizeDelta = new Vector2(0f, offers.Count * RowHeight);
        _content.anchoredPosition = Vector2.zero;
        _first = -1;
        Refresh();
    }

    public void SetSelected(Offer selected)
    {
        _selected = selected;
        _first = -1;
        Refresh();
    }

    private void Refresh()
    {
        var first = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0f, _content.anchoredPosition.y) / RowHeight), 0, Mathf.Max(0, _offers.Count - 1));
        if (first == _first)
        {
            return;
        }

        _first = first;
        for (var poolIndex = 0; poolIndex < _rows.Count; poolIndex++)
        {
            var dataIndex = first + poolIndex;
            var offer = dataIndex < _offers.Count ? _offers[dataIndex] : null;
            _rows[poolIndex].Bind(
                dataIndex,
                offer,
                _selected,
                offer is not null && _cartQuantities.ContainsKey(offer.Id),
                offer is null ? 1 : GetSelectedQuantity(offer));
        }
    }

    public void SetInCart(Offer offer, int quantity)
    {
        var alreadyInCart = _cartQuantities.ContainsKey(offer.Id);
        _selectedQuantities[offer.Id] = quantity;
        _cartQuantities[offer.Id] = quantity;
        if (alreadyInCart)
        {
            return;
        }
        _first = -1;
        Refresh();
    }

    public void RemoveFromCart(Offer offer)
    {
        _cartQuantities.Remove(offer.Id);
        _first = -1;
        Refresh();
    }

    private int GetSelectedQuantity(Offer offer) =>
        _selectedQuantities.TryGetValue(offer.Id, out var quantity)
            ? Mathf.Clamp(quantity, 1, Math.Max(1, offer.CurrentItemCount))
            : DefaultQuantity(offer);

    private static int DefaultQuantity(Offer offer) =>
        FleaUIController.IsIndivisibleOffer(offer) ? Math.Max(1, offer.CurrentItemCount) : 1;

    private void OnQuantityChanged(Offer offer, int quantity, bool inCart)
    {
        _selectedQuantities[offer.Id] = quantity;
        if (inCart)
        {
            _cartQuantities[offer.Id] = quantity;
        }
    }

    private sealed class OfferRow
    {
        private readonly RectTransform _root;
        private readonly Image _background;
        private readonly Outline _selectionOutline;
        private readonly RectTransform _iconHolder;
        private readonly Image _renderImage;
        private readonly CanvasGroup _renderGroup;
        private readonly TextMeshProUGUI _seller;
        private readonly TextMeshProUGUI _price;
        private readonly RectTransform _conditionRoot;
        private readonly Image _conditionFill;
        private readonly TextMeshProUGUI _conditionText;
        private readonly TextMeshProUGUI _availability;
        private readonly Button _buy;
        private readonly Button _cart;
        private readonly Button _quantityMinus;
        private readonly Button _quantityPlus;
        private readonly RectTransform _quantityRoot;
        private readonly TextMeshProUGUI _quantityText;
        private readonly RectTransform _iconClickSurface;
        private readonly RectTransform _unavailableIconVeil;
        private readonly RectTransform _barterRequirementsRoot;
        private readonly BarterRequirementTile[] _barterRequirementTiles;
        private readonly FleaUIController _controller;
        private readonly Action<Offer> _onSelect;
        private readonly Action<Offer, int> _onBuy;
        private readonly Action<Offer, int> _onCart;
        private readonly Action<Offer> _onRemoveCart;
        private readonly Action<Offer, int, bool> _onQuantityChanged;
        private Offer? _offer;
        private RagfairOfferItemView? _icon;
        private int _quantity = 1;
        private int _maximumQuantity = 1;
        private bool _inCart;
        private bool _available;
        private int _bindGeneration;

        public OfferRow(
            RectTransform parent,
            FleaUIController controller,
            TMP_FontAsset font,
            Action<Offer> onSelect,
            Action<Offer, int> onBuy,
            Action<Offer, int> onCart,
            Action<Offer> onRemoveCart,
            Action<Offer, int, bool> onQuantityChanged)
        {
            _controller = controller;
            _onSelect = onSelect;
            _onBuy = onBuy;
            _onCart = onCart;
            _onRemoveCart = onRemoveCart;
            _onQuantityChanged = onQuantityChanged;
            _root = UiFactory.PanelRect("VirtualOfferRow", parent, UiFactory.Panel);
            _background = _root.GetComponent<Image>();
            _root.anchorMin = new Vector2(0f, 1f);
            _root.anchorMax = new Vector2(1f, 1f);
            _root.pivot = new Vector2(0.5f, 1f);
            _root.sizeDelta = new Vector2(0f, RowHeight - 5f);
            var rowButton = _root.gameObject.AddComponent<Button>();
            rowButton.onClick.AddListener(() => { if (_offer is not null) _onSelect(_offer); });
            _root.gameObject.AddComponent<EFT.UI.ButtonFeedback>();
            _selectionOutline = _root.gameObject.AddComponent<Outline>();
            _selectionOutline.effectColor = UiFactory.Accent;
            _selectionOutline.effectDistance = new Vector2(2f, -2f);
            _selectionOutline.enabled = false;

            _iconHolder = UiFactory.Rect("Icon", _root);
            UiFactory.Anchor(_iconHolder, 0.012f, 0.24f, 0.29f, 0.93f);
            _iconHolder.gameObject.AddComponent<RectMask2D>();
            var renderRect = UiFactory.Rect("CachedOfferImage", _iconHolder);
            UiFactory.Anchor(renderRect, 0.035f, 0.04f, 0.965f, 0.96f);
            _renderImage = renderRect.gameObject.AddComponent<Image>();
            _renderImage.preserveAspect = true;
            _renderImage.raycastTarget = false;
            _renderGroup = renderRect.gameObject.AddComponent<CanvasGroup>();
            _renderGroup.alpha = 0f;
            _seller = UiFactory.TextLabel("Seller", _root, font, string.Empty, 10.5f, TextAlignmentOptions.TopLeft, UiFactory.Muted);
            _seller.maxVisibleLines = 1;
            _seller.overflowMode = TextOverflowModes.Ellipsis;
            UiFactory.Anchor(_seller.rectTransform, 0.31f, 0.77f, 0.64f, 0.95f);

            _conditionRoot = UiFactory.PanelRect("Condition", _root, new Color(0.10f, 0.11f, 0.10f, 1f));
            UiFactory.Anchor(_conditionRoot, 0.012f, 0.055f, 0.29f, 0.21f);
            var conditionFill = UiFactory.PanelRect("Fill", _conditionRoot, new Color(0.44f, 0.58f, 0.55f, 1f));
            conditionFill.anchorMin = Vector2.zero;
            conditionFill.anchorMax = Vector2.one;
            conditionFill.offsetMin = Vector2.zero;
            conditionFill.offsetMax = Vector2.zero;
            _conditionFill = conditionFill.GetComponent<Image>();
            _conditionText = UiFactory.TextLabel("Value", _conditionRoot, font, string.Empty, 10f, TextAlignmentOptions.Center, Color.white);
            UiFactory.Stretch(_conditionText.rectTransform);
            _availability = UiFactory.TextLabel("Availability", _root, font, string.Empty, 11f, TextAlignmentOptions.MidlineLeft, new Color(0.76f, 0.48f, 0.36f));
            _availability.maxVisibleLines = 2;
            _availability.overflowMode = TextOverflowModes.Ellipsis;
            _availability.enableAutoSizing = true;
            _availability.fontSizeMin = 8.5f;
            _availability.fontSizeMax = 10.5f;
            UiFactory.Anchor(_availability.rectTransform, 0.31f, 0.08f, 0.64f, 0.32f);
            _availability.gameObject.SetActive(false);

            _barterRequirementsRoot = UiFactory.Rect("BarterRequirements", _root);
            UiFactory.Anchor(_barterRequirementsRoot, 0.31f, 0.04f, 0.64f, 0.72f);
            _barterRequirementTiles = new BarterRequirementTile[4];
            for (var index = 0; index < _barterRequirementTiles.Length; index++)
            {
                var tile = new BarterRequirementTile(_barterRequirementsRoot, controller, font);
                var column = index % 2;
                var row = index / 2;
                var left = column == 0 ? 0f : 0.52f;
                var right = column == 0 ? 0.48f : 1f;
                var bottom = row == 0 ? 0.52f : 0f;
                var top = row == 0 ? 1f : 0.48f;
                UiFactory.Anchor(tile.Rect, left, bottom, right, top);
                _barterRequirementTiles[index] = tile;
            }
            _price = UiFactory.TextLabel("Price", _root, font, string.Empty, 15f, TextAlignmentOptions.Center, new Color(0.90f, 0.85f, 0.70f));
            UiFactory.Anchor(_price.rectTransform, 0.66f, 0.79f, 0.98f, 0.97f);
            _buy = UiFactory.Button("Buy", _root, font, AlternativeLocale.Text("ui-buy", "КУПИТЬ"), BuyCurrentOffer, UiFactory.Accent, 11.5f);
            UiFactory.Anchor(_buy.transform.Cast<RectTransform>(), 0.66f, 0.55f, 0.98f, 0.77f);
            _quantityMinus = UiFactory.Button("QuantityMinus", _root, font, "−", DecreaseQuantity, UiFactory.Panel, 13f);
            UiFactory.Anchor(_quantityMinus.transform.Cast<RectTransform>(), 0.66f, 0.31f, 0.735f, 0.52f);
            _quantityRoot = UiFactory.PanelRect("Quantity", _root, new Color(0.07f, 0.08f, 0.075f, 0.98f));
            UiFactory.Anchor(_quantityRoot, 0.742f, 0.31f, 0.898f, 0.52f);
            _quantityText = UiFactory.TextLabel("QuantityValue", _quantityRoot, font, "1", 11.5f, TextAlignmentOptions.Center, UiFactory.Text);
            UiFactory.Stretch(_quantityText.rectTransform);
            _quantityPlus = UiFactory.Button("QuantityPlus", _root, font, "+", IncreaseQuantity, UiFactory.Panel, 13f);
            UiFactory.Anchor(_quantityPlus.transform.Cast<RectTransform>(), 0.905f, 0.31f, 0.98f, 0.52f);
            _cart = UiFactory.Button("Cart", _root, font, AlternativeLocale.Text("ui-add-to-cart", "В КОРЗИНУ"), CartCurrentOffer, UiFactory.Panel, 10.5f);
            UiFactory.Anchor(_cart.transform.Cast<RectTransform>(), 0.66f, 0.06f, 0.98f, 0.28f);

            _unavailableIconVeil = UiFactory.PanelRect("UnavailableIconVeil", _iconHolder, new Color(0f, 0f, 0f, 0.24f));
            UiFactory.Stretch(_unavailableIconVeil);
            _unavailableIconVeil.GetComponent<Image>().raycastTarget = false;
            _unavailableIconVeil.gameObject.SetActive(false);

            _iconClickSurface = UiFactory.Rect("IconClickSurface", _iconHolder);
            UiFactory.Stretch(_iconClickSurface);
            var hitImage = _iconClickSurface.gameObject.AddComponent<Image>();
            hitImage.color = new Color(0f, 0f, 0f, 0f);
            hitImage.raycastTarget = true;
            UiFactory.BindClick(_iconClickSurface.gameObject, HandleIconClick);
            _iconClickSurface.gameObject.AddComponent<EFT.UI.ButtonFeedback>();
        }

        public void Bind(int index, Offer? offer, Offer? selected, bool inCart, int quantity)
        {
            var generation = ++_bindGeneration;
            _root.anchoredPosition = new Vector2(0f, -index * RowHeight);
            _root.gameObject.SetActive(offer is not null);
            BrandHooks.Bind(_root, offer?.Item?.TemplateId, 1);
            ReleaseIcon();
            _renderImage.sprite = null;
            _renderGroup.alpha = 0f;
            _offer = offer;
            if (offer is null)
            {
                return;
            }

            _inCart = inCart;
            _maximumQuantity = Math.Max(1, FleaUIController.PurchaseLimit(offer));
            _quantity = FleaUIController.IsIndivisibleOffer(offer)
                ? _maximumQuantity
                : Mathf.Clamp(quantity, 1, _maximumQuantity);
            UpdateQuantityControls();
            var showQuantity = _maximumQuantity > 1 && !FleaUIController.IsIndivisibleOffer(offer);
            _quantityMinus.gameObject.SetActive(showQuantity);
            _quantityRoot.gameObject.SetActive(showQuantity);
            _quantityPlus.gameObject.SetActive(showQuantity);

            _selectionOutline.enabled = offer == selected || inCart;
            var sellerName = _controller.GetSellerName(offer);
            _seller.text = offer.MemberType == EMemberCategory.Trader
                ? $"{AlternativeLocale.Text("ui-trader", "Торговец")}: {sellerName}"
                : $"{AlternativeLocale.Text("ui-seller", "Продавец")}: {sellerName}";
            var repairable = offer.Item.GetItemComponent<RepairableComponent>();
            if (repairable is null || repairable.MaxDurability <= 0f)
            {
                _conditionRoot.gameObject.SetActive(false);
            }
            else
            {
                _conditionRoot.gameObject.SetActive(true);
                var normalized = Mathf.Clamp01(repairable.Durability / repairable.MaxDurability);
                var fillRect = _conditionFill.rectTransform;
                fillRect.anchorMax = new Vector2(normalized, 1f);
                _conditionFill.color = Color.Lerp(new Color(0.62f, 0.22f, 0.16f), new Color(0.40f, 0.62f, 0.56f), normalized);
                _conditionText.text = $"{repairable.Durability:0.#}/{repairable.MaxDurability:0.#}";
            }
            var moneyOffer = UiFactory.TryGetOfferMoney(offer, out _, out _);
            UpdatePrice();
            UpdateBarterRequirements(offer, generation);
            var listingAvailable = _controller.CanPurchaseOffer(offer);
            var purchasable = _controller.CanPurchaseOfferQuantity(offer, _quantity);
            _available = listingAvailable;
            _background.color = listingAvailable
                ? inCart
                    ? new Color(0.070f, 0.115f, 0.100f, 0.99f)
                    : UiFactory.Panel
                : new Color(0.018f, 0.021f, 0.020f, 0.99f);
            _seller.color = listingAvailable
                ? UiFactory.Muted
                : new Color(0.23f, 0.24f, 0.23f, 1f);
            _price.color = listingAvailable
                ? new Color(0.90f, 0.85f, 0.70f)
                : new Color(0.29f, 0.29f, 0.27f, 1f);
            _selectionOutline.effectColor = inCart
                ? new Color(0.42f, 0.68f, 0.57f, 0.95f)
                : listingAvailable
                    ? UiFactory.Accent
                : new Color(0.34f, 0.35f, 0.34f, 0.60f);
            _buy.interactable = purchasable;
            _buy.GetComponent<Image>().color = purchasable ? UiFactory.Accent : new Color(0.16f, 0.17f, 0.16f, 0.94f);
            var buyText = _buy.GetComponentInChildren<TextMeshProUGUI>();
            buyText.text = purchasable
                ? AlternativeLocale.Text("ui-buy", "КУПИТЬ")
                : listingAvailable ? AlternativeLocale.Text("ui-not-enough", "НЕ ХВАТАЕТ") : string.Empty;
            buyText.color = purchasable ? UiFactory.Text : UiFactory.Muted;
            _quantityText.color = listingAvailable ? UiFactory.Text : new Color(0.34f, 0.35f, 0.34f, 1f);
            if (!listingAvailable)
            {
                _quantityMinus.interactable = false;
                _quantityPlus.interactable = false;
            }
            // A cart is a plan, not an immediate transaction. Keep a valid barter
            // listing addable even when the stash cannot satisfy it yet; the cart
            // planner will keep the purchase button disabled until it can be paid.
            _cart.interactable = listingAvailable || inCart;
            _cart.GetComponent<Image>().color = listingAvailable || inCart
                ? inCart ? new Color(0.12f, 0.24f, 0.20f, 0.98f) : UiFactory.Panel
                : new Color(0.12f, 0.13f, 0.12f, 0.94f);
            var cartText = _cart.GetComponentInChildren<TextMeshProUGUI>();
            cartText.text = inCart
                ? AlternativeLocale.Text("ui-remove", "УБРАТЬ")
                : AlternativeLocale.Text("ui-add-to-cart", "В КОРЗИНУ");
            cartText.color = listingAvailable || inCart ? UiFactory.Text : UiFactory.Muted;
            _availability.gameObject.SetActive(!listingAvailable);
            _availability.text = listingAvailable ? string.Empty : _controller.GetOfferBlockReason(offer);
            _unavailableIconVeil.gameObject.SetActive(!listingAvailable);
            if (!listingAvailable) _conditionRoot.gameObject.SetActive(false);
            if (!moneyOffer)
            {
                UiFactory.Anchor(_availability.rectTransform, 0.31f, 0.55f, 0.64f, 0.75f);
                UiFactory.Anchor(_barterRequirementsRoot, 0.31f, 0.035f, 0.64f, listingAvailable ? 0.72f : 0.53f);
            }
            else
            {
                UiFactory.Anchor(_availability.rectTransform, 0.31f, 0.18f, 0.64f, 0.72f);
            }
            RenderOfferIcon(offer, generation);
        }

        private void UpdateBarterRequirements(Offer offer, int generation)
        {
            var requirements = offer.Requirements
                .Where(requirement => !UiFactory.IsCurrencyTemplate(requirement.TemplateId))
                .GroupBy(requirement => requirement.TemplateId, StringComparer.Ordinal)
                .Select(group => new
                {
                    Requirement = group.First(),
                    Required = group.Sum(requirement => Math.Max(1, requirement.IntCount)) * Math.Max(1, _quantity),
                    Owned = group.Min(_controller.GetAvailableBarterRequirementCount),
                })
                .ToArray();
            _barterRequirementsRoot.gameObject.SetActive(requirements.Length > 0);
            for (var index = 0; index < _barterRequirementTiles.Length; index++)
            {
                if (index < requirements.Length)
                {
                    var requirement = requirements[index];
                    var overflow = index == _barterRequirementTiles.Length - 1
                        ? Math.Max(0, requirements.Length - _barterRequirementTiles.Length)
                        : 0;
                    _barterRequirementTiles[index].Bind(
                        requirement.Requirement.TemplateId,
                        requirement.Required,
                        requirement.Owned >= requirement.Required,
                        overflow,
                        generation);
                }
                else
                {
                    _barterRequirementTiles[index].Hide();
                }
            }
        }

        private async void RenderOfferIcon(Offer offer, int generation)
        {
            var cacheKey = offer.Item.TryCast<CompoundItem>() is CompoundItem
                ? $"offer:{offer.Id}:{offer.Item.TemplateId}"
                : $"template:{offer.Item.TemplateId}";
            try
            {
                if (!OfferSpriteCache.TryGetValue(cacheKey, out var sprite) || sprite == null)
                {
                    sprite = await PersistentSpriteCache.LoadAsync("offer-preview:" + cacheKey);
                    if (sprite != null)
                    {
                        OfferSpriteCache[cacheKey] = sprite;
                    }
                    else
                    {
                        if (generation != _bindGeneration || _offer?.Id != offer.Id || _renderImage == null) return;
                        if (!OfferSpriteRequests.TryGetValue(cacheKey, out var request))
                        {
                            var scale = offer.Item.TryCast<Weapon>() is Weapon weapon && weapon.CalculateCellSize().X <= 4 ? 2 : 1;
                            request = PreviewWorkScheduler.StartAsync(() => ItemViewFactory.GetItemSpriteAsync(offer.Item, scale).AsManaged());
                            OfferSpriteRequests[cacheKey] = request;
                        }
                        sprite = await request;
                        OfferSpriteRequests.Remove(cacheKey);
                        if (sprite != null)
                        {
                            OfferSpriteCache[cacheKey] = sprite;
                            // Simple item appearances are template-stable across
                            // sessions. Offer-specific weapon builds remain RAM-only.
                            if (offer.Item.TryCast<CompoundItem>() is not CompoundItem)
                                PersistentSpriteCache.Save("offer-preview:" + cacheKey, sprite);
                        }
                    }
                }

                if (sprite == null || _renderImage == null || generation != _bindGeneration || _offer?.Id != offer.Id) return;
                if (sprite.texture != null) sprite.texture.filterMode = FilterMode.Bilinear;
                _renderImage.sprite = sprite;
                _renderImage.color = !_controller.InventoryController.Examined(offer.Item) ? Color.black : _available
                    ? Color.white
                    : new Color(0.62f, 0.62f, 0.62f, 0.52f);
                _renderImage.rectTransform.localScale = offer.Item.TryCast<Weapon>() is Weapon
                    ? new Vector3(0.86f, 0.86f, 1f)
                    : Vector3.one;
                _renderGroup.alpha = 1f;
                _unavailableIconVeil.SetAsLastSibling();
                _iconClickSurface.SetAsLastSibling();
            }
            catch (Exception exception)
            {
                OfferSpriteRequests.Remove(cacheKey);
                Plugin.Log.LogDebug($"Unable to render cached offer thumbnail: {exception.GetBaseException().Message}");
            }
        }

        private void HandleIconClick(PointerEventData eventData)
        {
            if (_offer is null) return;
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                _onSelect(_offer);
                return;
            }

            if (eventData.button == PointerEventData.InputButton.Right)
            {
                EnsureNativeIcon();
                _icon?.OnClick(eventData.button, eventData.position, eventData.clickCount > 1);
            }
        }

        private void EnsureNativeIcon()
        {
            if (_icon is not null || _offer is null) return;
            try
            {
                _icon = ItemViewFactory.CreateFromPool<RagfairOfferItemView>("ragfair_offer_layout");
                _icon.Show(null, _offer.Item, ItemRotation.Horizontal, true,
                    _controller.InventoryController, _controller.InventoryController,
                    _controller.ItemUiContext, _controller.InsuranceCompany);
                _icon.transform.SetParent(_iconHolder, false);
                UiFactory.Stretch(_icon.transform.Cast<RectTransform>());
                _icon.gameObject.SetActive(true);
                _icon.MainImage.color = Color.clear;
                _icon.ColorPanel.color = Color.clear;
                _renderImage.transform.SetAsLastSibling();
                _unavailableIconVeil.SetAsLastSibling();
                _iconClickSurface.SetAsLastSibling();
            }
            catch (Exception exception)
            {
                if (_icon is not null) _icon.Kill();
                _icon = null;
                Plugin.Log.LogDebug($"Unable to open native offer item actions: {exception.GetBaseException().Message}");
            }
        }

        private void BuyCurrentOffer()
        {
            // A virtual row is rebound while scrolling. Capture the currently bound
            // offer once, select that exact row, and pass the same object onward.
            // Reading _offer twice could otherwise mix two bindings in one click.
            var clickedOffer = _offer;
            if (clickedOffer is null) return;
            if (!_controller.CanPurchaseOffer(clickedOffer))
            {
                _controller.ShowUnavailableOfferMessage(clickedOffer);
                return;
            }
            _onSelect(clickedOffer);
            _onBuy(clickedOffer, _quantity);
        }

        private void CartCurrentOffer()
        {
            var clickedOffer = _offer;
            if (clickedOffer is null) return;
            if (_inCart)
            {
                _onSelect(clickedOffer);
                _onRemoveCart(clickedOffer);
                return;
            }
            if (!_controller.CanPurchaseOffer(clickedOffer))
            {
                _controller.ShowUnavailableOfferMessage(clickedOffer);
                return;
            }
            _onSelect(clickedOffer);
            _onCart(clickedOffer, _quantity);
        }

        private void DecreaseQuantity() => ChangeQuantity(-1);

        private void IncreaseQuantity() => ChangeQuantity(1);

        private void ChangeQuantity(int delta)
        {
            if (_offer is null || FleaUIController.IsIndivisibleOffer(_offer)) return;
            var next = Mathf.Clamp(_quantity + delta, 1, _maximumQuantity);
            if (next == _quantity) return;
            _quantity = next;
            UpdateQuantityControls();
            UpdatePrice();
            UpdateBarterRequirements(_offer, _bindGeneration);
            var purchasable = _controller.CanPurchaseOfferQuantity(_offer, _quantity);
            _buy.interactable = purchasable;
            _buy.GetComponent<Image>().color = purchasable ? UiFactory.Accent : new Color(0.16f, 0.17f, 0.16f, 0.94f);
            var buyText = _buy.GetComponentInChildren<TextMeshProUGUI>();
            buyText.text = purchasable
                ? AlternativeLocale.Text("ui-buy", "КУПИТЬ")
                : AlternativeLocale.Text("ui-not-enough", "НЕ ХВАТАЕТ");
            buyText.color = purchasable ? UiFactory.Text : UiFactory.Muted;
            _onQuantityChanged(_offer, _quantity, _inCart);
            if (_inCart)
            {
                _onCart(_offer, _quantity);
            }
        }

        private void UpdateQuantityControls()
        {
            _quantityText.text = _quantity.ToString();
            var adjustable = _offer is not null && !FleaUIController.IsIndivisibleOffer(_offer) && _maximumQuantity > 1;
            _quantityMinus.interactable = adjustable && _quantity > 1;
            _quantityPlus.interactable = adjustable && _quantity < _maximumQuantity;
        }

        private void UpdatePrice()
        {
            if (_offer is null) return;
            if (UiFactory.TryGetOfferMoney(_offer, out var unitPrice, out var currency))
            {
                _price.text = UiFactory.FormatPrice(unitPrice * Math.Max(1, _quantity), currency);
                _price.fontSize = 15f;
            }
            else
            {
                _price.text = AlternativeLocale.Text("ui-barter", "БАРТЕР");
                _price.fontSize = 12f;
            }
        }

        private sealed class BarterRequirementTile
        {
            private readonly FleaUIController _controller;
            private readonly Image _image;
            private readonly Outline _outline;
            private readonly TextMeshProUGUI _quantity;
            private string _templateId = string.Empty;
            private int _generation;

            public RectTransform Rect { get; }

            public BarterRequirementTile(RectTransform parent, FleaUIController controller, TMP_FontAsset font)
            {
                _controller = controller;
                Rect = UiFactory.PanelRect("BarterRequirement", parent, new Color(0.045f, 0.052f, 0.050f, 0.98f));
                Rect.gameObject.AddComponent<RectMask2D>();
                _outline = Rect.gameObject.AddComponent<Outline>();
                _outline.effectDistance = new Vector2(1.5f, -1.5f);
                var imageRect = UiFactory.Rect("Item", Rect);
                UiFactory.Anchor(imageRect, 0.14f, 0.12f, 0.86f, 0.88f);
                _image = imageRect.gameObject.AddComponent<Image>();
                _image.preserveAspect = true;
                _image.raycastTarget = false;
                _quantity = UiFactory.TextLabel("Required", Rect, font, string.Empty, 9.5f,
                    TextAlignmentOptions.BottomRight, Color.white);
                UiFactory.Anchor(_quantity.rectTransform, 0.04f, 0.02f, 0.96f, 0.45f);
                _quantity.raycastTarget = false;
                var button = Rect.gameObject.AddComponent<Button>();
                button.onClick.AddListener(OpenRequirement);
                Rect.gameObject.AddComponent<EFT.UI.ButtonFeedback>();
            }

            public void Bind(string templateId, int required, bool satisfied, int overflow, int generation)
            {
                _templateId = templateId;
                _generation = generation;
                Rect.gameObject.SetActive(true);
                _outline.effectColor = satisfied
                    ? new Color(0.34f, 0.72f, 0.53f, 0.95f)
                    : new Color(0.78f, 0.25f, 0.20f, 0.95f);
                _quantity.text = overflow > 0 ? $"×{required}  +{overflow}" : $"×{required}";
                LoadSpriteAsync(templateId, generation);
            }

            public void Hide()
            {
                _templateId = string.Empty;
                _generation++;
                Rect.gameObject.SetActive(false);
            }

            private async void LoadSpriteAsync(string templateId, int generation)
            {
                var cacheKey = "barter-requirement:" + templateId;
                try
                {
                    if (!OfferSpriteCache.TryGetValue(cacheKey, out var sprite) || sprite == null)
                    {
                        sprite = await PersistentSpriteCache.LoadAsync(cacheKey);
                        if (sprite == null)
                        {
                            if (generation != _generation || templateId != _templateId || _image == null) return;
                            if (!OfferSpriteRequests.TryGetValue(cacheKey, out var request))
                            {
                                request = PreviewWorkScheduler.StartAsync(() =>
                                    ItemViewFactory.GetItemSpriteAsync(_controller.CreateDisplayItem(templateId), 1).AsManaged());
                                OfferSpriteRequests[cacheKey] = request;
                            }
                            sprite = await request;
                            OfferSpriteRequests.Remove(cacheKey);
                            if (sprite != null)
                            {
                                OfferSpriteCache[cacheKey] = sprite;
                                PersistentSpriteCache.Save(cacheKey, sprite);
                            }
                        }
                        else OfferSpriteCache[cacheKey] = sprite;
                    }

                    if (sprite == null || _image == null || generation != _generation || !string.Equals(templateId, _templateId, StringComparison.Ordinal)) return;
                    if (sprite.texture != null) sprite.texture.filterMode = FilterMode.Bilinear;
                    _image.sprite = sprite;
                    _image.color = Color.white;
                }
                catch (Exception exception)
                {
                    OfferSpriteRequests.Remove(cacheKey);
                    Plugin.Log.LogDebug($"Unable to render barter requirement {templateId}: {exception.GetBaseException().Message}");
                }
            }

            private void OpenRequirement()
            {
                if (!string.IsNullOrWhiteSpace(_templateId))
                    _controller.OpenTemplateAsync(_templateId).HandleExceptions();
            }
        }

        private void ReleaseIcon()
        {
            if (_icon is null) return;
            _icon.Kill();
            _icon = null;
        }
    }
}
