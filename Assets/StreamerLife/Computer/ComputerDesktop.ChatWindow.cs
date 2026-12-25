using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        private RectTransform chatWindow;
        private StreamSession chatOwner,chatClosedFor;
        private StreamChatView chatFeed;
        private Action refreshChat;
        private bool chatWanted=true;
        private Vector2 chatPosition=new Vector2(730,-60);
        private void ToggleChatWindow()
        {
            if(career.ActiveSession==null)return;
            if(ReferenceEquals(chatClosedFor,career.ActiveSession)){chatClosedFor=null;chatWanted=true;}else chatWanted=!chatWanted;SyncChatWindow();RefreshWindowGates();Cue("click");
        }
        private void DropChatWindow()
        {
            if(chatWindow!=null){
                RemoveChatFocus();chatWindow.gameObject.SetActive(false);Destroy(chatWindow.gameObject);
            }
            chatWindow=null;chatOwner=null;chatClosedFor=null;chatFeed=null;refreshChat=null;chatWanted=true;
        }
        private void RemoveChatFocus()
        {
            if(ui==null||chatWindow==null)return;
            ui.FocusOrder.RemoveAll(s=>!s||(s.transform!=null&&s.transform.IsChildOf(chatWindow)));
        }
        private void SyncChatWindow()
        {
            var active=career?.ActiveSession;
            if(active==null){DropChatWindow();return;}
            if(ReferenceEquals(chatClosedFor,active)&&!chatWanted)return;
            if(!ReferenceEquals(chatOwner,active)||chatWindow==null){
                DropChatWindow();chatOwner=active;BuildChatWindow();
            }
            // Same surface remains visible from the room; the root CanvasGroup gates unseated input.
            bool visible=chatWanted&&!captured&&page!=Page.Pause&&page!=Page.RetrySave;
            if(chatWindow.parent!=pageRoot)chatWindow.SetParent(pageRoot,false);
            if(chatWindow.gameObject.activeSelf!=visible)chatWindow.gameObject.SetActive(visible);
            RemoveChatFocus();
            if(visible){
                chatWindow.SetAsLastSibling();
                foreach(var control in chatWindow.GetComponentsInChildren<Selectable>())if(control!=null)ui.Add(control);
                refreshChat?.Invoke();
            }
            RefreshWindowGates();
        }
        private void BuildChatWindow()
        {
            chatWindow=DeskWidgets.Box(pageRoot,"ЧАТ • независимое приложение",chatPosition.x,-chatPosition.y,420,484);
            DeskShellSkin.WindowMask(chatWindow);
            ui.Fill(chatWindow,"Рамка",0,0,420,484,DeskPalette.Rim).raycastTarget=true;
            ui.Fill(chatWindow,"Подложка",1,1,418,482,DeskPalette.Ink);
            var top=ui.Fill(chatWindow,"Перемещение чата",1,1,418,30,DeskPalette.Panel);top.raycastTarget=true;
            top.gameObject.AddComponent<DeskWindowDrag>().Configure(chatWindow,p=>chatPosition=p,this);
            ui.Label(top.transform,"Имя окна",12,0,230,30,"ЧАТ  /  ЗРИТЕЛИ В ЭФИРЕ",14,true);
            ChromeButton(top.transform,"Развернуть чат",255,3,47,24,15,chatWindow.GetComponent<DeskWindowPose>().Toggle);
            ChromeButton(top.transform,"Свернуть чат",307,3,47,24,14,()=>{chatWanted=false;SyncChatWindow();});
            ChromeButton(top.transform,"Закрыть чат",359,3,49,24,16,()=>{var active=career.ActiveSession;DropChatWindow();chatClosedFor=active;chatWanted=false;Deselect();RefreshWindowGates();});
            ui.Fill(chatWindow,"Линия",1,31,418,1,DeskPalette.Rim);
            var chat=DeskWidgets.Box(chatWindow,"Лента и звук",5,33,410,448);
            ui.Fill(chat,"Фон",0,0,410,448,DeskPalette.Base);
            Section(chat,"ЧАТ ЭФИРА",12,5,385);
            chatFeed=new StreamChatView(ui,chat,12,39,386,111);
            ui.Fill(chat,"Перегородка",12,158,386,1,DeskPalette.Rim);
            var qheader=ui.Label(chat,"Запрос",12,164,386,31,"",15,true,DeskPalette.Iris);
            var qtext=ui.Label(chat,"Вопрос",12,198,386,68,"",17,false,DeskPalette.White,TextAnchor.UpperLeft);
            var answer=ui.Button(chat,"Ответ в чат",12,277,386,42,"Ответить   ·   F",TryAnswer);
            var mix=BuildMixer(chat,12,337,386,false);
            refreshChat=()=>{
                var active=career.ActiveSession;if(active==null)return;
                chatFeed.Sync(active.Chat);
                var q=active.ActiveQuestion;answer.interactable=CanAnswer(active);DeskWidgets.Set(answer.GetComponentInChildren<Text>(),AnswerCaption(active,"Ответить   ·   F"));
                DeskWidgets.Set(qheader,q==null?"ЗАПРОС ЗРИТЕЛЯ":q.Nick+"  ·  "+Math.Max(0,(int)Math.Ceiling(q.SecondsLeft))+" с");
                DeskWidgets.Set(qtext,q==null?"Здесь появится вопрос зрителя.":q.Text);
                if(q!=null&&q.Id!=lastQuestion){lastQuestion=q.Id;Cue("question");}
                mix();
            };
        }
        private bool ChatScroll(int direction)
        {
            if(chatWindow==null||!chatWindow.gameObject.activeInHierarchy||chatFeed==null)return false;
            var selected=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
            if(selected==null||!selected.transform.IsChildOf(chatWindow))return false;
            chatFeed.Page(direction);return true;
        }
    }
}
