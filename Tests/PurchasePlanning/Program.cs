using FleaUI.Client;
using EFT;
using EFT.UI.Ragfair;

var tests = new (string Name, Action Run)[]
{
    ("Currency re-quote aggregates two rows using one offer", RequoteAggregates),
    ("Shared stock spills to the next seller", SharedStockSpills),
    ("Shared stock cannot falsely complete the plan", SharedStockInsufficient),
    ("Exact listings stay separate without currency override", ExactListingsPreserved),
    ("Indivisible bundle cannot be reused by another row", BundleReserved),
    ("Selection aggregation handles different instances with the same offer ID", StableIdentityAggregation),
    ("Barter summary contains only actual currencies", ActualBarterCost),
    ("Barter stock remains reserved between rows", BarterReservation),
    ("Unchecked rows release offer and barter allocations", SelectionReleasesReservations),
    ("Selected revalidation retains unchecked candidates", SelectedRefreshPreservesOtherRows),
};
foreach (var test in tests)
{
    test.Run();
    Console.WriteLine("PASS " + test.Name);
}
Console.WriteLine($"{tests.Length} purchase planning regressions passed.");

static CartRequest Row(string preferred, int quantity = 2) => new()
{
    TemplateId = "item", PreferredOfferId = preferred, Name = "Item", Quantity = quantity,
};

static Offer Money(string id, int stock, int price = 100, bool bundle = false) => new()
{
    Id = id, CurrentItemCount = stock, RequirementsCost = price,
    Requirements = [new Requirement("RUB", price)], SellInOnePiece = bundle,
};

static PurchasePlan Plan(CartRequest[] rows, Offer[] offers, string currency = "RUB", Func<IExchangeRequirement, int>? available = null) =>
    PurchasePlanner.Build(rows, new Dictionary<string, IReadOnlyList<Offer>> { ["item"] = offers },
        currencyFilter: currency, availableRequirementCount: available);

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static void RequoteAggregates()
{
    var offer = Money("cheapest", 10);
    var plan = Plan([Row("original-a"), Row("original-b", 3)], [offer]);
    Check(plan.Complete && plan.Picks.Single().Value == 5, "Handoff must include all five requested units.");
    Check(plan.CurrencyTotals["RUB"] == 500, "Summary must include both rows.");
    Check(PurchasePlan.AggregatePicks(plan.Lines).Single().Value == 5, "Selecting both rows must aggregate safely.");
    Check(PurchasePlan.AggregatePicks(plan.Lines.Take(1)).Single().Value == 2, "Selecting one row must preserve its allocation.");
}

static void SharedStockSpills()
{
    var cheap = Money("cheap", 3);
    var dear = Money("dear", 3, 200);
    var plan = Plan([Row("original-a"), Row("original-b")], [cheap, dear]);
    Check(plan.Complete && plan.Picks[cheap] == 3 && plan.Picks[dear] == 1, "Stock must be reserved globally before using the next seller.");
    Check(plan.CurrencyTotals["RUB"] == 500, "Price must reflect spillover.");
}

static void SharedStockInsufficient()
{
    var plan = Plan([Row("original-a"), Row("original-b")], [Money("only", 3)]);
    Check(!plan.Complete && plan.FulfilledQuantity == 3, "Three units cannot fulfill four requested units.");
    Check(plan.Lines[1].Failure == PurchasePlanFailure.InsufficientStock, "Second row must expose insufficient stock.");
}

static void ExactListingsPreserved()
{
    var first = Money("seller-a", 3);
    var second = Money("seller-b", 3, 200);
    var plan = Plan([Row(first.Id), Row(second.Id)], [first, second], currency: "");
    Check(plan.Complete && plan.Picks[first] == 2 && plan.Picks[second] == 2, "Default mode must preserve explicit sellers.");
}

static void BundleReserved()
{
    var plan = Plan([Row("original-a"), Row("original-b")], [Money("bundle", 2, bundle: true)]);
    Check(!plan.Complete && plan.Picks.Single().Value == 2, "One indivisible bundle must never be bought twice.");
}

