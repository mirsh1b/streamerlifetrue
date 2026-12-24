using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private Transform sideAnchor;
        private Canvas sideCanvas;
        private CanvasGroup sideGate;
        private RectTransform sidePanel;
        private Image sideMatte;
        private DeskWidgets sideUI;
        private RectTransform transcriptMount;
        private Text sideStatus,sideTitle,sideAudience,sideIncome,sideEmpty;
        private RawImage sideGame,sideHost;
        private StreamChatView sideTranscript;
        private StreamSession sideOwner;
        private bool selectedSide,lookingAway;
        public void SetSeatedLookInput(bool looking)
        {
            lookingAway=looking&&seated&&!IsDirectMonitor;
            GateInput();
            if(lookingAway)Deselect();
        }
        private int sideTab;
        private bool HasSide=>sideAnchor!=null&&sideAnchor.gameObject.activeInHierarchy;
        private bool DirectSide=>IsDirectMonitor&&selectedSide&&HasSide;
        public Transform SelectedMonitorAnchor=>selectedSide&&HasSide?sideAnchor:screenAnchor;
        public bool SelectPhysicalMonitor(Transform center)
        {
            bool side=HasSide&&center==sideAnchor;
            if(!side&&(center==null||center!=screenAnchor))return false;
            if(selectedSide!=side)CloseAppMenu(false);selectedSide=side;
            if(IsDirectMonitor){Capture(false);ApplyCanvasMode();Deselect();}
            return true;
        }
        public void SetCompanionScreen(Transform center,Transform physicalPanel=null)
        {
            if(sideAnchor==center&&sideCanvas!=null){sideCanvas.GetComponent<PhysicalMonitorRaycaster>().ExemptMonitor=physicalPanel!=null?physicalPanel:center;return;}
            ClearCompanion();sideAnchor=center;
            if(center==null||ui==null||overlay==null){if(overlay!=null)ApplyCanvasMode();return;}
            sideCanvas=NewCanvas(center,"Экран второго монитора",RenderMode.WorldSpace);
            sideGate=sideCanvas.gameObject.AddComponent<CanvasGroup>();
            var caster=sideCanvas.gameObject.AddComponent<PhysicalMonitorRaycaster>();
            caster.ExemptMonitor=physicalPanel!=null?physicalPanel:center;
            sideUI=new DeskWidgets{HighContrast=largeContrast,TextScale=typeScale};
            sideMatte=sideUI.Fill(sideCanvas.transform,"Поля второго экрана",0,0,1,1,Color.black);
            sideMatte.rectTransform.anchorMin=Vector2.zero;sideMatte.rectTransform.anchorMax=Vector2.one;
            sideMatte.rectTransform.offsetMin=sideMatte.rectTransform.offsetMax=Vector2.zero;sideMatte.raycastTarget=true;
            sidePanel=DeskWidgets.Box(sideCanvas.transform,"Личный кабинет на втором мониторе",0,0,1152,648);
            sidePanel.anchorMin=sidePanel.anchorMax=sidePanel.pivot=new Vector2(.5f,.5f);
            BuildSidePanel();ApplyCanvasMode();
        }
        private void BuildSidePanel()
        {
            foreach(Transform child in sidePanel){child.gameObject.SetActive(false);Destroy(child.gameObject);}
            sideUI.FocusOrder.Clear();sideTranscript=null;sideOwner=null;sideGame=sideHost=null;
            sideUI.Fill(sidePanel,"Фон",0,0,1152,648,DeskPalette.Ink).raycastTarget=true;
            sideUI.Fill(sidePanel,"Шапка",0,0,1152,54,DeskPalette.Panel);
            sideUI.Label(sidePanel,"Приложение",22,0,756,54,"ВОЛНА   /   КАБИНЕТ АВТОРА",24,true);
            sideStatus=sideUI.Label(sidePanel,"Доступность",799,0,325,54,"",19,true,DeskPalette.Soft,TextAnchor.MiddleRight);
            sideTitle=sideUI.Label(sidePanel,"Заголовок",25,71,1096,65,"",31,true);
            sideAudience=sideUI.Label(sidePanel,"Зрители и подписки",26,148,1098,59,"",23,true);
            sideIncome=sideUI.Label(sidePanel,"Донаты",26,210,1098,46,"",21,false,DeskPalette.Mint);
            sideUI.Fill(sidePanel,"Раздел",26,279,1096,1,DeskPalette.Rim);
            if(sideTab==0){
                sideUI.Label(sidePanel,"Чат",26,291,975,35,"ЛЕНТА ЭФИРА",17,true);
                transcriptMount=DeskWidgets.Box(sidePanel,"Лента",26,344,1096,208);
                sideTranscript=new StreamChatView(sideUI,transcriptMount,0,0,1096,208);
                sideEmpty=sideUI.Label(sidePanel,"Нет сообщений",26,339,1088,150,"Эфир ещё не начался. Сообщения зрителей появятся здесь.",20,false,DeskPalette.Soft);
            }else if(sideTab==2){
                var preview=sideUI.Fill(sidePanel,"Контрольный выход",26,292,480,270,DeskPalette.Base);
                sideEmpty=sideUI.Label(preview.transform,"Ожидание источника",12,77,456,116,"",18,false,DeskPalette.Soft,TextAnchor.MiddleCenter);
                sideGame=DeskWidgets.Box(preview.transform,"Игра на втором",0,0,480,270).gameObject.AddComponent<RawImage>();sideGame.raycastTarget=false;
                sideHost=DeskWidgets.Box(preview.transform,"Камера на втором",0,0,480,270).gameObject.AddComponent<RawImage>();sideHost.raycastTarget=false;
                sideUI.Label(sidePanel,"Что видит зритель",540,300,568,58,"ЧТО ВИДИТ ЗРИТЕЛЬ",23,true);
                sideUI.Label(sidePanel,"О контрольном мониторе",540,369,556,141,"Здесь тот же кадр, что на канале. На основном мониторе можно играть или открыть другую программу.",18,false,DeskPalette.Soft,TextAnchor.UpperLeft);
            }else{
                sideUI.Label(sidePanel,"Сводка",26,298,1088,40,"ПОСЛЕДНИЙ ЗАВЕРШЁННЫЙ ЭФИР",17,true);
                sideEmpty=sideUI.Label(sidePanel,"Реальный итог",26,345,1096,170,"",23,false,DeskPalette.Soft,TextAnchor.UpperLeft);
            }
            sideUI.Fill(sidePanel,"Док",0,584,1152,64,DeskPalette.Base);
            sideUI.Button(sidePanel,"Открыть чат на втором",17,596,255,40,"Чат",()=>SwitchSide(0),sideTab==0);
            sideUI.Button(sidePanel,"Открыть итог на втором",280,596,255,40,"Последний эфир",()=>SwitchSide(1),sideTab==1);
            sideUI.Button(sidePanel,"Открыть эфир на втором",543,596,239,40,"Эфир",()=>SwitchSide(2),sideTab==2);
            sideUI.Button(sidePanel,"Фокус второго монитора",790,596,345,40,"Фокус экрана   ·   F2",()=>{SelectPhysicalMonitor(sideAnchor);ToggleMonitor();});
            RefreshCompanion();
        }
        private void SwitchSide(int tab){SelectPhysicalMonitor(sideAnchor);if(sideTab!=tab){sideTab=tab;BuildSidePanel();}}
        private void RefreshCompanion()
        {
            if(sideCanvas==null||career==null||sideUI==null)return;
            if(!HasSide){if(selectedSide){selectedSide=false;if(IsDirectMonitor)ApplyCanvasMode();}return;}
            var s=career.ActiveSession;var p=career.Profile;
            DeskWidgets.Set(sideStatus,s==null?"НЕ В ЭФИРЕ":"В ЭФИРЕ   •   "+Timecode(s.ElapsedSeconds));
            DeskWidgets.Set(sideTitle,s==null?"Твой канал":s.Draft.Title);
            DeskWidgets.Set(sideAudience,s==null?"Фолловеры: "+p.Subscribers+"     •     Платные подписки: "+p.PaidSubscribers:"Онлайн: "+s.Viewers+"     •     Фолловеры: +"+s.NewSubscribers+"     •     Платные: "+s.PaidSubscribers);
            DeskWidgets.Set(sideIncome,s==null?"Баланс платформы: "+StreamRules.Rubles(p.PendingDonations):"Донаты: "+StreamRules.Rubles(s.GrossDonationsRubles)+"    •    Платные подписки: "+StreamRules.Rubles(s.GrossPaidSubscriptionsRubles));
            if(sideTab==0){
                if(sideOwner!=s&&sideOwner!=null){sideOwner=null;BuildSidePanel();return;}
                sideOwner=s;
                sideEmpty.gameObject.SetActive(s==null);transcriptMount.gameObject.SetActive(s!=null);
                if(s!=null)sideTranscript.Sync(s.Chat);
            }else if(sideTab==2){
                SyncProgramImage(sideGame,sideHost,sideEmpty,480,270,true);
            }else{
                var recent=p.History.Count>0?p.History[0]:null;
                DeskWidgets.Set(sideEmpty,recent==null?"Завершённых эфиров пока нет.":recent.Summary+"\n\nДлительность: "+Timecode(recent.ElapsedSeconds));
            }
        }
        private void ArrangeCompanion()
        {
            if(sideCanvas==null||sideAnchor==null)return;
            var r=(RectTransform)sideCanvas.transform;
            if(DirectSide){
                r.SetParent(null,false);sideCanvas.renderMode=RenderMode.ScreenSpaceOverlay;sideCanvas.worldCamera=null;
                r.localRotation=Quaternion.identity;r.localScale=Vector3.one;sideCanvas.sortingOrder=32;
            }else{
                sideCanvas.renderMode=RenderMode.WorldSpace;sideCanvas.worldCamera=roomCamera;r.SetParent(sideAnchor,false);
                r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(1152,648);
                r.localPosition=new Vector3(0,0,-.002f);r.localRotation=Quaternion.identity;r.localScale=Vector3.one*(.43928f/1152f);
                sideCanvas.sortingOrder=0;
            }
            sideMatte.gameObject.SetActive(DirectSide);
            sidePanel.localScale=Vector3.one*(DirectSide?Mathf.Max(.01f,Mathf.Min(Screen.width/1152f,Screen.height/648f)):1f);
        }
        private void ClearCompanion()
        {
            if(sideCanvas!=null){sideCanvas.gameObject.SetActive(false);Destroy(sideCanvas.gameObject);}
            sideOwner=null;sideCanvas=null;sidePanel=null;sideGate=null;sideUI=null;sideTranscript=null;sideAnchor=null;selectedSide=false;lookingAway=false;
        }
    }
}
