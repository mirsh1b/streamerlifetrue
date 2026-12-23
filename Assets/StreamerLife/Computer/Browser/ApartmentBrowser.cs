using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // One session per physical computer. All URLs resolve through OfflineWebCatalog only.
    // Leaving the desk disposes the view but keeps each tab's history while this career is open.
    internal sealed partial class ApartmentBrowser : IDeskBrowser
    {
        enum Drawer { None, History, Bookmarks }
        readonly BrowserSession session=new BrowserSession();
        DeskBrowserContext host;
        RectTransform root;
        InputField address;
        ScrollRect scroll;
        Drawer drawer;
        int focusMark;
        bool rebuilding;
        static readonly Color CanvasColor=DeskPalette.Hex(0x101113),Chrome=DeskPalette.Hex(0x222326),
            Sheet=DeskPalette.Hex(0x1a1b1e),Rule=DeskPalette.Hex(0x434449),TextColor=DeskPalette.Hex(0xf0f0ef),
            Dim=DeskPalette.Hex(0xb9b9bd),Silver=DeskPalette.Hex(0xd7d8db);
        DeskWidgets Ui=>host.UI;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            DeskBrowserBridge.Create=()=>new ApartmentBrowser();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DeskBrowserBridge.ProbeJourney=Probe;
#endif
        }
        public void Mount(DeskBrowserContext context)
        {
            Unmount();host=context;focusMark=Ui.FocusOrder.Count;Build();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            lastMountedProbeView=this;
#endif
        }
        public void Unmount()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(lastMountedProbeView==this)lastMountedProbeView=null;
