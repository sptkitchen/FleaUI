using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Helpers.Commerce;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Helpers.Ragfair;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Eft.Ragfair;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Services.Ragfair;
using SPTarkov.Server.Core.Utils;
using System.Reflection;

namespace FleaUI.Server;

[Injectable]
public sealed class FleaUICatalogRouter : StaticRouter
{
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromSeconds(3);
    private static readonly object CacheLock = new();
    private static readonly Dictionary<string, CacheEntry> Cache = new(StringComparer.Ordinal);
    private static readonly SemaphoreSlim CatalogBuildGate = new(1, 1);
    // Locked trader offers remain inspectable, but they must pass exactly the
    // same price, currency, quantity, condition and owner filters as native
    // results. Reuse the installed server's rule implementation rather than
    // maintaining a subtly different copy for condition-sensitive item types.
    private static readonly Func<RagfairOfferHelper, SearchRequestData, RagfairOffer, Item, PmcData, bool>?
        PassesNativeSearchFilters = ResolveNativeSearchFilters();

    private static Func<RagfairOfferHelper, SearchRequestData, RagfairOffer, Item, PmcData, bool>?
        ResolveNativeSearchFilters()
    {
        try
        {
            return typeof(RagfairOfferHelper).GetMethod("PassesSearchFilterCriteria",
                    BindingFlags.Instance | BindingFlags.NonPublic, binder: null,
                    types: [typeof(SearchRequestData), typeof(RagfairOffer), typeof(Item), typeof(PmcData)],
                    modifiers: null)
                ?.CreateDelegate<Func<RagfairOfferHelper, SearchRequestData, RagfairOffer, Item, PmcData, bool>>();
        }
        catch (Exception)
        {
            // An incompatible future server may omit locked supplements. The
            // public native offer query must remain available in that case.
            return null;
        }
    }

    public FleaUICatalogRouter(
        JsonUtil jsonUtil,
        ProfileHelper profileHelper,
        RagfairHelper ragfairHelper,
        RagfairOfferHelper ragfairOfferHelper,
        RagfairOfferService ragfairOfferService,
        RagfairLevelService levelService,
        PaymentHelper paymentHelper)
        : base(jsonUtil,
        [
            new RouteAction(
                "/alternative-flea/catalog",
                async (url, info, sessionId, output, cancellationToken) =>
                {
                    var request = info as CatalogRequest ?? new CatalogRequest();
                    await CatalogBuildGate.WaitAsync(cancellationToken);
                    try
                    {
                        var response = BuildCatalog(
                            sessionId,
                            request,
                            profileHelper,
                            ragfairHelper,
                            ragfairOfferHelper,
                            ragfairOfferService,
                            levelService,
                            paymentHelper);
                        return jsonUtil.Serialize(response, false) ?? "{\"items\":[]}";
                    }
                    finally
                    {
                        CatalogBuildGate.Release();
                    }
                },
                typeof(CatalogRequest))
        ])
    {
    }

