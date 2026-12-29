using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using System.Text.Json.Serialization;

namespace FleaUI.Client;

internal sealed class CatalogRequest
{
    [JsonPropertyName("handbookId")] public string? HandbookId { get; set; }
    [JsonPropertyName("linkedSearchId")] public string? LinkedSearchId { get; set; }
    [JsonPropertyName("neededSearchId")] public string? NeededSearchId { get; set; }
    [JsonPropertyName("currency")] public int Currency { get; set; }
    [JsonPropertyName("priceFrom")] public int PriceFrom { get; set; }
    [JsonPropertyName("priceTo")] public int PriceTo { get; set; }
    [JsonPropertyName("quantityFrom")] public int QuantityFrom { get; set; }
    [JsonPropertyName("quantityTo")] public int QuantityTo { get; set; }
    [JsonPropertyName("oneHourExpiration")] public bool OneHourExpiration { get; set; }
    [JsonPropertyName("conditionFrom")] public int ConditionFrom { get; set; }
    [JsonPropertyName("conditionTo")] public int ConditionTo { get; set; } = 100;
    [JsonPropertyName("removeBartering")] public bool RemoveBartering { get; set; }
    [JsonPropertyName("onlyFunctional")] public bool OnlyFunctional { get; set; }
    [JsonPropertyName("offerOwnerType")] public int OfferOwnerType { get; set; }
}

internal sealed class CatalogResponse
{
    [JsonPropertyName("generatedAt")] public DateTimeOffset GeneratedAt { get; set; }
    [JsonRequired, JsonPropertyName("items")] public List<CatalogEntry> Items { get; set; } = new();
}

internal sealed class CatalogEntry
{
    [JsonPropertyName("templateId")] public string TemplateId { get; set; } = string.Empty;
    [JsonPropertyName("cheapestOfferId")] public string CheapestOfferId { get; set; } = string.Empty;
    [JsonPropertyName("cheapestOfferInternalId")] public long CheapestOfferInternalId { get; set; }
    [JsonPropertyName("price")] public double Price { get; set; }
    [JsonPropertyName("currency")] public string Currency { get; set; } = string.Empty;
    [JsonPropertyName("normalizedPrice")] public double NormalizedPrice { get; set; }
    [JsonPropertyName("fullDurability")] public bool FullDurability { get; set; }
    [JsonPropertyName("durability")] public double? Durability { get; set; }
    [JsonPropertyName("maxDurability")] public double? MaxDurability { get; set; }
    [JsonPropertyName("available")] public bool Available { get; set; }
    [JsonPropertyName("requiredLevel")] public int RequiredLevel { get; set; }
    [JsonPropertyName("requiredLoyalty")] public int RequiredLoyalty { get; set; }
    [JsonPropertyName("barter")] public bool Barter { get; set; }

    [JsonIgnore] public string Name { get; set; } = string.Empty;
    [JsonIgnore] public string ShortName { get; set; } = string.Empty;
    [JsonIgnore] public string CategoryId { get; set; } = string.Empty;
    [JsonIgnore] public string CategoryName { get; set; } = string.Empty;
    [JsonIgnore] public string CategoryIcon { get; set; } = string.Empty;
    [JsonIgnore] public string SubcategoryId { get; set; } = string.Empty;
    [JsonIgnore] public string SubcategoryName { get; set; } = string.Empty;
    [JsonIgnore] public string SubcategoryIcon { get; set; } = string.Empty;
    [JsonIgnore] public string LeafCategoryId { get; set; } = string.Empty;
    [JsonIgnore] public string LeafCategoryName { get; set; } = string.Empty;
    [JsonIgnore] public string LeafCategoryIcon { get; set; } = string.Empty;
    [JsonIgnore] public string CardSubtitle { get; set; } = string.Empty;
    [JsonIgnore] public string WeaponCaliber { get; set; } = string.Empty;
    [JsonIgnore] public string WeaponCaliberName { get; set; } = string.Empty;
    [JsonIgnore] public bool KeyStatResolved { get; set; }
    [JsonIgnore] public double? KeyStatValue { get; set; }
    [JsonIgnore] public string KeyStatText { get; set; } = string.Empty;
    [JsonIgnore] public EItemAttributeId KeyStatAttribute { get; set; } = EItemAttributeId.Undefined;
    [JsonIgnore] public bool SemanticResolved { get; set; }
    [JsonIgnore] public bool IsArmoredSemantic { get; set; }
    [JsonIgnore] public bool HasAvailableOffer => Available
        && !string.IsNullOrWhiteSpace(CheapestOfferId)
        && (NormalizedPrice > 0d || (Barter && NormalizedPrice == 0d));
}
