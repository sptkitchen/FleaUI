using System;
using System.Collections.Generic;
using System.Linq;
using static FleaUI.Client.V3Surface;
using static FleaUI.Client.AlternativeLocale;
using EFT;
using EFT.Ballistics;
using EFT.HandBook;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.Ragfair;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FleaUI.Client;

internal sealed class AmmoSelectedItemView
{
    private readonly FleaUIController _controller;
    private readonly TMP_FontAsset _font;
    private readonly RectTransform _root, _allocation, _allocationViewport, _footer;
    private readonly TMP_InputField _quantityInput;
    private readonly TextMeshProUGUI _minimumPrice, _stock, _total, _buyLabel, _summary, _funds;
    private readonly Image _buy, _cart;
    private readonly RawImage _purchaseGold;
    private readonly Action _onQuantity;
    private readonly List<(TextMeshProUGUI Seller, TextMeshProUGUI Amount)> _rows = new();
    private IReadOnlyList<Offer> _offers = Array.Empty<Offer>();
    private CatalogEntry? _entry, _comparison;
    private Ammo _ammo = null!;
    private PurchasePlan? _plan;
    private int _quantity = 1, _max;
    private bool _canPay;
    internal int Quantity => _quantity;
    internal void KeepComparison(CatalogEntry entry) => _comparison = entry;
    internal bool Comparing { get; private set; }

