using System;
using System.Collections.Generic;
using System.Linq;
using Comfort.Common;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;

namespace FleaUI.Client;

internal enum CatalogSortMetric
{
    Price,
    Ergonomics,
    Recoil,
    VerticalRecoil,
    HorizontalRecoil,
    Accuracy,
    DurabilityBurn,
    Heat,
    Cooling,
    Loudness,
    SightingRange,
    MagazineCapacity,
    LoadUnloadSpeed,
    CheckSpeed,
    ArmorClass,
    ContainerCapacity,
    MovementPenalty,
    TurnPenalty,
    ErgonomicsPenalty,
    Penetration,
    Damage,
    ArmorDamage,
    InitialSpeed,
    FireRate,
    Energy,
    Hydration,
    Resource,
}

internal readonly struct CatalogSortChoice
{
    public CatalogSortChoice(CatalogSortMetric metric, string label, EItemAttributeId attribute)
    {
        Metric = metric;
        Label = label;
        Attribute = attribute;
    }

    public CatalogSortMetric Metric { get; }
    public string Label { get; }
    public EItemAttributeId Attribute { get; }
}

/// <summary>
/// Resolves real EFT item characteristics lazily. Values are cached by template and
/// metric so changing direction or returning to a category never rebuilds items.
/// </summary>
internal static class CatalogDynamicSort
{
    private static readonly Dictionary<string, Dictionary<CatalogSortMetric, double?>> Cache =
        new(StringComparer.Ordinal);

    public static bool TryGetCached(CatalogEntry entry, CatalogSortMetric metric, out double? value)
    {
        value = null;
        if (metric == CatalogSortMetric.Price)
        {
            value = entry.NormalizedPrice;
            return true;
        }
        return Cache.TryGetValue(entry.TemplateId, out var values) && values.TryGetValue(metric, out value);
    }

    public static double? Resolve(CatalogEntry entry, FleaUIController controller, CatalogSortMetric metric)
    {
        if (metric == CatalogSortMetric.Price) return entry.NormalizedPrice;
        if (!Cache.TryGetValue(entry.TemplateId, out var values))
        {
            values = new Dictionary<CatalogSortMetric, double?>();
            Cache[entry.TemplateId] = values;
        }
        if (values.TryGetValue(metric, out var cached)) return cached;

        double? value = null;
        try
        {
            var item = controller.GetCatalogStatsItem(entry.TemplateId);
            value = Resolve(item, metric);
        }
        catch (Exception exception)
        {
            Plugin.Log.LogDebug($"Sort value {metric} unavailable for {entry.TemplateId}: {exception.GetBaseException().Message}");
        }
        values[metric] = value;
        return value;
    }

