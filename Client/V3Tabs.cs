using System;
using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.InventoryLogic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FleaUI.Client.V3Surface;
using static FleaUI.Client.AlternativeLocale;

namespace FleaUI.Client;

internal sealed partial class V3WeaponView
{
    private enum Page { Overview, Stats, Kit, Extras, Similar, Ballistics, Caliber, Weapons }
    private RectTransform _details = null!;
    private RectTransform _deckLine = null!;
    private List<CatalogEntry>? _weapons;
    private bool LargeProducts => _tab is Page.Similar or Page.Weapons;
    private float ProductStep => LargeProducts ? 104 : _tab == Page.Caliber ? 84 : 74;
    private Page _tab;
    private readonly List<(TextMeshProUGUI label, Image underline)> _tabs = new();
    private RectTransform _deck = null!;
    private float _deckOffset;
    private ScrollRect _deckScroll = null!;
    private int _group;
    private readonly List<PartTile> _tiles = new();
    private RectTransform? _tabBody;
    private List<CatalogEntry>? _products;
    private List<CatalogEntry>? _similar;
    private int _columns;
    private float _listTop;
    private float _stride;
    private TextMeshProUGUI? _activeGroup;
    private static Color GroupTint() => Color.Lerp(Dark, Accent, .27f);

    private void BuildTabs()
    {
        var deck = _details = Box(_page, "Details", 42, 451, 1040, 291);
        Paint(deck, PanelTone(), true);
        Frame(deck);
        _deckLine = Fill(deck, 0, 55, 1040, 1, Line).rectTransform;
        var names = new[] { Select("Обзор", "Overview"), Select("Характеристики", "Stats"),
            Select("Комплектация", "Components"), Select("Докупить", "Accessories"),
            Select("Похожие", "Similar"), Select("Баллистика", "Ballistics"),
            Select("Тот же калибр", "Same caliber"), Select("Оружие", "Weapons") };
        float x = 14;
        for (int i = 0; i < names.Length; i++)
        {
            var page = (Page)i;
            float w = new float[] { 81, 166, 152, 126, 111, 130, 157, 111 }[i];
            var label = Button(deck, names[i], x, 0, w, 55, () => { _tab = page; DrawTab(0); }, false, 16);
            _tabs.Add((label, Fill(deck, x + 9, 54, w - 18, 2, Accent)));
            x += w;
        }
        (_deckScroll, _deck) = ListArea(deck, 24, 58, 1019, 228);
        _deckScroll.onValueChanged.AddListener(_ => RefreshProducts());
    }

    private void ResizeDetails(bool chart, Vector2 spare)
    {
        Place(_details, 42 - spare.x / 2, chart ? 56 - spare.y / 2 : 479 + spare.y / 2,
            1040 + spare.x, chart ? 714 + spare.y : 291);
        _deckLine.sizeDelta = new Vector2(1040 + spare.x, 1);
        Place(_deckScroll.transform.Cast<RectTransform>(), 24 + spare.x / 2, chart ? 72 + spare.y / 2 : 58, 1019, chart ? 620 : 228);
    }

