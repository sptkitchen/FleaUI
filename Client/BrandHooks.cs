using System;
using UnityEngine;

namespace FleaUI.Client;

// The optional add-on subscribes once. No patching of managed view methods in IL2CPP.
public static class BrandHooks
{
    public static event Action<RectTransform, string?, int>? Bound;
    internal static void Bind(RectTransform host, string? template, int kind) => Bound?.Invoke(host, template, kind);
}