    internal AmmoSelectedItemView(RectTransform page, FleaUIController controller, TMP_FontAsset font, Action onQuantity)
    {
        _controller = controller;
        _font = font;
        _onQuantity = onQuantity;
        _root = Box(page, "AmmoPurchase", 1102, 56, 456, 686);
        Paint(_root, PanelTone(.13f, .8f), true);
        Frame(_root);
        TextMeshProUGUI Field(string s, float x, float y, float w, float h, float size, Color color,
            bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
            => Label(_root, font, s, x, y, w, h, size, color, bold, align);
        Image ActionButton(string label, float x, float y, float w, float h, Action click, float size = 16)
        {
            var r = Box(_root, "Action", x, y, w, h);
            var hit = Paint(r, Tile);
            Frame(r);
            Label(r, font, label, 0, 0, w, h, size, Ink, false, TextAlignmentOptions.Center);
            Click(hit, click);
            return hit;
        }
        Field(Select("КУПИТЬ ПАТРОНЫ", "BUY AMMO"), 23, 0, 410, 62, 18, Ink, true).characterSpacing = 3;
        Fill(_root, 0, 62, 456, 1, Line);
        Field(Select("Цена за единицу", "Unit price"), 23, 76, 158, 33, 15, Ink);
        _minimumPrice = Field("", 181, 76, 252, 33, 16, Gold, true, TextAlignmentOptions.MidlineRight);
        Field(Select("Количество", "Quantity"), 23, 111, 158, 32, 15, Ink);
        _stock = Field("", 181, 111, 252, 32, 15, Soft, false, TextAlignmentOptions.MidlineRight);
        ActionButton("−", 23, 154, 43, 43, () => SetQuantity(_quantity - 1), 22);
        ActionButton("+", 390, 154, 43, 43, () => SetQuantity((int)Math.Min(int.MaxValue, (long)_quantity + 1)), 22);
        _quantityInput = UiFactory.InputField("Quantity", _root, font, "1");
        Place(_quantityInput.transform.Cast<RectTransform>(), 66, 154, 324, 43);
        _quantityInput.contentType = TMP_InputField.ContentType.IntegerNumber;
        _quantityInput.textComponent.alignment = TextAlignmentOptions.Center;
        _quantityInput.onValueChanged.AddListener(value =>
        {
            if (int.TryParse(value, out var n) && n > 0) SetQuantity(n, false);
        });
        _quantityInput.onEndEdit.AddListener(_ => _quantityInput.SetTextWithoutNotify(_quantity.ToString()));
        for (int i = 0; i < 4; i++)
        {
            int amount = new[] { 10, 30, 60, 0 }[i];
            ActionButton(amount == 0 ? Select("Макс.", "Max.") : "+" + amount, 23 + i * 105, 211, 95, 35,
                () => SetQuantity(amount == 0 ? _max : (int)Math.Min(int.MaxValue, (long)_quantity + amount)));
        }
        Fill(_root, 23, 266, 410, 1, Line);
        Field(Select("КАК НАБИРАЕТСЯ ЗАКАЗ", "ORDER BREAKDOWN"), 23, 274, 410, 32, 14, Soft);
        var (scroll, content) = ListArea(_root, 23, 310, 426, 116);
        _allocationViewport = scroll.GetComponent<RectTransform>();
        _allocation = content;
        scroll.GetComponent<SmoothWheelScroll>().Step = 29;
        _footer = Box(_root, "OrderFooter", 0, 0, 456, 686);
        int first = _footer.GetSiblingIndex() + 1;
        Fill(_root, 23, 431, 410, 1, Line);
        _funds = Field("", 23, 437, 410, 55, 15, Soft);
        _funds.enableWordWrapping = true;
        Fill(_root, 0, 499, 456, 1, Line);
        _summary = Field("", 23, 505, 155, 48, 16, Ink);
        _total = Field("", 181, 505, 252, 48, 21, Gold, true, TextAlignmentOptions.MidlineRight);
        _total.enableAutoSizing = true;
        _total.fontSizeMin = 12;
        _total.fontSizeMax = 21;
        _total.enableWordWrapping = true;
        _cart = ActionButton(Select("В КОРЗИНУ", "ADD TO CART"), 23, 561, 410, 46, AddToCart);
        var buy = Box(_root, "Buy", 23, 618, 410, 46);
        _buy = Paint(buy, Tile);
        _purchaseGold = FinishPanel(buy, Finish.Brass);
        _buyLabel = Label(buy, font, "", 4, 0, 402, 46, 16, Ink, true, TextAlignmentOptions.Center);
        Click(_buy, Buy);
        while (_root.childCount > first) _root.GetChild(first).SetParent(_footer, false);
    }

    internal void Resize(Vector2 spare)
    {
        Place(_root, 1102 + spare.x / 2, 56 - spare.y / 2, 456, 714 + spare.y);
        Place(_allocationViewport, 23, 310, 426, 144 + spare.y);
        Place(_footer, 0, 28 + spare.y, 456, 686);
    }

    internal void Show(CatalogEntry entry, IReadOnlyList<Offer> offers, Ammo ammo)
    {
        _entry = entry;
        _offers = offers;
        _ammo = ammo;
        Comparing = _comparison == entry;
        _comparison = null;
        _root.gameObject.SetActive(true);
        var cheapest = offers.Where(_controller.CanPurchaseOffer).OrderBy(o => o.RequirementsCost).FirstOrDefault();
        _minimumPrice.text = cheapest == null ? "—" : Select("от ", "from ") + _controller.FormatOfferRequirements(cheapest);
        _max = (int)Math.Min(int.MaxValue, offers.Sum(o => (long)_controller.GetAffordableOfferQuantity(o)));
        _stock.text = Select($"Доступно {_max} шт.", $"{_max} available");
        SetQuantity(_quantity);
    }

    internal void Close()
    {
        _root.gameObject.SetActive(false);
        _plan = null;
        _entry = null;
        _offers = Array.Empty<Offer>();
        _ammo = null!;
    }

    internal void BuildSummary(RectTransform body)
    {
        string[] labels = { Select("Урон", "Damage"), Select("Пробитие", "Penetration"), Select("Скорость", "Velocity") };
        string[] values = { _ammo.Damage.ToString(), _ammo.PenetrationPower.ToString(), $"{_ammo.InitialSpeed:0} " + Select("м/с", "m/s") };
        for (int i = 0; i < labels.Length; ++i)
        {
            Label(body, _font, labels[i], i * 170, 15, 162, 27, 15, Soft);
            Label(body, _font, values[i], i * 170, 40, 162, 35, 22, Ink, true);
            if (i > 0) Fill(body, i * 170 - 15, 17, 1, 58, Line);
        }
        var scale = Box(body, "Penetration", 510, 5, 482, 95);
        Label(scale, _font, Select("Класс брони", "Armor class"), 13, 1, 460, 21, 14, Soft);
        BuildPenetrationScale(scale, _ammo.PenetrationPower);
        Fill(body, 0, 89, 992, 1, Line);
    }

    internal void BuildStats(RectTransform main, CompactCharacteristicPanel? template)
    {
        var ammo = _ammo;
        void AddNativeStat(RectTransform parent, int n, string label, string value) =>
            CreateStat(parent, template, n, label, value);
        AddNativeStat(main, 0, AlternativeLocale.Text("ammo-damage", "Урон"), ammo.Damage.ToString());
        AddNativeStat(main, 1, AlternativeLocale.Text("ammo-penetration", "Пробивная способность"), ammo.PenetrationPower.ToString());
        AddNativeStat(main, 2, AlternativeLocale.Text("ammo-armor-damage", "Урон по броне"), ammo.ArmorDamage + "%");
        AddNativeStat(main, 3, AlternativeLocale.Text("ammo-muzzle-velocity", "Начальная скорость"), $"{ammo.InitialSpeed:0} {AlternativeLocale.Select("м/с", "m/s")}");
        AddNativeStat(main, 4, AlternativeLocale.Text("ammo-accuracy", "Точность"), $"{ammo.ammoAccr:+0.##;-0.##;0}%");
        AddNativeStat(main, 5, AlternativeLocale.Text("ammo-recoil", "Отдача"), $"{ammo.ammoRec:+0.##;-0.##;0}");
        AddNativeStat(main, 6, AlternativeLocale.Text("ammo-fragmentation", "Фрагментация"), ammo.FragmentationChance.ToString("P0"));
        AddNativeStat(main, 7, AlternativeLocale.Text("ammo-ricochet", "Рикошет"), ammo.RicochetChance.ToString("P0"));
        AddNativeStat(main, 8, AlternativeLocale.Text("ammo-light-bleed", "Лёгкое кровотечение"), ammo.LightBleedingDelta.ToString("P0"));
        AddNativeStat(main, 9, AlternativeLocale.Text("ammo-heavy-bleed", "Тяжёлое кровотечение"), ammo.HeavyBleedingDelta.ToString("P0"));
        AddNativeStat(main, 10, AlternativeLocale.Text("ammo-heat-wear", "Нагрев / износ"), $"×{ammo.HeatFactor:0.##} / ×{ammo.DurabilityBurnModificator:0.##}");
        AddNativeStat(main, 11, AlternativeLocale.Text("ammo-tracer", "Трассирующий"),
            ammo.Tracer ? AlternativeLocale.Text("ui-yes", "Да") : AlternativeLocale.Text("ui-no", "Нет"));

    }

    internal void BuildBallistics(RectTransform _ballistics)
    {
        var ammo = _ammo;
        var samples = CalculateBallistics(ammo);

        var stats = UiFactory.PanelRect("BallisticData", _ballistics, Tile);
        UiFactory.Anchor(stats, 0.015f, 0.80f, 0.985f, 0.985f);
        AddCompactBallisticStat(stats, 0, AlternativeLocale.Text("ammo-mass", "МАССА"), $"{ammo.BulletMassGram:0.###} {AlternativeLocale.Select("г", "g")}");
        AddCompactBallisticStat(stats, 1, AlternativeLocale.Text("ammo-diameter", "ДИАМЕТР"), $"{ammo.BulletDiameterMilimeters:0.###} {AlternativeLocale.Select("мм", "mm")}");
        AddCompactBallisticStat(stats, 2, AlternativeLocale.Text("ammo-muzzle-velocity", "НАЧАЛЬНАЯ СКОРОСТЬ"), $"{ammo.InitialSpeed:0} {AlternativeLocale.Select("м/с", "m/s")}");
        AddCompactBallisticStat(stats, 3, AlternativeLocale.Text("ammo-shot-energy", "ЭНЕРГИЯ ВЫСТРЕЛА"), $"{samples[0].Energy:0} {AlternativeLocale.Select("Дж", "J")}");

        var trajectory = UiFactory.PanelRect("TrajectoryChart", _ballistics, Tile);
        UiFactory.Anchor(trajectory, 0.015f, 0.40f, 0.49f, 0.78f);
        var minimumDrop = Math.Min(-1d, samples.Min(sample => sample.DropCentimeters));
        var trajectoryScale = Enumerable.Range(0, 5)
            .Select(index => $"{minimumDrop * index / 4d:0} {AlternativeLocale.Select("см", "cm")}")
            .ToArray();
        CreateChartFrame(trajectory,
            AlternativeLocale.Text("ammo-trajectory", "ТРАЕКТОРИЯ"),
            AlternativeLocale.Text("ammo-drop-cm", "падение, см"), trajectoryScale);
        AddChartLine(trajectory, samples.Select(sample => new Vector2(
            sample.Distance / 300f,
            Mathf.InverseLerp((float)minimumDrop, 0f, (float)sample.DropCentimeters))).ToArray(),
            new Color(0.34f, 0.68f, 0.76f), 2.2f);
        AddChartEndpoint(trajectory, $"{samples.Last().DropCentimeters:0.0} {AlternativeLocale.Select("см", "cm")}");

        var retention = UiFactory.PanelRect("RetentionChart", _ballistics, Tile);
        UiFactory.Anchor(retention, 0.51f, 0.40f, 0.985f, 0.78f);
        var speedScale = Enumerable.Range(0, 5)
            .Select(index => $"{ammo.InitialSpeed * (4 - index) / 4f:0} {AlternativeLocale.Select("м/с", "m/s")}")
            .ToArray();
        var initialEnergy = Math.Max(1d, samples[0].Energy);
        var energyScale = Enumerable.Range(0, 5)
            .Select(index => $"{initialEnergy * (4 - index) / 4d:0} {AlternativeLocale.Select("Дж", "J")}")
            .ToArray();
        CreateChartFrame(retention,
            AlternativeLocale.Text("ammo-speed-energy", "СКОРОСТЬ / ЭНЕРГИЯ"), string.Empty,
            speedScale, energyScale);
        AddChartLine(retention, samples.Select(sample => new Vector2(
            sample.Distance / 300f,
            (float)(sample.Speed / Math.Max(1f, ammo.InitialSpeed)))).ToArray(),
            new Color(0.34f, 0.68f, 0.76f), 2.2f);
        AddChartLine(retention, samples.Select(sample => new Vector2(
            sample.Distance / 300f,
            (float)(sample.Energy / initialEnergy))).ToArray(),
            new Color(0.87f, 0.52f, 0.18f), 2.2f);
        var legend = UiFactory.TextLabel("Legend", retention, _font,
            $"<color=#57AFC2>■ {AlternativeLocale.Text("ammo-speed", "Скорость").ToLowerInvariant()}</color>   " +
            $"<color=#DE852E>■ {AlternativeLocale.Text("ammo-energy", "Энергия").ToLowerInvariant()}</color>", 10f,
            TextAlignmentOptions.TopRight, UiFactory.Muted);
        UiFactory.Anchor(legend.rectTransform, 0.44f, 0.82f, 0.97f, 0.98f);

        var table = UiFactory.PanelRect("DistanceTable", _ballistics, Tile);
        UiFactory.Anchor(table, 0.015f, 0.015f, 0.985f, 0.38f);
        var tableTitle = UiFactory.TextLabel("TableTitle", table, _font,
            AlternativeLocale.Text("ammo-distance-data", "ХАРАКТЕРИСТИКИ ПО ДИСТАНЦИИ"), 12f,
            TextAlignmentOptions.MidlineLeft, Color.white);
        UiFactory.Anchor(tableTitle.rectTransform, 0.025f, 0.82f, 0.98f, 0.98f);
        AddBallisticTableRow(table, -1,
            AlternativeLocale.Text("ammo-distance", "Дистанция"),
            AlternativeLocale.Text("ammo-speed", "Скорость"),
            AlternativeLocale.Text("ammo-energy", "Энергия"),
            AlternativeLocale.Text("ammo-drop", "Падение"));
        for (var index = 0; index < samples.Count; index++)
        {
            var sample = samples[index];
            AddBallisticTableRow(table, index, $"{sample.Distance:0} {AlternativeLocale.Select("м", "m")}",
                $"{sample.Speed:0} {AlternativeLocale.Select("м/с", "m/s")}",
                $"{sample.Energy:0} {AlternativeLocale.Select("Дж", "J")}",
                $"{sample.DropCentimeters:0.0} {AlternativeLocale.Select("см", "cm")}");
        }
    }

    private IReadOnlyList<BallisticSample> CalculateBallistics(Ammo ammo)
    {
        var distances = new[] { 0f, 50f, 100f, 200f, 300f };
        var result = new List<BallisticSample>(distances.Length);
        var calculator = new TrajectoryCalculator();
        try
        {
            calculator.Initialize(Vector3.zero, Vector3.right * ammo.InitialSpeed, ammo.BulletMassGram,
                ammo.BulletDiameterMilimeters, ammo.BallisticCoeficient);
            var current = calculator.Current;
            var previous = current;
            foreach (var distance in distances)
            {
                while (current.position.x < distance && calculator.cursorIndex < calculator.MaxAllowedLength - 1)
                {
                    previous = current;
                    current = calculator.Next();
                }
                // EFT advances in 10 ms steps, which can span several metres.
                // Sample at the requested distance, rather than label the next
                // integration point as exactly 50/100/200/300 m.
                var fraction = Mathf.InverseLerp(previous.position.x, current.position.x, distance);
                var position = Vector3.Lerp(previous.position, current.position, fraction);
                var speed = Vector3.Lerp(previous.velocity, current.velocity, fraction).magnitude;
                result.Add(new BallisticSample(distance, speed,
                    0.5d * (ammo.BulletMassGram / 1000d) * speed * speed,
                    position.y * 100d));
            }
        }
        finally
        {
            if (calculator.history is not null) calculator.ClearClass();
        }
        return result;
    }

    private void AddCompactBallisticStat(RectTransform parent, int index, string label, string value)
    {
        var left = index / 4f;
        var text = UiFactory.TextLabel("BallisticStat_" + index, parent, _font,
            $"{label}\n<color=#E3D8B3><size=125%>{value}</size></color>", 14f,
            TextAlignmentOptions.Center, UiFactory.Muted);
        UiFactory.Anchor(text.rectTransform, left + 0.01f, 0.08f, left + 0.24f, 0.92f);
    }

    private void CreateChartFrame(RectTransform parent, string title, string axis,
        IReadOnlyList<string> leftScale, IReadOnlyList<string>? rightScale = null)
    {
        var titleText = UiFactory.TextLabel("Title", parent, _font, title, 14f, TextAlignmentOptions.MidlineLeft, Color.white);
        UiFactory.Anchor(titleText.rectTransform, 0.035f, 0.82f, 0.62f, 0.98f);
        var axisText = UiFactory.TextLabel("Axis", parent, _font, axis, 9f, TextAlignmentOptions.MidlineRight, UiFactory.Muted);
        UiFactory.Anchor(axisText.rectTransform, 0.60f, 0.82f, 0.965f, 0.98f);
        for (var index = 0; index < 5; index++)
        {
            var grid = UiFactory.PanelRect("Grid_" + index, parent, new Color(0.24f, 0.25f, 0.23f, 0.55f));
            UiFactory.Anchor(grid, 0.14f, 0.16f + index * 0.16f, 0.88f, 0.163f + index * 0.16f);
            if (index < leftScale.Count)
            {
                var leftLabel = UiFactory.TextLabel("LeftScale_" + index, parent, _font, leftScale[4 - index], 10f,
                    TextAlignmentOptions.MidlineRight, new Color(UiFactory.Muted.r, UiFactory.Muted.g, UiFactory.Muted.b, 0.80f));
                UiFactory.Anchor(leftLabel.rectTransform, 0.002f, 0.13f + index * 0.16f, 0.132f, 0.19f + index * 0.16f);
            }
            if (rightScale is not null && index < rightScale.Count)
            {
                var rightLabel = UiFactory.TextLabel("RightScale_" + index, parent, _font, rightScale[4 - index], 10f,
                    TextAlignmentOptions.MidlineLeft, new Color(0.87f, 0.52f, 0.18f, 0.82f));
                UiFactory.Anchor(rightLabel.rectTransform, 0.888f, 0.13f + index * 0.16f, 0.998f, 0.19f + index * 0.16f);
            }
        }
        var distanceValues = new[] { 0f, 50f, 100f, 200f, 300f };
        for (var index = 0; index < distanceValues.Length; index++)
        {
            var normalized = distanceValues[index] / 300f;
            var center = 0.14f + normalized * 0.74f;
            var distance = UiFactory.TextLabel("Distance_" + index, parent, _font,
                $"{distanceValues[index]:0}{(index == distanceValues.Length - 1 ? " " + AlternativeLocale.Select("м", "m") : string.Empty)}",
                11f, TextAlignmentOptions.Bottom, UiFactory.Muted);
            UiFactory.Anchor(distance.rectTransform, Mathf.Max(0f, center - 0.045f), 0.01f,
                Mathf.Min(1f, center + 0.045f), 0.14f);
        }
    }

    private static void AddChartLine(RectTransform parent, IReadOnlyList<Vector2> points, Color color, float thickness)
    {
        var rect = UiFactory.Rect("Line", parent);
        UiFactory.Anchor(rect, 0.14f, 0.16f, 0.88f, 0.80f);
        var line = rect.gameObject.AddComponent<BallisticLineGraphic>();
        line.raycastTarget = false;
        line.color = color;
        line.Points = points;
        line.Thickness = thickness;
    }

    private void AddChartEndpoint(RectTransform parent, string value)
    {
        var text = UiFactory.TextLabel("Endpoint", parent, _font, value, 9f, TextAlignmentOptions.TopRight,
            new Color(0.34f, 0.68f, 0.76f));
        UiFactory.Anchor(text.rectTransform, 0.72f, 0.15f, 0.95f, 0.29f);
    }

    private void AddBallisticTableRow(RectTransform parent, int index, string distance, string speed, string energy, string drop)
    {
        var top = index < 0 ? 0.80f : 0.68f - index * 0.115f;
        var bottom = index < 0 ? 0.69f : top - 0.105f;
        var color = index < 0 ? UiFactory.Muted : UiFactory.Text;
        var values = new[] { distance, speed, energy, drop };
        for (var column = 0; column < values.Length; column++)
        {
            var text = UiFactory.TextLabel($"Cell_{index}_{column}", parent, _font, values[column], index < 0 ? 10f : 14f,
                column == 0 ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight, color);
            UiFactory.Anchor(text.rectTransform, 0.03f + column * 0.24f, bottom, 0.24f + column * 0.24f, top);
        }
    }

    private readonly struct BallisticSample
    {
        public BallisticSample(float distance, float speed, double energy, double dropCentimeters)
        {
            Distance = distance;
            Speed = speed;
            Energy = energy;
            DropCentimeters = dropCentimeters;
        }

        public float Distance { get; }
        public float Speed { get; }
        public double Energy { get; }
        public double DropCentimeters { get; }
    }

    private void CreateStat(RectTransform parent, CompactCharacteristicPanel? template, int index, string name, string value)
    {
        var column = index % 2;
        var row = index / 2;
        var left = column == 0 ? 0.035f : 0.515f;
        var right = column == 0 ? 0.485f : 0.965f;
        var top = 0.96f - row * 0.155f;
        if (template is null)
        {
            var fallback = UiFactory.TextLabel("Stat_" + index, parent, _font, $"{name}   <color=#E3D8B3>{value}</color>",
                12f, TextAlignmentOptions.MidlineLeft, UiFactory.Text);
            UiFactory.Anchor(fallback.rectTransform, left, top - 0.135f, right, top);
            return;
        }

        var panel = UnityEngine.Object.Instantiate(template, parent, false);
        panel.name = "NativeAmmoStat_" + index;
        panel.gameObject.SetActive(true);
        UiFactory.Anchor(panel.transform.Cast<RectTransform>(), left, top - 0.135f, right, top);
        if (panel.Icon is not null) panel.Icon.gameObject.SetActive(false);
        panel.NameText.text = name.ToUpperInvariant();
        panel.NameText.color = UiFactory.Muted;
        panel.ValueText.text = value;
        panel.ValueText.color = new Color(0.89f, 0.85f, 0.70f);
    }

    private void BuildPenetrationScale(RectTransform parent, float penetrationPower)
    {
        const int segmentsPerClass = 6;
        const int classes = 6;
        for (var armorClass = 1; armorClass <= classes; armorClass++)
        {
            var label = UiFactory.TextLabel($"Class_{armorClass}", parent, _font, armorClass.ToString(), 11f, TextAlignmentOptions.Center, UiFactory.Muted);
            UiFactory.Anchor(label.rectTransform, (armorClass - 1f) / classes, 0.58f, armorClass / (float)classes, 0.78f);
            var chance = ShotSharedMethods.RealResistance(100f, 100f, armorClass, penetrationPower).GetPenetrationChance(penetrationPower);
            var active = Mathf.RoundToInt(Mathf.Clamp01(chance / 100f) * segmentsPerClass);
            for (var segment = 0; segment < segmentsPerClass; segment++)
            {
                var global = (armorClass - 1) * segmentsPerClass + segment;
                var rect = UiFactory.PanelRect($"Segment_{global}", parent,
                    segment < active ? Color.Lerp(new Color(0.46f, 0.39f, 0.20f), UiFactory.Accent, chance / 100f) : new Color(0.12f, 0.13f, 0.12f, 1f));
                var left = 0.025f + global / (float)(classes * segmentsPerClass) * 0.95f;
                var right = 0.025f + (global + 0.72f) / (classes * segmentsPerClass) * 0.95f;
                UiFactory.Anchor(rect, left, 0.33f, right, 0.53f);
            }
        }
    }

    private void SetQuantity(int quantity, bool sync = true)
    {
        if (_entry == null) return;
        // A comparison keeps the requested batch even when another round is out of stock.
        _quantity = Math.Max(1, quantity);
        if (sync) _quantityInput.SetTextWithoutNotify(_quantity.ToString());
        var request = new CartRequest { TemplateId = _entry.TemplateId, Name = _entry.Name, Quantity = _quantity };
        var offers = new Dictionary<string, IReadOnlyList<Offer>>(StringComparer.Ordinal) { [_entry.TemplateId] = _offers };
        UpdatePlanPresentation(PurchasePlanner.Build(new[] { request }, offers, _controller.CanPurchaseOffer,
            availableRequirementCount: _controller.GetAvailableBarterRequirementCount));
        _onQuantity();
    }

    private void UpdatePlanPresentation(PurchasePlan plan)
    {
        _plan = plan;
        int i = 0;
        foreach (var (offer, count) in plan.Picks)
        {
            if (i == _rows.Count)
            {
                _rows.Add((Label(_allocation, _font, "", 0, i * 29, 180, 29, 15, Ink),
                    Label(_allocation, _font, "", 181, i * 29, 229, 29, 15, Ink, true, TextAlignmentOptions.MidlineRight)));
            }
            var row = _rows[i++];
            row.Seller.text = _controller.GetSellerName(offer);
            row.Amount.text = $"{count} × " + _controller.FormatOfferRequirements(offer);
        }
        for (int j = i; j < _rows.Count; ++j) _rows[j].Seller.text = _rows[j].Amount.text = "";
        _allocation.sizeDelta = new Vector2(0, i * 29);
        _allocation.anchoredPosition = Vector2.zero;
        _summary.text = Select($"Итого за {_quantity} шт.", $"Total for {_quantity}");
        _total.text = plan.Complete ? _controller.FormatPlanCost(plan) : "—";
        _canPay = plan.Complete;
        if (_max == 0)
        {
            var locked = _offers.FirstOrDefault(o => !_controller.CanPurchaseOffer(o));
            _funds.text = _offers.Count == 0 ? Select("Нет предложений", "No listings") :
                locked != null && !_offers.Any(_controller.CanPurchaseOffer) ? _controller.GetOfferBlockReason(locked)
                    : Select("Недостаточно предметов для обмена", "Missing barter items");
        }
        else if (!plan.Complete) _funds.text = Select($"Можно собрать {plan.FulfilledQuantity} из {_quantity} шт.",
            $"Can supply {plan.FulfilledQuantity} of {_quantity} rounds");
        else
        {
            var rest = new List<string>();
            foreach (var (id, total) in plan.CurrencyTotals)
            {
                var requirements = plan.Picks.Keys.SelectMany(o => o.Requirements).Where(r => r.TemplateId == id);
                double balance = requirements.Select(_controller.GetAvailableBarterRequirementCount).DefaultIfEmpty().Min() - total;
                if (balance < 0) _canPay = false;
                rest.Add((balance < 0 ? "−" : "") + UiFactory.FormatPrice(Math.Abs(balance), id));
            }
            _funds.text = rest.Count == 0 ? "" : Select("Остаток после покупки    ", "After purchase    ") + string.Join("   ", rest);
        }
        _buy.raycastTarget = _purchaseGold.enabled = _canPay;
        _cart.raycastTarget = plan.Complete;
        _cart.color = plan.Complete ? Tile : Dark;
        _buyLabel.text = !plan.Complete ? Select("ПОКУПКА НЕДОСТУПНА", "UNAVAILABLE") :
            !_canPay ? Select("НЕДОСТАТОЧНО СРЕДСТВ", "INSUFFICIENT FUNDS") :
            Select($"КУПИТЬ {_quantity} ШТ.", $"BUY {_quantity} ROUNDS");
        _buyLabel.color = _canPay ? Rgb(0x2d2415) : Soft;
        RefreshTheme();
    }

    internal void RefreshTheme()
    {
        _root.GetComponent<Image>().color = PanelTone(.13f, .8f);
        _funds.color = _canPay ? Accent : Rust;
    }

    private void AddToCart()
    {
        if (_entry == null || _plan is not { Complete: true }) return;
        _controller.AddToCart(_entry.TemplateId, _entry.Name, _quantity);
    }

    private void Buy()
    {
        if (!_canPay || _plan is not { Complete: true } submitted) return;
        _buy.raycastTarget = false;
        _controller.PurchasePlanAsync(submitted, updated =>
        {
            if (_plan == submitted && _entry != null) UpdatePlanPresentation(updated);
        }).HandleExceptions();
    }
}

internal sealed class BallisticLineGraphic : MaskableGraphic
{
    public BallisticLineGraphic(System.IntPtr ptr) : base(ptr) { }
    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    public IReadOnlyList<Vector2> Points { get; set; } = Array.Empty<Vector2>();
    public float Thickness { get; set; } = 2f;
    private float _animationStarted;
    private float _progress;

