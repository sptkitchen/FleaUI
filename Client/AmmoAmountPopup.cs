using System;
using System.Collections.Generic;
using System.Linq;
using SPTushonka.Reflection.Il2Cpp;
using EFT.UI.Ragfair;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static FleaUI.Client.V3Surface;
using static FleaUI.Client.AlternativeLocale;

namespace FleaUI.Client;

internal sealed class AmmoAmountPopup
{
    private readonly RectTransform _overlay, _page, _box;
    private readonly FleaUIController _controller;
    private readonly TMP_InputField _input;
    private readonly TextMeshProUGUI _name, _category, _stepLabel, _minus, _plus, _note, _cost, _confirm, _limit;
    private readonly TextMeshProUGUI[] _quick = new TextMeshProUGUI[4];
    private readonly Image _hit, _icon;
    private readonly RawImage _brass;
    private CatalogEntry? _entry;
    private int _step, _amount, _existing, _maximum, _generation;
    private readonly Dictionary<string, IReadOnlyList<Offer>> _offers = new();
    private PurchasePlan? _base;

    internal AmmoAmountPopup(RectTransform parent, FleaUIController controller, TMP_FontAsset font)
    {
        _controller = controller;
        _overlay = UiFactory.Rect("AmmoModal", parent);
        UiFactory.Stretch(_overlay);
        UiFactory.BindClick(Paint(_overlay, Color.clear, true).gameObject, _ => Close());
        _page = PageLayout(_overlay);
        _box = Box(_page, "Amount", 0, 0, 348, 360);
        var background = Paint(_box, Rgb(0x122126, .995f), true);
        UiFactory.BindClick(background.gameObject, _ => { });
        Frame(_box);
        TextMeshProUGUI Text(string text, float x, float y, float w, float h, float size, Color color,
            bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft) =>
            Label(_box, font, text, x, y, w, h, size, color, bold, align);
        TextMeshProUGUI Button(string text, int x, int y, int w, int h, Action onClick)
        {
            var rect = Box(_box, "AmountAction", x, y, w, h);
            Click(Paint(rect, Tile), onClick);
            Frame(rect);
            return Label(rect, font, text, 0, 0, w, h, 15, Ink, false, TextAlignmentOptions.Center);
        }
        _icon = Fill(_box, 16, 13, 55, 55, Color.white);
        _icon.preserveAspect = true;
        _category = Text("", 78, 13, 218, 22, 12, Soft);
        _name = Text("", 78, 35, 223, 32, 18, Ink, true);
        Button("×", 302, 15, 30, 30, () => Close());
        Fill(_box, 18, 78, 312, 1, Line);
        Text(Select("Добавить, шт.", "Add rounds"), 18, 87, 136, 30, 15, Ink, true);
        _stepLabel = Text("", 152, 87, 178, 30, 14, Soft, false, TextAlignmentOptions.MidlineRight);
        _minus = Button("", 18, 123, 68, 49, () => Set(Math.Max(_step, _amount - _step)));
        _plus = Button("", 262, 123, 68, 49, () => Set((int)Math.Min(_maximum, (long)_amount + _step)));
        _input = UiFactory.InputField("Rounds", _box, font, "");
        Place(_input.transform.Cast<RectTransform>(), 86, 123, 176, 49);
        _input.textComponent.alignment = TextAlignmentOptions.Center;
        _input.textComponent.fontSize = 23;
        _input.contentType = TMP_InputField.ContentType.IntegerNumber;
        _input.onValueChanged.AddListener(value => Set(int.TryParse(value, out var n) ? Math.Max(0, n) : 0, false));
        for (int i = 0; i < 4; ++i)
        {
            int k = i;
            _quick[i] = Button("", 18 + 80 * i, 181, 72, 34, () => Set(k == 3 ? _maximum : _step << k));
        }
        _limit = Text("", 18, 221, 312, 24, 14, Soft);
        _note = Text("", 18, 245, 180, 39, 14, Soft);
        _cost = Text("", 201, 245, 129, 39, 18, Gold, true, TextAlignmentOptions.MidlineRight);
        _cost.enableAutoSizing = true;
        _cost.fontSizeMin = 11;
        _cost.fontSizeMax = 18;
        _cost.enableWordWrapping = true;
        var add = Box(_box, "Confirm", 18, 294, 312, 46);
        _hit = Paint(add, Tile);
        _brass = FinishPanel(add, Finish.Brass);
        _confirm = Label(add, font, "", 4, 0, 304, 46, 16, Ink, true, TextAlignmentOptions.Center);
        Click(_hit, Confirm);
        _overlay.gameObject.SetActive(false);
    }

    internal bool Close()
    {
        if (_overlay == null || !_overlay.gameObject.activeSelf) return false;
        ++_generation;
        _entry = null;
        _base = null;
        _offers.Clear();
        _overlay.gameObject.SetActive(false);
        return true;
    }