static void StableIdentityAggregation()
{
    var lines = new[]
    {
        new PurchasePlanLine { Picks = new Dictionary<Offer, int> { [Money("same-id", 10)] = 2 } },
        new PurchasePlanLine { Picks = new Dictionary<Offer, int> { [Money("same-id", 10)] = 3 } },
    };
    var picks = PurchasePlan.AggregatePicks(lines);
    Check(picks.Count == 1 && picks.Single().Value == 5, "Identity is the stable offer ID, not the object instance.");
}

static void ActualBarterCost()
{
    var pure = new Offer { Id = "pure", CurrentItemCount = 10, RequirementsCost = 20000, Requirements = [new Requirement("bolt", 2)] };
    var purePlan = Plan([Row("pure")], [pure], currency: "", available: _ => 20);
    Check(purePlan.Complete && purePlan.CurrencyTotals.Count == 0 && purePlan.BarterRequirements["bolt"] == 4,
        "Pure barter must not invent a RUB payment from its valuation.");
    var mixed = new Offer { Id = "mixed", CurrentItemCount = 10, RequirementsCost = 25000,
        Requirements = [new Requirement("bolt", 2), new Requirement("RUB", 500)] };
    var mixedPlan = Plan([Row("mixed")], [mixed], currency: "", available: _ => 20);
    Check(mixedPlan.Complete && mixedPlan.CurrencyTotals.Count == 1 && mixedPlan.CurrencyTotals["RUB"] == 1000,
        "Mixed barter must show its actual monetary requirement.");
}

static void BarterReservation()
{
    var offer = new Offer { Id = "barter", CurrentItemCount = 10, RequirementsCost = 20000, Requirements = [new Requirement("bolt", 2)] };
    var plan = Plan([Row("original-a"), Row("original-b")], [offer], currency: UiFactory.Barter, available: _ => 6);
    Check(!plan.Complete && plan.FulfilledQuantity == 3 && plan.BarterRequirements["bolt"] == 6,
        "A shared barter pool must not be spent twice.");
}

static void SelectionReleasesReservations()
{
    var first = Row("original-a");
    var second = Row("original-b");
    var plan = Plan([first, second], [Money("only", 3)]);
    Check(!plan.Complete && plan.Lines[1].Fulfilled == 1, "Full cart must expose limited stock.");
    var selected = plan.SelectRequests([second]);
    Check(selected.Complete && selected.Picks.Single().Value == 2, "Unchecked first row must release its stock to the selected second row.");

    var barter = new Offer { Id = "barter", CurrentItemCount = 10, RequirementsCost = 20000, Requirements = [new Requirement("bolt", 2)] };
    var barterPlan = Plan([first, second], [barter], currency: UiFactory.Barter, available: _ => 6);
    Check(!barterPlan.Complete && barterPlan.SelectRequests([second]).Complete, "Unchecked rows must release barter items too.");
}

static void SelectedRefreshPreservesOtherRows()
{
    var first = Row("first");
    var second = new CartRequest { TemplateId = "other-item", PreferredOfferId = "second", Name = "Other", Quantity = 1 };
    var other = Money("second", 5, 300);
    var full = PurchasePlanner.Build([first, second], new Dictionary<string, IReadOnlyList<Offer>>
    {
        ["item"] = [Money("first", 5)], ["other-item"] = [other],
    });
    var changed = Plan([first], [Money("first", 1)], currency: "");
    var merged = full.WithRefreshedOffers(changed);
    Check(merged.Requests.Count == 2 && !merged.SelectRequests([first]).Complete,
        "Revalidated shortage must remain visible to later selection.");
    var otherOnly = merged.SelectRequests([second]);
    Check(otherOnly.Complete && otherOnly.Picks.Single().Key == other && otherOnly.CurrencyTotals["RUB"] == 300,
        "Unchecked template candidates must survive selected-only revalidation.");
}

sealed record Requirement(string TemplateId, int IntCount) : IExchangeRequirement;
