using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace FleaUI.Client;

/// <summary>
/// Stores generated item sprites as cropped PNG files. EFT's item camera cache is
/// process-local, so without this layer every game launch rebuilds the same images.
/// </summary>
internal static class PersistentSpriteCache
{
    private static readonly string CacheDirectory = Path.Combine(BepInEx.Paths.CachePath, "FleaUI", "item-previews-v1");
    private static readonly Dictionary<string, Task<Sprite?>> Loads = new(StringComparer.Ordinal);
    private static readonly HashSet<string> PendingSaves = new(StringComparer.Ordinal);
    private static readonly HashSet<string> InvalidFiles = new(StringComparer.Ordinal);

    public static Task<Sprite?> LoadAsync(string key)
    {
        if (Loads.TryGetValue(key, out var pending)) return pending;
        // Recycled cards must not create an unbounded I/O/decode backlog.
        if (Loads.Count >= 64) return Task.FromResult<Sprite?>(null);
        var completion = new TaskCompletionSource<Sprite?>();
        Loads[key] = completion.Task;
        LoadCoreAsync(key, completion);
        return completion.Task;
    }

    private static async void LoadCoreAsync(string key, TaskCompletionSource<Sprite?> completion)
    {
        Sprite? sprite = null;
        try
        {
            var path = GetPath(key);
            var bytes = await PreviewFileIo.ReadAsync(path);
            if (bytes is null || bytes.Length == 0)
            {
                if (bytes is not null) InvalidFiles.Add(key);
                return;
            }
            var decoded = await PreviewWorkScheduler.RunAsync(() => sprite = Decode(bytes, path));
            if (decoded && sprite == null) InvalidFiles.Add(key);
        }
        catch (Exception exception)
        {
            InvalidFiles.Add(key);
            Plugin.Log.LogDebug($"Persistent preview load failed: {exception.GetBaseException().Message}");
        }
        finally
        {
            // Remove before completing continuations can start a fresh request.
            Loads.Remove(key);
            completion.TrySetResult(sprite);
        }
    }

    private static Sprite? Decode(byte[] bytes, string path)
    {
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
        {
            name = "AFM_DiskPreview_" + Path.GetFileNameWithoutExtension(path),
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontUnloadUnusedAsset,
        };
        try
        {
            if (!ImageConversion.LoadImage(texture, bytes, markNonReadable: false))
            {
                UnityEngine.Object.Destroy(texture);
                return null;
            }
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = texture.name;
            sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return sprite;
        }
        catch
        {
            UnityEngine.Object.Destroy(texture);
            throw;
        }
    }

    public static void Save(string key, Sprite sprite)
    {
        if (sprite == null || sprite.texture == null || PendingSaves.Count >= 32 || !PendingSaves.Add(key)) return;
        SaveCoreAsync(key, sprite);
    }

    private static async void SaveCoreAsync(string key, Sprite sprite)
    {
        try
        {
            var path = GetPath(key);
            if (!InvalidFiles.Contains(key) && await PreviewFileIo.RunAsync(() => File.Exists(path))) return;
            byte[]? bytes = null;
            if (!await PreviewWorkScheduler.RunAsync(() => bytes = Encode(sprite),
                    () => sprite != null && sprite.texture != null, lowPriority: true)
                || bytes is null || bytes.Length == 0) return;
            await PreviewFileIo.RunAsync(() =>
            {
                Directory.CreateDirectory(CacheDirectory);
                // Readers see either complete PNG. A failed write cannot replace
                // the last usable cache image with a partially written file.
                var temporary = path + ".tmp";
                try
                {
                    File.WriteAllBytes(temporary, bytes);
                    if (File.Exists(path)) File.Replace(temporary, path, null);
                    else File.Move(temporary, path);
                }
                finally
                {
                    if (File.Exists(temporary)) File.Delete(temporary);
                }
                return true;
            });
            InvalidFiles.Remove(key);
        }
        catch (Exception exception)
        {
            Plugin.Log.LogDebug($"Persistent preview save failed: {exception.GetBaseException().Message}");
        }
        finally
        {
            PendingSaves.Remove(key);
        }
    }

    private static byte[]? Encode(Sprite sprite)
    {
        RenderTexture? target = null;
        Texture2D? readable = null;
        var previous = RenderTexture.active;
        try
        {
            var width = Math.Max(1, Mathf.RoundToInt(sprite.rect.width));
            var height = Math.Max(1, Mathf.RoundToInt(sprite.rect.height));
            target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var texture = sprite.texture;
            var scale = new Vector2(sprite.rect.width / texture.width, sprite.rect.height / texture.height);
            var offset = new Vector2(sprite.rect.x / texture.width, sprite.rect.y / texture.height);
            Graphics.Blit(texture, target, scale, offset);
            RenderTexture.active = target;
            readable = new Texture2D(width, height, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
            readable.Apply(false, false);
            return ImageConversion.EncodeToPNG(readable);
        }
        finally
        {
            RenderTexture.active = previous;
            if (target != null) RenderTexture.ReleaseTemporary(target);
            if (readable != null) UnityEngine.Object.Destroy(readable);
        }
    }

    private static string GetPath(string key)
    {
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(key));
        return Path.Combine(CacheDirectory, BitConverter.ToString(hash).Replace("-", string.Empty) + ".png");
    }
}