    private static CatalogResponse BuildCatalog(
        MongoId sessionId,
        CatalogRequest request,
        ProfileHelper profileHelper,
        RagfairHelper ragfairHelper,
        RagfairOfferHelper offerHelper,
        RagfairOfferService offerService,
        RagfairLevelService levelService,
        PaymentHelper paymentHelper)
    {
        var key = BuildCacheKey(sessionId, request);
        lock (CacheLock)
        {
            if (Cache.TryGetValue(key, out var cached) && DateTimeOffset.UtcNow - cached.CreatedAt < CacheLifetime)
            {
                return cached.Response;
            }
        }

        var profile = profileHelper.GetFullProfile(sessionId);
        var pmcData = profile.CharacterData?.PmcData
            ?? throw new InvalidOperationException("PMC profile was not found for the current session.");
        var nativeRequest = ToNativeRequest(request);
        // Only explicit category and linked searches need the lazy linked-item index.
        var requiresNativeCategoryFilter =
            !string.IsNullOrWhiteSpace(request.HandbookId) ||
            !string.IsNullOrWhiteSpace(request.LinkedSearchId);
        var allowedTemplates = requiresNativeCategoryFilter
            ? ragfairHelper.FilterCategories(sessionId, nativeRequest).ToHashSet()
            : offerService.GetOffers()
                .Where(offer => offer.Items is { Count: > 0 })
                .Select(GetOfferRootTemplate)
                .ToHashSet();
        if (allowedTemplates.Count == 0 && !requiresNativeCategoryFilter)
        {
            // The native client normally supplies the handbook root on Browse. The
            // alternative view can open before that selection is created, so an empty
            // category means the complete active catalog rather than zero templates.
            allowedTemplates = offerService.GetOffers()
                .Where(offer => offer.Items is { Count: > 0 })
                .Select(GetOfferRootTemplate)
                .ToHashSet();
        }
        var traderAssorts = ragfairHelper.GetDisplayableAssorts(sessionId);
        var activeOffers = ResolveNativeOffers(nativeRequest, offerHelper, allowedTemplates, traderAssorts, pmcData);
        var activeOfferIds = activeOffers.Select(offer => offer.Id).ToHashSet();
        // Distinct exchanges for the same item have independent stock and
        // per-profile limits. Match the exact assort root used by SPT.
        var traderItems = traderAssorts
            .SelectMany(pair => pair.Value.Items.Select(item => (Trader: pair.Key, Item: item)))
            .ToLookup(x => (x.Trader, x.Item.Id), x => x.Item);
        // Keep trader offers which are visible in the assort but locked by loyalty/
        // quest state. They remain inspectable in Alternative Browse, while the
        // explicit Available flag prevents them from reaching either buy path.
        var neededSearch = !string.IsNullOrWhiteSpace(request.NeededSearchId);
        // A Needed Search is an offer-level query ("which offers require this
        // item?"), not a template-category query. Appending every visible trader
        // assort here used to drown the actual result in the full catalog and made
        // the Alternative action appear broken.
        var visibleOffers = neededSearch
            ? activeOffers
            : activeOffers.Concat(offerService.GetOffers()
                .Where(offer => offer.IsTraderOffer())
                .Where(offer => offer.Items is { Count: > 0 })
                .Where(offer => allowedTemplates.Contains(GetOfferRootTemplate(offer)))
                .Where(IsCatalogVisibleNow)
                .Where(offer => PassesNativeSearchFilters?.Invoke(offerHelper, nativeRequest, offer,
                    offer.Items!.FirstOrDefault(item => item.Id == offer.Root) ?? offer.Items![0], pmcData) == true));
        var catalogOffers = visibleOffers
            .GroupBy(offer => offer.Id)
            .Select(group => group.First());

        var items = catalogOffers
            .Select(offer =>
            {
                var requiredLevel = 0;
                var requiredLoyalty = 0;
                var stock = offer.IsTraderOffer() ? traderItems[(offer.User.Id, offer.Root)].FirstOrDefault() : null;
                var available = activeOfferIds.Contains(offer.Id) && IsBuyableNow(offer, profile, stock)
                    && IsAvailableToProfile(offer, offerHelper, levelService, traderAssorts, pmcData,
                        out requiredLevel, out requiredLoyalty);
                return Candidate.From(offer, paymentHelper, available, requiredLevel, requiredLoyalty);
            })
            .Where(candidate => candidate is not null)
            .Cast<Candidate>()
            .GroupBy(candidate => candidate.TemplateId, StringComparer.Ordinal)
            .Select(SelectPreferredCandidate)
            .OrderBy(candidate => candidate.NormalizedPrice)
            .ThenBy(candidate => candidate.TemplateId, StringComparer.Ordinal)
            .Select(candidate => candidate.ToCatalogEntry())
            .ToArray();

        var response = new CatalogResponse(DateTimeOffset.UtcNow, items);
        lock (CacheLock)
        {
            Cache[key] = new CacheEntry(DateTimeOffset.UtcNow, response);
            foreach (var staleKey in Cache.Where(pair => DateTimeOffset.UtcNow - pair.Value.CreatedAt > CacheLifetime * 4).Select(pair => pair.Key).ToArray())
            {
                Cache.Remove(staleKey);
            }
        }

        return response;
    }

    private static MongoId GetOfferRootTemplate(RagfairOffer offer)
    {
        var items = offer.Items!;
        var root = items.FirstOrDefault(item => item.Id == offer.Root) ?? items[0];
        return root.Template;
    }

    private static List<RagfairOffer> ResolveNativeOffers(
        SearchRequestData request,
        RagfairOfferHelper helper,
        HashSet<MongoId> allowedTemplates,
        Dictionary<MongoId, TraderAssort> traderAssorts,
        PmcData pmcData)
    {
        if (request.NeededSearchId.HasValue && !request.NeededSearchId.Value.IsEmpty)
        {
            return helper.GetOffersThatRequireItem(request, pmcData);
        }

        return helper.GetValidOffers(
            request,
            allowedTemplates,
            traderAssorts.ToDictionary(pair => pair.Key, pair => (TraderAssort?)pair.Value),
            pmcData);
    }

