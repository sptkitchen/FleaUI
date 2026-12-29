using FleaUI.Client;
using System.Reflection;
using UnityEngine;

SynchronizationContext.SetSynchronizationContext(new FrameContext());
var tests = new (string Name, Action Run)[]
{
    ("Only one heavy action runs per frame", OneActionPerFrame),
    ("Foreground work wins and background waits for idle", PriorityAndDefer),
    ("Cancelled work never executes and skip work is bounded", Cancellation),
    ("Queue capacity rejects work without executing it", Capacity),
    ("An action failure faults only that request", FailureIsolation),
    ("Async render start does not block later frame work", NativeStart),
    ("Cancelled async start never invokes the native renderer", CancelledStart),
    ("Only two native renders run across all callers", GlobalNativeLimit),
    ("A native waiter rechecks cancellation before starting", CancelledNativeWaiter),
    ("Shutdown drains pending work and prevents late starts", Shutdown),
};
foreach (var test in tests)
{
    Drain();
    test.Run();
    Console.WriteLine("PASS " + test.Name);
}
Console.WriteLine($"{tests.Length} preview scheduler regressions passed.");

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static void Pump(float elapsed = 0.016f)
{
    ((FrameContext)SynchronizationContext.Current!).Flush();
    Time.unscaledTime += elapsed;
    var scheduler = GameObject.LastComponent;
    Check(scheduler is not null, "Scheduler must exist before pumping.");
    typeof(PreviewWorkScheduler).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(scheduler, null);
    ((FrameContext)SynchronizationContext.Current!).Flush();
}

static void Drain() => typeof(PreviewWorkScheduler).GetMethod("Drain", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null);

static bool Completed(Task<bool> task)
{
    Check(task.IsCompleted, "Expected request to complete in this frame.");
    return task.GetAwaiter().GetResult();
}

static void SettleUntil(Func<bool> ready, bool pump = false)
{
    var timeout = System.Diagnostics.Stopwatch.StartNew();
    while (!ready())
    {
        ((FrameContext)SynchronizationContext.Current!).Flush();
        if (pump) Pump();
        Check(timeout.Elapsed.TotalSeconds < 3, "Asynchronous scheduler work failed to settle.");
        Thread.Sleep(1);
    }
}

