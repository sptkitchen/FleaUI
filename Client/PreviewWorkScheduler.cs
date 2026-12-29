using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace FleaUI.Client;

/// <summary>Serializes expensive Unity preview work across frames, on Unity's thread.</summary>
internal sealed class PreviewWorkScheduler : MonoBehaviour
{
    public PreviewWorkScheduler(System.IntPtr ptr) : base(ptr) { }
    private const int ForegroundCapacity = 256;
    private const int NativeRenderCapacity = 128;
    private const int BackgroundCapacity = 32;
    private static readonly Queue<Work> Foreground = new();
    private static readonly Queue<Work> Background = new();
    private static PreviewWorkScheduler? _instance;
    private static float _backgroundNotBefore;
    private static bool _shuttingDown;
    private static readonly SemaphoreSlim NativeRenderSlots = new(2, 2);
    private static readonly CancellationTokenSource NativeShutdown = new();
    private static readonly TaskCompletionSource<bool> ShutdownSignal = new();
    private static int _pendingNativeRenders;

    public static Task<bool> RunAsync(Action work, Func<bool>? isCurrent = null, bool lowPriority = false)
    {
        if (_shuttingDown) return Task.FromResult(false);
        var queue = lowPriority ? Background : Foreground;
        if (queue.Count >= (lowPriority ? BackgroundCapacity : ForegroundCapacity))
            return Task.FromResult(false);
        if (_instance == null)
        {
            var root = new GameObject("FleaUIPreviewWork");
            DontDestroyOnLoad(root);
            _instance = root.AddComponent<PreviewWorkScheduler>();
        }
        var pending = new Work(work, isCurrent);
        queue.Enqueue(pending);
        if (!lowPriority) DeferBackgroundWork();
        return pending.Completion.Task;
    }

    public static async Task<T> StartAsync<T>(Func<Task<T>> start, Func<bool>? isCurrent = null) where T : class
    {
        if (_shuttingDown || _pendingNativeRenders >= NativeRenderCapacity || isCurrent?.Invoke() == false) return null!;
        _pendingNativeRenders++;
        var acquired = false;
        try
        {
            try
            {
                await NativeRenderSlots.WaitAsync(NativeShutdown.Token);
                acquired = true;
            }
            catch (OperationCanceledException)
            {
                return null!;
            }
            Task<T>? result = null;
            if (!await RunAsync(() => result = start(), isCurrent)) return null!;
            if (result is null) return null!;
            if (await Task.WhenAny(result, ShutdownSignal.Task) == result) return await result;
            // The native camera request cannot be cancelled. Release our callers
            // on shutdown and observe any later fault without touching Unity.
            _ = result.ContinueWith(task => { _ = task.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
            return null!;
        }
        finally
        {
            _pendingNativeRenders--;
            if (acquired) NativeRenderSlots.Release();
        }
    }

    public static void DeferBackgroundWork() => _backgroundNotBefore = Time.unscaledTime + 0.2f;

    private void LateUpdate()
    {
        // Skip a bounded number of cancelled rows. Only one valid action is
        // executed in a frame, shared by PNG decoding and native render starts.
        for (var skipped = 0; skipped < 16; skipped++)
        {
            var queue = Foreground.Count > 0 ? Foreground
                : Time.unscaledTime >= _backgroundNotBefore ? Background : null;
            if (queue is null || queue.Count == 0) return;
            var work = queue.Dequeue();
            try
            {
                if (work.IsCurrent?.Invoke() == false)
                {
                    work.Completion.TrySetResult(false);
                    continue;
                }
                work.Action();
                work.Completion.TrySetResult(true);
            }
            catch (Exception exception)
            {
                work.Completion.TrySetException(exception);
            }
            return;
        }
    }

    public static void Shutdown()
    {
        _shuttingDown = true;
        NativeShutdown.Cancel();
        ShutdownSignal.TrySetResult(true);
        Drain();
        if (_instance != null) Destroy(_instance.gameObject);
        _instance = null;
    }

    private void OnApplicationQuit() => Shutdown();

    private void OnDestroy()
    {
        if (_instance != this) return;
        _instance = null;
        Drain();
    }

    private static void Drain()
    {
        while (Foreground.Count > 0) Foreground.Dequeue().Completion.TrySetResult(false);
        while (Background.Count > 0) Background.Dequeue().Completion.TrySetResult(false);
    }

    private sealed class Work
    {
        public readonly Action Action;
        public readonly Func<bool>? IsCurrent;
        public readonly TaskCompletionSource<bool> Completion = new();

        public Work(Action action, Func<bool>? isCurrent)
        {
            Action = action;
            IsCurrent = isCurrent;
        }
    }
}
