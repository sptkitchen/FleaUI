using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Comfort.Common;
using EFT;
using EFT.HandBook;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using EFT.UI.Ragfair;
using SPTushonka.Reflection.Il2Cpp;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FleaUI.Client;

internal sealed class SelectedItemView
{
    private readonly FleaUIController _controller;
    private readonly TextMeshProUGUI _title;
    private readonly TextMeshProUGUI _breadcrumb;
    private readonly HandbookItemPreview _handbookPreview;
    private readonly ContainerSlotsPreview _storagePreview;
    private readonly VirtualOfferList _offerList;
    private readonly TextMeshProUGUI _offersTitle;
    private readonly TextMeshProUGUI _offerStatus;
    private readonly RectTransform _previewRect;
    private readonly RectTransform _leftRect;
    private readonly TextMeshProUGUI _cartCount;
    private CatalogEntry? _entry;
    private Offer? _selected;
    private bool _specificationShown;
    private int _layoutGeneration;

    public SelectedItemView(RectTransform root, FleaUIController controller, TMP_FontAsset font, Action onBack)
    {
        _controller = controller;

        var content = UiFactory.Rect("SelectedCenteredContent", root);
        content.anchorMin = new Vector2(0.5f, 0f);
        content.anchorMax = new Vector2(0.5f, 1f);
        content.pivot = new Vector2(0.5f, 0.5f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        content.gameObject.AddComponent<CenteredMaxWidth>().Initialize(10000f, Plugin.SelectedItemSideMargin.Value);

        var back = UiFactory.Button("Back", content, font,
            "‹  " + AlternativeLocale.Text("ui-back", "НАЗАД"), () => onBack(), UiFactory.Panel, 14f);
        UiFactory.Anchor(back.transform.Cast<RectTransform>(), 0f, 0.935f, 0.105f, 0.987f);
        var backOutline = back.gameObject.AddComponent<Outline>();
        backOutline.effectColor = new Color(UiFactory.Accent.r, UiFactory.Accent.g, UiFactory.Accent.b, 0.48f);
        backOutline.effectDistance = new Vector2(1f, -1f);
        var cart = UiFactory.Button(
            "SelectedCart",
            content,
            font,
            string.Empty,
            () => controller.OpenSessionCartAsync().HandleExceptions(),
            UiFactory.Panel,
            18f);
        UiFactory.Anchor(cart.transform.Cast<RectTransform>(), 0.108f, 0.935f, 0.145f, 0.987f);
        var cartIconRect = UiFactory.Rect("BasketIcon", cart.transform);
        UiFactory.Anchor(cartIconRect, 0.12f, 0.15f, 0.72f, 0.85f);
        var cartIcon = cartIconRect.gameObject.AddComponent<Image>();
        cartIcon.preserveAspect = true;
        cartIcon.raycastTarget = false;
        if (InterfaceIconLoader.TryLoad(InterfaceIconLoader.Resolve("alternative-cart", string.Empty), out var basketSprite))
            cartIcon.sprite = basketSprite;
        _cartCount = UiFactory.TextLabel("CartCount", cart.transform, font, string.Empty, 10f,
            TextAlignmentOptions.BottomRight, new Color(0.92f, 0.84f, 0.58f));
        UiFactory.Anchor(_cartCount.rectTransform, 0.50f, 0.02f, 0.96f, 0.50f);
        _title = UiFactory.TextLabel("Title", content, font, string.Empty, 21f, TextAlignmentOptions.MidlineLeft, Color.white);
        UiFactory.Anchor(_title.rectTransform, 0.155f, 0.952f, 0.74f, 0.995f);
        _breadcrumb = UiFactory.TextLabel("Breadcrumb", content, font, string.Empty, 12f, TextAlignmentOptions.MidlineLeft, UiFactory.Muted);
        UiFactory.Anchor(_breadcrumb.rectTransform, 0.155f, 0.915f, 0.74f, 0.952f);

        // The native Handbook preview already draws its own EFT background. An
        // additional full-size translucent panel made the whole detail page look
        // like a loose sheet placed over the Flea screen.
        _leftRect = UiFactory.Rect("SelectedLeft", content);
        UiFactory.Anchor(_leftRect, 0f, 0.012f, 0.74f, 0.91f);
        var right = UiFactory.PanelRect("SelectedOffers", content, new Color(0.018f, 0.025f, 0.024f, 0.97f));
        UiFactory.Anchor(right, 0.752f, 0.012f, 1f, 0.91f);
        var rightOutline = right.gameObject.AddComponent<Outline>();
        rightOutline.effectColor = new Color(UiFactory.Border.r, UiFactory.Border.g, UiFactory.Border.b, 0.42f);
        rightOutline.effectDistance = new Vector2(1f, -1f);
        var topRule = UiFactory.PanelRect("TopRule", right, new Color(UiFactory.Accent.r, UiFactory.Accent.g, UiFactory.Accent.b, 0.62f));
        UiFactory.Anchor(topRule, 0f, 0.996f, 1f, 1f);
        var bottomRule = UiFactory.PanelRect("BottomRule", right, new Color(UiFactory.Border.r, UiFactory.Border.g, UiFactory.Border.b, 0.45f));
        UiFactory.Anchor(bottomRule, 0f, 0f, 1f, 0.003f);
        _offersTitle = UiFactory.TextLabel("OffersTitle", right, font,
            AlternativeLocale.Text("ui-offers", "ПРЕДЛОЖЕНИЯ"), 16f, TextAlignmentOptions.Center, Color.white);
        UiFactory.Anchor(_offersTitle.rectTransform, 0f, 0.935f, 0.84f, 1f);
        var refresh = UiFactory.Button("RefreshOffers", right, font, "↻", Reload, UiFactory.Panel, 18f);
        UiFactory.Anchor(refresh.transform.Cast<RectTransform>(), 0.855f, 0.945f, 0.975f, 0.992f);
        var offerListRoot = UiFactory.Rect("OfferList", right);
        UiFactory.Anchor(offerListRoot, 0.01f, 0.01f, 0.99f, 0.935f);
        _offerList = offerListRoot.gameObject.AddComponent<VirtualOfferList>();
        _offerList.Initialize(controller, font, SelectOffer, PurchaseOffer, SetOfferCartQuantity, RemoveOfferFromCart);
        _offerStatus = UiFactory.TextLabel(
            "OfferStatus",
            right,
            font,
            AlternativeLocale.Text("ui-no-offers",
                "ЭТОТ ПРЕДМЕТ НЕЛЬЗЯ КУПИТЬ НА БАРАХОЛКЕ\n\nСейчас для него нет предложений."),
            16f,
            TextAlignmentOptions.Center,
            UiFactory.Muted);
        UiFactory.Anchor(_offerStatus.rectTransform, 0.08f, 0.36f, 0.92f, 0.64f);
        _offerStatus.gameObject.SetActive(false);

        // Clone the embedded Handbook preview, not the modal Inspect window. This is
        // the native borderless composition used by EFT's Handbook description pane.
        var template = Resources.FindObjectsOfTypeAll<HandbookItemPreview>()
            .FirstOrDefault(preview => preview is not null
                && preview._itemSpecificationPanel is not null
                && !preview.name.StartsWith("FleaUI", StringComparison.Ordinal))
            ?? throw new InvalidOperationException("EFT HandbookItemPreview template is not available.");
        _handbookPreview = UnityEngine.Object.Instantiate(template, _leftRect, false);
        _handbookPreview.name = "FleaUIHandbookPreview";
        _previewRect = _handbookPreview.transform.Cast<RectTransform>();
        UiFactory.Anchor(_previewRect, 0.005f, 0.005f, 0.995f, 0.995f);
        _handbookPreview.Show(controller.ItemUiContext);
        _storagePreview = UiFactory.Rect("StorageSlots", _leftRect).gameObject.AddComponent<ContainerSlotsPreview>();
        _storagePreview.raycastTarget = false;
        _storagePreview.Clear();
    }

    public void Show(CatalogEntry entry, IReadOnlyList<Offer> offers, Offer? selected)
    {
        _layoutGeneration++;
        _storagePreview.Clear();
        _entry = entry;
        _title.text = entry.Name;
        _breadcrumb.text = string.IsNullOrEmpty(entry.SubcategoryName)
            ? entry.CategoryName
            : $"{entry.CategoryName}  ›  {entry.SubcategoryName}";
        _offerList.SetOffers(offers, selected);
        _offerStatus.gameObject.SetActive(offers.Count == 0);
        // Do not scan the player's barter inventory for every listing merely to
        // build the title. Visible rows resolve affordability through the cached
        // stash index below.
        var availableCount = offers.Count(_controller.CanPurchaseOffer);
        _offersTitle.text = offers.Count > 0 && availableCount == 0
            ? AlternativeLocale.Text("ui-offers-unavailable", "ПРЕДЛОЖЕНИЯ  •  ПОКУПКА НЕДОСТУПНА")
            : AlternativeLocale.Text("ui-offers", "ПРЕДЛОЖЕНИЯ");
        if (selected is not null && _controller.CanPurchaseOfferQuantity(selected))
        {
            SelectOffer(selected);
        }
        else
        {
            _selected = selected;
            try
            {
                // A locked/expired listing can contain only the weapon receiver.
                // The detail preview should still explain the catalog item, so use
                // EFT's canonical preset until the player explicitly selects a row.
                var fallback = _controller.CreateDisplayItem(entry.TemplateId);
                ShowNativeSpecification(fallback);
            }
            catch (Exception exception)
            {
                Plugin.Log.LogWarning($"Unable to show catalog-only item {entry.TemplateId}: {exception.GetBaseException().Message}");
                ClearSpecification();
            }
        }
    }

    public void Reload()
    {
        if (_entry is not null)
        {
            _controller.OpenSelectedAsync(_entry, _selected?.Id, recordHistory: false).HandleExceptions();
        }
    }

    private void SelectOffer(Offer offer)
    {
        _selected = offer;
        _offerList.SetSelected(offer);
        ShowNativeSpecification(offer.Item);
    }

    private void PurchaseOffer(Offer offer, int quantity)
    {
        // The Buy button belongs to an individual virtualized row. Make that row
        // authoritative before purchase instead of relying on an older selection.
        if (_selected is null || !string.Equals(_selected.Id, offer.Id, StringComparison.Ordinal))
        {
            SelectOffer(offer);
        }

        _controller.Purchase(offer, quantity);
    }

    private void SetOfferCartQuantity(Offer offer, int quantity)
    {
        if (!_controller.CanPurchaseOffer(offer))
        {
            _controller.ShowUnavailableOfferMessage(offer);
            return;
        }

        if (_selected is null || !string.Equals(_selected.Id, offer.Id, StringComparison.Ordinal))
        {
            SelectOffer(offer);
        }
        _controller.SetOfferCartQuantity(offer, _entry?.Name ?? offer.Item.Name.Localized(), quantity);
        _offerList.SetInCart(offer, quantity);
    }

    private void RemoveOfferFromCart(Offer offer)
    {
        _controller.RemoveOfferFromCart(offer);
        _offerList.RemoveFromCart(offer);
    }

    private void ShowNativeSpecification(Item item)
    {
        BrandHooks.Bind(_leftRect, item.TemplateId, 2);
        _layoutGeneration++;
        _storagePreview.Clear();
        try
        {
            ClearSpecification();

            item.UpdateAttributes();
            _storagePreview.Show(item, _leftRect);
            SetModelPreviewWidth(_handbookPreview._itemSpecificationPanel);
            _specificationShown = true;
            _handbookPreview.ChooseEntity(item);
            // Hide this redundant action at the native interaction source so a
            // wishlist or availability redraw cannot bring it back later.
            var itemContext = new DefaultItemContext(item, EItemViewType.Handbook);
            _handbookPreview._itemSpecificationPanel._interactionButtonsContainer.Show(
                new HandbookContextInteractions(itemContext, _controller.ItemUiContext),
                prohibitedInteractions: new Il2CppSystem.Collections.Generic.List<EItemInfoButton> { EItemInfoButton.Inspect, EItemInfoButton.FilterSearch },
                item: item,
                autoClose: false);
            CompactNativeSpecification(item);
        }
        catch (Exception exception)
        {
            _storagePreview.Clear();
            SetModelPreviewWidth(_handbookPreview._itemSpecificationPanel);
            Plugin.Log.LogWarning($"Native EFT item specification failed: {exception}");
            ClearSpecification();
        }
    }

    private void CompactNativeSpecification(Item item)
    {
        var panel = _handbookPreview._itemSpecificationPanel;
        var labels = panel._itemLabels;

        // The external Flea header already carries both values. Keeping the Handbook
        // copies wastes the most valuable vertical space in the preview.
        labels._caption.gameObject.SetActive(false);
        labels._itemType.gameObject.SetActive(false);
        labels._description.gameObject.SetActive(true);
        labels._description.maxVisibleLines = 3;
        labels._description.overflowMode = TextOverflowModes.Ellipsis;
        labels._description.fontSize = 11.5f;
        var captionBar = labels._caption.transform.parent;
        if (captionBar != labels.transform && !labels._previewPanel.transform.IsChildOf(captionBar))
        {
            captionBar.gameObject.SetActive(false);
        }
        labels.SetWeightText(item.GetSingleItemWeightString() + " kg".Localized());

        if (labels._previewPanel is not null)
        {
            var previewRect = labels._previewPanel.GetComponent<RectTransform>();
            previewRect.anchorMin = new Vector2(0f, previewRect.anchorMin.y);
            previewRect.anchorMax = new Vector2(1f, previewRect.anchorMax.y);
            previewRect.offsetMin = new Vector2(0f, previewRect.offsetMin.y);
            previewRect.offsetMax = new Vector2(0f, previewRect.offsetMax.y);
            if (previewRect.GetComponent<RectMask2D>() is null)
            {
                previewRect.gameObject.AddComponent<RectMask2D>();
            }

            var previewElement = previewRect.GetComponent<LayoutElement>() ?? previewRect.gameObject.AddComponent<LayoutElement>();
            previewElement.minHeight = _storagePreview.HasStorage ? 320f : 190f;
            previewElement.preferredHeight = _storagePreview.HasStorage
                ? Mathf.Clamp(_leftRect.rect.height * 0.58f, 340f, 500f)
                : 215f;
            previewElement.flexibleHeight = 0f;
        }

        panel._masteringPanel.SetActive(false);
        panel._masteringBg.gameObject.SetActive(false);
        panel._charMastering.gameObject.SetActive(false);

        if (panel._modsScrollBar is not null)
        {
            panel._modsScrollBar.gameObject.SetActive(false);
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(panel.transform.Cast<RectTransform>());
        var expectsMods = item.TryCast<Weapon>() is Weapon;
        if (expectsMods)
        {
            RestoreModArea(panel);
        }

        var generation = ++_layoutGeneration;
        _handbookPreview.StartCoroutine(ApplyDeferredNativeLayout(panel, generation, expectsMods, item).ToIl2Cpp());
    }

    private IEnumerator ApplyDeferredNativeLayout(ItemSpecificationPanel panel, int generation, bool expectsMods, Item item)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        if (generation != _layoutGeneration || panel is null || panel._item?.TemplateId.ToString() != item.TemplateId.ToString()) yield break;

        PlaceInteractionButtonsInPreviewCorner(panel);
        BuildCharacteristicColumns(panel);

        // Weapon slots are populated by the native preview after ChooseEntity().
        // Do not interpret an early empty frame as a weapon without components.
        if (expectsMods)
        {
            for (var attempt = 0; attempt < 12 && CountVisibleMods(panel) == 0; attempt++)
            {
                yield return new WaitForEndOfFrame();
                if (generation != _layoutGeneration || panel is null) yield break;
            }
        }

        CompactModStrip(panel, expectsMods);
        yield return new WaitForEndOfFrame();
        if (generation != _layoutGeneration || panel is null) yield break;
        ApplyMaximumSafeWeaponZoom(panel, item);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(panel.transform.Cast<RectTransform>());
        _storagePreview.AttachToPreview(panel._itemLabels._previewPanel.transform.Cast<RectTransform>(),
            panel._interactionButtonsContainer._buttonsContainer);
    }

    private static void ApplyMaximumSafeWeaponZoom(ItemSpecificationPanel panel, Item item)
    {
        if (item.TryCast<Weapon>() is not Weapon || panel?._itemLabels is null) return;
        // WeaponPreview itself backs the camera away until the complete bounds fit,
        // so a deliberately large positive delta means "largest safe fit" without
        // clipping long barrels or stocks. This must run after the native preview
        // has produced its bounds; calling it immediately after ChooseEntity is lost.
        var zoomEvent = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
        {
            scrollDelta = new Vector2(0f, 10f),
        };
        panel._itemLabels.Zoom(zoomEvent);

        // EFT's native fit leaves a very large presentation margin. Preserve its
        // complete-bounds calculation, then move only the preview camera 30% closer.
        // Doing this after the mod strip has settled prevents the model rebuild from
        // silently restoring the old distance on the following frame.
        var camera = panel._itemLabels._weaponPreview?.WeaponPreviewCamera;
        if (camera is null) return;
        var position = camera.transform.localPosition;
        position.z = Mathf.Clamp(position.z * 0.70f, -2.7f, -0.45f);
        camera.transform.localPosition = position;
    }

    private void SetModelPreviewWidth(ItemSpecificationPanel panel)
    {
        var camera = panel._cameraImage.GetComponent<RectTransform>();
        if (camera is not null)
        {
            camera.anchorMin = Vector2.zero;
            camera.anchorMax = new Vector2(_storagePreview.HasStorage ? 0.68f : 1f, 1f);
            camera.offsetMin = Vector2.zero;
            camera.offsetMax = Vector2.zero;
        }
    }

    private void PlaceInteractionButtonsInPreviewCorner(ItemSpecificationPanel panel)
    {
        var preview = _leftRect;
        SetModelPreviewWidth(panel);

        var buttons = panel._interactionButtonsContainer._buttonsContainer;
        var oldHolder = buttons.parent?.TryCast<RectTransform>();
        var holder = preview.Find("AlternativeActionButtonsAnchor")?.TryCast<RectTransform>();
        if (holder is null)
        {
            holder = UiFactory.Rect("AlternativeActionButtonsAnchor", preview);
        }
        holder.anchorMin = Vector2.one;
        holder.anchorMax = Vector2.one;
        holder.pivot = Vector2.one;
        holder.sizeDelta = new Vector2(194f, 164f);
        holder.anchoredPosition = new Vector2(-12f, -12f);
        holder.SetAsLastSibling();

        buttons.SetParent(holder, false);
        UiFactory.Stretch(buttons);
        var positionLock = buttons.GetComponent<PreviewActionButtonsLock>() ?? buttons.gameObject.AddComponent<PreviewActionButtonsLock>();
        positionLock.Initialize(holder);
        foreach (var layout in buttons.GetComponents<LayoutGroup>()) layout.enabled = false;
        var grid = buttons.GetComponent<GridLayoutGroup>() ?? buttons.gameObject.AddComponent<GridLayoutGroup>();
        grid.enabled = true;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 1;
        grid.padding = new RectOffset(0, 0, 0, 0);
        grid.spacing = new Vector2(0f, 4f);
        grid.cellSize = new Vector2(190f, 28f);
        foreach (var child in Children(buttons))
        {
            var element = child.GetComponent<LayoutElement>();
            if (element is not null)
            {
                element.ignoreLayout = false;
                element.minWidth = 0f;
                element.preferredWidth = 190f;
                element.flexibleWidth = 0f;
            }
        }

        // Keep the native controller alive so it can update button state, but remove
        // the abandoned backing graphics after detaching the visible button grid.
        foreach (var graphic in panel._interactionButtonsContainer.GetComponents<Graphic>())
        {
            graphic.enabled = false;
        }
        if (oldHolder is not null && oldHolder != holder)
            foreach (var graphic in oldHolder.GetComponents<Graphic>()) graphic.enabled = false;
        LayoutRebuilder.ForceRebuildLayoutImmediate(buttons);
    }

    public void SetCartCount(int count) =>
        _cartCount.text = count > 0 ? count.ToString() : string.Empty;

    private static System.Collections.Generic.IEnumerable<Transform> Children(Transform parent)
    {
        for (var index = 0; index < parent.childCount; index++) yield return parent.GetChild(index);
    }

    private static int CountVisibleMods(ItemSpecificationPanel panel) =>
        Children(panel._modsContainer).Count(child => child.gameObject.activeSelf);

    private static void RestoreModArea(ItemSpecificationPanel panel)
    {
        panel._modsPanel.gameObject.SetActive(true);
        foreach (var graphic in panel._modsPanel.GetComponents<Graphic>()) graphic.enabled = true;
        foreach (var layout in panel._modsContainer.GetComponents<LayoutGroup>()) layout.enabled = true;
        var nativeFitter = panel._modsContainer.GetComponent<ContentSizeFitter>();
        if (nativeFitter is not null) nativeFitter.enabled = true;

        var containerElement = panel._modsContainer.GetComponent<LayoutElement>() ??
            panel._modsContainer.gameObject.AddComponent<LayoutElement>();
        containerElement.minHeight = 62f;
        containerElement.preferredHeight = 62f;
        containerElement.flexibleHeight = 0f;

        if (panel._modsPanel?.TryCast<RectTransform>() is RectTransform modsPanel)
        {
            var panelElement = modsPanel.GetComponent<LayoutElement>() ?? modsPanel.gameObject.AddComponent<LayoutElement>();
            panelElement.minHeight = 62f;
            panelElement.preferredHeight = 62f;
            panelElement.flexibleHeight = 0f;
        }
    }

    private static void CompactModStrip(ItemSpecificationPanel panel, bool expectsMods)
    {
        var container = panel._modsContainer;
        if (expectsMods) RestoreModArea(panel);
        Canvas.ForceUpdateCanvases();
        var panelWidth = Mathf.Max(600f, (panel.transform.Cast<RectTransform>()).rect.width - 18f);
        var specificationElement = panel.GetComponent<LayoutElement>();
        if (specificationElement is not null)
        {
            // EFT sizes this panel for at most three rows of mod slots. That minimum
            // width is what made complex weapons such as the G28 wrap into 3-4 rows.
            specificationElement.minWidth = 0f;
            specificationElement.preferredWidth = panelWidth;
            specificationElement.flexibleWidth = 1f;
        }
        if (panel._modsPanel?.TryCast<RectTransform>() is RectTransform modsPanel)
        {
            modsPanel.anchorMin = new Vector2(0f, modsPanel.anchorMin.y);
            modsPanel.anchorMax = new Vector2(1f, modsPanel.anchorMax.y);
            modsPanel.offsetMin = new Vector2(0f, modsPanel.offsetMin.y);
            modsPanel.offsetMax = new Vector2(0f, modsPanel.offsetMax.y);
        }

        foreach (var layout in container.GetComponents<LayoutGroup>()) layout.enabled = false;
        var fitter = container.GetComponent<ContentSizeFitter>();
        if (fitter is not null) fitter.enabled = false;

        var activeChildren = Children(container).Where(child => child.gameObject.activeSelf).ToArray();
        var count = activeChildren.Length;
        if (count == 0)
        {
            if (expectsMods)
            {
                // Keep the native slot area alive. A later native refresh can still
                // populate it; collapsing it here permanently hid weapon components.
                RestoreModArea(panel);
                return;
            }

            var emptyElement = container.GetComponent<LayoutElement>() ?? container.gameObject.AddComponent<LayoutElement>();
            emptyElement.minHeight = 0f;
            emptyElement.preferredHeight = 0f;
            emptyElement.flexibleHeight = 0f;
            if (panel._modsPanel?.TryCast<RectTransform>() is RectTransform emptyModsPanel)
            {
                var emptyModsElement = emptyModsPanel.GetComponent<LayoutElement>() ?? emptyModsPanel.gameObject.AddComponent<LayoutElement>();
                emptyModsElement.minHeight = 0f;
                emptyModsElement.preferredHeight = 0f;
                emptyModsElement.flexibleHeight = 0f;
                foreach (var graphic in emptyModsPanel.GetComponents<Graphic>()) graphic.enabled = false;
            }
            return;
        }
        var grid = container.GetComponent<GridLayoutGroup>() ?? container.gameObject.AddComponent<GridLayoutGroup>();
        grid.enabled = true;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.padding = new RectOffset(0, 0, 0, 0);
        grid.spacing = new Vector2(3f, 3f);
        const float slotSize = 62f;
        var oneRowCapacity = Mathf.Max(1, Mathf.FloorToInt((panelWidth + grid.spacing.x) / (slotSize + grid.spacing.x)));
        // When a second row is needed, balance it instead of leaving a nearly full
        // first row and one orphan icon below it.
        var columns = count <= oneRowCapacity ? count : Mathf.CeilToInt(count / 2f);
        grid.constraintCount = Mathf.Max(1, columns);
        grid.cellSize = new Vector2(slotSize, slotSize);
        var rows = Mathf.CeilToInt(count / (float)Mathf.Max(1, columns));

        foreach (var child in activeChildren)
        {
            child.localScale = Vector3.one;
            var childRect = child.Cast<RectTransform>();
            childRect.sizeDelta = new Vector2(slotSize, slotSize);
            var childElement = child.GetComponent<LayoutElement>();
            if (childElement is not null)
            {
                childElement.ignoreLayout = false;
                childElement.minWidth = slotSize;
                childElement.preferredWidth = slotSize;
                childElement.minHeight = slotSize;
                childElement.preferredHeight = slotSize;
            }
        }

        container.anchorMin = new Vector2(0f, container.anchorMin.y);
        container.anchorMax = new Vector2(0f, container.anchorMax.y);
        container.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, panelWidth);

        var element = container.GetComponent<LayoutElement>() ?? container.gameObject.AddComponent<LayoutElement>();
        var stripHeight = rows * slotSize + Mathf.Max(0, rows - 1) * grid.spacing.y;
        element.minHeight = stripHeight;
        element.preferredHeight = stripHeight;
        element.flexibleHeight = 0f;
        if (panel._modsPanel?.TryCast<RectTransform>() is RectTransform sizedModsPanel)
        {
            var modsElement = sizedModsPanel.GetComponent<LayoutElement>() ?? sizedModsPanel.gameObject.AddComponent<LayoutElement>();
            modsElement.minHeight = stripHeight;
            modsElement.preferredHeight = stripHeight;
            modsElement.flexibleHeight = 0f;
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(container);
    }

    private static void ResetCharacteristicPresentation(ItemSpecificationPanel panel)
    {
        var container = panel._charPanelContainer.Cast<RectTransform>();
        if (container.parent?.TryCast<RectTransform>() is not RectTransform parent) return;
        for (var index = parent.childCount - 1; index >= 0; index--)
        {
            var child = parent.GetChild(index);
            if (!string.Equals(child.name, "AlternativeCharacteristicColumns", StringComparison.Ordinal)) continue;
            child.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(child.gameObject);
        }

        container.gameObject.SetActive(true);
        foreach (var layout in container.GetComponents<LayoutGroup>()) layout.enabled = true;
        var nativeFitter = container.GetComponent<ContentSizeFitter>();
        if (nativeFitter is not null) nativeFitter.enabled = true;
        var nativeElement = container.GetComponent<LayoutElement>();
        if (nativeElement is not null)
        {
            nativeElement.ignoreLayout = false;
            nativeElement.minHeight = -1f;
            nativeElement.preferredHeight = -1f;
            nativeElement.flexibleHeight = -1f;
        }
    }

    private static void BuildCharacteristicColumns(ItemSpecificationPanel panel)
    {
        var container = panel._charPanelContainer.Cast<RectTransform>();
        if (container.parent?.TryCast<RectTransform>() is not RectTransform parent) return;

        Canvas.ForceUpdateCanvases();
        // ClearEntity can leave old rows in the transform hierarchy until Unity
        // releases them. Only copy views owned by this binding, in layout order.
        var current = new HashSet<int>();
        var full = panel._fullBarAttributeViewers;
        var compact = panel._compactBarAttributeViewers;
        var dropdowns = panel._createdCompatibleAttrivieViewers;
        if (full is { IsAlive: true })
            for (var i = 0; i < full.Count; i++) Include(full.ViewAt(i));
        if (compact is { IsAlive: true })
            for (var i = 0; i < compact.Count; i++) Include(compact.ViewAt(i));
        if (dropdowns is { IsAlive: true })
            for (var i = 0; i < dropdowns.Count; i++) Include(dropdowns.ViewAt(i));
        Include(panel._charDurability);
        Include(panel._examineCharacteristicPanel);

        void Include(Component? view)
        {
            if (view == null) return;
            var row = view.transform;
            while (row != null && row.parent != container) row = row.parent;
            if (row != null) current.Add(row.GetInstanceID());
        }

        var activeChildren = Children(container)
            .Where(child => child.gameObject.activeSelf && current.Contains(child.GetInstanceID())).ToArray();
        var count = activeChildren.Length;
        if (count == 0)
        {
            container.gameObject.SetActive(false);
            return;
        }

        var root = UiFactory.Rect("AlternativeCharacteristicColumns", parent);
        root.SetSiblingIndex(container.GetSiblingIndex());
        root.anchorMin = container.anchorMin;
        root.anchorMax = container.anchorMax;
        root.pivot = container.pivot;
        root.anchoredPosition = container.anchoredPosition;
        root.sizeDelta = container.sizeDelta;

        const float rowHeight = 26f;
        const float rowSpacing = 2f;
        var firstColumnCount = Mathf.CeilToInt(count * 0.5f);
        var totalHeight = firstColumnCount * rowHeight + Mathf.Max(0, firstColumnCount - 1) * rowSpacing;
        root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, totalHeight);
        var rootElement = root.gameObject.AddComponent<LayoutElement>();
        rootElement.minHeight = totalHeight;
        rootElement.preferredHeight = totalHeight;
        rootElement.flexibleHeight = 0f;

        var horizontal = root.gameObject.AddComponent<HorizontalLayoutGroup>();
        horizontal.padding = new RectOffset(0, 0, 0, 0);
        horizontal.spacing = 6f;
        horizontal.childControlWidth = true;
        horizontal.childControlHeight = true;
        horizontal.childForceExpandWidth = true;
        horizontal.childForceExpandHeight = false;

        var columns = new RectTransform[2];
        for (var column = 0; column < columns.Length; column++)
        {
            columns[column] = UiFactory.Rect(column == 0 ? "Left" : "Right", root);
            var columnElement = columns[column].gameObject.AddComponent<LayoutElement>();
            columnElement.minWidth = 0f;
            columnElement.preferredWidth = 0f;
            columnElement.flexibleWidth = 1f;
            columnElement.minHeight = totalHeight;
            columnElement.preferredHeight = totalHeight;
            var vertical = columns[column].gameObject.AddComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(0, 0, 0, 0);
            vertical.spacing = rowSpacing;
            vertical.childControlWidth = true;
            vertical.childControlHeight = true;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;
        }

        for (var index = 0; index < activeChildren.Length; index++)
        {
            var column = index < firstColumnCount ? 0 : 1;
            var clone = UnityEngine.Object.Instantiate(activeChildren[index].gameObject, columns[column], false);
            clone.name = activeChildren[index].name + "_Alternative";
            clone.SetActive(true);
            clone.transform.localScale = Vector3.one;
            var cloneElement = clone.GetComponent<LayoutElement>() ?? clone.AddComponent<LayoutElement>();
            cloneElement.ignoreLayout = false;
            cloneElement.minWidth = 0f;
            cloneElement.preferredWidth = 0f;
            cloneElement.flexibleWidth = 1f;
            cloneElement.minHeight = rowHeight;
            cloneElement.preferredHeight = rowHeight;
            cloneElement.flexibleHeight = 0f;
        }

        container.gameObject.SetActive(false);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(root);
        LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
    }

