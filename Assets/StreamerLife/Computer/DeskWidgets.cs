using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // All coordinates are authored from the top left on a 1152 × 648 monitor.
    // The full composition scales uniformly; text never changes its own wrapping on resize.
    internal static class DeskPalette
    {
        internal static readonly Color Ink = Hex(0x101010), Base = Hex(0x191919), Panel = Hex(0x222222);
        internal static readonly Color Rim = Hex(0x494949), Soft = Hex(0xb9b9b5), White = Hex(0xf6f5f0);
        internal static readonly Color Iris = Hex(0xe8e7e1), Mint = Hex(0x9bc5af), Peach = Hex(0xe8b88b);
        internal static readonly Color Salmon = Hex(0xe99d94), Blue = Hex(0xd8dddd), Deep = Hex(0x343434);
        internal static Color Hex(int value) => (Color)new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);
    }

    internal sealed class DeskWidgets
    {
        internal readonly Font Regular, Bold;
        internal readonly List<Selectable> FocusOrder = new List<Selectable>(20);
        internal bool HighContrast;
        internal float TextScale = 1;
        internal ComputerDesktop WindowOwner;
        internal DeskWidgets()
        {
            Regular = Resources.Load<Font>("Volna/VolnaRegular");
            Bold = Resources.Load<Font>("Volna/VolnaBold");
            if (Regular == null) Regular = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (Bold == null) Bold = Regular;
        }

        internal static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer=parent!=null?parent.gameObject.layer:5;
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, -y);
            return r;
        }

        internal Image Fill(Transform p, string name, float x, float y, float w, float h, Color c)
        {
            var img = Box(p, name, x, y, w, h).gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        internal Text Label(Transform p, string name, float x, float y, float w, float h, string content,
            int size = 18, bool bold = false, Color? color = null, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = Box(p, name, x, y, w, h).gameObject.AddComponent<Text>();
            t.font = bold ? Bold : Regular;
            var style=t.gameObject.AddComponent<DeskTextStyle>();
            style.Initialize(t,size,color??DeskPalette.White,h<=65);
            style.Apply(TextScale,HighContrast);
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.text = content;
            return t;
        }

        internal Button Button(Transform p, string id, float x, float y, float w, float h, string label,
            Action action, bool primary = false)
        {
            var bg = Fill(p, id, x, y, w, h, Color.white);
            bg.raycastTarget = true;DeskShellSkin.RoundedPanel(bg);
            var b = bg.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.normalColor = primary ? DeskPalette.Iris : DeskPalette.Deep;
            colors.highlightedColor = primary ? DeskPalette.White : DeskPalette.Hex(0x505050);
            colors.selectedColor = primary ? DeskPalette.White : DeskPalette.Hex(0x575757);
            colors.pressedColor = primary ? DeskPalette.Blue : DeskPalette.Rim;
            // Primary actions have dark text: a dark disabled fill made near-end match controls
            // and unavailable confirmation labels almost unreadable (1.51:1). Keep the disabled
            // primary fill clearly dimmer than enabled, but >=4.95:1 against Ink.
            colors.disabledColor = DeskPalette.Hex(primary ? 0x828282 : 0x333333);
            colors.fadeDuration = .06f;
            b.colors = colors;
            b.targetGraphic = bg;
            b.onClick.AddListener(() => action());
            Label(b.transform, "Подпись", 6, 0, w - 12, h, label, 17, true,
                primary ? DeskPalette.Ink : DeskPalette.White, TextAnchor.MiddleCenter);
            var focus=b.gameObject.AddComponent<DeskFocusMark>();focus.Initialize(primary);
            Add(b);
            return b;
        }

        internal void Add(Selectable item)
        {
            // We explicitly manage Tab traversal, but leave arrow navigation to the EventSystem,
            // including the slider's native directional stepping and gamepad submit.
            if(item==null||FocusOrder.Contains(item))return;
            FocusOrder.Add(item);
            if(WindowOwner!=null){
                var guard=item.GetComponent<DeskWindowControl>()??item.gameObject.AddComponent<DeskWindowControl>();
                guard.Configure(WindowOwner);
            }
        }

        internal void Cycle(bool reverse)
        {
            if (FocusOrder.Count == 0 || EventSystem.current == null) return;
            var selected = EventSystem.current.currentSelectedGameObject;
            int at = FocusOrder.FindIndex(s => s != null && s.gameObject == selected);
            for (int i = 0; i < FocusOrder.Count; i++)
            {
                if (at < 0 && reverse) at = 0;
                at = (at + (reverse ? -1 : 1) + FocusOrder.Count) % FocusOrder.Count;
                var s = FocusOrder[at];
                if (s != null && s.isActiveAndEnabled && s.IsInteractable())
                {
                    EventSystem.current.SetSelectedGameObject(s.gameObject);
                    return;
                }
            }
        }

        internal Slider Gain(Transform panel, float x, float y, float w, Action<float> changed)
        {
            var area = Fill(panel, "Усиление", x, y, w, 34, DeskPalette.Base);
            area.raycastTarget = true;
            Fill(area.transform, "Шкала", 10, 15, w - 20, 4, DeskPalette.Rim);
            var usable = Box(area.transform, "Направляющая", 10, 0, w - 20, 34);
            var knob = Fill(usable, "Ручка", 0, 0, 14, 24, DeskPalette.Iris);
            knob.rectTransform.pivot = new Vector2(.5f,.5f);
            knob.rectTransform.anchoredPosition = Vector2.zero;
            knob.rectTransform.sizeDelta = new Vector2(14, -8);
            var slider = area.gameObject.AddComponent<Slider>();
            slider.targetGraphic = knob;
            slider.direction = Slider.Direction.LeftToRight;
            slider.handleRect = knob.rectTransform;
            slider.minValue = 0; slider.maxValue = 100; slider.wholeNumbers = true;
            slider.onValueChanged.AddListener(v => changed(v * .01f));
            var colors = slider.colors;
            colors.selectedColor = DeskPalette.Mint; colors.highlightedColor = DeskPalette.White;
            slider.colors = colors;
            Add(slider);
            return slider;
        }

        internal void ApplyExisting(Transform root)
        {
            if(root==null)return;
            foreach(var style in root.GetComponentsInChildren<DeskTextStyle>(true))style.Apply(TextScale,HighContrast);
        }
        internal static void Set(Text t, string value)
        { if (t != null && t.text != value) t.text = value; }
    }
    internal sealed class DeskTextStyle : MonoBehaviour
    {
        Text label;int baseline;Color shade;bool compact;
        internal void Initialize(Text t,int size,Color color,bool shortControl){label=t;baseline=size;shade=color;compact=shortControl;}
        internal void Apply(float scale,bool contrast)
        {
            if(label==null)return;
            label.fontSize=Mathf.RoundToInt(baseline*scale);
            label.resizeTextForBestFit=compact&&scale>1.001f&&label.horizontalOverflow!=HorizontalWrapMode.Overflow;
            label.resizeTextMinSize=baseline;label.resizeTextMaxSize=label.fontSize;
            label.color=contrast&&shade==DeskPalette.Soft?DeskPalette.White:shade;
        }
    }
}
