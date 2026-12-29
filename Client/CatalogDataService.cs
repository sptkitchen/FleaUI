using SPTushonka.Reflection.Il2Cpp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EFT;
using EFT.UI.Ragfair;
using System.Text.Json;
using SPTushonka.Common.Http;

namespace FleaUI.Client;

internal sealed class CatalogDataService
{
    private const int OfferBatchSize = 100;

    public static bool IsSlotSearch(string? linkedSearchId) =>
        !string.IsNullOrEmpty(linkedSearchId) && linkedSearchId!.IndexOf(':') >= 0;

    public Task<IReadOnlyList<Offer>> LoadSlotOffersAsync(IEftSession session, FilterRule rule, Func<bool>? isCurrent = null)
    {
        // UIFixes encodes the parent template and the exact slot in this string.
        // Its optional GetOffers patch owns the request protocol and server-side
        // slot rules. Do not trim the suffix or send it to our MongoId endpoint.
        return LoadPagesAsync(session, rule, string.Empty, rule.LinkedSearchId, rule.NeededSearchId, isCurrent);
    }

    private static async Task<IReadOnlyList<Offer>> LoadPagesAsync(IEftSession session, FilterRule rule,
        string template, string linked, string needed, Func<bool>? isCurrent)
    {
        var all = new Dictionary<string, Offer>(StringComparer.Ordinal);
        for (var page = 0; ; page++)
        {
            if (isCurrent?.Invoke() == false) throw new OperationCanceledException();
            var result = await session.GetOffers(
                page, OfferBatchSize, (int)ESortType.Price, false,
                rule.CurrencyType, rule.PriceFrom, rule.PriceTo,
                rule.QuantityFrom, rule.QuantityTo, rule.ConditionFrom, rule.ConditionTo,
                rule.OneHourExpiration, false, rule.OfferOwnerType, rule.OnlyFunctional,
                template, linked, needed,
                new Il2CppSystem.Collections.Generic.Dictionary<string, int>(), 0, false).AsManaged();
            if (!result.Succeed || result.Value is null)
                throw new InvalidOperationException("Failed to load flea offers.");
            if (isCurrent?.Invoke() == false) throw new OperationCanceledException();
            var batch = result.Value.offers;
            if (batch is null || batch.Length == 0)
            {
                if (all.Count < result.Value.offersCount)
                    throw new InvalidOperationException("Offer search returned an incomplete result.");
                break;
            }
            var previousCount = all.Count;
            foreach (var offer in batch)
            {
                if (offer?.Item is not null && !string.IsNullOrEmpty(offer.Id))
                    all[offer.Id] = offer;
            }
            // A server that ignores pagination must fail visibly, rather than
            // loop forever or present a silently truncated catalog.
            if (all.Count == previousCount)
                throw new InvalidOperationException("Offer search repeated a page without completing the result.");
            if (all.Count >= result.Value.offersCount) break;
        }
        return all.Values.ToArray();
    }

    public async Task<IReadOnlyList<CatalogEntry>> LoadCatalogAsync(RagFair ragfair)
    {
        var rule = ragfair.FilterRule;
        var request = new CatalogRequest
        {
            // The native ragfair screen keeps the last handbook branch in its filter rule.
            // Alternative Browse owns its category navigation and must always receive the
            // complete catalog; linked/required searches remain intentional contexts.
            HandbookId = null,
            LinkedSearchId = EmptyToNull(rule.LinkedSearchId),
            NeededSearchId = EmptyToNull(rule.NeededSearchId),
            Currency = rule.CurrencyType,
            PriceFrom = rule.PriceFrom,
            PriceTo = rule.PriceTo,
            QuantityFrom = rule.QuantityFrom,
            QuantityTo = rule.QuantityTo,
            OneHourExpiration = rule.OneHourExpiration,
            ConditionFrom = rule.ConditionFrom,
            ConditionTo = rule.ConditionTo,
            // FleaUI supports barter offers natively. Do not inherit
            // EFT's common "remove bartering" browse default.
            RemoveBartering = false,
            OnlyFunctional = rule.OnlyFunctional,
            OfferOwnerType = rule.OfferOwnerType,
        };
        var json = await RequestHandler.PostJsonAsync("/alternative-flea/catalog", JsonSerializer.Serialize(request));
        var response = JsonSerializer.Deserialize<CatalogResponse>(json, JsonSerializerOptions.Web);
        return response?.Items ?? throw new InvalidOperationException("Missing FleaUI catalog response.");
    }

    public async Task<IReadOnlyList<Offer>> LoadOffersAsync(IEftSession session, RagFair ragfair, string templateId,
        bool ignoreNeededSearch = false)
    {
        var rule = ragfair.FilterRule;
        var offers = await LoadPagesAsync(session, rule, templateId, string.Empty,
            ignoreNeededSearch ? string.Empty : rule.NeededSearchId, null);
        return offers.Where(offer => offer.Item.TemplateId == templateId).ToArray();
    }

    public void FindFreshOffer(IEftSession session, long internalId, Action<Offer?> callback)
    {
        session.FindById(internalId, result => callback(result.Succeed ? result.Value : null));
    }

    private static string? EmptyToNull(string value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
