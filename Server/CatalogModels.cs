using System.Text.Json.Serialization;
using SPTarkov.Server.Core.Models.Utils;

namespace FleaUI.Server;

public sealed record CatalogRequest : IRequestData
{
    [JsonPropertyName("handbookId")]
    public string? HandbookId { get; init; }

    [JsonPropertyName("linkedSearchId")]
    public string? LinkedSearchId { get; init; }

    [JsonPropertyName("neededSearchId")]
    public string? NeededSearchId { get; init; }

    [JsonPropertyName("currency")]
    public int Currency { get; init; }

    [JsonPropertyName("priceFrom")]
    public int PriceFrom { get; init; }

    [JsonPropertyName("priceTo")]
    public int PriceTo { get; init; }

    [JsonPropertyName("quantityFrom")]
    public int QuantityFrom { get; init; }

    [JsonPropertyName("quantityTo")]
    public int QuantityTo { get; init; }

    [JsonPropertyName("oneHourExpiration")]
    public bool OneHourExpiration { get; init; }

    [JsonPropertyName("conditionFrom")]
    public int ConditionFrom { get; init; }

    [JsonPropertyName("conditionTo")]
    public int ConditionTo { get; init; } = 100;

    [JsonPropertyName("removeBartering")]
    public bool RemoveBartering { get; init; }

    [JsonPropertyName("onlyFunctional")]
    public bool OnlyFunctional { get; init; } = true;

    [JsonPropertyName("offerOwnerType")]
    public int OfferOwnerType { get; init; }
}

public sealed record CatalogResponse(DateTimeOffset GeneratedAt, IReadOnlyList<CatalogEntry> Items);

public sealed record CatalogEntry(
    string TemplateId,
    string CheapestOfferId,
    int CheapestOfferInternalId,
    double Price,
    string Currency,
    double NormalizedPrice,
    bool FullDurability,
    double? Durability,
    double? MaxDurability,
    bool Available,
    bool Barter,
    int RequiredLevel,
    int RequiredLoyalty);
