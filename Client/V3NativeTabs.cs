using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using SPTushonka.Reflection.Il2Cpp;
using UnityEngine;
using static FleaUI.Client.V3Surface;

namespace FleaUI.Client;

internal sealed partial class V3WeaponView
{
    // Borrow live EFT views for the visible tab only. Return them before ChooseEntity,
    // ClearEntity or a tab change so EFT can safely recycle its own bound controls.
    private readonly List<NativePlacement> _nativeRows = new();
    private int _nativeRevision;

    private sealed class NativePlacement
    {
        private readonly RectTransform _rect;
        private readonly Transform _parent;
        private readonly Vector2 _min, _max, _pivot, _pos, _size;
        private readonly Vector3 _scale;
        private readonly int _index;

        internal NativePlacement(RectTransform rect, Transform host)
        {
            _rect = rect;
            _parent = rect.parent;
            _index = rect.GetSiblingIndex();
            _min = rect.anchorMin;
            _max = rect.anchorMax;
            _pivot = rect.pivot;
            _pos = rect.anchoredPosition;
            _size = rect.sizeDelta;
            _scale = rect.localScale;
            rect.SetParent(host, false);
        }

        internal void Restore()
        {
            if (_rect == null || _parent == null) return;
            _rect.SetParent(_parent, false);
            _rect.SetSiblingIndex(_index);
            _rect.anchorMin = _min;
            _rect.anchorMax = _max;
            _rect.pivot = _pivot;
            _rect.sizeDelta = _size;
            _rect.anchoredPosition = _pos;
            _rect.localScale = _scale;
        }
    }

    private void ReleaseNativeTab()
    {
        ++_nativeRevision;
        for (int i = _nativeRows.Count - 1; i >= 0; --i) _nativeRows[i].Restore();
        _nativeRows.Clear();
    }

    private void DrawNativeTab(RectTransform body)
    {
        // Keep EFT's own hover, context and double-click handlers on ModSlotView.
        _owner.StartCoroutine(WaitForViews(body, _nativeRevision).ToIl2Cpp());
    }

    private IEnumerator WaitForViews(RectTransform body, int revision)
    {
        while (_fadingOut)
        {
            yield return null;
            if (!Active || revision != _nativeRevision || body == null) yield break;
        }
        // Slots are populated by the handbook after ChooseEntity. Do not copy
        // transforms pending destruction from the previous seller.
        for (int frame = 0; frame < 24; ++frame)
        {
            yield return null;
            if (!Active || revision != _nativeRevision || body == null) yield break;
            var panel = _preview.Panel;
            if (panel._item?.Id != _item.Id) continue;
            bool kit = _tab == Page.Kit;
            if (frame == 0) continue;
            var views = kit ? SlotViews(panel) : StatViews(panel);
            if (views.Count == 0 && frame < 23) continue;
            int borrowed = views.Count;
            if (!kit) AddMissingStats(panel, body, views);
            if (views.Count == 0) break;

            int cols = kit ? Math.Min(13, views.Count) : Math.Min(views.Count > 20 ? 3 : 2, views.Count);
            int rows = (views.Count + cols - 1) / cols;
            if (kit) cols = (views.Count + rows - 1) / rows;
            float gap = kit ? 5 : 2;
            float height = Math.Min(kit ? 54 : 26, (210 - gap * (rows - 1)) / rows);
            float width = kit ? Math.Min(height, (992 - gap * (cols - 1)) / cols) : (992 - 8 * (cols - 1)) / cols;
            if (kit) height = width;
            float x0 = kit ? (992 - cols * width - (cols - 1) * gap) * .5f : 0;
            float y0 = kit ? (228 - rows * height - (rows - 1) * gap) * .5f : 9f;
            for (int i = 0; i < views.Count; ++i)
            {
                var rect = views[i];
                if (i < borrowed) _nativeRows.Add(new NativePlacement(rect, body));
                int column = kit ? i % cols : i / rows;
                int row = kit ? i / cols : i % rows;
                float scale = kit ? width / 64f : Math.Min(1, height / 23f);
                rect.localScale = new Vector3(scale, scale, 1);
                Place(rect, x0 + column * (width + (kit ? gap : 8)), y0 + row * (height + gap), width / scale, height / scale);
            }
            Plugin.Log.LogDebug($"V3 {_tab}: {views.Count} native controls, {cols}x{rows}");
            yield break;
        }
        if (revision == _nativeRevision && Active)
        {
            Plugin.Log.LogWarning($"V3 {_tab}: EFT did not supply active controls for {_entry.TemplateId}.");
            Text(body, AlternativeLocale.Select("Нет данных для этого лота", "No details for this listing"), 0, 12, 900, 38, 16, Soft);
        }
    }

