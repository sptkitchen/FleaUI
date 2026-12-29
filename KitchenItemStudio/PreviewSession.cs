using System;
using System.Collections.Generic;
using EFT.UI;
using EFT.UI.WeaponModding;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace KitchenItemStudio;

internal sealed class PreviewSession : IDisposable
{
    internal readonly WeaponPreview View;
    internal readonly Camera Camera;
    private readonly GameObject _model;
    private readonly CameraImage? _image;
    private readonly List<Renderer> _meshes = new();
    private StudioMaterials? _materials;
    private PreviewLightRig? _rig;
    private PreviewWhites? _whites;
    private ImageOutput? _output;
    private int _revision = -1;
    private (int Gloss, int Reflection) _surface;
    private int _mask;
    private Vector3 _center;
    private float _radius;

    internal PreviewSession(WeaponPreview view, Camera camera, CameraImage? image)
    {
        View = view;
        Camera = camera;
        _model = view._originalObject;
        _image = image;
    }

    internal bool Matches(WeaponPreview view, Camera camera, CameraImage? image) =>
        view == View && camera == Camera && image == _image && _model == view._originalObject;

    private bool Measure()
    {
        var bounds = new Bounds();
        _meshes.Clear();
        _mask = 0;
        foreach (var mesh in _model.GetComponentsInChildren<Renderer>(false))
        {
            if (mesh == null || !mesh.enabled || mesh.shadowCastingMode == ShadowCastingMode.ShadowsOnly ||
                (mesh.TryCast<MeshRenderer>() == null && mesh.TryCast<SkinnedMeshRenderer>() == null)) continue;
            var box = mesh.bounds;
            if (!float.IsFinite(box.size.sqrMagnitude) || box.size.sqrMagnitude < 1e-8f) continue;
            int layer = (1 << mesh.gameObject.layer) & Camera.cullingMask;
            if (layer == 0) continue;
            _mask |= layer;
            if (_meshes.Count == 0) bounds = box;
            else bounds.Encapsulate(box);
            _meshes.Add(mesh);
        }
        if (_mask == 0) return false;
        _center = _model.transform.InverseTransformPoint(bounds.center);
        _radius = bounds.extents.magnitude;
        return true;
    }

    internal void Update()
    {
        if (_revision != Plugin.Revision)
        {
            var preset = Plugin.Lighting.Value;
            bool studio = preset != PreviewLighting.Original;
            if (studio && _mask == 0 && !Measure()) return;
            _revision = Plugin.Revision;
            if (studio && _rig == null)
            {
                _rig = Camera.gameObject.AddComponent<PreviewLightRig>();
                _rig.Bind(View._weaponPreviewLights, _model.transform, _center);
            }
            float gain = studio ? Plugin.ModelLight.Value * .01f : 1f;
            if (_rig != null) _rig.Configure(preset, _mask, gain, _model.transform.TransformPoint(_center), _radius);
            var surface = studio ? (Plugin.Gloss.Value, Plugin.Reflection.Value) : (0, 0);
            if (surface != _surface)
            {
                if (surface == (0, 0)) _materials?.Dispose();
                else (_materials ??= new StudioMaterials()).Apply(_meshes);
                _surface = surface;
            }

            // Build and modding screens use a direct camera. No image effects,
            // scaling or viewport changes there, preserving EFT's part picking.
            if (_image != null)
            {
                bool neutral = preset == PreviewLighting.NeutralStudio;
                float whites = (neutral || preset == PreviewLighting.HighContrast) && gain > 0
                    ? Plugin.Whites.Value * .01f : 0f;
                float highlights = studio && gain > 0 ? Plugin.Highlights.Value * .01f : 0f;
                float contact = studio && gain > 0 ? Plugin.Contact.Value * .01f : 0f;
                if ((whites > 0 || highlights > 0 || contact > 0) && _whites == null)
                    _whites = Camera.gameObject.AddComponent<PreviewWhites>();
                if (_whites != null) _whites.Configure(Camera, whites, highlights, contact, _radius);
                (_output ??= new ImageOutput(_image)).Configure(gain, neutral);
            }
        }
        _output?.UpdateResolution();
    }

