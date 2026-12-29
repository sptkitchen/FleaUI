using FleaUI.Client;
using EFT;
using EFT.UI.Ragfair;
using System.Text.Json.Nodes;
using SPTushonka.Common.Http;

var service = new CatalogDataService();
var rule = new FilterRule
{
    LinkedSearchId = "55d7217a4bdc2d86028b456d:Headwear", NeededSearchId = "",
    CurrencyType = 2, PriceFrom = 12, PriceTo = 1300,
    QuantityFrom = 3, QuantityTo = 50, ConditionFrom = 10, ConditionTo = 99,
    OneHourExpiration = true, OfferOwnerType = 1, OnlyFunctional = true,
};
var passed = 0;
void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
    passed++;
    Console.WriteLine("PASS " + message);
}
static Result<OffersList> Batch(int total, params string[] ids) => new()
{
    Value = new OffersList { offersCount = total, offers = ids.Select(id => new Offer { Id = id }).ToArray() }
};
async Task Reject(Func<Task> action, string message)
{
    try { await action(); }
    catch (InvalidOperationException) { Check(true, message); return; }
    throw new Exception("Expected failure: " + message);
}

Check(CatalogDataService.IsSlotSearch(rule.LinkedSearchId)
    && !CatalogDataService.IsSlotSearch("012345678901234567890123")
    && !CatalogDataService.IsSlotSearch(null), "slot protocol detection keeps normal linked search separate");
var many = new Session(call => Batch(5101, Enumerable.Range(call.Page * call.Limit,
    Math.Min(call.Limit, 5101 - call.Page * call.Limit)).Select(n => n.ToString()).ToArray()));
var offers = await service.LoadSlotOffersAsync(many, rule);
Check(offers.Count == 5101 && many.Calls.Count == 52, "all 52 pages loaded without the old 5000-offer ceiling");
Check(many.Calls.All(c => c.Linked == rule.LinkedSearchId && c.Handbook == "" && c.Needed == ""),
    "exact equipment template:slot is forwarded on every page without a handbook category");
Check(many.Calls.All(c => c.Filter == "2|12|1300|3|50|10|99|True|False|1|True"),
    "native currency, price, quantity, condition, expiry, owner and functionality filters preserved");
Check(many.Calls.Select(c => c.Page).SequenceEqual(Enumerable.Range(0, 52)), "native zero-based pages remain sequential");

var overlap = new Session(c => c.Page switch
{
    0 => Batch(3, "a", "b"), 1 => Batch(3, "b", "c"), _ => throw new Exception("Unexpected page")
});
Check((await service.LoadSlotOffersAsync(overlap, rule)).Count == 3, "overlapping pages deduplicate canonical offer IDs");
await Reject(() => service.LoadSlotOffersAsync(new Session(_ => Batch(3, "a", "b")), rule),
    "repeated page is rejected instead of falsely completing by raw row count");
await Reject(() => service.LoadSlotOffersAsync(new Session(c => c.Page == 0 ? Batch(3, "a") : Batch(3)), rule),
    "empty page before advertised total fails visibly");
await Reject(() => service.LoadSlotOffersAsync(new Session(_ => new Result<OffersList> { Succeed = false }), rule),
    "missing or failed UIFixes backend fails visibly");
Check((await service.LoadSlotOffersAsync(new Session(_ => Batch(0)), rule)).Count == 0, "valid empty slot returns an empty catalog");
var current = true;
var cancelled = new Session(_ => { current = false; return Batch(1, "a"); });
try
{
    await service.LoadSlotOffersAsync(cancelled, rule, () => current);
    throw new Exception("Cancellation was ignored");
}
catch (OperationCanceledException) { Check(cancelled.Calls.Count == 1, "superseded request stops after its in-flight page"); }

rule.LinkedSearchId = "012345678901234567890123";
await service.LoadCatalogAsync(new RagFair { FilterRule = rule });
var body = JsonNode.Parse(RequestHandler.Body)!;
Check(RequestHandler.Url == "/alternative-flea/catalog" && body["linkedSearchId"]!.GetValue<string>() == rule.LinkedSearchId,
    "ordinary linked search still uses the companion catalog route");
Check(body["quantityFrom"]!.GetValue<int>() == 3 && body["quantityTo"]!.GetValue<int>() == 50
    && body["oneHourExpiration"]!.GetValue<bool>(), "ordinary catalog carries native quantity and expiry filters");
RequestHandler.Response = "{}";
try
{
    await service.LoadCatalogAsync(new RagFair { FilterRule = rule });
    throw new Exception("Invalid catalog accepted");
}
catch (System.Text.Json.JsonException) { Check(true, "missing catalog data differs from an empty catalog"); }
var usual = new RagFair { FilterRule = new FilterRule { NeededSearchId = "barter" } };
var normal = new Session(c => c.Page == 0 ? Batch(3, "a", "b") : Batch(3, "b", "c"));
Check((await service.LoadOffersAsync(normal, usual, "template")).Count == 3 &&
    normal.Calls.All(c => c.Needed == "barter" && c.Handbook == "template"),
    "item offers deduplicate overlapping pages and retain required search");
var cart = new Session(_ => Batch(1, "a"));
await service.LoadOffersAsync(cart, usual, "template", ignoreNeededSearch: true);
Check(cart.Calls.Single().Needed == "", "cart ignores the active required search");
await Reject(() => service.LoadOffersAsync(new Session(c => c.Page == 0
    ? Batch(2, "a") : new Result<OffersList> { Succeed = false }), usual, "template"),
    "failed second page does not produce a partial price list");
await Reject(() => service.LoadOffersAsync(new Session(_ => Batch(2, "a")), usual, "template"),
    "regular offer search stops on a repeated page");
Console.WriteLine($"{passed} slot/catalog regressions passed.");

sealed record Call(int Page, int Limit, string Linked, string Handbook, string Needed, string Filter);
sealed class Session(Func<Call, Result<OffersList>> responder) : IEftSession
{
    public List<Call> Calls { get; } = [];
    public Task<Result<OffersList>> GetOffers(int page, int limit, int sortType, bool direction, int currency,
        int priceFrom, int priceTo, int quantityFrom, int quantityTo, int conditionFrom, int conditionTo,
        bool oneHourExpiration, bool removeBartering, int offerOwnerType, bool onlyFunctional,
        string handbookId, string linkedSearchId, string neededSearchId, Dictionary<string, int> buildItems,
        int buildCount, bool updateOfferCount)
    {
        var call = new Call(page, limit, linkedSearchId, handbookId, neededSearchId,
            string.Join("|", currency, priceFrom, priceTo, quantityFrom, quantityTo, conditionFrom,
                conditionTo, oneHourExpiration, removeBartering, offerOwnerType, onlyFunctional));
        Calls.Add(call);
        return Task.FromResult(responder(call));
    }
    public void FindById(long id, Action<Result<Offer>> callback) => throw new NotSupportedException();
}
