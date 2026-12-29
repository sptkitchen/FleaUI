using System.Collections.Generic;
using EFT.UI.Ragfair;
using UnityEngine;

namespace FleaUI.Client;

internal static class FleaUIRegistry
{
    private static readonly Dictionary<RagfairScreen, FleaUIController> Controllers = new();
    private static (nint Session, string ProfileId) _cartOwner;
    private static SessionCart? _cart;

    // Native searches reopen RagfairScreen. Keep only the ordinary cart's data,
    // never a screen, IL2CPP wrapper, build request or purchase callback.
    internal static SessionCart CartFor(nint session, string profileId)
    {
        if (session == 0 || string.IsNullOrEmpty(profileId)) return new SessionCart();
        if (_cart == null || _cartOwner != (session, profileId))
        {
            _cartOwner = (session, profileId);
            _cart = new SessionCart();
        }
        return _cart;
    }

    private static bool _initializationFailed;
    public static bool AlternativeEnabled => !_initializationFailed && Plugin.UiMode.Value == FleaMarketUiMode.Alternative;

    public static void RestoreNative(RagfairScreen screen)
    {
        _initializationFailed = true;
        try { Detach(screen); }
        catch (System.Exception error) { Plugin.Log.LogWarning(error); }
        screen._offersListContainer.gameObject.SetActive(true);
        screen._selectedTab = null;
        screen.SelectAllOffersTab();
    }

    public static void Attach(RagfairScreen screen, FleaUIController controller)
    {
        if (Controllers.TryGetValue(screen, out var previous))
        {
            previous.Dispose();
        }

        Controllers[screen] = controller;
    }

    public static FleaUIController? Get(RagfairScreen screen) =>
        Controllers.TryGetValue(screen, out var controller) ? controller : null;

    public static void Detach(RagfairScreen screen)
    {
        if (!Controllers.TryGetValue(screen, out var controller))
        {
            return;
        }

        controller.Dispose();
        Controllers.Remove(screen);
    }

    public static void ApplyConfiguredMode()
    {
        foreach (var pair in new List<KeyValuePair<RagfairScreen, FleaUIController>>(Controllers))
        {
            if (pair.Key == null)
            {
                continue;
            }

            pair.Value.ApplyMode();
        }
    }

    public static void Shutdown()
    {
        foreach (var controller in Controllers.Values)
        {
            controller.Dispose();
        }

        Controllers.Clear();
        _cart = null;
        _cartOwner = default;
    }
}