    public override void OnEnable()
    {
        base.OnEnable();
        _animationStarted = Time.unscaledTime;
        _progress = 0f;
        SetVerticesDirty();
    }

    private void Update()
    {
        if (_progress >= 1f) return;
        _progress = Mathf.Clamp01(Time.unscaledTime - _animationStarted);
        SetVerticesDirty();
    }

    public override void UpdateGeometry()
    {
        var mesh = FleaMesh.Begin();
        DrawGeometry(mesh);
        mesh.Submit(canvasRenderer);
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private void DrawGeometry(FleaMesh vh)
    {
        if (Points.Count < 2) return;
        var bounds = rectTransform.rect;
        for (var index = 0; index < Points.Count - 1; index++)
        {
            if (Points[index].x >= _progress) break;
            var a = new Vector2(bounds.xMin + Points[index].x * bounds.width, bounds.yMin + Points[index].y * bounds.height);
            var b = new Vector2(bounds.xMin + Points[index + 1].x * bounds.width, bounds.yMin + Points[index + 1].y * bounds.height);
            b = Vector2.Lerp(a, b, Mathf.InverseLerp(Points[index].x, Points[index + 1].x, _progress));
            var direction = (b - a).normalized;
            var normal = new Vector2(-direction.y, direction.x) * (Thickness * 0.5f);
            var start = vh.VertexCount;
            vh.AddVert(a - normal, color, Vector2.zero);
            vh.AddVert(a + normal, color, Vector2.zero);
            vh.AddVert(b + normal, color, Vector2.zero);
            vh.AddVert(b - normal, color, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
