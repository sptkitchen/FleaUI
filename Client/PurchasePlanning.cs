using System;
using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.UI.Ragfair;

namespace FleaUI.Client;

internal sealed class CartRequest
{
    public string TemplateId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string PreferredOfferId { get; set; } = string.Empty;

    public string Key => BuildKey(TemplateId, PreferredOfferId);

    public static string BuildKey(string templateId, string? preferredOfferId) =>
        string.IsNullOrWhiteSpace(preferredOfferId)
            ? "template:" + templateId
            : "offer:" + preferredOfferId;
}

internal sealed class PurchasePlanLine
{
    public CartRequest Request { get; set; } = null!;
    public int Fulfilled { get; set; }
    public int OfferCount { get; set; }
    public double Cost { get; set; }
    public IReadOnlyDictionary<string, double> CurrencyTotals { get; set; } = new Dictionary<string, double>();
    public IReadOnlyDictionary<Offer, int> Picks { get; set; } = new Dictionary<Offer, int>();
    public IReadOnlyDictionary<string, int> BarterRequirements { get; set; } = new Dictionary<string, int>();
    public IReadOnlyList<BarterRequirementDisplay> DisplayedBarterRequirements { get; set; } = Array.Empty<BarterRequirementDisplay>();
    public PurchasePlanFailure Failure { get; set; }
}

internal sealed class BarterRequirementDisplay
{
    public string TemplateId { get; set; } = string.Empty;
    public int Required { get; set; }
    public int Available { get; set; }
    public bool Satisfied => Available >= Required;
}

internal enum PurchasePlanFailure
{
    None,
    NoOffer,
    PreferredOfferUnavailable,
    CurrencyUnavailable,
    InsufficientBarterItems,
    InsufficientStock,
}

internal sealed class PurchasePlan
{
    public IReadOnlyList<CartRequest> Requests { get; set; } = Array.Empty<CartRequest>();
    public IReadOnlyList<PurchasePlanLine> Lines { get; set; } = Array.Empty<PurchasePlanLine>();
    public IReadOnlyDictionary<Offer, int> Picks { get; set; } = new Dictionary<Offer, int>();
    public string CurrencyFilter { get; set; } = string.Empty;
    internal IReadOnlyDictionary<string, IReadOnlyList<Offer>> CandidateOffers { get; set; } =
        new Dictionary<string, IReadOnlyList<Offer>>(StringComparer.Ordinal);
    internal Func<Offer, bool>? CanPurchase { get; set; }
    internal Func<IExchangeRequirement, int>? AvailableRequirementCount { get; set; }
    public IReadOnlyDictionary<string, int> BarterRequirements
    {
        get
        {
            var totals = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var line in Lines)
            foreach (var requirement in line.BarterRequirements)
                totals[requirement.Key] = totals.TryGetValue(requirement.Key, out var current)
                    ? current + requirement.Value
                    : requirement.Value;
            return totals;
        }
    }
    public int RequestedQuantity => Requests.Sum(request => request.Quantity);
    public int FulfilledQuantity => Lines.Sum(line => line.Fulfilled);
    public int OffersUsed => Picks.Count;
    public double TotalCost => Lines.Sum(line => line.Cost);
    public IReadOnlyDictionary<string, double> CurrencyTotals
    {
        get
        {
            var totals = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var line in Lines)
            foreach (var amount in line.CurrencyTotals)
            {
                totals[amount.Key] = totals.TryGetValue(amount.Key, out var current)
                    ? current + amount.Value
                    : amount.Value;
            }
            return totals;
        }
    }
    public bool Complete => RequestedQuantity > 0 && RequestedQuantity == FulfilledQuantity;

    public static Dictionary<Offer, int> AggregatePicks(IEnumerable<PurchasePlanLine> lines) => lines
        .SelectMany(line => line.Picks)
        .GroupBy(pick => pick.Key.Id, StringComparer.Ordinal)
        .ToDictionary(group => group.First().Key, group => group.Sum(pick => pick.Value));

    // Selection is its own allocation: unchecked rows must not reserve offer
    // stock or barter items that the checked rows could otherwise purchase.
    public PurchasePlan SelectRequests(IReadOnlyList<CartRequest> requests) => PurchasePlanner.Build(
        requests, CandidateOffers, CanPurchase, CurrencyFilter, AvailableRequirementCount);

    public PurchasePlan WithRefreshedOffers(PurchasePlan refreshed)
    {
        var candidates = CandidateOffers.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        foreach (var pair in refreshed.CandidateOffers) candidates[pair.Key] = pair.Value;
        return PurchasePlanner.Build(Requests, candidates, refreshed.CanPurchase, CurrencyFilter,
            refreshed.AvailableRequirementCount);
    }
}

