using System;
using System.Reflection;
using System.Linq;
using HarmonyLib;

namespace FleaUI.Client;

internal static class UiFixesCompatibility
{
    // UIFixes restores its saved handbook category after the native offer
    // list finishes loading. Alternative Browse owns category navigation and
    // never runs that callback. Acknowledge the deferred restore after our own
    // catalog load so its history button can record the next native search.
    // Resolve lazily: UIFixes may be loaded after this plugin, and is optional.
    private static readonly Lazy<FieldInfo?> HistoryField = new(() =>
    {
        var type = Type.GetType("UIFixes.FleaPrevSearchPatches, UIFixes", false)
            ?? AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("UIFixes.FleaPrevSearchPatches", false))
                .FirstOrDefault(candidate => candidate != null);
        return type == null ? null : AccessTools.Field(type, "DelayedHandbookId");
    });

    public static void CompleteAlternativeSearch()
    {
        try
        {
            var field = HistoryField.Value;
            if (field?.FieldType != typeof(string) || !field.IsStatic) return;
            field.SetValue(null, string.Empty);
        }
        catch (Exception exception)
        {
            Plugin.Log.LogWarning($"Could not complete UIFixes flea history restore: {exception.GetBaseException().Message}");
        }
    }
}
