using System;
using System.IO;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using UnityEngine.Rendering;

namespace KitchenItemStudio;

// Only attached to the active off-screen inspection camera. Never grade the final UI.
internal sealed class PreviewWhites : MonoBehaviour
{
    public PreviewWhites(IntPtr ptr) : base(ptr) { }
    private static Material? _filter;
    private static bool _failed;
    private static readonly int Source = Shader.PropertyToID("_AFMSource");
    private static readonly int Grade = Shader.PropertyToID("_AFMGrade");
    private static readonly int Depth = Shader.PropertyToID("_StudioDepth");
    private Camera? _camera;
    private bool _addedDepth;
    private float _amount, _highlights, _contact, _range;

    [HideFromIl2Cpp]
    internal void Configure(Camera camera, float amount, float highlights, float contact, float radius)
    {
        _amount = amount;
        _highlights = highlights;
        _contact = contact;
        _range = Mathf.Clamp(radius * .11f, .002f, .12f);
        if (_failed || (amount <= 0 && highlights <= 0 && contact <= 0))
        {
            enabled = false;
            return;
        }
        try
        {
            if (_filter == null)
            {
                if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Direct3D11)
                    throw new NotSupportedException("Preview whites require D3D11");
                using var stream = typeof(PreviewWhites).Assembly.GetManifestResourceStream("Studio.PreviewWhites.bundle");
                using var buffer = new MemoryStream();
                stream!.CopyTo(buffer);
                var bundle = AssetBundle.LoadFromMemory(buffer.ToArray());
                if (bundle == null) throw new InvalidDataException("Preview bundle unavailable");
                try
                {
                    var shader = bundle.LoadAsset("assets/kitchen/previewwhites.shader")?.TryCast<Shader>();
                    if (shader == null || !shader.isSupported || shader.passCount != 1)
                        throw new InvalidDataException("Preview shader unsupported");
                    _filter = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                }
                finally { bundle.Unload(false); }
            }
            _camera = camera;
            if (contact <= 0) RestoreDepth();
            else if ((camera.depthTextureMode & DepthTextureMode.Depth) == 0)
            {
                camera.depthTextureMode |= DepthTextureMode.Depth;
                _addedDepth = true;
            }
            enabled = true;
        }
        catch (Exception e) { DisableFilter(e); }
    }

    private void OnDisable() => RestoreDepth();

    private void RestoreDepth()
    {
        if (_addedDepth && _camera != null)
            _camera.depthTextureMode &= ~DepthTextureMode.Depth;
        _addedDepth = false;
    }

    [HideFromIl2Cpp]
    private void DisableFilter(Exception e)
    {
        enabled = false;
        _failed = true;
        Plugin.Log.LogWarning($"Studio lights only: {e.GetBaseException().Message}");
    }

    private void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (_filter == null || _camera == null || (_amount <= 0 && _highlights <= 0 && _contact <= 0) ||
            dst == null || src.width != dst.width || src.height != dst.height)
        {
            Graphics.Blit(src, dst);
            return;
        }
        bool previous = GL.sRGBWrite;
        try
        {
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            GL.sRGBWrite = linear && dst.sRGB;
            _filter.SetTexture(Source, src);
            float near = Mathf.Max(.0001f, _camera.nearClipPlane), far = _camera.farClipPlane;
            bool ortho = _camera.orthographic;
            float a = ortho ? near : 1f / near, b = ortho ? far : 1f / far;
            if (SystemInfo.usesReversedZBuffer) (a, b) = (b, a);
            _filter.SetVector(Depth, new Vector4(b - a, a, _range, ortho ? 1 : 0));
            _filter.SetVector(Grade, new Vector4(_amount, linear ? 1f : 0f, _contact * .8f, _highlights));
            Graphics.SetRenderTarget(dst);
            if (!_filter.SetPass(0)) throw new InvalidOperationException("Preview shader pass unavailable");
            Graphics.DrawProceduralNow(MeshTopology.Triangles, 3, 1);
        }
        catch (Exception e)
        {
            GL.sRGBWrite = previous;
            Graphics.Blit(src, dst);
            DisableFilter(e);
        }
        finally
        {
            GL.sRGBWrite = previous;
            if (_filter != null) _filter.SetTexture(Source, null);
        }
    }

    [HideFromIl2Cpp]
    internal static void Shutdown()
    {
        if (_filter != null) Destroy(_filter);
        _filter = null;
        _failed = false;
    }
}