    public void Dispose()
    {
        try { _materials?.Dispose(); }
        finally
        {
            if (_rig != null) _rig.Release();
            if (_whites != null)
            {
                _whites.enabled = false;
                Object.Destroy(_whites);
            }
            _output?.Dispose();
        }
    }
}

internal sealed class ImageOutput : IDisposable
{
    private readonly CameraImage _image;
    private readonly RawImage _raw;
    private readonly RectTransform _rect;
    private readonly Vector3 _scale;
    private readonly Vector2 _delta;
    private readonly Color _tint;
    private readonly Material _original;
    private Material? _exposure;
    private Vector2 _lastSize;
    private float _factor = 1;
    private int _screenWidth, _screenHeight;

    internal ImageOutput(CameraImage image)
    {
        _image = image;
        _raw = image._rawImage;
        _rect = _raw.rectTransform;
        _scale = _rect.localScale;
        _delta = _rect.sizeDelta;
        _tint = _raw.color;
        _original = _raw.material;
    }

    internal void Configure(float gain, bool neutral)
    {
        _screenWidth = 0;
        float exposure = Mathf.Lerp(1f, gain, .6f);
        var tint = neutral ? Color.white : _tint;
        float value = Mathf.Min(1, exposure);
        _raw.color = new Color(tint.r * value, tint.g * value, tint.b * value, _tint.a);
        if (exposure > 1)
        {
            if (_exposure == null) _exposure = new Material(Graphic.defaultGraphicMaterial)
                { name = "Kitchen Studio Exposure", hideFlags = HideFlags.HideAndDontSave };
            _exposure.SetColor("_Color", new Color(exposure, exposure, exposure, 1));
            _raw.material = _exposure;
        }
        else _raw.material = neutral ? Graphic.defaultGraphicMaterial : _original;
    }

    private static float PreviewScale(PreviewAntialiasing aa, float pixelsPerUnit,
        float width, float height, float nativeX, float nativeY)
    {
        if (aa == PreviewAntialiasing.Native || width <= 0 || height <= 0 || nativeX <= 0 || nativeY <= 0)
            return 1f;
        float requested = (aa == PreviewAntialiasing.High ? 2f : 1.5f) * pixelsPerUnit / MathF.Min(nativeX, nativeY);
        float w = width * nativeX, h = height * nativeY;
        float limit = MathF.Min(4096f / MathF.Max(w, h), MathF.Sqrt(5_000_000f / (w * h)));
        return MathF.Max(1f, MathF.Min(requested, limit));
    }

    internal void UpdateResolution()
    {
        // Inverse scaling around the same pivot keeps the interaction area
        // and apparent size unchanged. EFT owns the texture and resizes it.
        var size = _rect.rect.size - (_rect.sizeDelta - _delta);
        int width = Screen.width, height = Screen.height;
        if (_screenWidth == width && _screenHeight == height && (size - _lastSize).sqrMagnitude < .01f) return;
        var texture = _image._renderTexture;
        if (texture == null || _image._width <= 0 || _image._height <= 0 || size.x <= 0 || size.y <= 0) return;
        var canvas = _raw.canvas?.rootCanvas;
        float pixels = canvas != null
            ? canvas.scaleFactor * Mathf.Abs(_rect.lossyScale.x / canvas.transform.lossyScale.x) * _factor
            : 1f;
        if (!float.IsFinite(pixels) || pixels <= 0) return;
        float factor = PreviewScale(Plugin.ModelAA.Value, pixels, size.x, size.y,
            (float)texture.width / _image._width, (float)texture.height / _image._height);
        _screenWidth = width;
        _screenHeight = height;
        _lastSize = size;
        if (factor == 1 && _factor == 1) return;
        _factor = factor;
        _rect.sizeDelta = _delta + size * (factor - 1f);
        _rect.localScale = new Vector3(_scale.x / factor, _scale.y / factor, _scale.z);
    }

    public void Dispose()
    {
        if (_raw != null)
        {
            if (_factor != 1)
            {
                _rect.sizeDelta = _delta;
                _rect.localScale = _scale;
            }
            _raw.material = _original;
            _raw.color = _tint;
        }
        if (_exposure != null) Object.Destroy(_exposure);
    }
}
