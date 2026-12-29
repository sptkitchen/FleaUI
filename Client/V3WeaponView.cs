using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
using UnityEngine.EventSystems;
using WeaponPreview = EFT.UI.WeaponModding.WeaponPreview;
using static FleaUI.Client.V3Surface;
using static FleaUI.Client.AlternativeLocale;

namespace FleaUI.Client;

internal sealed partial class V3WeaponView
{
    private string Template => _entry.TemplateId;
    private readonly RectTransform _root, _page, _meter, _brand, _pocketButton;
    private readonly RectTransform _hero;
    private AmmoSelectedItemView? _ammoView;
    private Ammo? _ammo;
    private readonly Image _track;
    private readonly ContainerSlotsPreview _storage;
    private bool _pinned, _restoreScroll;
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<CatalogEntry, ViewState> _states = new();
    private sealed record ViewState(Page Tab, int Group, float Offers, float Deck, Dictionary<string, int> Counts, bool Pinned);
    private readonly FleaUIController _controller;
    private readonly FleaUIRoot _owner;
    private readonly TMP_FontAsset _font;
    private readonly NativePreviewPane _preview;
    private readonly Image _favorite;
    private readonly TextMeshProUGUI _name, _category, _caption, _condition;
    private readonly Image _fallback;
    private readonly RawImage _canvas, _spotlight;
    private readonly Image _ambient;
    private int _themeRevision = -1;
    private readonly CanvasGroup _cameraGroup;
    private readonly Dictionary<string, Sprite> _sprites = new();
    private CatalogEntry _entry = null!;
    private IReadOnlyList<CatalogEntry> _catalog = Array.Empty<CatalogEntry>();
    private Offer? _selected;
    private Item _item = null!;
    private Slot[] _slots = Array.Empty<Slot>();
    private bool _examined;
    private int _generation;
    private bool _fadingOut;
    private bool Active => _root != null && _root.gameObject.activeSelf && _selectedView;
    private bool _selectedView;
    private TextMeshProUGUI Text(Transform parent, string value, float x, float y, float w, float h,
        float size = 15, Color? color = null, bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        => Label(parent, _font, value, x, y, w, h, size, color ?? Ink, bold, align);

    private TextMeshProUGUI Button(Transform parent, string value, float x, float y, float w, float h,
        Action action, bool border = true, float size = 15, Action<bool>? onHover = null)
    {
        var rect = Box(parent, "Action", x, y, w, h);
        var hit = Paint(rect, border ? Dark : Rgb(0x567870, .02f));
        if (border) Frame(rect);
        var label = Text(rect, value, 2, 0, w - 4, h, size, Ink, false, TextAlignmentOptions.Center);
        Click(hit, action, onHover: onHover);
        return label;
    }

    private static Image Icon(Transform parent, float x, float y, float w, float h)
    {
        var image = Fill(parent, x, y, w, h, Color.white);
        image.preserveAspect = true;
        image.enabled = false;
        return image;
    }

    private static void Basket(Transform parent, float x, float y)
    {
        if (!InterfaceIconLoader.TryLoad(InterfaceIconLoader.Resolve("alternative-cart", string.Empty), out var sprite)) return;
        var icon = Icon(parent, x, y, 19, 19);
        icon.sprite = sprite;
        icon.color = Ink;
        icon.enabled = true;
    }

    public V3WeaponView(RectTransform root, FleaUIController controller, TMP_FontAsset font, FleaUIRoot owner)
    {
        _root = root;
        _font = font;
        _controller = controller;
        _owner = owner;
        ReadTheme();
        _canvas = FinishPanel(root, Finish.Canvas);
        _page = PageLayout(root);

        var catalog = Box(_page, "ItemCategory", 42, 6, 116, 40);
        Click(Paint(catalog, Tile), controller.OpenItemCategory);
        FleaUIRoot.AddGridIcon(catalog, 11, 10);
        Text(catalog, Select("Каталог", "Catalog"), 38, 0, 76, 40, 16);
        _caption = Text(_page, "", 167, 6, 1010, 40, 16, Soft);
        Button(_page, Select("По связи", "Linked search"), 1200, 7, 136, 37,
            () => Interact(EItemInfoButton.LinkedSearch), false);
        Button(_page, Select("По необходимости", "Required search"), 1340, 7, 218, 37,
            () => Interact(EItemInfoButton.NeededSearch), false);

        var hero = _hero = Box(_page, "Item", 42, 56, 1040, 410);
        _ambient = Paint(hero, Dark);
        _spotlight = FinishPanel(hero, Finish.Spotlight);
        _fallback = Icon(hero, 103, 39, 834, 304);
        var viewport = Box(hero, "LiveModel", 1, 1, 1038, 408);
        UiFactory.Stretch(viewport, 1);
        _cameraGroup = viewport.gameObject.AddComponent<CanvasGroup>();
        _preview = new NativePreviewPane(viewport, controller.ItemUiContext);
        // A single, stable hit surface for this viewport. EFT can rebuild the
        // handbook drag target when switching listings or opening an inspect window.
        var input = UiFactory.Rect("ModelInput", viewport);
        UiFactory.Stretch(input);
        Paint(input, Color.clear, true);
        var events = input.gameObject.AddComponent<EventTrigger>();
        var drag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
        drag.callback.AddListener((Action<BaseEventData>)(e => RotateModel(e.Cast<PointerEventData>())));
        events.triggers.Add(drag);
        var scroll = new EventTrigger.Entry { eventID = EventTriggerType.Scroll };
        scroll.callback.AddListener((Action<BaseEventData>)(e => ZoomModel(e.Cast<PointerEventData>())));
        events.triggers.Add(scroll);
        _category = Text(hero, "", 25, 16, 580, 26, 14, Rgb(0xb4cdc7));
        _category.characterSpacing = 4;
        _name = Text(hero, "", 24, 40, 439, 53, 44, Rgb(0xf1f0e5), true);
        _name.enableAutoSizing = true;
        _name.fontSizeMin = 20;
        _name.fontSizeMax = 44;
        _name.rectTransform.localScale = new Vector3(.83f, 1, 1);
        foreach (var x in new[] { 27, 1013 })
        {
            Fill(hero, x - 8, 194, 16, 1, Rgb(0xb4d8cb, .41f));
            Fill(hero, x, 187, 1, 15, Rgb(0xb4d8cb, .41f));
        }
        var wish = Box(hero, "Wishlist", 919, 22, 42, 42);
        Frame(wish);
        Click(Paint(wish, Dark), ToggleFavorite);
        _favorite = Icon(wish, 11, 11, 20, 20);
        var actions = Button(hero, "+", 973, 22, 42, 42, () => Context(_item, Input.mousePosition), true, 21)
            .transform.parent.Cast<RectTransform>();
        actions.anchorMin = actions.anchorMax = Vector2.one;
        actions.anchoredPosition = new Vector2(-67, -22);
        _brand = Box(hero, "Maker", 18, -71, 600, 130);
        _brand.anchorMin = _brand.anchorMax = Vector2.zero;
        _brand.localScale = new Vector3(.57f, .57f, 1);
        _track = Fill(hero, 189, -39, 90, 5, Rgb(0x425753));
        _meter = Fill(hero, 189, -39, 90, 5, Accent).rectTransform;
        _condition = Text(hero, "", 292, -57, 188, 38, 15, Accent, true);
        foreach (var t in new[] { _track.rectTransform, _meter, _condition.rectTransform })
            t.anchorMin = t.anchorMax = Vector2.zero;
        _storage = Box(hero, "Storage", 775, 121, 240, 197).gameObject.AddComponent<ContainerSlotsPreview>();
        _pocketButton = Button(hero, Select("Карманы", "Pockets"), 875, 329, 140, 35, () =>
        {
            _pinned = !_pinned;
            _storage.gameObject.SetActive(_pinned);
        }, onHover: over => _storage.gameObject.SetActive(_pinned || over)).transform.parent.Cast<RectTransform>();
        _pocketButton.anchorMin = _pocketButton.anchorMax = new Vector2(1, 0);
        _pocketButton.anchoredPosition = new Vector2(-165, 55);
        _storage.rectTransform.anchorMin = _storage.rectTransform.anchorMax = new Vector2(1, 0);
        _storage.rectTransform.anchoredPosition = new Vector2(-265, 263);
        wish.anchorMin = wish.anchorMax = Vector2.one;
        wish.anchoredPosition = new Vector2(-121, -22);
        Frame(hero);
        BuildTabs();
        BuildOffers();
    }

    public void Resize()
    {
        FitPage(_page);
        var spare = SpareSpace(_page);
        Place(_hero, 42 - spare.x / 2, 56 - spare.y / 2, 1040 + spare.x, 410 + spare.y);
        Place(_fallback.rectTransform, 103 + spare.x / 2, 53 + spare.y / 2, 834, 304);
        ResizeOffers(spare);
        ResizeDetails(_tab == Page.Ballistics, spare);
        _ammoView?.Resize(spare);
    }

    public void Show(CatalogEntry entry, IReadOnlyList<Offer> offers, Offer? selected,
        IReadOnlyList<CatalogEntry> catalog, bool restore)
    {
        Resize();
        _entry = entry;
        _hero.gameObject.SetActive(true);
        _catalog = catalog;
        _selectedView = true;
        _counts.Clear();
        _restoreScroll = false;
        if (restore && _states.TryGetValue(entry, out var state))
        {
            _restoreScroll = true;
            _tab = state.Tab;
            _group = state.Group;
            _offset = state.Offers;
            _deckOffset = state.Deck;
            _pinned = state.Pinned;
            foreach (var pair in state.Counts) _counts[pair.Key] = pair.Value;
        }
        else
        {
            _tab = Page.Overview;
            _group = 0;
            _offset = _deckOffset = 0;
            _pinned = false;
        }
        _caption.text = "›    " + string.Join("    ›    ", new[] { entry.CategoryName,
            entry.SubcategoryId == entry.TemplateId ? "" : entry.SubcategoryName, entry.Name }
            .Where(s => !string.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase));
        _category.text = string.Join("   /   ", new[] { entry.SubcategoryName.ToUpperInvariant(),
            (entry.WeaponCaliberName.Length > 0 ? entry.WeaponCaliberName : entry.LeafCategoryName).Replace("x", "×") }
            .Where(s => !string.IsNullOrWhiteSpace(s)).Distinct(StringComparer.OrdinalIgnoreCase));
        _name.text = string.IsNullOrWhiteSpace(entry.ShortName) ? entry.Name : entry.ShortName;
        _similar = null;
        _weapons = null;
        RefreshFavorite();
        _ammo = (selected?.Item ?? _controller.GetCatalogStatsItem(Template)).TryCast<Ammo>();
        _offersPanel.gameObject.SetActive(_ammo == null);
        if (_ammo != null)
        {
            _ammoView ??= new AmmoSelectedItemView(_page, _controller, _font, RefreshBatchPrices);
            _ammoView.Resize(SpareSpace(_page));
            _ammoView.Show(entry, offers, _ammo);
            if (_ammoView.Comparing && !restore) _tab = Page.Caliber;
            SelectListing(selected, true);
        }
        else BindOffers(offers, selected);
        RefreshTheme();
        Plugin.Log.LogDebug($"V3 {Template}: {offers.Count} listings, area {_root.rect.size}, scale {_page.localScale.x:0.00}, font {_font.name}");
    }

    public void Reload()
    {
        if (Active) _controller.OpenSelectedAsync(_entry, _selected?.Id, false).HandleExceptions();
    }

    public void Close()
    {
        if (!Active) return;
        _offset = _content.anchoredPosition.y;
        _deckOffset = _deck.anchoredPosition.y;
        _states.AddOrUpdate(_entry, new ViewState(_tab, _group, _offset, _deckOffset, new(_counts), _pinned));
        _storage.Clear();
        _ammoView?.Close();
        _ammo = null;
        _selectedView = false;
        _products = null;
        foreach (var tile in _tiles) tile.Hide();
        ++_generation;
        ReleaseNativeTab();
        ReleaseModel();
        _preview.Close();
        _root.gameObject.SetActive(false);
        _sprites.Clear();
        foreach (var row in _rows) row.Hide();
        _listings.Clear();
        _selected = null;
        _slots = Array.Empty<Slot>();
        _item = null!;
    }

    public void RefreshFavorite()
    {
        if (!Active) return;
        var on = _controller.GetFavoriteTemplateIds().Contains(Template);
        var icons = EFTHardSettings.Instance.StaticIcons;
        var set = on ? icons.WishlistSprites : icons.WishlistSpritesOutline;
        if (set.TryGetValue(EWishlistGroup.Other, out var sprite))
        {
            _favorite.sprite = sprite;
            _favorite.color = on ? Accent : Soft;
            _favorite.enabled = true;
        }
    }

    private void ToggleFavorite()
    {
        var ui = _controller.ItemUiContext;
        if (_controller.GetFavoriteTemplateIds().Contains(Template)) ui.RemoveFromWishList(_item.TemplateId);
        else ui.AddToWishList(_item.TemplateId, EWishlistGroup.Other);
        RefreshFavorite();
    }

    private void Interact(EItemInfoButton button)
    {
        var ctx = new DefaultItemContext(_item, EItemViewType.Handbook);
        new HandbookContextInteractions(ctx, _controller.ItemUiContext).ExecuteInteraction(button);
    }

    // Theme changes tint cached grayscale textures. No PNG decoding, camera
    // restart or rebind of the current listing while dragging a slider.
    public void RefreshTheme()
    {
        if (_themeRevision == Plugin.ThemeRevision || !Active) return;
        _themeRevision = Plugin.ThemeRevision;
        ReadTheme();
        _canvas.color = Surface;
        _ambient.color = PanelTone(.08f, 1);
        _category.color = Color.Lerp(Ink, Accent, .39f);
        _track.color = Color.Lerp(Color.black, Accent, .36f);
        _details.GetComponent<Image>().color = PanelTone();
        _offersPanel.GetComponent<Image>().color = PanelTone(.13f, .8f);
        _checkout.GetComponent<Image>().color = PanelTone(.085f);
        _spotlight.color = V3Surface.Light;
        _ammoView?.RefreshTheme();
        _meter.GetComponent<Image>().color = _condition.color = Accent;
        if (_favorite.color != Soft) _favorite.color = Accent;
        foreach (var (label, underline) in _tabs)
        {
            underline.color = Accent;
            if (underline.enabled) label.color = Accent;
        }
        foreach (var row in _rows) row.Tint();
        if (_cartAction.color != Ink && _cartAction.color != Soft) _cartAction.color = Accent;
        if (_activeGroup != null)
        {
            _activeGroup.color = Accent;
            _activeGroup.transform.parent.GetComponent<Image>().color = GroupTint();
        }
    }

    private void Context(Item item, Vector2 position) =>
        _controller.ItemUiContext.ShowContextMenu(new DefaultItemContext(item, EItemViewType.Handbook), position);

    private void SelectListing(Offer? offer, bool restore = false)
    {
        _selected = offer;
        if (offer != null) _controller.RememberListing(_entry, offer.Id);
        _item = offer?.Item ?? _controller.CreateDisplayItem(Template);
        _examined = _controller.InventoryController.Examined(_item);
        _slots = Slots(_item);
        _extras = null;
        BrandHooks.Bind(_brand, _examined ? Template : null, 2);
        _condition.text = _examined ? Condition(_item) : "";
        var repair = _item.GetItemComponent<RepairableComponent>();
        _track.enabled = _examined && repair?.MaxDurability > 0;
        _storage.Clear();
        if (_examined && _item.TryCast<Weapon>() == null) _storage.Show(_item, _page);
        _pocketButton.gameObject.SetActive(_storage.HasStorage);
        _storage.gameObject.SetActive(_storage.HasStorage && _pinned);
        _meter.sizeDelta = new Vector2(_examined && repair?.MaxDurability > 0 ? 90 * Mathf.Clamp01(repair.Durability / repair.MaxDurability) : 0, 5);
        ShowModel();
        if (_ammo == null)
        {
            UpdateFooter();
            RefreshRows();
        }
        DrawTab(restore ? _deckOffset : _deck.anchoredPosition.y);
    }

    private static string Condition(Item item)
    {
        var r = item.GetItemComponent<RepairableComponent>();
        return r?.MaxDurability > 0 ? $"{r.Durability:0.#} / {r.MaxDurability:0.#}" : "";
    }

    private static Slot[] Slots(Item item)
    {
        var result = new List<Slot>();
        if (item.TryCast<Weapon>() is Weapon weapon)
        {
            foreach (var slot in weapon.AllSlots) if (slot != null) result.Add(slot);
            if (weapon.Chambers != null)
                foreach (var chamber in weapon.Chambers)
                    if (chamber != null && !result.Any(s => s.Pointer == chamber.Pointer)) result.Add(chamber);
        }
        else if (item.TryCast<CompoundItem>() is CompoundItem compound)
            foreach (var slot in compound.Slots) if (slot != null) result.Add(slot);
        return result.ToArray();
    }

    private static string Variant(Slot[] slots)
    {
        bool Has(string prefix) => slots.Any(s => s.ContainedItem != null && s.ID.StartsWith(prefix, StringComparison.Ordinal));
        var suppressed = slots.Any(s => s.ContainedItem?.TryCast<Silencer>() != null);
        if (Has("mod_scope")) return suppressed ? Select("Прицел и глушитель", "Sight and suppressor") : Select("С прицелом", "With sight");
        if (suppressed) return Select("С глушителем", "Suppressed");
        if (Has("mod_launcher")) return Select("С гранатомётом", "With launcher");
        if (Has("mod_tactical")) return Select("С обвесом", "With accessories");
        return slots.Any(s => s.Required && s.ContainedItem == null)
            ? Select("Неполная сборка", "Incomplete") : Select("В сборе", "Assembled");
    }

    private void ShowModel()
    {
        ReleaseNativeTab();
        int generation = ++_generation;
        _fallback.enabled = false;
        if (!_examined)
        {
            ReleaseModel();
            _preview.Close();
            Fallback(generation);
            return;
        }
        // The overview and native tab visibility need the new attributes now,
        // even while the old camera is fading out.
        try
        {
            _item.UpdateAttributes();
            _owner.StartCoroutine(SwitchModel(generation).ToIl2Cpp());
        }
        catch (Exception e)
        {
            ReleaseModel();
            Plugin.Log.LogWarning($"V3 model: {e.GetBaseException().Message}");
            Fallback(generation);
        }
    }

    private void Fallback(int generation) =>
        LoadImage(_fallback, _item, () => Active && generation == _generation && _cameraGroup.alpha == 0);

    private IEnumerator SwitchModel(int generation)
    {
        // Use the live camera for the outgoing frame. No second render target,
        // CPU readback or enlarged catalogue icon during the load.
        _fadingOut = _modelView != null && _cameraGroup.alpha > 0;
        if (_fadingOut)
        {
            float start = _cameraGroup.alpha;
            float elapsed = 0;
            while (elapsed < .10f * start)
            {
                yield return null;
                if (!Active || generation != _generation) yield break;
                elapsed += Time.unscaledDeltaTime;
                _cameraGroup.alpha = Mathf.SmoothStep(start, 0, elapsed / (.10f * start));
            }
        }
        ReleaseModel();
        try { _preview.Show(_item, isolateCamera: true); }
        catch (Exception e)
        {
            Plugin.Log.LogWarning($"V3 model: {e.GetBaseException().Message}");
            Fallback(generation);
            yield break;
        }

        float deadline = Time.unscaledTime + 12f;
        while (Time.unscaledTime < deadline)
        {
            yield return null;
            if (!Active || generation != _generation) yield break;
            var panel = _preview.Panel;
            var view = panel._itemLabels._weaponPreview;
            var image = panel._cameraImage;
            if (view == null || view.WeaponPreviewCamera == null || view._originalObject == null ||
                view._currentItem?.Id != _item.Id || image == null || !image.isActiveAndEnabled ||
                image._renderTexture == null || image.targetCamera != view.WeaponPreviewCamera ||
                (panel._loader != null && panel._loader.activeSelf)) continue;
            try
            {
                FrameModel(view);
                if (_modelView == null) continue;
            }
            catch (Exception e)
            {
                ReleaseModel();
                Plugin.Log.LogWarning($"V3 fit: {e.GetBaseException().Message}");
                Fallback(generation);
                yield break;
            }
            // Let CameraImage.Update resize the texture and render the new
            // framing before revealing it. A newer click owns the next frame.
            yield return null;
            float elapsed = 0;
            while (elapsed < .16f)
            {
                yield return null;
                if (!Active || generation != _generation) yield break;
                elapsed += Time.unscaledDeltaTime;
                _cameraGroup.alpha = Mathf.SmoothStep(0, 1, elapsed / .16f);
            }
            yield break;
        }
        Plugin.Log.LogWarning($"V3 preview timed out: {Template}");
        Fallback(generation);
    }

    // Only the cloned handbook viewport uses this framing. Follow a point in
    // model space so EFT can still rotate around its own weapon-specific pivot.
    private Camera? _modelCamera;
    private Transform? _modelRoot;
    private Vector3 _centerLocal, _cameraHome;
    private float _nativeFov, _nativeOrtho, _baseSize, _zoom, _lastAspect;
    private Vector3 _lastCenter;
    private WeaponPreview? _modelView;

    private void FrameModel(WeaponPreview view)
    {
        var camera = view.WeaponPreviewCamera;
        var bounds = ModelBounds(view._originalObject);
        if (!float.IsFinite(bounds.size.sqrMagnitude) || bounds.size.sqrMagnitude < 1e-8f) return;
        _modelRoot = view._originalObject.transform;
        _modelView = view;
        _modelCamera = camera;
        _cameraHome = camera.transform.localPosition;
        _nativeFov = camera.fieldOfView;
        _nativeOrtho = camera.orthographicSize;
        _centerLocal = _modelRoot.InverseTransformPoint(bounds.center);
        _lastCenter = bounds.center;
        _zoom = 1;
        FitDistance(bounds);
    }

    // Use the visible assembly, excluding helpers such as particle systems,
    // disabled meshes and shadow proxies. Only scan once per loaded model.
    private static Bounds ModelBounds(GameObject model)
    {
        var result = new Bounds();
        foreach (var renderer in model.GetComponentsInChildren<Renderer>(false))
        {
            if (renderer == null || !renderer.enabled ||
                renderer.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly ||
                (renderer.TryCast<MeshRenderer>() == null && renderer.TryCast<SkinnedMeshRenderer>() == null)) continue;
            var box = renderer.bounds;
            if (!float.IsFinite(box.size.sqrMagnitude) || box.size.sqrMagnitude < 1e-8f) continue;
            if (result.size.sqrMagnitude == 0) result = box;
            else result.Encapsulate(box);
        }
        return result.size.sqrMagnitude > 0 ? result : WeaponPreview.GetBounds(model);
    }

    private void RotateModel(PointerEventData data)
    {
        if (!Active || _fadingOut || _modelView == null || data == null || data.button != PointerEventData.InputButton.Left) return;
        var delta = data.delta * (300f / Mathf.Max(1f, Screen.height));
        _modelView.Rotate(delta.x, delta.y, -40, 40);
        data.Use();
    }

    private void FitDistance(Bounds bounds)
    {
        var camera = _modelCamera!;
        _lastAspect = camera.aspect;
        float aspect = Mathf.Max(.1f, camera.aspect);
        float fill = Mathf.Lerp(.53f, .8f, Mathf.InverseLerp(.08f, .42f, bounds.size.magnitude));
        float tan = Mathf.Tan(Mathf.Clamp(_nativeFov, 1, 150) * Mathf.Deg2Rad * .5f);
        var half = bounds.extents;
        float distance = 0, size = 0;
        var inverse = Quaternion.Inverse(camera.transform.rotation);
        for (int n = 0; n < 8; n++)
        {
            var p = inverse * new Vector3((n & 1) == 0 ? half.x : -half.x,
                (n & 2) == 0 ? half.y : -half.y, (n & 4) == 0 ? half.z : -half.z);
            float extent = Mathf.Max(Mathf.Abs(p.x) / aspect, Mathf.Abs(p.y)) / fill;
            size = Mathf.Max(size, extent);
            distance = Mathf.Max(distance, extent / tan - p.z);
        }
        // Keep even the nearest corner outside the clipping plane during a turn.
        float safe = camera.nearClipPlane + half.magnitude * 1.06f;
        _baseSize = camera.orthographic ? size : Mathf.Max(distance, safe, .08f);
        if (camera.orthographic) _baseSize = Mathf.Max(.005f, _baseSize);
        PositionCamera();
    }

    private void PositionCamera()
    {
        var camera = _modelCamera!;
        if (camera.orthographic) camera.orthographicSize = _baseSize / _zoom;
        else camera.fieldOfView = 2 * Mathf.Atan(Mathf.Tan(_nativeFov * Mathf.Deg2Rad * .5f) / _zoom) * Mathf.Rad2Deg;
        float distance = camera.orthographic
            ? Mathf.Max(.5f, Vector3.Distance(_lastCenter, camera.transform.parent != null
                ? camera.transform.parent.TransformPoint(_cameraHome) : _cameraHome)) : _baseSize;
        camera.transform.position = _lastCenter - camera.transform.forward * distance;
    }

    private void ZoomModel(PointerEventData data)
    {
        if (!Active || _fadingOut || _modelCamera == null || data == null || data.scrollDelta.y == 0) return;
        _zoom = Mathf.Clamp(_zoom * Mathf.Pow(1.115f, Mathf.Clamp(data.scrollDelta.y, -2, 2)), .65f, 2.25f);
        PositionCamera();
        data.Use();
    }

    internal void TrackModel()
    {
        if (!Active || _modelRoot == null || _modelCamera == null) return;
        var center = _modelRoot.TransformPoint(_centerLocal);
        if (!Mathf.Approximately(_lastAspect, _modelCamera.aspect))
        {
            _lastCenter = center;
            FitDistance(ModelBounds(_modelRoot.gameObject));
        }
        else if ((center - _lastCenter).sqrMagnitude > 1e-10f)
        {
            _lastCenter = center;
            PositionCamera();
        }
    }

    internal void ReleaseModel()
    {
        _fadingOut = false;
        if (_cameraGroup != null) _cameraGroup.alpha = 0;
        _modelView = null;
        if (_modelCamera != null)
        {
            _modelCamera.transform.localPosition = _cameraHome;
            _modelCamera.fieldOfView = _nativeFov;
            _modelCamera.orthographicSize = _nativeOrtho;
        }
        _modelRoot = null;
        _modelCamera = null;
    }

    private async void LoadImage(Image target, Item item, Func<bool> current)
    {
        target.enabled = false;
        target.sprite = null;
        try
        {
            bool Live() => Active && target != null && current();
            string key = item.TryCast<Weapon>() != null ? item.Id : item.TemplateId.ToString();
            if (!_sprites.TryGetValue(key, out var sprite) || sprite == null)
            {
                sprite = await PreviewWorkScheduler.StartAsync(() => ItemViewFactory.GetItemSpriteAsync(item, 1).AsManaged(), Live);
                if (sprite == null || !Live()) return;
                _sprites[key] = sprite;
            }
            if (!Live()) return;
            target.sprite = sprite;
            target.color = _controller.InventoryController.Examined(item) ? Color.white : Color.black;
            target.enabled = true;
        }
        catch (Exception ex) { Plugin.Log.LogDebug($"V3 item image: {ex.GetBaseException().Message}"); }
    }
}