internal static class PurchasePlanner
{
    public static PurchasePlan Build(
        IReadOnlyList<CartRequest> requests,
        IReadOnlyDictionary<string, IReadOnlyList<Offer>> offersByTemplate,
        Func<Offer, bool>? canPurchase = null,
        string currencyFilter = "",
        Func<IExchangeRequirement, int>? availableRequirementCount = null)
    {
        canPurchase ??= FleaUIController.IsOfferValid;
        var lines = new List<PurchasePlanLine>(requests.Count);
        var reservedOffers = new Dictionary<string, int>(StringComparer.Ordinal);
        var reservedRequirements = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var request in requests.Where(request => request.Quantity > 0))
        {
            var linePicks = new Dictionary<Offer, int>();
            var remaining = request.Quantity;
            var cost = 0d;
            var offersUsed = 0;
            var currencyTotals = new Dictionary<string, double>(StringComparer.Ordinal);
            var barterRequirements = new Dictionary<string, int>(StringComparer.Ordinal);
            IReadOnlyList<BarterRequirementDisplay> displayedBarterRequirements = Array.Empty<BarterRequirementDisplay>();
            var failure = PurchasePlanFailure.NoOffer;
            if (offersByTemplate.TryGetValue(request.TemplateId, out var source))
            {
                var validCandidates = source.Where(canPurchase).ToArray();
                IEnumerable<Offer> candidates = validCandidates;
                if (!string.IsNullOrWhiteSpace(currencyFilter))
                {
                    candidates = currencyFilter == UiFactory.Barter
                        ? candidates.Where(offer => !UiFactory.TryGetOfferMoney(offer, out _, out _))
                        : candidates.Where(offer =>
                            UiFactory.TryGetOfferMoney(offer, out _, out var currency)
                            && string.Equals(currency, currencyFilter, StringComparison.Ordinal));
                }
                // An explicit currency/type selection means "re-quote this item in
                // that currency". Preserve an exact listing only in the default
                // mode; otherwise a barter line could never switch to RUB/USD/EUR.
                if (!string.IsNullOrWhiteSpace(request.PreferredOfferId)
                    && string.IsNullOrWhiteSpace(currencyFilter))
                {
                    // A cart row added from the offer panel represents that exact
                    // listing. Never silently replace it with another seller or a
                    // different preset when the listing changes.
                    candidates = candidates.Where(offer =>
                        string.Equals(offer.Id, request.PreferredOfferId, StringComparison.Ordinal));
                }

                var orderedCandidates = candidates
                    .GroupBy(offer => offer.Id, StringComparer.Ordinal)
                    .Select(group => group.First())
                    .OrderBy(offer => offer.RequirementsCost)
                    .ThenBy(offer => offer.MemberType == EMemberCategory.Trader ? 0 : 1)
                    .ToArray();
                if (orderedCandidates.Length == 0)
                {
                    failure = !string.IsNullOrWhiteSpace(currencyFilter) && validCandidates.Length > 0
                        ? PurchasePlanFailure.CurrencyUnavailable
                        : !string.IsNullOrWhiteSpace(request.PreferredOfferId) && validCandidates.Length > 0
                            ? PurchasePlanFailure.PreferredOfferUnavailable
                            : PurchasePlanFailure.NoOffer;
                }
                else
                {
                    displayedBarterRequirements = BuildDisplayedBarterRequirements(
                        orderedCandidates[0], request.Quantity, availableRequirementCount, reservedRequirements);
                    failure = PurchasePlanFailure.InsufficientStock;
                }

                foreach (var offer in orderedCandidates)
                {
                    if (remaining <= 0) break;
                    var offerAvailable = FleaUIController.PurchaseLimit(offer);
                    if (offerAvailable <= 0) continue;
                    // Different cart rows may re-quote to the same listing. Reserve
                    // its stock across the whole plan, including trader buy limits.
                    var alreadyPicked = reservedOffers.TryGetValue(offer.Id, out var picked) ? picked : 0;
                    var available = Math.Max(0, offerAvailable - alreadyPicked);
                    if (available <= 0) continue;

                    var itemRequirements = offer.Requirements
                        .Where(requirement => !UiFactory.IsCurrencyTemplate(requirement.TemplateId))
                        .ToArray();
                    if (!UiFactory.TryGetOfferMoney(offer, out _, out _) && itemRequirements.Length == 0)
                        continue;
                    if (itemRequirements.Length > 0)
                    {
                        if (availableRequirementCount is null) continue;
                        foreach (var requirement in itemRequirements)
                        {
                            var perUnit = Math.Max(1, requirement.IntCount);
                            var owned = Math.Max(0, availableRequirementCount(requirement));
                            var reserved = reservedRequirements.TryGetValue(requirement.TemplateId, out var used) ? used : 0;
                            available = Math.Min(available, Math.Max(0, owned - reserved) / perUnit);
                        }
                        if (available <= 0) continue;
                    }

                    int count;
                    if (FleaUIController.IsIndivisibleOffer(offer))
                    {
                        if (available < offerAvailable || offerAvailable > remaining) continue;
                        count = offerAvailable;
                    }
                    else
                    {
                        count = Math.Min(remaining, available);
                    }

                    if (count <= 0) continue;
                    reservedOffers[offer.Id] = alreadyPicked + count;
                    linePicks[offer] = count;
                    offersUsed++;
                    remaining -= count;
                    cost += (double)offer.RequirementsCost * count;
                    if (UiFactory.TryGetOfferMoney(offer, out var unitPrice, out var currency))
                    {
                        currencyTotals[currency] = currencyTotals.TryGetValue(currency, out var current)
                            ? current + unitPrice * count
                            : unitPrice * count;
                    }
                    else
                    {
                        foreach (var moneyRequirement in offer.Requirements.Where(requirement =>
                                     UiFactory.IsCurrencyTemplate(requirement.TemplateId)))
                        {
                            var requiredMoney = Math.Max(1, moneyRequirement.IntCount) * count;
                            currencyTotals[moneyRequirement.TemplateId] = currencyTotals.TryGetValue(moneyRequirement.TemplateId, out var current)
                                ? current + requiredMoney
                                : requiredMoney;
                        }
                    }
                    foreach (var requirement in itemRequirements)
                    {
                        var required = Math.Max(1, requirement.IntCount) * count;
                        reservedRequirements[requirement.TemplateId] = reservedRequirements.TryGetValue(requirement.TemplateId, out var reserved)
                            ? reserved + required
                            : required;
                        barterRequirements[requirement.TemplateId] = barterRequirements.TryGetValue(requirement.TemplateId, out var current)
                            ? current + required
                            : required;
                    }
                }

                if (remaining <= 0)
                {
                    failure = PurchasePlanFailure.None;
                    // A cheaper barter may have been skipped or only partly used.
                    // Show requirements for the actual allocation, before this row's reservation.
                    displayedBarterRequirements = barterRequirements.Select(pair =>
                    {
                        var owned = linePicks.Keys.SelectMany(o => o.Requirements)
                            .Where(r => r.TemplateId == pair.Key)
                            .Min(r => availableRequirementCount!(r));
                        return new BarterRequirementDisplay
                        {
                            TemplateId = pair.Key, Required = pair.Value,
                            Available = Math.Max(0, owned - (reservedRequirements[pair.Key] - pair.Value))
                        };
                    }).ToArray();
                }
                else if (displayedBarterRequirements.Any(requirement => !requirement.Satisfied))
                {
                    failure = PurchasePlanFailure.InsufficientBarterItems;
                }
            }

            lines.Add(new PurchasePlanLine
            {
                Request = request,
                Fulfilled = request.Quantity - remaining,
                OfferCount = offersUsed,
                Cost = cost,
                CurrencyTotals = currencyTotals,
                Picks = linePicks,
                BarterRequirements = barterRequirements,
                DisplayedBarterRequirements = displayedBarterRequirements,
                Failure = failure,
            });
        }