    private static SearchRequestData ToNativeRequest(CatalogRequest request)
    {
        return new SearchRequestData
        {
            Page = 0,
            Limit = int.MaxValue,
            SortType = RagfairSort.PRICE,
            SortDirection = 0,
            Currency = request.Currency,
            PriceFrom = request.PriceFrom,
            PriceTo = request.PriceTo,
            QuantityFrom = request.QuantityFrom,
            QuantityTo = request.QuantityTo,
            ConditionFrom = request.ConditionFrom,
            ConditionTo = request.ConditionTo,
            OneHourExpiration = request.OneHourExpiration,
            RemoveBartering = request.RemoveBartering,
            OfferOwnerType = (OfferOwnerType)request.OfferOwnerType,
            OnlyFunctional = request.OnlyFunctional,
            UpdateOfferCount = false,
            HandbookId = ParseMongoId(request.HandbookId),
            LinkedSearchId = ParseMongoId(request.LinkedSearchId),
            NeededSearchId = ParseMongoId(request.NeededSearchId),
            BuildItems = new Dictionary<MongoId, double>(),
            BuildCount = 0,
        };
    }

    // Native search requests use an empty MongoId as the default.
    // RagfairOfferHelper dereferences NeededSearchId.Value even on its "not set" path.
    private static MongoId? ParseMongoId(string? value) => new MongoId(value);

