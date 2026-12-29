// Only the game-facing types are substituted. The harness compiles the production
// PurchasePlanning.cs directly, without loading Unity or changing a player profile.
namespace EFT
{
    public enum EMemberCategory { Default, Trader }
    public interface IExchangeRequirement
    {
        string TemplateId { get; }
        int IntCount { get; }
    }
}

namespace EFT.UI.Ragfair
{
    public sealed class Offer
    {
        public string Id { get; init; } = string.Empty;
        public int CurrentItemCount { get; init; }
        public int RequirementsCost { get; init; }
        public EFT.EMemberCategory MemberType { get; init; }
        public EFT.IExchangeRequirement[] Requirements { get; init; } = [];
        public bool SellInOnePiece { get; init; }
    }
}

namespace FleaUI.Client
{
    internal static class FleaUIController
    {
        public static int PurchaseLimit(EFT.UI.Ragfair.Offer offer) => Math.Max(0, offer.CurrentItemCount);
        public static bool IsOfferValid(EFT.UI.Ragfair.Offer offer) => offer.CurrentItemCount > 0;
        public static bool IsIndivisibleOffer(EFT.UI.Ragfair.Offer offer) =>
            offer.SellInOnePiece && offer.MemberType != EFT.EMemberCategory.Trader;
    }

    internal static class UiFactory
    {
        public const string Rubles = "RUB";
        public const string Barter = "BARTER";
        public static bool IsCurrencyTemplate(string templateId) => templateId is "RUB" or "USD" or "EUR" or "GP";
        public static bool TryGetOfferMoney(EFT.UI.Ragfair.Offer offer, out double unitPrice, out string currency)
        {
            unitPrice = 0;
            currency = "RUB_EQUIVALENT";
            if (offer.Requirements.Length != 1) return false;
            var requirement = offer.Requirements[0];
            currency = requirement.TemplateId;
            if (!IsCurrencyTemplate(currency)) return false;
            unitPrice = requirement.IntCount;
            return unitPrice > 0;
        }
    }
}