        return new PurchasePlan
        {
            Requests = requests,
            Lines = lines,
            Picks = PurchasePlan.AggregatePicks(lines),
            CurrencyFilter = currencyFilter,
            CandidateOffers = offersByTemplate,
            CanPurchase = canPurchase,
            AvailableRequirementCount = availableRequirementCount,
        };
    }

    private static IReadOnlyList<BarterRequirementDisplay> BuildDisplayedBarterRequirements(
        Offer offer,
        int quantity,
        Func<IExchangeRequirement, int>? availableRequirementCount,
        IReadOnlyDictionary<string, int> reservedRequirements)
    {
        return offer.Requirements
            .Where(requirement => !UiFactory.IsCurrencyTemplate(requirement.TemplateId))
            .GroupBy(requirement => requirement.TemplateId, StringComparer.Ordinal)
            .Select(group => new BarterRequirementDisplay
            {
                TemplateId = group.Key,
                Required = group.Sum(requirement => Math.Max(1, requirement.IntCount)) * Math.Max(1, quantity),
                Available = availableRequirementCount is null
                    ? 0
                    : Math.Max(0,
                        group.Min(requirement => Math.Max(0, availableRequirementCount(requirement)))
                        - (reservedRequirements.TryGetValue(group.Key, out var reserved) ? reserved : 0)),
            })
            .ToArray();
    }
}