    private static bool IsBuyableNow(RagfairOffer offer, SptProfile profile, Item? stock)
    {
        if (offer.Items is not { Count: > 0 } || offer.Requirements is null || !offer.Requirements.Any())
        {
            return false;
        }

        if (offer.Locked ?? false)
        {
            return false;
        }

        if (offer.Quantity <= 0)
        {
            return false;
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (offer.StartTime > now || (!offer.IsTraderOffer() && offer.EndTime <= now))
        {
            return false;
        }

        // SPT populates BuyRestrictionCurrent for the last player to request a
        // native page. Read this PMC's counter without mutating the shared offer.
        if (offer.IsTraderOffer())
        {
            // Trader stock is refreshed separately from expiring player listings.
            if (stock == null || stock.Template != GetOfferRootTemplate(offer)
                || stock.Upd?.StackObjectsCount <= 0) return false;
            var max = stock.Upd?.BuyRestrictionMax ?? offer.BuyRestrictionMax;
            if (max > 0 && stock.Upd?.BuyRestrictionCurrent >= max) return false;
            if (max > 0 && profile.TraderPurchases is { } counters && counters.TryGetValue(offer.User.Id, out var purchases)
                && purchases is not null && purchases.TryGetValue(stock.Id, out var purchase)
                && purchase?.PurchaseCount >= max) return false;
        }
        else if (offer.BuyRestrictionMax is > 0 && offer.BuyRestrictionCurrent >= offer.BuyRestrictionMax)
        {
            return false;
        }

        // Monetary and barter requirements are validated in Candidate.From.
        return true;
    }

    private static bool IsAvailableToProfile(
        RagfairOffer offer,
        RagfairOfferHelper offerHelper,
        RagfairLevelService levelService,
        Dictionary<MongoId, TraderAssort> traderAssorts,
        PmcData pmcData,
        out int requiredLevel,
        out int requiredLoyalty)
    {
        requiredLevel = 0;
        requiredLoyalty = 0;
        if (!offer.IsTraderOffer())
        {
            // GetValidOffers includes inspectable player offers. Apply SPT's
            // purchase rules to this specific preset, including its children.
            return offer.User.Id != pmcData.Id
                && !levelService.IsLocked(offer.Items!, pmcData.Info?.Level ?? 0, out requiredLevel);
        }

        if (pmcData.TradersInfo is null || !pmcData.TradersInfo.TryGetValue(offer.User.Id, out var trader)
            || trader is null || trader.Disabled == true
            || pmcData.GetLockedTraderIds().Contains(offer.User.Id)) return false;
        if (!pmcData.ProfileMeetsTraderLoyaltyLevelToBuyOffer(offer))
        {
            requiredLoyalty = offer.LoyaltyLevel ?? 0;
            return false;
        }

        return traderAssorts.ContainsKey(offer.User.Id)
            && !offerHelper.TraderOfferItemQuestLocked(offer, traderAssorts);
    }

    private static bool IsCatalogVisibleNow(RagfairOffer offer)
    {
        if (offer.Items is not { Count: > 0 } || offer.Requirements is null || !offer.Requirements.Any())
        {
            return false;
        }

        return offer.Quantity > 0;
    }

    private static Candidate SelectPreferredCandidate(IGrouping<string, Candidate> group)
    {
        var purchasable = group.Where(candidate => candidate.Available).ToArray();
        if (purchasable.Length == 0)
        {
            var firstUnlock = group.Where(candidate => candidate.RequiredLevel > 0)
                .OrderBy(candidate => candidate.RequiredLevel)
                .ThenByDescending(candidate => candidate.FullDurability)
                .ThenBy(candidate => candidate.NormalizedPrice)
                .ThenBy(candidate => candidate.OfferId, StringComparer.Ordinal).FirstOrDefault();
            if (firstUnlock is not null) return firstUnlock;
        }
        var source = purchasable.Length > 0 ? purchasable : group.ToArray();
        var fullDurability = source.Where(candidate => candidate.FullDurability).ToArray();
        var pool = fullDurability.Length > 0 ? fullDurability : source;
        return pool.OrderBy(candidate => candidate.NormalizedPrice <= 0)
            .ThenBy(candidate => candidate.NormalizedPrice).ThenBy(candidate => candidate.OfferId, StringComparer.Ordinal).First();
    }

    private static string BuildCacheKey(MongoId sessionId, CatalogRequest request) => string.Join("|",
        sessionId,
        request.HandbookId,
        request.LinkedSearchId,
        request.NeededSearchId,
        request.Currency,
        request.PriceFrom,
        request.PriceTo,
        request.QuantityFrom,
        request.QuantityTo,
        request.OneHourExpiration,
        request.ConditionFrom,
        request.ConditionTo,
        request.RemoveBartering,
        request.OnlyFunctional,
        request.OfferOwnerType);

    private sealed record CacheEntry(DateTimeOffset CreatedAt, CatalogResponse Response);

    private sealed record Candidate(
        string TemplateId,
        string OfferId,
        int InternalId,
        double DisplayPrice,
        string Currency,
        double NormalizedPrice,
        bool FullDurability,
        double? Durability,
        double? MaxDurability,
        bool Available,
        bool Barter,
        int RequiredLevel,
        int RequiredLoyalty)
    {
        public static Candidate? From(RagfairOffer offer, PaymentHelper paymentHelper, bool available,
            int requiredLevel, int requiredLoyalty)
        {
            var items = offer.Items!;
            var root = items.FirstOrDefault(item => item.Id == offer.Root) ?? items[0];
            if (offer.Requirements == null) return null;
            var requirements = offer.Requirements.ToArray();
            if (requirements.Length == 0) return null;
            var requirement = requirements[0];
            var isMoney = requirements.Length == 1 && paymentHelper.IsMoneyTpl(requirement.TemplateId);
            var isDisplayCurrency = isMoney || (requirements.Length == 1 && requirement.TemplateId.ToString() == "5d235b4d86f7742e017bc88a");
            var repairable = root.Upd?.Repairable;
            var hasDurability = repairable?.Durability is not null && repairable.MaxDurability is > 0;
            var fullDurability = !hasDurability || repairable!.Durability!.Value + 0.001 >= repairable.MaxDurability!.Value;
            // A barter is paid in items. A missing rouble valuation must not
            // turn an otherwise valid exchange into a locked or free money lot.
            var normalized = offer.RequirementsCost ?? offer.SummaryCost ?? 0;
            if (!double.IsFinite(normalized) || normalized < 0 ||
                (normalized == 0 && (isDisplayCurrency || requirements.Any(r => !(r.Count > 0))
                    || requirements.All(r => paymentHelper.IsMoneyTpl(r.TemplateId)))))
            {
                return null;
            }

            return new Candidate(
                root.Template.ToString(),
                offer.Id.ToString(),
                offer.InternalId ?? 0,
                isDisplayCurrency ? requirement.Count ?? normalized : normalized,
                isDisplayCurrency ? requirement.TemplateId.ToString() : "RUB_EQUIVALENT",
                normalized,
                fullDurability,
                repairable?.Durability,
                repairable?.MaxDurability,
                available,
                !isDisplayCurrency,
                requiredLevel,
                requiredLoyalty);
        }

        public CatalogEntry ToCatalogEntry() => new(
            TemplateId,
            OfferId,
            InternalId,
            DisplayPrice,
            Currency,
            NormalizedPrice,
            FullDurability,
            Durability,
            MaxDurability,
            Available,
            Barter,
            RequiredLevel,
            RequiredLoyalty);
    }
}
