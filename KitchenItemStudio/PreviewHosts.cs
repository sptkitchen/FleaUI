using System;
using System.Collections.Generic;
using Comfort.Common;
using EFT;
using EFT.HandBook;
using EFT.UI;
using EFT.UI.WeaponModding;
using HarmonyLib;
using UnityEngine;

namespace KitchenItemStudio;

internal sealed class StudioPulse : MonoBehaviour
{
    public StudioPulse(IntPtr ptr) : base(ptr) { }
    private void LateUpdate() => PreviewHosts.Tick();
}

// Track the UI owner, not the pooled WeaponPreview. EFT may replace the view,
// the camera or just its model asynchronously while a window stays open.
[HarmonyPatch]
internal static class PreviewHosts
{
    private static readonly List<Host> Hosts = new();

    [HarmonyPostfix, HarmonyPatch(typeof(ItemSpecificationPanel), nameof(ItemSpecificationPanel.Show))]
    private static void Show(ItemSpecificationPanel __instance)
    {
        try
        {
            Unregister(__instance);
            var handbook = __instance.GetComponentInParent<HandbookItemPreview>(true);
            if (handbook != null)
            {
                var screen = handbook.name.StartsWith("FleaUINativePreviewPane", StringComparison.Ordinal)
                    ? Surface.FleaMarket : Surface.Handbook;
                Hosts.Add(new Host(__instance, screen, __instance, null));
            }
            else if (__instance.GetComponentInParent<InfoWindow>(true) != null)
                Hosts.Add(new Host(__instance, Surface.Inspection, __instance, null));
        }
        catch (Exception ex) { Warn(ex); }
    }

    [HarmonyPostfix, HarmonyPatch(typeof(CameraViewporter), nameof(CameraViewporter.OnEnable))]
    private static void EnableEditor(CameraViewporter __instance)
    {
        try
        {
            Unregister(__instance);
            Surface screen;
            if (__instance.GetComponentInParent<EditBuildScreen>(true) != null) screen = Surface.BuildEditor;
            else if (__instance.GetComponentInParent<WeaponModdingScreen>(true) != null) screen = Surface.Modding;
            else return;
            Hosts.Add(new Host(__instance, screen, null, __instance));
        }
        catch (Exception ex) { Warn(ex); }
    }

    [HarmonyPrefix, HarmonyPatch(typeof(ItemSpecificationPanel), nameof(ItemSpecificationPanel.Close))]
    private static void Close(ItemSpecificationPanel __instance) => Unregister(__instance);

    [HarmonyPrefix, HarmonyPatch(typeof(CameraViewporter), nameof(CameraViewporter.OnDisable))]
    private static void DisableEditor(CameraViewporter __instance) => Unregister(__instance);

    [HarmonyPrefix, HarmonyPatch(typeof(WeaponPreview), nameof(WeaponPreview.DestroyOriginalObject))]
    private static void BeforeReturn(WeaponPreview __instance)
    {
        for (int i = Hosts.Count - 1; i >= 0; --i)
            if (Hosts[i].Session?.View == __instance) Hosts[i].Detach();
    }

    private static void Unregister(Behaviour owner)
    {
        for (int i = Hosts.Count - 1; i >= 0; --i)
            if (Hosts[i].Owner == owner) Remove(i);
    }

    private static void Remove(int index)
    {
        var host = Hosts[index];
        Hosts.RemoveAt(index);
        host.Detach();
    }

    internal static void Clear()
    {
        while (Hosts.Count != 0) Remove(Hosts.Count - 1);
    }

    internal static void Tick()
    {
        if (Hosts.Count == 0) return;
        try
        {
            if (Singleton<AbstractGame>.Instantiated && Singleton<AbstractGame>.Instance.InRaid)
            {
                Clear();
                return;
            }
        }
        catch (Exception ex) { Clear(); Warn(ex); return; }
        for (int i = Hosts.Count - 1; i >= 0; --i)
        {
            var host = Hosts[i];
            try
            {
                if (host.Owner == null) Remove(i);
                else host.Update();
            }
            catch (Exception ex) { Remove(i); Warn(ex); }
        }
    }

    private static void Warn(Exception e) => Plugin.Log.LogWarning("Preview skipped. " + e.GetBaseException().Message);

    private sealed class Host(Behaviour owner, Surface surface, ItemSpecificationPanel? panel, CameraViewporter? editor)
    {
        internal readonly Behaviour Owner = owner;
        internal PreviewSession? Session;

        internal void Detach()
        {
            var previous = Session;
            Session = null;
            try { previous?.Dispose(); }
            catch (Exception e) { Warn(e); }
        }

        internal void Update()
        {
            if (!Plugin.Active(surface) || !Owner.isActiveAndEnabled) { Detach(); return; }
            WeaponPreview? view;
            CameraImage? image = null;
            if (panel != null)
            {
                image = panel._cameraImage;
                view = panel._itemLabels?._weaponPreview ?? panel._weaponPreview;
                if (image == null || !image.isActiveAndEnabled ||
                    image._renderTexture == null || image._rawImage == null ||
                    (panel._loader != null && panel._loader.activeSelf) || view == null)
                { Detach(); return; }
            }
            else view = editor!._weaponPreview;

            if (view == null || !view.isActiveAndEnabled || view._originalObject == null ||
                !view._originalObject.activeInHierarchy || view.WeaponPreviewCamera == null)
            { Detach(); return; }
            var camera = view.WeaponPreviewCamera;
            if (image != null ? image.targetCamera != camera : editor!.TargetCamera != camera)
            { Detach(); return; }
            if (Session != null && !Session.Matches(view, camera, image)) Detach();
            if (Session == null)
            {
                // Check identity on attach to avoid marshalling IDs each frame.
                if (panel != null && (panel._item == null || !panel.Examined || view._currentItem?.Id != panel._item.Id))
                    return;
                foreach (var other in Hosts)
                    if (other.Session?.Camera == camera) return;
                Session = new PreviewSession(view, camera, image);
                Plugin.Log.LogDebug($"Studio attached to {surface} / {camera.name}");
            }
            Session.Update();
        }
    }
}