    private static double? Resolve(Item item, CatalogSortMetric metric)
    {
        switch (metric)
        {
            case CatalogSortMetric.Ergonomics:
                if (item.TryCast<Weapon>() is Weapon ergonomicWeapon) return ergonomicWeapon.ErgonomicsTotal;
                if (item.TryCast<Mod>() is Mod ergonomicMod) return ergonomicMod.Ergonomics;
                return NativeAttribute(item, EItemAttributeId.Ergonomics);

            case CatalogSortMetric.Recoil:
                if (item.TryCast<Mod>() is Mod recoilMod) return recoilMod.Recoil;
                return NativeAttribute(item, EItemAttributeId.Recoil);

            case CatalogSortMetric.VerticalRecoil:
                return NativeAttribute(item, EItemAttributeId.RecoilUp)
                    ?? (item.TryCast<Weapon>() is Weapon verticalWeapon ? verticalWeapon.RecoilBase : null);

            case CatalogSortMetric.HorizontalRecoil:
                return NativeAttribute(item, EItemAttributeId.RecoilBack)
                    ?? (item.TryCast<Weapon>() is Weapon horizontalWeapon ? horizontalWeapon.RecoilForceBack : null);

            case CatalogSortMetric.Accuracy:
                if (item.TryCast<Weapon>() is Weapon accuracyWeapon) return accuracyWeapon.TotalAccuracy;
                if (item.TryCast<Mod>() is Mod accuracyMod) return accuracyMod.Accuracy;
                return NativeAttribute(item, EItemAttributeId.Accuracy)
                    ?? NativeAttribute(item, EItemAttributeId.CenterOfImpact);

            case CatalogSortMetric.DurabilityBurn:
                if (item.TryCast<Ammo>() is Ammo durabilityAmmo) return durabilityAmmo.DurabilityBurnModificator;
                if (item.TryCast<Mod>() is Mod durabilityMod) return durabilityMod.DurabilityBurnModificator;
                if (item.TryCast<Weapon>() is Weapon durabilityWeapon) return durabilityWeapon.DurabilityBurnRatio;
                return NativeAttribute(item, EItemAttributeId.DurabilityBurn);

            case CatalogSortMetric.Heat:
                if (item.TryCast<Ammo>() is Ammo heatAmmo) return heatAmmo.HeatFactor;
                if (item.TryCast<Mod>() is Mod heatMod) return heatMod.HeatFactor;
                if (item.TryCast<Weapon>() is Weapon heatWeapon) return heatWeapon.HeatFactorGun;
                return NativeAttribute(item, EItemAttributeId.HeatFactor);

            case CatalogSortMetric.Cooling:
                if (item.TryCast<Mod>() is Mod coolingMod) return coolingMod.CoolFactor;
                if (item.TryCast<Weapon>() is Weapon coolingWeapon) return coolingWeapon.CoolFactorGun;
                return NativeAttribute(item, EItemAttributeId.CoolFactor);

            case CatalogSortMetric.Loudness:
                if (item.TryCast<Mod>() is Mod loudnessMod) return loudnessMod.Loudness;
                return NativeAttribute(item, EItemAttributeId.Loudness);

            case CatalogSortMetric.SightingRange:
                if (item.TryCast<Mod>() is Mod sightMod) return sightMod.SightingRange;
                if (item.TryCast<Weapon>() is Weapon sightWeapon) return sightWeapon.SightingRange;
                return NativeAttribute(item, EItemAttributeId.SightingRange);

            case CatalogSortMetric.MagazineCapacity:
                return item.TryCast<Magazine>() is Magazine magazine ? magazine.MaxCount : NativeAttribute(item, EItemAttributeId.MaxCount);

            case CatalogSortMetric.LoadUnloadSpeed:
                return item.TryCast<Magazine>() is Magazine loadMagazine
                    ? loadMagazine.LoadUnloadModifier
                    : NativeAttribute(item, EItemAttributeId.LoadUnloadSpeed);

            case CatalogSortMetric.CheckSpeed:
                return item.TryCast<Magazine>() is Magazine checkMagazine
                    ? checkMagazine.CheckTimeModifier
                    : NativeAttribute(item, EItemAttributeId.CheckTimeSpeed);

            case CatalogSortMetric.ArmorClass:
                return item.GetItemComponentsInChildren<CompositeArmorComponent>()
                    .Select(component => (double?)component.ArmorClass)
                    .Where(value => value > 0d)
                    .DefaultIfEmpty(null)
                    .Max();

            case CatalogSortMetric.ContainerCapacity:
                return item.TryCast<CompoundItem>() is CompoundItem compound
                    ? compound.Grids.Sum(grid => (double)grid.GridWidth * grid.GridHeight)
                    : NativeAttribute(item, EItemAttributeId.ContainerSize);

            case CatalogSortMetric.MovementPenalty:
                return MaximumArmorPenalty(item, component => component.SpeedPenalty)
                    ?? NativeAttribute(item, EItemAttributeId.ChangeMovementSpeed);

            case CatalogSortMetric.TurnPenalty:
                return MaximumArmorPenalty(item, component => component.MousePenalty)
                    ?? NativeAttribute(item, EItemAttributeId.ChangeTurningSpeed);

            case CatalogSortMetric.ErgonomicsPenalty:
                return MaximumArmorPenalty(item, component => component.WeaponErgonomicPenalty);

            case CatalogSortMetric.Penetration:
                return item.TryCast<Ammo>() is Ammo penetrationAmmo ? penetrationAmmo.PenetrationPower : null;

            case CatalogSortMetric.Damage:
                return item.TryCast<Ammo>() is Ammo damageAmmo ? damageAmmo.Damage : null;

            case CatalogSortMetric.ArmorDamage:
                return item.TryCast<Ammo>() is Ammo armorDamageAmmo ? armorDamageAmmo.ArmorDamage : null;

            case CatalogSortMetric.InitialSpeed:
                if (item.TryCast<Ammo>() is Ammo speedAmmo) return speedAmmo.InitialSpeed;
                if (item.TryCast<Mod>() is Mod velocityMod) return velocityMod.Velocity;
                return NativeAttribute(item, EItemAttributeId.BulletSpeed)
                    ?? NativeAttribute(item, EItemAttributeId.Velocity);

            case CatalogSortMetric.FireRate:
                return item.TryCast<Weapon>() is Weapon fireRateWeapon ? fireRateWeapon.FireRate : NativeAttribute(item, EItemAttributeId.FireRate);

            case CatalogSortMetric.Energy:
                return HealthFactor(item, EHealthFactorType.Energy);

            case CatalogSortMetric.Hydration:
                return HealthFactor(item, EHealthFactorType.Hydration);

            case CatalogSortMetric.Resource:
                var medKit = item.GetItemComponent<MedKitComponent>();
                if (medKit is not null) return medKit.MaxHpResource;
                var food = item.GetItemComponent<FoodDrinkComponent>();
                if (food is not null) return food.MaxResource;
                return NativeAttribute(item, EItemAttributeId.Resource)
                    ?? NativeAttribute(item, EItemAttributeId.HpResource)
                    ?? NativeAttribute(item, EItemAttributeId.FoodResource);

            default:
                return null;
        }
    }

    private static double? NativeAttribute(Item item, EItemAttributeId id)
    {
        var attribute = item.Attributes?.FirstOrDefault(candidate =>
            candidate.Id != null && candidate.Id.TryUnbox<EItemAttributeId>(out var actual) && actual == id);
        if (attribute?.Base is null) return null;
        try
        {
            return attribute.Base.Invoke();
        }
        catch
        {
            return null;
        }
    }

    private static double? MaximumArmorPenalty(Item item, Func<CompositeArmorComponent, float> selector)
    {
        var values = item.GetItemComponentsInChildren<CompositeArmorComponent>()
            .Select(component => Math.Abs((double)selector(component)))
            .Where(value => value > 0.0001d)
            .ToArray();
        return values.Length == 0 ? null : values.Max();
    }

    private static double? HealthFactor(Item item, EHealthFactorType factor)
    {
        var effects = item.GetItemComponent<HealthEffectsComponent>()?.HealthEffects;
        return effects is not null && effects.TryGetValue(factor, out var specification)
            ? specification.Value
            : null;
    }
}
