using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace KitchenItemStudio;

// EFT may render inventory icons and other inspections on the same layers.
// Enable the lights only during this camera's own render.
internal sealed class PreviewLightRig : MonoBehaviour
{
    public PreviewLightRig(System.IntPtr ptr) : base(ptr) { }
    private Light? _key, _fill, _rim, _color;
    private bool _ready, _useColor;
    private Vector3 _offset, _localCenter;
    private Transform? _root;
    private readonly System.Collections.Generic.List<Light> _native = new();
    private float[] _saved = System.Array.Empty<float>();
    private float _nativeGain;
    private bool _rendering;

    private static Color Rgb(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

    [HideFromIl2Cpp]
    internal void Bind(GameObject lights, Transform root, Vector3 localCenter)
    {
        _root = root;
        _localCenter = localCenter;
        if (lights == null || !lights.scene.IsValid()) return;
        foreach (var source in lights.GetComponentsInChildren<Light>(true))
            if (source != null && !source.transform.IsChildOf(root))
                _native.Add(source);
        _saved = new float[_native.Count];
    }

    [HideFromIl2Cpp]
    internal void Configure(PreviewLighting preset, int mask, float gain, Vector3 center, float radius)
    {
        _ready = false;
        EndRender();
        _useColor = false;
        _nativeGain = gain * (preset == PreviewLighting.NeutralStudio ? 0f : .18f);
        if (preset == PreviewLighting.Original || mask == 0) return;
        if (_key == null) _key = Create("Key");
        if (_fill == null) _fill = Create("Fill");
        if (_rim == null) _rim = Create("Rim");

        // Positions describe the source in camera space. Negative Z is
        // in front of the item, positive Z grazes its far edge.
        void Set(Light lamp, float x, float y, float z, Color tint, float power)
        {
            lamp.transform.localRotation = Quaternion.LookRotation(new Vector3(-x, -y, -z));
            lamp.cullingMask = mask;
            lamp.color = tint;
            lamp.intensity = power * gain;
        }

        switch (preset)
        {
            case PreviewLighting.NeutralStudio:
                // Raking white key, low frontal fill, narrow back edge.
                // Independent of the warm key and theme spot in HighContrast.
                Set(_key, -.18f, 1, -.36f, Color.white, 1.24f);
                Set(_fill, .85f, .12f, -1, Color.white, .105f);
                Set(_rim, .4f, .64f, 1, Color.white, 1.32f);
                break;
            case PreviewLighting.HighContrast:
                // Change key/fill ratio without tinting the render or UI.
                // At 100 and with the colour spot off this is the 0.5.7 rig.
                float bias = (Plugin.Contrast.Value - 100) / 100f;
                Set(_key, -.32f, 1, -.18f, Rgb(0xffefd7),
                    1.48f * (1 + bias * .5f) * (Plugin.KeyPower.Value / 100f));
                Set(_fill, .7f, -.3f, -1, Rgb(0xb0c3df), .16f * Mathf.Pow(5, -bias));
                Set(_rim, .75f, .32f, 1, Rgb(0xfff6e5), 1.15f * (1 + bias * .38f));
                if (Plugin.ColorPower.Value > 0) ConfigureSpot(mask, gain, center, radius);
                break;
            case PreviewLighting.ColdRim:
            case PreviewLighting.ThemeRim:
                Set(_key, -.72f, .78f, -1, Rgb(0xffead5), .79f);
                Set(_fill, .75f, -.42f, -1, Rgb(0xc2d6e8), .31f);
                var rim = preset == PreviewLighting.ThemeRim ? ThemeColor() : Rgb(0x84cdff);
                Set(_rim, .24f, .85f, 1, rim, 1.75f);
                break;
            default:
                Set(_key, -.6f, .94f, -.83f, Rgb(0xfff3e4), .92f);
                Set(_fill, .8f, -.2f, -1, Rgb(0xd1e4ff), .52f);
                Set(_rim, .54f, 1, .77f, Rgb(0xe4f3ff), .89f);
                break;
        }
        int shadows = Plugin.Shadows.Value;
        _key.shadows = shadows > 0 ? LightShadows.Soft : LightShadows.None;
        _key.shadowStrength = shadows * .01f;
        _key.shadowBias = .018f;
        _key.shadowNormalBias = .12f;
        _ready = true;
    }

    private static Color ThemeColor() =>
        Color.HSVToRGB(Plugin.ThemeHue.Value / 360f, Plugin.ThemeSaturation.Value / 100f, 1);

    private void ConfigureSpot(int mask, float gain, Vector3 center, float radius)
    {
        if (_color == null) _color = Create("Theme", LightType.Spot);
        var aim = Quaternion.Euler(Plugin.ColorElevation.Value, -Plugin.ColorAzimuth.Value, 0);
        float distance = Mathf.Max(.12f, radius * 2.35f);
        _offset = (aim * Vector3.forward) * -distance;
        _color.transform.localRotation = aim;
        _color.range = distance * 2.5f;
        _color.cullingMask = mask;
        _color.color = ThemeColor();
        _color.intensity = gain * (Plugin.ColorPower.Value / 100f) * 5f;
        float focus = Plugin.ColorFocus.Value / 100f;
        _color.spotAngle = Mathf.Lerp(96, 24, focus);
        _color.innerSpotAngle = _color.spotAngle * Mathf.Lerp(.15f, .95f, focus);
        _useColor = true;
        AimAt(center);
    }

    // Keep the source at the same point relative to the visible assembly
    // when the camera compensates for an off-centre rotation pivot.
    [HideFromIl2Cpp]
    internal void AimAt(Vector3 center)
    {
        if (_useColor && _color != null)
            _color.transform.position = center + transform.rotation * _offset;
    }

    private Light Create(string role, LightType type = LightType.Directional)
    {
        var go = new GameObject("KitchenStudio." + role) { hideFlags = HideFlags.HideAndDontSave };
        go.transform.SetParent(transform, false);
        var lamp = go.AddComponent<Light>();
        lamp.enabled = false;
        lamp.type = type;
        lamp.shadows = LightShadows.None;
        return lamp;
    }

    private void Switch(bool on)
    {
        if (_key != null) _key.enabled = on;
        if (_fill != null) _fill.enabled = on;
        if (_rim != null) _rim.enabled = on;
        if (_color != null) _color.enabled = on && _useColor;
    }

    private void OnPreCull()
    {
        if (!_ready || _root == null || _rendering) return;
        if (_useColor) AimAt(_root.TransformPoint(_localCenter));
        for (int i = 0; i < _native.Count; i++)
        {
            var lamp = _native[i];
            if (lamp == null) continue;
            _saved[i] = lamp.intensity;
            lamp.intensity = _saved[i] * _nativeGain;
        }
        _rendering = true;
        Switch(true);
    }

    private void EndRender()
    {
        if (!_rendering) return;
        _rendering = false;
        Switch(false);
        for (int i = 0; i < _native.Count; i++)
            if (_native[i] != null) _native[i].intensity = _saved[i];
    }

    private void OnPostRender() => EndRender();
    private void OnDisable() => EndRender();

    [HideFromIl2Cpp]
    internal void Release()
    {
        _ready = false;
        EndRender();
        if (_key != null) Destroy(_key.gameObject);
        if (_fill != null) Destroy(_fill.gameObject);
        if (_rim != null) Destroy(_rim.gameObject);
        if (_color != null) Destroy(_color.gameObject);
        Destroy(this);
    }
}