#endif
            Drop();host=null;
        }
        void Drop()
        {
            rebuilding=true;
            if(host!=null&&Ui.FocusOrder.Count>focusMark)Ui.FocusOrder.RemoveRange(focusMark,Ui.FocusOrder.Count-focusMark);
            if(root){root.gameObject.SetActive(false);UnityEngine.Object.Destroy(root.gameObject);}
            root=null;address=null;scroll=null;
        }
        public bool Back()
        {
            if(host==null)return false;
            if(address&&address.isFocused){address.DeactivateInputField();return true;}
            if(drawer!=Drawer.None){drawer=Drawer.None;Build();return true;}
            if(!session.Back())return false;
            Build();return true;
        }
        public void Refresh() => RevealKeyboardFocus();
        void Go(BrowserVisit v){drawer=Drawer.None;session.Visit(v);Build();}
        void Open(string route)=>Go(BrowserSession.Parse(route));
        void Toggle(Drawer d){drawer=drawer==d?Drawer.None:d;Build();}
        void Build()
        {
            if(host==null)return;Drop();rebuilding=false;
            root=DeskWidgets.Box(host.Host,"Тракт · внутриигровой браузер",0,0,1112,505);
            Ui.Fill(root,"Окно",0,0,1112,505,CanvasColor).raycastTarget=true;
            Ui.Fill(root,"Вкладки",0,0,1112,44,CanvasColor);
            Ui.Label(root,"Имя приложения",12,0,91,42,"ТРАКТ",16,true,TextColor);
            for(int i=0;i<session.Count;i++)
            {
                int index=i;float x=106+i*162;
                string symbol=session.At(i).Kind==VisitKind.Search?"Поиск":TabName(session.At(i));
                var tab=Btn(root,"Вкладка "+(i+1),x,3,150,38,symbol,()=>{session.Select(index);drawer=Drawer.None;Build();},i==session.Selected);
                if(i==session.Selected)Ui.Fill(tab.transform,"Текущая",0,36,150,2,TextColor);
            }
            var plus=Btn(root,"Новая вкладка",106+session.Count*162,3,42,38,"+",()=>{if(session.AddTab()){drawer=Drawer.None;Build();FocusAddress();}});
            plus.interactable=session.Count<BrowserSession.MaxTabs;
            Btn(root,"Закрыть текущую вкладку",900,3,204,38,"Закрыть вкладку",()=>{session.Close(session.Selected);drawer=Drawer.None;Build();});
            Ui.Fill(root,"Навигация",0,44,1112,55,Chrome);
            var prev=Btn(root,"Предыдущая страница",8,51,55,40,"<",()=>{if(session.Back()){drawer=Drawer.None;Build();}});prev.interactable=session.CanBack;
            var next=Btn(root,"Следующая страница",66,51,55,40,">",()=>{if(session.Forward()){drawer=Drawer.None;Build();}});next.interactable=session.CanForward;
            Btn(root,"Обновить страницу",127,51,110,40,"Обновить",()=>{drawer=Drawer.None;Build();host.Hint?.Invoke("Страница обновлена из состояния игры.");});
            MakeAddress();
            Btn(root,"Открыть введённый адрес",716,51,102,40,"Перейти",()=>CommitAddress());
            Btn(root,"Закладки",824,51,126,40,"Закладки",()=>Toggle(Drawer.Bookmarks),drawer==Drawer.Bookmarks);
            Btn(root,"Локальная история",956,51,148,40,"История",()=>Toggle(Drawer.History),drawer==Drawer.History);
            Ui.Fill(root,"Линия",0,98,1112,1,Rule);
            MakeDocument();
        }
        static string TabName(BrowserVisit v)
        {
            if(v.Kind==VisitKind.Unavailable)return "Недоступно";
            if(v.Value.StartsWith("volna.local",StringComparison.Ordinal))return "Волна";
            if(v.Value.StartsWith("lavka.local",StringComparison.Ordinal))return "Лавка";
            if(v.Value.StartsWith("spravka.local",StringComparison.Ordinal))return "Справочная";
            if(v.Value.StartsWith("kontur.local",StringComparison.Ordinal))return "Контур";
            return "Старт";
        }
        void MakeAddress()
        {
            var bg=Ui.Fill(root,"Адрес или поисковый запрос",244,51,466,40,CanvasColor);bg.raycastTarget=true;
            var label=Ui.Label(bg.transform,"Адрес",11,0,444,40,"",16,false,TextColor);
            label.horizontalOverflow=HorizontalWrapMode.Overflow;label.resizeTextForBestFit=false;
            address=bg.gameObject.AddComponent<InputField>();address.targetGraphic=bg;
            address.lineType=InputField.LineType.SingleLine;address.characterLimit=BrowserSession.MaxInput;address.textComponent=label;
            var hint=Ui.Label(bg.transform,"Подсказка адреса",11,0,444,40,"Адрес сайта или запрос",16,false,Dim);
            address.placeholder=hint;address.text=session.Now.Address;address.customCaretColor=true;address.caretColor=TextColor;
            address.selectionColor=new Color(.64f,.68f,.73f,.45f);Ui.Add(address);
            address.onEndEdit.AddListener(_=>{if(!rebuilding && (Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)))CommitAddress();});
        }
        void FocusAddress()
        {
            if(!address||EventSystem.current==null)return;
            EventSystem.current.SetSelectedGameObject(address.gameObject);address.ActivateInputField();
        }
        void CommitAddress(){if(!rebuilding&&address)Open(address.text);}
        Button Btn(Transform p,string id,float x,float y,float w,float h,string title,Action act,bool marked=false)
        {
            var b=Ui.Button(p,id,x,y,w,h,title,act);var colors=b.colors;
            colors.normalColor=marked?Silver:Chrome;colors.highlightedColor=marked?Color.white:DeskPalette.Hex(0x48494d);
            colors.selectedColor=marked?Color.white:DeskPalette.Hex(0x54565e);colors.pressedColor=marked?Dim:DeskPalette.Hex(0x393a3d);
            colors.disabledColor=DeskPalette.Hex(0x2e2f32);colors.fadeDuration=host.ReducedMotion?0:.05f;b.colors=colors;
            var t=b.GetComponentInChildren<Text>();if(t)t.color=marked?CanvasColor:TextColor;return b;
        }
    }
}