    private void DrawTab(float offset)
    {
        ReleaseNativeTab();
        _activeGroup = null;
        _batchLabel = null;
        _products = null;
        _deckScroll.StopMovement();
        foreach (var t in _tiles) t.Hide();
        if (_tabBody != null)
        {
            _tabBody.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(_tabBody.gameObject);
        }
        var body = _tabBody = Box(_deck, "Body", 0, 0, 992, 228);
        var description = _examined ? _item.Description.Localized() ?? "" : "";
        bool weapon = _item.TryCast<Weapon>() != null;
        var similar = _similar ??= _ammo != null ? SameCaliber(_ammo) :
            _catalog.Where(c => c.CategoryId == _entry.CategoryId && c.TemplateId != Template
            && (weapon && _entry.WeaponCaliber.Length > 0
                ? c.WeaponCaliber == _entry.WeaponCaliber
                : _entry.SubcategoryId.Length > 0 && c.SubcategoryId == _entry.SubcategoryId
                    && c.LeafCategoryId == _entry.LeafCategoryId)).ToList();
        bool Visible(Page page) => page switch
        {
            Page.Overview => true,
            Page.Stats => _examined && (_ammo != null || _item.Attributes?.Count > 0),
            Page.Kit => _examined && _ammo == null && _slots.Length > 0,
            Page.Extras => _examined && _ammo == null && _slots.Length > 0 && _catalog.Count > 0
                && (weapon || (_extras ??= BuildExtras()).Count > 0),
            Page.Similar => _ammo == null && similar.Count > 0 && _examined,
            Page.Ballistics => _examined && _ammo is { InitialSpeed: > 0, BulletMassGram: > 0, BallisticCoeficient: > 0 },
            Page.Caliber => _examined && _ammo != null && similar.Count > 0,
            Page.Weapons => _examined && _ammo != null && (_weapons ??= CompatibleWeapons(_ammo)).Count > 0,
            _ => false
        };
        if (!Visible(_tab)) _tab = Page.Overview;
        bool chart = _tab == Page.Ballistics;
        bool returnFromChart = !_hero.gameObject.activeSelf && !chart;
        if (chart && _hero.gameObject.activeSelf)
        {
            ++_generation;
            ReleaseModel();
        }
        _hero.gameObject.SetActive(!chart);
        if (returnFromChart) ShowModel();
        ResizeDetails(chart, SpareSpace(_page));
        if (chart) body.sizeDelta = new Vector2(992, 620);
        float x = 14;
        for (int i = 0; i < _tabs.Count; ++i)
        {
            var (label, line) = _tabs[i];
            var rect = label.transform.parent.Cast<RectTransform>();
            bool current = i == (int)_tab;
            bool show = Visible((Page)i);
            rect.gameObject.SetActive(show);
            label.color = current ? Accent : Soft;
            line.enabled = show && current;
            if (!show) continue;
            rect.anchoredPosition = new Vector2(x, 0);
            line.rectTransform.anchoredPosition = new Vector2(x + 9, -54);
            x += rect.sizeDelta.x;
        }
        float height = 228;
        if (!_examined)
        {
            Button(body, Select("Изучить предмет", "Examine item"), 0, 20, 220, 42,
                () => _controller.ExamineCatalogItem(_entry, ok => { if (ok && Active) Reload(); }));
        }
        else switch (_tab)
        {
            case Page.Ballistics: _ammoView!.BuildBallistics(body); break;
            case Page.Caliber:
                _batchLabel = Text(body, "", 0, 4, 992, 37, 15, Soft);
                height = ProductList(similar, 4, 47);
                RefreshBatchPrices();
                break;
            case Page.Weapons: height = ProductList(_weapons!, 2, 10); break;
            case Page.Stats when _ammo != null: _ammoView!.BuildStats(body, _preview.Panel._compactCharTemplate); break;
            case Page.Kit:
            case Page.Stats: DrawNativeTab(body); break;
            case Page.Extras: height = DrawExtras(body); break;
            case Page.Similar: height = ProductList(similar, 2, 10); break;
            default:
                string[] titles = { Select("Калибр", "Caliber"), Select("Эргономика", "Ergonomics"),
                    Select("Отдача", "Recoil"), Select("Вес", "Weight") };
                if (_item.TryCast<Weapon>() is Weapon gun)
                {
                    string[] values = { _entry.WeaponCaliberName, $"{gun.ErgonomicsTotal:0.#}", $"{gun.RecoilTotal:0.#}",
                        gun.GetSingleItemWeightString() + " kg".Localized() };
                    for (int i = 0; i < titles.Length; i++)
                    {
                        Text(body, titles[i], i * 249, 15, 225, 27, 15, Soft);
                        Text(body, values[i], i * 249, 40, 225, 35, 22, Ink, true);
                        if (i > 0) Fill(body, i * 249 - 15, 17, 1, 58, Line);
                    }
                    Fill(body, 0, 89, 992, 1, Line);
                }
                float top = weapon ? 101 : 16;
                if (_ammo != null)
                {
                    _ammoView!.BuildSummary(body);
                    top = 101;
                }
                var blurb = Text(body, description, 0, top, 984, 220 - top, 16, Soft, false, TextAlignmentOptions.TopLeft);
                blurb.enableWordWrapping = true;
                blurb.overflowMode = TextOverflowModes.Overflow;
                height = Math.Max(228, blurb.preferredHeight + top + 11);
                blurb.rectTransform.sizeDelta = new Vector2(984, height - top - 7);
                break;
        }
        _deckScroll.vertical = height > 228;
        _deckScroll.GetComponent<SmoothWheelScroll>().Step = ProductStep;
        _deck.sizeDelta = new Vector2(0, chart ? 620 : Math.Max(228, height));
        _deck.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, Math.Max(0, height - 228)));
        RefreshProducts();
    }

    private TextMeshProUGUI? _batchLabel;

    private void RefreshBatchPrices()
    {
        if (!Active || _tab != Page.Caliber || _batchLabel == null || _ammoView == null || _products == null) return;
        int n = _ammoView.Quantity;
        _batchLabel.text = _entry.CardSubtitle + "    /    " + _products.Count +
            Select($" вариантов     ·     Стоимость {n} шт. по минимальной цене", $" variants     ·     Starting prices for {n} rounds");
        foreach (var t in _tiles) t.BatchPrice();
    }

    private List<CatalogEntry> SameCaliber(Ammo ammo)
    {
        var result = new List<CatalogEntry>();
        foreach (var candidate in _catalog)
        {
            if (candidate.CategoryId != _entry.CategoryId || candidate.TemplateId == Template) continue;
            if (candidate.LeafCategoryId.Length > 0 && candidate.LeafCategoryId != ammo.Caliber) continue;
            try
            {
                if (_controller.GetCatalogStatsItem(candidate.TemplateId).TryCast<Ammo>()?.Caliber == ammo.Caliber)
                    result.Add(candidate);
            }
            catch (Exception ex) { Plugin.Log.LogDebug($"V3 ammo {candidate.TemplateId}: {ex.Message}"); }
        }
        if (result.Count > 0) result.Add(_entry);
        return result;
    }

    private List<CatalogEntry> CompatibleWeapons(Ammo ammo)
    {
        var result = new List<CatalogEntry>();
        foreach (var candidate in _catalog)
        {
            if (string.IsNullOrEmpty(candidate.WeaponCaliber) || candidate.WeaponCaliber != ammo.Caliber) continue;
            try
            {
                if (_controller.GetCatalogStatsItem(candidate.TemplateId).TryCast<Weapon>() is not Weapon weapon) continue;
                if (weapon.Chambers is { Length: > 0 }
                    ? weapon.Chambers.Any(chamber => chamber != null && chamber.CheckCompatibility(ammo))
                    : CompatibleMagazines(weapon).Any(mag => mag.Cartridges.CheckCompatibility(ammo))) result.Add(candidate);
            }
            catch (Exception ex) { Plugin.Log.LogDebug($"V3 weapon {candidate.TemplateId}: {ex.Message}"); }
        }
        return result;
    }

    // Open-bolt templates can lack chambers. In that case EFT defines accepted
    // cartridges on a compatible magazine. Never infer compatibility by name.
    private IEnumerable<Magazine> CompatibleMagazines(Weapon weapon)
    {
        var slot = weapon.GetMagazineSlot();
        if (slot?.Filters == null) yield break;
        foreach (var filter in slot.Filters)
        {
            if (filter.Filter == null) continue;
            foreach (var id in filter.Filter)
            {
                Magazine? mag;
                try
                {
                    mag = _controller.GetCatalogStatsItem(id.ToString()).TryCast<Magazine>();
                    if (mag?.Cartridges == null || !slot.CheckCompatibility(mag)) continue;
                }
                catch (Exception error)
                {
                    Plugin.Log.LogDebug($"Skipping magazine {id}: {error.Message}");
                    continue;
                }
                yield return mag;
            }
        }
    }

    private float DrawExtras(RectTransform body)
    {
        _extras ??= BuildExtras();
        if (_extras.Count == 0)
        {
            Text(body, Select("В текущей выдаче нет совместимых товаров.", "No compatible items in this search."),
                0, 12, 910, 40, 16, Soft);
            return 228;
        }
        if (!_extras.ContainsKey(_group)) _group = _extras.Keys.Min();
        string[] labels = { _entry.ShortName, _item.TryCast<Weapon>() != null ? Select("Обвесы", "Parts") :
            Select("Подходит", "Compatible"), Select("Магазины", "Magazines"),
            Select("Боеприпасы", "Ammo"), Select("Оптика", "Sights") };
        float x = 0;
        foreach (int k in _extras.Keys.OrderBy(id => id))
        {
            var button = Button(body, labels[k] + "   " + _extras[k].Count, x, 12, 161, 33,
                () => { _group = k; DrawTab(0); }, true);
            if (k == _group)
            {
                _activeGroup = button;
                button.color = Accent;
                button.transform.parent.GetComponent<Image>().color = GroupTint();
            }
            x += 168;
        }
        return ProductList(_extras[_group], _group == 3 ? 4 : 3, 55);
    }

    private Dictionary<int, List<CatalogEntry>>? _extras;

    private static string ModelKey(string text) => new string(text.ToUpperInvariant()
        .Replace('А', 'A').Replace('К', 'K').Where(char.IsLetterOrDigit).ToArray());

    private Dictionary<int, List<CatalogEntry>> BuildExtras()
    {
        // A universal rail on an installed handguard does not make every optic
        // a weapon-specific accessory. Always require a real EFT slot match first.
        var index = new Dictionary<string, CatalogEntry>(StringComparer.Ordinal);
        foreach (var c in _catalog) index[c.TemplateId] = c;
        // Compare template IDs across the entire selected assembly, including
        // nested parts. A different colour has its own ID and stays eligible.
        var accepted = new HashSet<string>(StringComparer.Ordinal) { Template };
        foreach (var installed in _slots)
            if (installed.ContainedItem is Item part) accepted.Add(part.TemplateId.ToString());
        var model = ModelKey(_entry.ShortName);
        var groups = new Dictionary<int, List<CatalogEntry>>();
        var direct = new HashSet<IntPtr>();
        if (_item.TryCast<CompoundItem>() is CompoundItem parent)
            foreach (var slot in parent.Slots) direct.Add(slot.Pointer);
        foreach (var slot in _slots)
        {
            if (slot.Filters == null) continue;
            foreach (var filter in slot.Filters)
            {
                if (filter.Filter == null) continue;
                foreach (var template in filter.Filter)
                {
                    string id = template.ToString();
                    if (accepted.Contains(id) || !index.TryGetValue(id, out var entry)) continue;
                    var specific = model.Length >= 3 && ModelKey(entry.Name + " " + entry.ShortName).Contains(model, StringComparison.Ordinal);
                    int group = entry.CategoryId == "5b47574386f77428ca22b346" ? 3 :
                        entry.SubcategoryId == "alternative-parts-magazines" ? 2 : specific ? 0 :
                        entry.SubcategoryId == "alternative-parts-sights" && entry.LeafCategoryId != "alternative-sights-iron" ? 4 : 1;
                    if (group == 1 && !direct.Contains(slot.Pointer)) continue;
                    try
                    {
                        if (!slot.CheckCompatibility(_controller.GetCatalogStatsItem(id))) continue;
                        if (!groups.TryGetValue(group, out var list)) groups[group] = list = new();
                        list.Add(entry);
                        accepted.Add(id);
                    }
                    catch (Exception e) { Plugin.Log.LogDebug($"V3 compatibility: {e.GetBaseException().Message}"); }
                }
            }
        }
        if (_item.TryCast<Weapon>() is Weapon gun && gun.Chambers is not { Length: > 0 })
        {
            foreach (var mag in CompatibleMagazines(gun))
            foreach (var filter in mag.Cartridges.Filters)
            foreach (var template in filter.Filter)
            {
                string id = template.ToString();
                if (accepted.Contains(id) || !index.TryGetValue(id, out var entry)) continue;
                try
                {
                    if (_controller.GetCatalogStatsItem(id).TryCast<Ammo>() is not Ammo round
                        || !mag.Cartridges.CheckCompatibility(round)) continue;
                    if (!groups.TryGetValue(3, out var list)) groups[3] = list = new();
                    list.Add(entry);
                    accepted.Add(id);
                }
                catch (Exception ex) { Plugin.Log.LogDebug($"V3 magazine {id}: {ex.Message}"); }
            }
        }
        return groups;
    }

    private float ProductList(IEnumerable<CatalogEntry> source, int columns, float top)
    {
        _products = source.OrderByDescending(c => c.HasAvailableOffer).ThenBy(c => c.NormalizedPrice).ToList();
        _listTop = top;
        _stride = ProductStep;
        _columns = columns;
        return top + ((_products.Count + columns - 1) / columns) * _stride + 6;
    }

    private PartTile TileAt(int n)
    {
        while (_tiles.Count <= n) _tiles.Add(new PartTile(this));
        return _tiles[n];
    }

    private void RefreshProducts()
    {
        if (_products == null || !Active) return;
        float y = _deck.anchoredPosition.y - _listTop;
        int first = Math.Max(0, (int)Math.Floor(y / _stride)) * _columns;
        int end = Math.Min(_products.Count, first + 5 * _columns);
        for (int i = first; i < end; i++) TileAt(i % (5 * _columns)).Product(_products[i], i);
        foreach (var tile in _tiles) if (tile.Index < first || tile.Index >= end) tile.Hide();
    }

    private sealed class PartTile
    {
        private readonly V3WeaponView _v;
        private readonly RectTransform _rect, _add;
        private readonly Image _bg, _image;
        private readonly TextMeshProUGUI _title, _price;
        private CatalogEntry? _product;
        private int _stamp;
        public int Index { get; private set; } = -1;

        public PartTile(V3WeaponView v)
        {
            _v = v;
            _rect = Box(v._deck, "Part", 0, 0, 158, 57);
            _bg = Paint(_rect, Tile);
            Frame(_rect);
            _image = Icon(_rect, 6, 6, 42, 44);
            _title = v.Text(_rect, "", 51, 2, 102, 53, 14);
            _price = v.Text(_rect, "", 75, 32, 132, 25, 14, Gold);
            _add = Box(_rect, "QuickAdd", 0, 15, 34, 34);
            var cart = Paint(_add, Tile);
            Basket(_add, 7, 7);
            Frame(_add);
            Click(cart, () =>
            {
                if (_product is { HasAvailableOffer: true } p) v._controller.QuickAdd(p, _rect);
            });
            Click(_bg, () =>
            {
                if (_product == null || _product.TemplateId == v.Template) return;
                if (v._tab == Page.Caliber) v._ammoView!.KeepComparison(_product);
                v._controller.OpenSelectedAsync(_product).HandleExceptions();
            }, position =>
            {
                if (_product != null) v.Context(v._controller.CreateDisplayItem(_product.TemplateId), position);
            });
        }

        public void Hide()
        {
            if (Index < 0) return;
            _stamp++;
            Index = -1;
            _product = null;
            _rect.gameObject.SetActive(false);
            _image.enabled = false;
            _image.sprite = null;
        }

        public void BatchPrice()
        {
            if (_product == null || Index < 0) return;
            _price.text = _product.Barter ? Select("Бартер", "Barter") : _product.Price <= 0 ? "—" :
                Select("от ", "from ") + UiFactory.FormatPrice(_product.Price * _v._ammoView!.Quantity, _product.Currency);
            _bg.color = _product.TemplateId == _v.Template ? GroupTint() : Tile;
        }

        private async void ShowSimilar(CatalogEntry product, int stamp, bool wide)
        {
            bool Live() => _v.Active && _stamp == stamp && _image != null;
            try
            {
                var sprite = await VirtualCatalogGrid.TemplatePreviewAsync(_v._controller, product, Live);
                if (!Live() || sprite == null) return;
                // Size by height. Very wide rifles still leave the price and cart clear.
                var aspect = sprite.rect.width / Math.Max(1f, sprite.rect.height);
                float span = wide ? 257 : 105;
                float height = Math.Min(79, span / aspect);
                float width = height * aspect;
                Place(_image.rectTransform, 9 + (span - width) / 2, (96 - height) / 2, width, height);
                _image.sprite = sprite;
                _image.color = _v._controller.IsCatalogItemExamined(product.TemplateId) ? Color.white : Color.black;
                _image.enabled = true;
            }
            catch (Exception e) { Plugin.Log.LogDebug($"V3 similar: {e.GetBaseException().Message}"); }
        }

        public void Product(CatalogEntry product, int index)
        {
            if (Index == index && ReferenceEquals(product, _product)) return;
            Index = index;
            int stamp = ++_stamp;
            _product = product;
            _rect.gameObject.SetActive(true);
            float stride = 1000f / _v._columns;
            bool similar = _v.LargeProducts;
            float h = _v._stride - 8;
            Place(_rect, index % _v._columns * stride, _v._listTop + index / _v._columns * _v._stride, stride - 8, h);
            _bg.color = Tile;
            _title.text = product.ShortName;
            _price.text = product.Barter ? Select("Бартер", "Barter") : product.Price > 0 ?
                UiFactory.FormatPrice(product.Price, product.Currency) : "—";
            bool wide = _v._tab == Page.Weapons || similar && _v._item.TryCast<Weapon>() != null;
            float left = wide ? 276 : similar ? 122 : 74;
            Place(_title.rectTransform, left, h / 2 - 27, stride - left - 54, 27);
            Place(_price.rectTransform, left, h / 2, stride - left - 54, 24);
            Place(_add, stride - 49, h / 2 - 17, 34, 34);
            bool batch = _v._tab == Page.Caliber;
            _add.gameObject.SetActive(!batch && product.HasAvailableOffer);
            if (batch)
            {
                var ammo = _v._controller.GetCatalogStatsItem(product.TemplateId).TryCast<Ammo>();
                _title.text = product.ShortName + "   ·   " + Select("Проб. ", "Pen. ") + ammo?.PenetrationPower;
                Place(_title.rectTransform, left, 9, stride - left - 12, 27);
                Place(_price.rectTransform, left, 37, stride - left - 12, 26);
                BatchPrice();
            }
            if (similar && !wide) Place(_image.rectTransform, 8, 8, 105, 80);
            else Place(_image.rectTransform, 6, 6, 62, 54);
            _image.enabled = false;
            _image.sprite = null;
            if (similar) ShowSimilar(product, stamp, wide);
            else _v.LoadImage(_image, _v._controller.GetCatalogStatsItem(product.TemplateId), () => stamp == _stamp);
        }
    }
}
