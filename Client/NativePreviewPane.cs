using System;
using System.Linq;
using EFT.HandBook;
using EFT.InventoryLogic;
using EFT.UI;
using UnityEngine;
using UnityEngine.UI;

namespace FleaUI.Client;

/// <summary>
/// Crops EFT's own Handbook item preview down to its interactive 3D viewport.
/// This keeps the native model renderer, drag rotation and wheel zoom without
/// reproducing them in FleaUI.
/// </summary>
internal sealed class NativePreviewPane
{
    private readonly HandbookItemPreview _preview;
    internal ItemSpecificationPanel Panel => _preview._itemSpecificationPanel;

    public NativePreviewPane(RectTransform parent, ItemUiContext itemUiContext)
    {
        var template = Resources.FindObjectsOfTypeAll<HandbookItemPreview>()
            .FirstOrDefault(candidate => candidate is not null
                && candidate._itemSpecificationPanel is not null
                && !candidate.name.StartsWith("FleaUI", StringComparison.Ordinal))
            ?? throw new InvalidOperationException("EFT HandbookItemPreview template is not available.");

        _preview = UnityEngine.Object.Instantiate(template, parent, false);
        _preview.name = "FleaUINativePreviewPane";
        UiFactory.Stretch(_preview.transform.Cast<RectTransform>());
        parent.gameObject.AddComponent<RectMask2D>();
        _preview.Show(itemUiContext);
    }

    public void Show(Item item, bool isolateCamera = false)
    {
        _preview.ClearEntity();
        if (isolateCamera)
        {
            Panel._charPanelContainer.gameObject.SetActive(true);
            Panel._compactPanel.gameObject.SetActive(true);
            Panel._modsPanel.gameObject.SetActive(true);
        }
        _preview.ChooseEntity(item);

        var panel = _preview._itemSpecificationPanel;
        UiFactory.Stretch(panel.transform.Cast<RectTransform>());

        panel._itemLabels._caption.gameObject.SetActive(false);
        panel._itemLabels._itemType.gameObject.SetActive(false);
        panel._itemLabels._description.gameObject.SetActive(false);
        panel._itemLabels._weightText.gameObject.SetActive(false);
        panel._interactionButtonsContainer.gameObject.SetActive(false);
        panel._charPanelContainer.gameObject.SetActive(false);
        panel._compactPanel.gameObject.SetActive(false);
        panel._modsPanel.gameObject.SetActive(false);
        panel._masteringPanel.SetActive(false);
        panel._masteringBg.gameObject.SetActive(false);
        panel._charMastering.gameObject.SetActive(false);
        panel._questItemViewPanel.gameObject.SetActive(false);

        var labelsRect = panel._itemLabels.transform.Cast<RectTransform>();
        UiFactory.Stretch(labelsRect);
        var previewRect = panel._itemLabels._previewPanel.GetComponent<RectTransform>();
        KeepOnlyPreviewPath(labelsRect, previewRect, panel._cameraImage?.transform);
        UiFactory.Stretch(previewRect);
        if (panel._cameraImage is not null)
        {
            UiFactory.Stretch(panel._cameraImage.transform.Cast<RectTransform>());
            if (isolateCamera)
            {
                // Keep EFT's drag/zoom handlers, but suppress the handbook backdrop and its layout.
                for (Transform node = panel._cameraImage.transform; node != _preview.transform && node != null; node = node.parent)
                {
                    if (node.GetComponent<LayoutGroup>() is LayoutGroup layout) layout.enabled = false;
                    if (node.GetComponent<ContentSizeFitter>() is ContentSizeFitter fit) fit.enabled = false;
                    UiFactory.Stretch(node.Cast<RectTransform>());
                }
                foreach (var graphic in panel.GetComponentsInChildren<Image>(true))
                {
                    // The V3 tabs display the actual EFT controls, including their bars and item icons.
                    var child = graphic.transform;
                    if (child.IsChildOf(panel._charPanelContainer) || child.IsChildOf(panel._compactPanel)
                        || child.IsChildOf(panel._modsPanel)) continue;
                    if (graphic.GetComponent<UnityEngine.UI.Mask>() == null) graphic.color = Color.clear;
                }
            }
        }
    }

    public void Close()
    {
        if (_preview is not null) _preview.ClearEntity();
    }

    private static void KeepOnlyPreviewPath(Transform current, Transform preview, Transform? camera)
    {
        for (var index = current.childCount - 1; index >= 0; index--)
        {
            var child = current.GetChild(index);
            var keepPreview = child == preview || preview.IsChildOf(child) || child.IsChildOf(preview);
            var keepCamera = camera is not null && (child == camera || camera.IsChildOf(child) || child.IsChildOf(camera));
            if (!keepPreview && !keepCamera)
            {
                child.gameObject.SetActive(false);
                continue;
            }

            if (child != preview && (camera is null || child != camera))
            {
                KeepOnlyPreviewPath(child, preview, camera);
            }
        }
    }
}
