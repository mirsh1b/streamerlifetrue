using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    internal sealed class ApartmentOverlay
    {
        readonly Font regular, bold;
        readonly Canvas canvas;
        readonly RectTransform root, hud, shade, card;
        readonly Text objective, hint, toast;
        readonly Image dot,sleepFade;
        readonly ApartmentPreferences prefs;
        Selectable first;
        readonly HudRevision hudRevision=new HudRevision();
        static readonly Color Ink = new Color(.97f, .97f, .97f);
        static readonly Color Subtle = new Color(.73f, .73f, .75f);
        static readonly Color Accent = new Color(.82f, .83f, .85f);
        Color Panel => prefs.HighContrast ? new Color(.025f, .025f, .027f) : new Color(.065f, .065f, .072f);
        int Size(float normal) => Mathf.RoundToInt(normal * prefs.TextScale);

        public ApartmentOverlay(Transform owner, ApartmentPreferences preferences)
        {
            prefs = preferences;
            regular = Resources.Load<Font>("Volna/VolnaRegular") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bold = Resources.Load<Font>("Volna/VolnaBold") ?? regular;
            var go = new GameObject("Окна и подсказки квартиры", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            // ScreenSpaceOverlay must stay a scene-root canvas even when the gameflow is nested.
            if (owner.gameObject.scene.IsValid() && go.scene != owner.gameObject.scene)
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, owner.gameObject.scene);
            root = (RectTransform)go.transform;
            canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            var scaler = go.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            hud = Node("Подсказки", root); Fill(hud);
            var point = Node("Точка", hud);
            At(point, .5f, .5f, 4, 4); dot = Paint(point, Ink, false);
            objective = Badge("Цель", hud, new Vector2(0, 1), new Vector2(21, -19), TextAnchor.MiddleLeft);
            hint = Badge("Действие", hud, new Vector2(.5f, 0), new Vector2(0, 40), TextAnchor.MiddleCenter);
            toast = Badge("Сообщение", hud, new Vector2(.5f, 1), new Vector2(0, -23), TextAnchor.MiddleCenter);
            var cover=Node("Сон",root);Fill(cover);sleepFade=Paint(cover,new Color(0,0,0,0),false);sleepFade.enabled=false;
            shade = Node("Фон меню", root); Fill(shade); Paint(shade, new Color(.012f,.012f,.014f,.51f), true);
            card = Node("Карточка", shade);
            card.anchorMin = card.anchorMax = new Vector2(.05f,.5f); card.pivot = new Vector2(0,.5f);
            card.sizeDelta = new Vector2(506, 0); Paint(card, Panel, true);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(26,26,22,22); layout.spacing = 7; layout.childControlWidth = true;
            layout.childForceExpandWidth = true; layout.childControlHeight = true; layout.childForceExpandHeight = false;
            var fit = card.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            // A save error must stay readable above a modal even when controls underneath are disabled.
            toast.transform.parent.SetParent(root, false);
            shade.gameObject.SetActive(false); SetHud(false, null, null, null);
        }

        public void SetHud(bool walking, string goal, string action, string message)
        {
            using var measured=ApartmentPerf.Hud.Auto();
            int font=Size(16);
            var changes=hudRevision.Project(walking,goal,action,message,font);
            if((changes&HudChange.Dot)!=0)dot.enabled=walking;
            if((changes&HudChange.Goal)!=0)ShowBadge(objective,walking?goal:null,font);
            if((changes&HudChange.Action)!=0)ShowBadge(hint,walking?action:null,font);
            if((changes&HudChange.Notice)!=0)ShowBadge(toast,message,font);
        }
        public void SetSleepFade(float opacity)
        {
            // Canvas is a separate scene root; Unity can destroy its Image before GameFlow.OnDestroy.
            if(!sleepFade)return;
            sleepFade.enabled=opacity>.001f;if(sleepFade.enabled)sleepFade.color=new Color(.012f,.012f,.014f,Mathf.Clamp01(opacity));
        }

        void ShowBadge(Text label, string value,int font)
        {
            var parent = label.transform.parent.gameObject;
            bool show = !string.IsNullOrEmpty(value);
            if (show)
            {
                if(label.fontSize!=font)label.fontSize=font;
                if (label.text != value) label.text = value;
            }
            if (parent.activeSelf != show) parent.SetActive(show);
        }

        Text Badge(string name, RectTransform parent, Vector2 anchor, Vector2 offset, TextAnchor align)
        {
            var box = Node(name, parent);
            box.anchorMin = box.anchorMax = box.pivot = anchor; box.anchoredPosition = offset;
            var layout = box.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(12,12,6,6); layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var fit = box.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Paint(box, new Color(.037f,.037f,.042f,.94f), false);
            var t = Label(name, box, 16, Ink, false); t.alignment = align;
            return t;
        }

        public void Open(string title, string copy = null)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            first = null;
            while (card.childCount > 0)
            {
                var old = card.GetChild(card.childCount-1);
                old.gameObject.SetActive(false); old.SetParent(null); UnityEngine.Object.Destroy(old.gameObject);
            }
            shade.gameObject.SetActive(true);
            card.GetComponent<Image>().color = Panel;
            TextLine(title=="Streamer Life" ? "КАРЬЕРА     /     КВАРТИРА 01" : "STREAMER LIFE     /     КВАРТИРА 01", 12, Accent, true);
            TextLine(title, 30, Ink, true);
            var divider=Node("Тонкая разделительная линия",card);AddHeight(divider,1);Paint(divider,new Color(.35f,.35f,.37f),false);
            if (!string.IsNullOrEmpty(copy)) TextLine(copy, 16, Subtle, false);
        }
        public void Dispose() { if (canvas != null) UnityEngine.Object.Destroy(canvas.gameObject); }
        public void RestoreMenuFocus()
        {
            if (shade.gameObject.activeSelf && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null) FinishLayout();
        }
        public void CycleFocus(bool backward)
        {
            if (!shade.gameObject.activeSelf || EventSystem.current == null) return;
            var choices=card.GetComponentsInChildren<Selectable>();
            if (choices.Length==0) return;
            var selected=EventSystem.current.currentSelectedGameObject;
            int at=backward?0:-1;
            for(int i=0;i<choices.Length;++i)if(choices[i].gameObject==selected){at=i;break;}
            for(int i=0;i<choices.Length;++i)
            {
                at=(at+(backward?-1:1)+choices.Length)%choices.Length;
                if(!choices[at].IsInteractable())continue;
                EventSystem.current.SetSelectedGameObject(choices[at].gameObject);break;
            }
        }
        public void Close()
        {
            shade.gameObject.SetActive(false); first = null;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }
        public void FinishLayout()
        {
            if (first != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }
        Text TextLine(string value, int size, Color color, bool weight)
        {
            var t = Label("Строка",card,size,color,weight); t.text = value;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        public void Button(string caption, Action click, bool available = true)
        {
            var row = Node(caption, card); AddHeight(row, 39 * prefs.TextScale);
            var image = Paint(row, Color.white, true); var b = row.gameObject.AddComponent<Button>();
            var colors = b.colors; colors.normalColor = new Color(.145f,.145f,.155f);
            colors.highlightedColor = new Color(.285f,.285f,.30f); colors.selectedColor = new Color(.32f,.32f,.34f);
            colors.pressedColor = new Color(.21f,.21f,.22f); colors.disabledColor = new Color(.115f,.115f,.122f);
            colors.fadeDuration = prefs.ReducedMotion ? 0f : .07f;
            b.colors = colors; b.targetGraphic = image; b.interactable = available; b.onClick.AddListener(() => click());
            var label = Label("Надпись",row,16,available ? Ink : Subtle,true);
            Fill(label.rectTransform); label.rectTransform.offsetMin = new Vector2(13,0); label.rectTransform.offsetMax = new Vector2(-10,0);
            label.text = caption; label.alignment = TextAnchor.MiddleLeft;
            if (first == null && available) first = b;
        }

        public void Slider(string caption, float value, float min, float max, bool percent, Action<float> changed)
        {
            var row = Node(caption, card); AddHeight(row, 51 * prefs.TextScale);
            var label = Label("Параметр",row,15,Ink,false);
            var rt = label.rectTransform;
            rt.anchorMin = new Vector2(0,.45f); rt.anchorMax = Vector2.one; rt.offsetMin=rt.offsetMax=Vector2.zero;
            label.alignment = TextAnchor.MiddleLeft;
            string Number(float v) => percent ? Mathf.RoundToInt(v*100f) + "%" :
                v.ToString("0.0",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"));
            label.text = caption + "   " + Number(value);
            var rail = Node("Шкала",row);
            rail.anchorMin=new Vector2(0,0); rail.anchorMax=new Vector2(1,.48f); rail.offsetMin=new Vector2(7,0);rail.offsetMax=new Vector2(-7,0);
            Paint(rail, new Color(.17f,.17f,.18f), true);
            var fillArea = Node("Полоса",rail); Fill(fillArea); Paint(fillArea, Accent, true);
            var handleArea = Node("Ход",rail);Fill(handleArea);
            var handle=Node("Бегунок",handleArea); handle.sizeDelta=new Vector2(13,0); var grip=Paint(handle,Ink,true);
            var slide = rail.gameObject.AddComponent<Slider>(); slide.direction=UnityEngine.UI.Slider.Direction.LeftToRight;
            slide.fillRect=fillArea; slide.handleRect=handle; slide.targetGraphic=grip;
            slide.minValue=min;slide.maxValue=max;slide.SetValueWithoutNotify(value);
            slide.onValueChanged.AddListener(v => { label.text=caption + "   " + Number(v); changed(v); });
            if (first == null) first=slide;
        }

        static RectTransform Node(string name, Transform parent)
        {
            var item = new GameObject(name, typeof(RectTransform)); var rt = (RectTransform)item.transform;
            rt.SetParent(parent,false); return rt;
        }
        static void At(RectTransform rect,float ax,float ay,float w,float h)
        { rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(ax,ay); rect.sizeDelta = new Vector2(w,h); }
        static void Fill(RectTransform rect)
        { rect.anchorMin = Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero; }
        static Image Paint(RectTransform rect, Color color, bool ray)
        {var image=rect.gameObject.AddComponent<Image>(); image.color=color;image.raycastTarget=ray;return image;}
        static void AddHeight(RectTransform rect,float height)
        {var element=rect.gameObject.AddComponent<LayoutElement>();element.preferredHeight=element.minHeight=height;}
        Text Label(string name, RectTransform parent, int size, Color color, bool weight)
        {
            var rt=Node(name,parent);var t=rt.gameObject.AddComponent<Text>();
            t.font=weight?bold:regular;t.fontSize=Size(size);t.color=color;t.raycastTarget=false;
            t.supportRichText=false;t.alignment=TextAnchor.MiddleLeft;return t;
        }
    }
}
