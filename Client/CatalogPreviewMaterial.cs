using UnityEngine;
using UnityEngine.UI;

namespace FleaUI.Client;

internal static class CatalogPreviewMaterial
{
    private static Material? _material;

    public static Material Get()
    {
        if (_material != null) return _material;
        // Use the standard UI shader, including its stencil/clip support. A
        // shared uniform lifts only item RGB, without readback or new textures.
        _material = new Material(Graphic.defaultGraphicMaterial)
        {
            name = "FleaUICatalogPreview",
            hideFlags = HideFlags.HideAndDontSave,
        };
        Refresh();
        return _material;
    }

    public static void Refresh()
    {
        if (_material == null || !_material.HasProperty("_Color")) return;
        var gain = Mathf.Clamp(Plugin.PreviewBrightness.Value, 1f, 1.3f);
        _material.SetColor("_Color", new Color(gain, gain, gain, 1f));
    }

    public static void Shutdown()
    {
        if (_material != null) Object.Destroy(_material);
        _material = null;
    }
}
