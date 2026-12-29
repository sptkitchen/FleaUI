using UnityEngine;

namespace FleaUI.Client;

internal sealed class CenteredMaxWidth : MonoBehaviour
{
    public CenteredMaxWidth(System.IntPtr ptr) : base(ptr) { }
    private RectTransform _rect = null!;
    private float _maximumWidth;
    private float _horizontalMargin;

    public void Initialize(float maximumWidth, float horizontalMargin)
    {
        _rect = transform.Cast<RectTransform>();
        _maximumWidth = maximumWidth;
        _horizontalMargin = horizontalMargin;
        ApplyWidth();
    }

    private void OnEnable() => ApplyWidth();

    private void OnRectTransformDimensionsChange() => ApplyWidth();

    private void ApplyWidth()
    {
        if (_rect is null || _rect.parent?.TryCast<RectTransform>() is not RectTransform parent)
        {
            return;
        }

        var available = Mathf.Max(0f, parent.rect.width - _horizontalMargin * 2f);
        _rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Min(_maximumWidth, available));
    }
}