    internal async void Show(CatalogEntry entry, RectTransform card, int step)
    {
        Close();
        int generation = ++_generation;
        _entry = entry;
        _step = step;
        _existing = _controller.CartQuantity(entry.TemplateId);
        _overlay.gameObject.SetActive(true);
        _overlay.SetAsLastSibling();
        FitPage(_page);
        var r = card.rect;
        var left = _page.InverseTransformPoint(card.TransformPoint(new Vector3(r.xMin, r.center.y, 0)));
        var right = _page.InverseTransformPoint(card.TransformPoint(new Vector3(r.xMax, r.center.y, 0)));
        float x = left.x + right.x > 0 ? left.x + 440 : right.x + 812;
        var spare = SpareSpace(_page) * .5f;
        Place(_box, Mathf.Clamp(x, 26 - spare.x, 1226 + spare.x),
            Mathf.Clamp(212 - left.y, 6 - spare.y, 418 + spare.y), 348, 360);
        _name.text = entry.Name;
        _category.text = entry.SubcategoryName;
        _stepLabel.text = Select($"Шаг {step} шт.", $"Step {step}");
        _minus.text = "−" + step;
        _plus.text = "+" + step;
        for (int i = 0; i < 4; i++) _quick[i].text = i == 3 ? Select("Макс.", "Max.") : (step << i).ToString();
        _limit.text = Select("Проверка предложений…", "Checking listings…");
        _icon.enabled = false;
        LoadIcon(entry, generation);
        _maximum = 0;
        Set(step);
        try
        {
            var offers = await _controller.AmmoOffersAsync(entry.TemplateId);
            if (generation != _generation || _overlay == null) return;
            _offers[entry.TemplateId] = offers;
            _base = Quote(_existing);
            var available = (int)Math.Min(int.MaxValue, offers.GroupBy(x => x.Id).Sum(g => (long)_controller.GetAffordableOfferQuantity(g.First())));
            var fulfilled = available > 0 ? Quote(available).FulfilledQuantity : 0;
            _maximum = Math.Max(0, fulfilled - _existing) / step * step;
            _limit.text = Select($"Уже в корзине {_existing}    ·    Можно добавить {_maximum}", $"In cart {_existing}    ·    Can add {_maximum}");
            Set(_amount, false);
        }
        catch (Exception ex)
        {
            if (generation != _generation) return;
            _limit.text = Select("Не удалось обновить предложения", "Could not load listings");
            Plugin.Log.LogWarning($"V3 quantity: {ex.Message}");
        }
    }

    private async void LoadIcon(CatalogEntry entry, int generation)
    {
        try
        {
            var sprite = await VirtualCatalogGrid.TemplatePreviewAsync(_controller, entry, () => generation == _generation);
            if (_icon == null || generation != _generation || sprite == null) return;
            _icon.sprite = sprite;
            _icon.color = _controller.IsCatalogItemExamined(entry.TemplateId) ? Color.white : Color.black;
            _icon.enabled = true;
        }
        catch (Exception e) { Plugin.Log.LogDebug(e.Message); }
    }

    private PurchasePlan Quote(int n) => PurchasePlanner.Build(n == 0 ? Array.Empty<CartRequest>() :
        new[] { new CartRequest { TemplateId = _entry!.TemplateId, Name = _entry.Name, Quantity = n } },
        _offers, _controller.CanPurchaseOffer, availableRequirementCount: _controller.GetAvailableBarterRequirementCount);

    private bool Set(int amount, bool sync = true)
    {
        _amount = amount;
        if (sync) _input.SetTextWithoutNotify(amount.ToString());
        bool multiple = amount > 0 && amount % _step == 0;
        bool valid = multiple && amount <= _maximum && _entry != null && _base != null;
        _cost.text = "";
        if (valid)
        {
            var plan = Quote(_existing + amount);
            valid = plan.Complete;
            if (valid)
            {
                var old = _base!.CurrencyTotals;
                var delta = plan.CurrencyTotals.ToDictionary(k => k.Key, k => k.Value - old.GetValueOrDefault(k.Key));
                _cost.text = UiFactory.FormatPriceBreakdown(delta);
                if (plan.BarterRequirements.Any(p => p.Value > _base.BarterRequirements.GetValueOrDefault(p.Key)))
                    _cost.text += (_cost.text.Length > 0 ? " + " : "") + Select("Обмен", "Trade");
            }
        }
        _note.text = valid ? Select($"Будет в корзине {_existing + amount} шт.", $"New cart total {_existing + amount}") :
            _base == null ? "" : !multiple ? Select($"Введите кратное {_step}", $"Enter a multiple of {_step}") :
            Select("Недостаточно товара", "Insufficient stock");
        _note.color = valid ? Soft : Rust;
        _hit.raycastTarget = _brass.enabled = valid;
        _confirm.color = valid ? Rgb(0x2d2415) : Soft;
        _confirm.text = valid ? Select($"ДОБАВИТЬ {amount} ШТ.", $"ADD {amount} ROUNDS") : Select("ДОБАВИТЬ", "ADD");
        for (int i = 0; i < 4; i++) _quick[i].color = valid && amount == (i == 3 ? _maximum : _step << i) ? Accent : Soft;
        return valid;
    }

    private void Confirm()
    {
        if (_entry == null || !Set(_amount, false)) return;
        if (_existing == _controller.CartQuantity(_entry.TemplateId))
        {
            _controller.AddToCart(_entry.TemplateId, _entry.Name, _existing + _amount);
            _controller.RefreshSessionCartAsync().HandleExceptions();
        }
        Close();
    }
}
