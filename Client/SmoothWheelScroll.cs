using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FleaUI.Client;

/// <summary>
/// ScrollRect applies mouse-wheel deltas immediately; its inertia only affects
/// dragging. This component accumulates wheel input into a target and eases the
/// content towards it at every list position.
/// </summary>
internal sealed class SmoothWheelScroll : MonoBehaviour
{
    public SmoothWheelScroll(System.IntPtr ptr) : base(ptr) { }
    private ScrollRect _scroll = null!;
    private float _targetY;
    private float _velocity;
    private float _lastContentHeight = -1f;
    private float _lastWrittenY;
    private bool _dragging;
    private bool _wheelAnimating;

    public float Step { get; set; } = 118f;
    public float SmoothTime { get; set; } = 0.13f;

    public void Initialize(ScrollRect scroll)
    {
        _scroll = scroll;
        // Unity calls the native EventTrigger, not an injected interface. It
        // sits beside ScrollRect so both receive drag events on the same root.
        var trigger = scroll.gameObject.AddComponent<EventTrigger>();
        Listen(trigger, EventTriggerType.Scroll, data => OnScroll(data.Cast<PointerEventData>()));
        Listen(trigger, EventTriggerType.BeginDrag, _ => OnBeginDrag());
        Listen(trigger, EventTriggerType.EndDrag, _ => OnEndDrag());
        _scroll.scrollSensitivity = 0f;
        _targetY = _scroll.content.anchoredPosition.y;
        _lastWrittenY = _targetY;
        _lastContentHeight = _scroll.content.rect.height;
    }

    [Il2CppInterop.Runtime.Attributes.HideFromIl2Cpp]
    private static void Listen(EventTrigger trigger, EventTriggerType type, System.Action<BaseEventData> action)
    {
        // The native Entry constructor initializes its own TriggerEvent.
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(action);
        trigger.triggers.Add(entry);
    }

    private void OnScroll(PointerEventData eventData)
    {
        if (_scroll is null || !_scroll.IsActive() || _scroll.content is null || _dragging) return;
        PreviewWorkScheduler.DeferBackgroundWork();
        SyncPosition();
        _targetY = Mathf.Clamp(_targetY - eventData.scrollDelta.y * Step, 0f, MaximumY());
        _wheelAnimating = true;
        eventData.Use();
    }

    private void OnBeginDrag()
    {
        PreviewWorkScheduler.DeferBackgroundWork();
        _dragging = true;
        _wheelAnimating = false;
        _velocity = 0f;
        _targetY = _scroll.content.anchoredPosition.y;
    }

    private void OnEndDrag()
    {
        _dragging = false;
        _targetY = Mathf.Clamp(_scroll.content.anchoredPosition.y, 0f, MaximumY());
    }

    private void OnDisable()
    {
        // Closing the catalog mid-drag can suppress the corresponding EndDrag.
        _dragging = false;
        _wheelAnimating = false;
        _velocity = 0f;
        _lastContentHeight = -1f;
    }

    private void SyncPosition()
    {
        var height = _scroll.content.rect.height;
        var current = _scroll.content.anchoredPosition.y;
        // A tab change may reset the offset even if both lists have equal height.
        if (!Mathf.Approximately(height, _lastContentHeight) || Mathf.Abs(current - _lastWrittenY) > 0.5f)
        {
            _lastContentHeight = height;
            _targetY = Mathf.Clamp(current, 0f, MaximumY());
            _lastWrittenY = current;
            _velocity = 0f;
            _wheelAnimating = false;
        }
    }

    private void LateUpdate()
    {
        if (_scroll is null || _scroll.content is null || _scroll.viewport is null) return;
        var position = _scroll.content.anchoredPosition;
        if (_dragging || _wheelAnimating || Mathf.Abs(position.y - _lastWrittenY) > 0.5f)
            PreviewWorkScheduler.DeferBackgroundWork();
        if (_dragging) return;
        SyncPosition();

        var next = Mathf.SmoothDamp(position.y, _targetY, ref _velocity, SmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
        if (Mathf.Abs(next - _targetY) < 0.05f)
        {
            next = _targetY;
            _velocity = 0f;
            _wheelAnimating = false;
        }

        _scroll.velocity = Vector2.zero;
        _scroll.content.anchoredPosition = new Vector2(position.x, next);
        _lastWrittenY = next;
    }

    private float MaximumY()
    {
        return Mathf.Max(0f, _scroll.content.rect.height - _scroll.viewport.rect.height);
    }
}