static int QueuedForeground()
{
    var queue = typeof(PreviewWorkScheduler).GetField("Foreground", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
    return (int)queue.GetType().GetProperty("Count")!.GetValue(queue)!;
}

static void OneActionPerFrame()
{
    var executed = new List<int>();
    var first = PreviewWorkScheduler.RunAsync(() => executed.Add(1));
    var second = PreviewWorkScheduler.RunAsync(() => executed.Add(2));
    Check(executed.Count == 0, "Enqueueing must not run heavy work inline.");
    Pump();
    Check(Completed(first) && !second.IsCompleted && executed.SequenceEqual([1]), "Only first action may execute.");
    Pump();
    Check(Completed(second) && executed.SequenceEqual([1, 2]), "Second action should execute next frame.");
}

static void PriorityAndDefer()
{
    var sequence = new List<string>();
    var background = PreviewWorkScheduler.RunAsync(() => sequence.Add("save"), lowPriority: true);
    var foreground = PreviewWorkScheduler.RunAsync(() => sequence.Add("decode"));
    Pump();
    Check(Completed(foreground) && !background.IsCompleted && sequence.SequenceEqual(["decode"]), "Foreground decode must overtake PNG save.");
    Pump(0.10f);
    Check(!background.IsCompleted, "Background save must wait through idle delay.");
    PreviewWorkScheduler.DeferBackgroundWork();
    Pump(0.10f);
    Check(!background.IsCompleted, "Scrolling must extend background defer.");
    Pump(0.11f);
    Check(Completed(background) && sequence.SequenceEqual(["decode", "save"]), "Background work must eventually progress after idle.");
}

static void Cancellation()
{
    var calls = 0;
    var cancelled = Enumerable.Range(0, 20).Select(_ => PreviewWorkScheduler.RunAsync(() => calls++, () => false)).ToArray();
    var valid = PreviewWorkScheduler.RunAsync(() => calls++);
    Pump();
    Check(calls == 0 && cancelled.Count(task => task.IsCompleted) == 16 && !valid.IsCompleted,
        "Cancellation scan must stop at sixteen without executing stale work.");
    Pump();
    Check(calls == 1 && Completed(valid) && cancelled.All(task => Completed(task) == false),
        "Cancelled work must not starve the next valid request.");
}

static void Capacity()
{
    var calls = 0;
    var requests = Enumerable.Range(0, 256).Select(_ => PreviewWorkScheduler.RunAsync(() => calls++)).ToArray();
    var rejected = PreviewWorkScheduler.RunAsync(() => calls++);
    Check(rejected.IsCompleted && !Completed(rejected) && calls == 0, "Full foreground queue must reject immediately.");
    Drain();
    Check(requests.All(task => Completed(task) == false) && calls == 0, "Draining must cancel every queued action.");
    var background = Enumerable.Range(0, 32).Select(_ => PreviewWorkScheduler.RunAsync(() => calls++, lowPriority: true)).ToArray();
    var rejectedBackground = PreviewWorkScheduler.RunAsync(() => calls++, lowPriority: true);
    Check(!Completed(rejectedBackground), "Background queue must be separately bounded.");
    Drain();
    Check(background.All(task => Completed(task) == false), "Background cancellations must complete.");
}

static void FailureIsolation()
{
    var failed = PreviewWorkScheduler.RunAsync(() => throw new InvalidOperationException("expected"));
    var calls = 0;
    var next = PreviewWorkScheduler.RunAsync(() => calls++);
    Pump();
    Check(failed.IsFaulted && failed.Exception!.GetBaseException().Message == "expected" && !next.IsCompleted,
        "Failure must be attached to its task and consume at most one frame action.");
    Pump();
    Check(Completed(next) && calls == 1, "A failed decode must not stop subsequent actions.");
}

static void NativeStart()
{
    var native = new TaskCompletionSource<string>();
    var starts = 0;
    var result = PreviewWorkScheduler.StartAsync(() => { starts++; return native.Task; });
    Check(starts == 0 && !result.IsCompleted, "Native renderer must start only on a frame.");
    Pump();
    Check(starts == 1 && !result.IsCompleted, "Native completion should remain asynchronous.");
    var other = PreviewWorkScheduler.RunAsync(() => { });
    Pump();
    Check(Completed(other), "An in-flight renderer must not block queued decoder work.");
    native.SetResult("sprite");
    Check(result.GetAwaiter().GetResult() == "sprite", "Native result must propagate unchanged.");
}

static void CancelledStart()
{
    var starts = 0;
    var result = PreviewWorkScheduler.StartAsync(() => { starts++; return Task.FromResult("sprite"); }, () => false);
    Pump();
    Check(result.GetAwaiter().GetResult() is null && starts == 0, "Recycled card must not invoke its queued renderer.");
}

static void GlobalNativeLimit()
{
    var completions = Enumerable.Range(0, 3).Select(_ => new TaskCompletionSource<string>()).ToArray();
    var starts = new List<int>();
    var results = Enumerable.Range(0, 3).Select(index => PreviewWorkScheduler.StartAsync(() =>
    {
        starts.Add(index);
        return completions[index].Task;
    })).ToArray();
    Pump();
    Pump();
    Pump();
    Check(starts.SequenceEqual([0, 1]) && results.All(result => !result.IsCompleted),
        "Third caller must wait while two native camera jobs are active.");
    completions[0].SetResult("first");
    SettleUntil(() => QueuedForeground() > 0);
    Pump();
    Check(starts.SequenceEqual([0, 1, 2]) && results[0].GetAwaiter().GetResult() == "first",
        "Finishing one native job must release exactly one slot.");
    completions[1].SetResult("second");
    completions[2].SetResult("third");
    SettleUntil(() => results.All(result => result.IsCompleted));
}

static void CancelledNativeWaiter()
{
    var first = new TaskCompletionSource<string>();
    var second = new TaskCompletionSource<string>();
    var activeFirst = PreviewWorkScheduler.StartAsync(() => first.Task);
    var activeSecond = PreviewWorkScheduler.StartAsync(() => second.Task);
    Pump();
    Pump();
    var current = true;
    var starts = 0;
    var waiting = PreviewWorkScheduler.StartAsync(() => { starts++; return Task.FromResult("stale"); }, () => current);
    current = false;
    first.SetResult("first");
    SettleUntil(() => QueuedForeground() > 0);
    Pump();
    SettleUntil(() => waiting.IsCompleted);
    Check(waiting.GetAwaiter().GetResult() is null && starts == 0,
        "A card recycled while waiting for a render slot must never start later.");
    second.SetResult("second");
    SettleUntil(() => activeFirst.IsCompleted && activeSecond.IsCompleted);
}

static void Shutdown()
{
    var calls = 0;
    var native = Enumerable.Range(0, 128).Select(_ => PreviewWorkScheduler.StartAsync(() =>
    {
        calls++;
        return new TaskCompletionSource<string>().Task;
    })).ToArray();
    var rejectedNative = PreviewWorkScheduler.StartAsync(() => { calls++; return Task.FromResult("overflow"); });
    Check(rejectedNative.IsCompleted && rejectedNative.GetAwaiter().GetResult() is null,
        "Native pending capacity must reject the 129th request.");
    Pump();
    Pump();
    Check(calls == 2, "Exactly two native jobs should have begun before shutdown.");
    var foreground = PreviewWorkScheduler.RunAsync(() => calls++);
    var background = PreviewWorkScheduler.RunAsync(() => calls++, lowPriority: true);
    PreviewWorkScheduler.Shutdown();
    SettleUntil(() => native.All(task => task.IsCompleted));
    Check(native.All(task => task.GetAwaiter().GetResult() is null),
        "Shutdown must release active and semaphore-waiting wrappers even if native tasks never complete.");
    Check(!Completed(foreground) && !Completed(background) && calls == 2, "Shutdown must cancel both queues.");
    var late = PreviewWorkScheduler.RunAsync(() => calls++);
    Check(!Completed(late) && calls == 2, "Late async continuation must not create a new Unity scheduler after shutdown.");
}

sealed class FrameContext : SynchronizationContext
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<(SendOrPostCallback Callback, object? State)> _posted = new();
    public override void Post(SendOrPostCallback callback, object? state) => _posted.Enqueue((callback, state));
    public void Flush()
    {
        while (_posted.TryDequeue(out var work)) work.Callback(work.State);
    }
}