    public void Close()
    {
        _layoutGeneration++;
        _storagePreview.Clear();
        ClearSpecification();
    }

    private void ClearSpecification()
    {
        if (!_specificationShown) return;
        // Restore the native container before EFT tears down its view lists.
        ResetCharacteristicPresentation(_handbookPreview._itemSpecificationPanel);
        _handbookPreview.ClearEntity();
        _specificationShown = false;
    }
}

internal sealed class PreviewActionButtonsLock : MonoBehaviour
{
    public PreviewActionButtonsLock(System.IntPtr ptr) : base(ptr) { }
    private RectTransform _rect = null!;
    private RectTransform _holder = null!;

    public void Initialize(RectTransform holder)
    {
        _rect = transform.Cast<RectTransform>();
        _holder = holder;
        Apply();
    }

    private void LateUpdate() => Apply();

    private void Apply()
    {
        if (_rect is null || _holder is null) return;
        if (_rect.parent != _holder) _rect.SetParent(_holder, false);
        _rect.anchorMin = Vector2.zero;
        _rect.anchorMax = Vector2.one;
        _rect.pivot = new Vector2(0.5f, 0.5f);
        _rect.offsetMin = Vector2.zero;
        _rect.offsetMax = Vector2.zero;
        _rect.localScale = Vector3.one;
    }
}