internal sealed class SessionCart
{
    private readonly Dictionary<string, CartRequest> _items = new(StringComparer.Ordinal);

    public int LineCount => _items.Count;
    public int ItemCount => _items.Values.Sum(item => Math.Max(0, item.Quantity));

    public IReadOnlyList<CartRequest> Items => _items.Values
        .OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
        .ThenBy(item => item.PreferredOfferId, StringComparer.Ordinal)
        .ToArray();

    public void Set(string templateId, string name, int quantity, string preferredOfferId = "")
    {
        var key = CartRequest.BuildKey(templateId, preferredOfferId);
        if (quantity <= 0)
        {
            _items.Remove(key);
            return;
        }

        _items[key] = new CartRequest
        {
            TemplateId = templateId,
            Name = name,
            Quantity = quantity,
            PreferredOfferId = preferredOfferId ?? string.Empty,
        };
    }

    public int GetQuantity(string templateId, string preferredOfferId)
    {
        return _items.TryGetValue(CartRequest.BuildKey(templateId, preferredOfferId), out var item)
            ? item.Quantity
            : 0;
    }

    public void Remove(string templateId, string preferredOfferId = "") =>
        _items.Remove(CartRequest.BuildKey(templateId, preferredOfferId));

    public bool Contains(string requestKey) => _items.ContainsKey(requestKey);

    public bool ApplyPurchasedRequest(string requestKey, int count)
    {
        if (string.IsNullOrWhiteSpace(requestKey) || count <= 0
            || !_items.TryGetValue(requestKey, out var request)) return false;
        request.Quantity -= count;
        if (request.Quantity <= 0) _items.Remove(requestKey);
        return true;
    }

    public void Clear() => _items.Clear();
}
