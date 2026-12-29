using EFT;
using EFT.InventoryLogic;
using EFT.InputSystem;
using EFT.UI.Ragfair;
using HarmonyLib;

namespace FleaUI.Client;

[HarmonyPatch(typeof(RagfairScreen), "TranslateCommand")]
internal static class FleaAmountEscapePatch
{
    private static bool Prefix(RagfairScreen __instance, ECommand __0, ref InputNode.ETranslateResult __result)
    {
        if (__0 != ECommand.Escape) return true;
        var controller = FleaUIRegistry.Get(__instance);
        if (controller == null || !(controller.DismissAmount() || controller.BackInsideMarket())) return true;
        __result = InputNode.ETranslateResult.BlockAll;
        return false;
    }
}

[HarmonyPatch(typeof(OfferViewList), nameof(OfferViewList.Show))]
internal static class SuppressOriginalBrowsePatch
{
    private static bool Prefix(EViewListType type)
    {
        return !FleaUIRegistry.AlternativeEnabled || (type != EViewListType.AllOffers && type != EViewListType.WeaponBuild);
    }
}

[HarmonyPatch(typeof(RagfairScreen), nameof(RagfairScreen.Show))]
internal static class RagfairScreenShowPatch
{
    // UI Fixes re-enables PreviousFilterButton in both Show and SelectTab.
    [HarmonyPriority(Priority.Last)]
    private static void Postfix(
        RagfairScreen __instance,
        Profile profile,
        InventoryController inventoryController,
        IEftSession session,
        RagfairSearch search)
    {
        if (!FleaUIRegistry.AlternativeEnabled)
        {
            return;
        }

        try
        {
            var controller = new FleaUIController(__instance, profile, inventoryController, session, search);
            FleaUIRegistry.Attach(__instance, controller);
            controller.Start();
        }
        catch (System.Exception exception)
        {
            Plugin.Log.LogError($"FleaUI initialization failed: {exception}");
            FleaUIRegistry.RestoreNative(__instance);
        }
    }
}

[HarmonyPatch(typeof(RagfairScreen), nameof(RagfairScreen.SelectTab))]
internal static class RagfairSelectTabPatch
{
    [HarmonyPriority(Priority.Last)]
    private static void Postfix(RagfairScreen __instance, EViewListType type)
    {
        FleaUIRegistry.Get(__instance)?.OnOriginalTabSelected(type);
    }
}

[HarmonyPatch(typeof(RagfairScreen), nameof(RagfairScreen.Close))]
internal static class RagfairScreenClosePatch
{
    private static void Prefix(RagfairScreen __instance)
    {
        FleaUIRegistry.Detach(__instance);
    }
}