    private List<RectTransform> SlotViews(ItemSpecificationPanel panel)
    {
        var result = new List<RectTransform>();
        var container = panel._modsContainer;
        if (container == null) return result;
        for (int i = 0; i < container.childCount; ++i)
        {
            var child = container.GetChild(i);
            if (!child.gameObject.activeSelf) continue;
            foreach (var view in child.GetComponentsInChildren<SlotView>(true))
            {
                if (!view.gameObject.activeSelf || view.Slot == null ||
                    !_slots.Any(slot => slot.Pointer == view.Slot.Pointer)) continue;
                result.Add(view.GetComponent<RectTransform>());
            }
        }
        return result;
    }

    private static List<RectTransform> StatViews(ItemSpecificationPanel panel)
    {
        var result = new List<RectTransform>();
        var owned = new HashSet<int>();
        void Add(Component? view)
        {
            if (view == null || !view.gameObject.activeSelf) return;
            var row = view.transform;
            if (!row.IsChildOf(panel.transform) || !owned.Add(row.GetInstanceID())) return;
            result.Add(row.Cast<RectTransform>());
        }
        // Compact viewers are separate children of _compactPanel. The panel
        // itself is hidden with the rest of the handbook in NativePreviewPane.
        Add(panel._charDurability);
        Add(panel._examineCharacteristicPanel);
        var full = panel._fullBarAttributeViewers;
        if (full is { IsAlive: true })
            for (int i = 0; i < full.Count; i++) Add(full.ViewAt(i));
        var compact = panel._compactBarAttributeViewers;
        if (compact is { IsAlive: true })
            for (int i = 0; i < compact.Count; i++) Add(compact.ViewAt(i));
        var dropdowns = panel._createdCompatibleAttrivieViewers;
        if (dropdowns is { IsAlive: true })
            for (int i = 0; i < dropdowns.Count; i++) Add(dropdowns.ViewAt(i));
        return result;
    }

    private void AddMissingStats(ItemSpecificationPanel panel, RectTransform body, List<RectTransform> views)
    {
        if (panel._compactCharTemplate == null || _item.Attributes == null) return;
        var shown = new HashSet<IntPtr>();
        foreach (var row in views)
        {
            var bound = row.GetComponent<CompactCharacteristicPanel>()?.ItemAttribute;
            if (bound != null) shown.Add(bound.Pointer);
        }
        // Some handbook layouts omit all compact viewers. Only use attributes
        // of this exact item, with EFT's own formatters and localized labels.
        foreach (var attr in _item.Attributes)
        {
            if (attr == null || !shown.Add(attr.Pointer) || attr.DisplayType == null) continue;
            try
            {
                if (attr.DisplayType.Invoke() != EItemAttributeDisplayType.Compact) continue;
                var name = attr.DisplayName;
                if (string.IsNullOrEmpty(name) || views.Any(row => string.Equals(
                    row.GetComponent<CompactCharacteristicPanel>()?.NameText?.text, name, StringComparison.OrdinalIgnoreCase))) continue;
                var value = attr.StringValue?.Invoke() ?? attr.FullStringValue?.Invoke();
                if (string.IsNullOrWhiteSpace(value)) continue;
                var copy = UnityEngine.Object.Instantiate(panel._compactCharTemplate, body, false);
                copy.gameObject.SetActive(true);
                copy.NameText.text = name.ToUpperInvariant();
                copy.ValueText.text = value;
                copy.Icon.sprite = attr.Id != null ? EFTHardSettings.Instance.StaticIcons.GetAttributeIcon(attr.Id) : null;
                copy.Icon.enabled = copy.Icon.sprite != null;
                views.Add(copy.GetComponent<RectTransform>());
            }
            catch (Exception ex) { Plugin.Log.LogDebug($"V3 compact stat: {ex.Message}"); }
        }
    }
}
