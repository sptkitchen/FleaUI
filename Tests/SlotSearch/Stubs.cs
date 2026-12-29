using EFT.UI.Ragfair;

public struct FilterRule
{
    public string LinkedSearchId, NeededSearchId;
    public int CurrencyType, PriceFrom, PriceTo, QuantityFrom, QuantityTo, ConditionFrom, ConditionTo, OfferOwnerType;
    public bool OneHourExpiration, OnlyFunctional;
}
public sealed class RagFair { public FilterRule FilterRule; }

namespace EFT.InventoryLogic { public enum EItemAttributeId { Undefined } }
namespace EFT.UI.Ragfair
{
    public enum ESortType { Price }
    public sealed class Item { public string TemplateId = "template"; }
    public sealed class Offer { public string Id = ""; public Item Item = new(); }
    public sealed class OffersList { public Offer[] offers = []; public int offersCount; }
}
namespace EFT
{
    public sealed class Result<T> { public bool Succeed = true; public T? Value; }
    public interface IEftSession
    {
        Task<Result<OffersList>> GetOffers(int page, int limit, int sortType, bool direction,
            int currency, int priceFrom, int priceTo, int quantityFrom, int quantityTo,
            int conditionFrom, int conditionTo, bool oneHourExpiration, bool removeBartering,
            int offerOwnerType, bool onlyFunctional, string handbookId, string linkedSearchId,
            string neededSearchId, Dictionary<string, int> buildItems, int buildCount, bool updateOfferCount);
        void FindById(long id, Action<Result<Offer>> callback);
    }
}
namespace SPTushonka.Common.Http
{
    public static class RequestHandler
    {
        public static string Url = "", Body = "";
        public static string Response = "{\"items\":[]}";
        public static Task<string> PostJsonAsync(string url, string body)
        {
            Url = url;
            Body = body;
            return Task.FromResult(Response);
        }
    }
}

namespace Il2CppSystem.Collections.Generic
{
    public class Dictionary<TKey, TValue> : global::System.Collections.Generic.Dictionary<TKey, TValue> where TKey : notnull { }
}
namespace SPTushonka.Reflection.Il2Cpp
{
    public static class TestAwait { public static Task<T> AsManaged<T>(this Task<T> task) => task; }
}
