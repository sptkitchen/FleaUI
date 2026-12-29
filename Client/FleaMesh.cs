using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.UI;

namespace FleaUI.Client;

// Unity calls UpdateGeometry synchronously on the canvas thread. Build into
// reusable arrays, then submit to the same scratch mesh used by uGUI. This
// avoids passing an overloaded OnPopulateMesh argument across IL2CPP.
internal sealed class FleaMesh
{
    private static readonly FleaMesh Buffer = new();
    private Il2CppStructArray<Vector3> _positions = new(64);
    private Il2CppStructArray<Color32> _colors = new(64);
    private Il2CppStructArray<Vector2> _uv = new(64);
    private Il2CppStructArray<int> _indices = new(96);
    private int _indexCount;
    internal int VertexCount { get; private set; }

    private FleaMesh() { }

    internal static FleaMesh Begin()
    {
        Buffer.VertexCount = 0;
        Buffer._indexCount = 0;
        return Buffer;
    }

    private static Il2CppStructArray<T> Grow<T>(Il2CppStructArray<T> source) where T : unmanaged
    {
        var result = new Il2CppStructArray<T>(source.Length * 2);
        source.AsSpan().CopyTo(result.AsSpan());
        return result;
    }

    internal void AddVert(Vector3 position, Color32 color, Vector2 uv)
    {
        if (VertexCount == _positions.Length)
        {
            _positions = Grow(_positions);
            _colors = Grow(_colors);
            _uv = Grow(_uv);
        }
        _positions[VertexCount] = position;
        _colors[VertexCount] = color;
        _uv[VertexCount] = uv;
        VertexCount++;
    }

    internal void AddTriangle(int a, int b, int c)
    {
        if (_indexCount + 3 > _indices.Length) _indices = Grow(_indices);
        _indices[_indexCount++] = a;
        _indices[_indexCount++] = b;
        _indices[_indexCount++] = c;
    }

    internal void Submit(CanvasRenderer renderer)
    {
        var mesh = Graphic.workerMesh;
        mesh.Clear(false);
        if (_indexCount != 0)
        {
            mesh.SetVertices(_positions, 0, VertexCount);
            mesh.SetColors(_colors, 0, VertexCount);
            mesh.SetUVs(0, _uv, 0, VertexCount);
            mesh.SetTriangles(_indices, 0, _indexCount, 0, true, 0);
        }
        renderer.SetMesh(mesh);
    }
}