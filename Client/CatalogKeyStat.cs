using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using EFT;
using EFT.InventoryLogic;

namespace FleaUI.Client;

internal static class CatalogKeyStat
{
    public static void Resolve(CatalogEntry entry, Item item)
    {
        entry.KeyStatResolved = true;
        entry.KeyStatValue = null;
        entry.KeyStatText = string.Empty;
        entry.KeyStatAttribute = EItemAttributeId.Undefined;

        if (item.TryCast<Ammo>() is Ammo ammo)
        {
            Set(entry, ammo.PenetrationPower, ammo.PenetrationPower.ToString(), EItemAttributeId.AmmoPenetrationPower);
            return;
        }

        var armorClass = item.GetItemComponentsInChildren<CompositeArmorComponent>()
            .Where(component => component.ArmorClass > 0)
            .Select(component => component.ArmorClass)
            .DefaultIfEmpty(0)
            .Max();
        if (armorClass > 0)
        {
            Set(entry, armorClass, armorClass.ToString(), EItemAttributeId.ArmorClass);
            return;
        }

        if (item.TryCast<Weapon>() is Weapon weapon)
        {
            var caliber = weapon.AmmoCaliber.Localized();
            Set(entry, GetCaliberSortValue(caliber), caliber, EItemAttributeId.AmmoCaliber);
            return;
        }

        var medKit = item.GetItemComponent<MedKitComponent>();
        if (medKit is not null && medKit.MaxHpResource > 0)
        {
            Set(entry, medKit.MaxHpResource, medKit.MaxHpResource.ToString(), EItemAttributeId.HpResource);
            return;
        }

        var food = item.GetItemComponent<FoodDrinkComponent>();
        if (food is not null && food.MaxResource > 0f)
        {
            Set(entry, food.MaxResource, food.MaxResource.ToString("0"), EItemAttributeId.FoodResource);
        }
    }

    private static void Set(CatalogEntry entry, double value, string text, EItemAttributeId attribute)
    {
        entry.KeyStatValue = value;
        entry.KeyStatText = text;
        entry.KeyStatAttribute = attribute;
    }

    private static double GetCaliberSortValue(string caliber)
    {
        var match = Regex.Match(caliber ?? string.Empty, @"\d+(?:[\.,]\d+)?");
        return match.Success
            && double.TryParse(match.Value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
                ? value
                : 0d;
    }
}
