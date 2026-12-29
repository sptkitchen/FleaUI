using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace KitchenItemStudio;

// Only override the slots of the temporary EFT model. Do not instantiate or
// mutate its shared materials, textures or shader keywords.
internal sealed class StudioMaterials : IDisposable
{
    private static readonly int Cube = Shader.PropertyToID("_Cube");
    private static readonly int Reflect = Shader.PropertyToID("_ReflectColor");
    private static readonly int Gloss = Shader.PropertyToID("_Glossness");
    private static readonly int Specular = Shader.PropertyToID("_Specularness");
    private static readonly int Owner = Shader.PropertyToID("_KitchenStudioSlot");
    private static Cubemap? _map;
    private static bool _mapUnavailable, _warnedGloss, _warnedReflection, _warnedMesh;
    private readonly List<(Renderer Mesh, int Index)> _owned = new();
    private readonly MaterialPropertyBlock _block = new();

    internal void Apply(List<Renderer> meshes)
    {
        Dispose();
        float boost = Plugin.Gloss.Value * .01f;
        float brightness = Plugin.Reflection.Value * .01f;
        if (boost == 0 && brightness == 0) return;
        int glossSlots = 0, reflectionSlots = 0;
        foreach (var mesh in meshes)
        {
            try
            {
                if (mesh == null || mesh.HasPropertyBlock()) continue;
                var slots = mesh.sharedMaterials;
                for (int i = 0; i < slots.Length; ++i)
                {
                    var mat = slots[i];
                    if (mat == null || mat.renderQueue > 2500) continue;
                    _block.Clear();
                    bool glossy = boost > 0 && SetGloss(mat, boost);
                    bool reflected = brightness > 0 && SetReflections(mat, brightness);
                    if (!glossy && !reflected) continue;
                    _block.SetFloat(Owner, 1);
                    mesh.SetPropertyBlock(_block, i);
                    _owned.Add((mesh, i));
                    if (glossy) ++glossSlots;
                    if (reflected) ++reflectionSlots;
                }
            }
            catch (Exception ex) { WarnOnce(ref _warnedMesh, "Renderer", ex); }
        }
        Plugin.Log.LogDebug($"Studio material slots: gloss={glossSlots}, reflections={reflectionSlots}");
    }

    private static void WarnOnce(ref bool warned, string feature, Exception ex)
    {
        if (warned) return;
        warned = true;
        Plugin.Log.LogWarning($"{feature} skipped. {ex.GetBaseException().Message}");
    }

    private bool SetGloss(Material mat, float boost)
    {
        try
        {
            bool gloss = mat.HasProperty(Gloss), spec = mat.HasProperty(Specular);
            if (gloss) _block.SetFloat(Gloss, mat.GetFloat(Gloss) * (1f + boost));
            if (spec) _block.SetFloat(Specular, mat.GetFloat(Specular) * (1f + boost * .5f));
            return gloss || spec;
        }
        catch (Exception ex) { WarnOnce(ref _warnedGloss, "Gloss Boost", ex); return false; }
    }

    private bool SetReflections(Material mat, float brightness)
    {
        if (_mapUnavailable) return false;
        try
        {
            if (!mat.HasProperty(Cube) || !mat.HasProperty(Reflect) ||
                mat.GetTexture(Cube)?.TryCast<Cubemap>() == null) return false;
            if (_map == null) _map = LoadMap();
            var color = mat.GetColor(Reflect);
            _block.SetTexture(Cube, _map);
            _block.SetColor(Reflect, new Color(color.r * brightness, color.g * brightness,
                color.b * brightness, color.a));
            return true;
        }
        catch (Exception ex) { WarnOnce(ref _warnedReflection, "Studio Reflections", ex); return false; }
    }

    // Load a prefiltered, packaged cubemap. This player strips Cubemap.Apply.
    // Keep material effects independent of the D3D11 camera filter.
    private static Cubemap LoadMap()
    {
        try
        {
            using var stream = typeof(StudioMaterials).Assembly.GetManifestResourceStream("Studio.Reflections.bundle");
            using var buffer = new MemoryStream();
            stream!.CopyTo(buffer);
            var bundle = AssetBundle.LoadFromMemory(buffer.ToArray());
            if (bundle == null) throw new InvalidDataException("Studio reflection bundle unavailable");
            try
            {
                var map = bundle.LoadAsset("assets/kitchen/striplights.cubemap")?.TryCast<Cubemap>();
                if (map == null) throw new InvalidDataException("Missing studio cubemap");
                map.hideFlags = HideFlags.HideAndDontSave;
                Plugin.Log.LogInfo("Studio reflection cubemap loaded.");
                return map;
            }
            finally { bundle.Unload(false); }
        }
        catch
        {
            _mapUnavailable = true;
            throw;
        }
    }

    public void Dispose()
    {
        foreach (var (mesh, i) in _owned)
        {
            if (mesh == null || !mesh.HasPropertyBlock() || i >= mesh.sharedMaterials.Length) continue;
            _block.Clear();
            mesh.GetPropertyBlock(_block, i);
            if (_block.GetFloat(Owner) == 1) mesh.SetPropertyBlock(null, i);
        }
        _owned.Clear();
    }

    internal static void Shutdown()
    {
        if (_map != null) UnityEngine.Object.Destroy(_map);
        _map = null;
        _mapUnavailable = _warnedGloss = _warnedReflection = _warnedMesh = false;
    }
}
