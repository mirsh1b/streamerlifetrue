using System;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // Original local-only messenger. All friend/DM/invite mutations enter the saved career service.
    public sealed partial class ComputerDesktop
    {
        RectTransform messenger;
        Vector2 messagePosition=new Vector2(171,-72);
        bool messengerWanted;float nextInboxCheck;
        int contactIndex;
        InputField outgoing;
        Text inboxTitle,dialogue,inviteInfo,dmError;
        Text[] contactsStatus;
        Button[] contactActions;
        string joinedPartner;
        StreamSession joinedSession;
        readonly StringBuilder dmText=new StringBuilder(1300);
        CreatorChannel Contact=>CreatorDirectory.All[contactIndex];
        string CoHost
        {
            get{if(career?.ActiveSession==null||!ReferenceEquals(joinedSession,career.ActiveSession))return null;
                foreach(var c in CreatorDirectory.All)if(c.Id==joinedPartner)return c.Handle;return null;}
        }
        static string PresenceWord(CreatorPresence state)
        {
            switch(state){case CreatorPresence.Available:return "На связи";case CreatorPresence.Playing:return "Играет";
            case CreatorPresence.Streaming:return "В эфире";default:return "Не в сети";}
        }
        void OpenMessenger(int index=-1)
        {
            if(!seated||suspended||page==Page.RetrySave)return;
            if(index>=0&&index<CreatorDirectory.All.Length){if(contactIndex!=index&&outgoing!=null)outgoing.text="";contactIndex=index;}
            messengerWanted=true;if(messenger==null)BuildMessenger();SyncMessenger();Cue("click");
        }
        bool DismissTopMessenger()
        {
            if(messenger==null||!messenger.gameObject.activeInHierarchy||messenger.GetSiblingIndex()!=messenger.parent.childCount-1)return false;
            messengerWanted=false;SyncMessenger();Deselect();return true;
        }
        void SyncMessenger()
        {
            if(messenger==null)return;
            if(messenger.parent!=pageRoot)messenger.SetParent(pageRoot,false);
            bool visible=messengerWanted&&!captured&&page!=Page.RetrySave&&page!=Page.Pause;messenger.gameObject.SetActive(visible);
            ui.FocusOrder.RemoveAll(v=>!v||v.transform.IsChildOf(messenger));
            if(visible){messenger.SetAsLastSibling();foreach(var c in messenger.GetComponentsInChildren<Selectable>())ui.Add(c);RefreshMessenger();}
        }
        void DropMessenger()
        {
            if(messenger!=null){ui.FocusOrder.RemoveAll(v=>!v||v.transform.IsChildOf(messenger));messenger.gameObject.SetActive(false);Destroy(messenger.gameObject);}
            messenger=null;messengerWanted=false;contactIndex=0;joinedSession=null;joinedPartner=null;
        }
        void BuildMessenger()
        {
            messenger=BuildAppWindow(pageRoot,"СВЯЗЬ   /   СТРИМЕРЫ",messagePosition.x,-messagePosition.y,928,510,false);
            messenger.GetComponentInChildren<DeskWindowDrag>().Configure(messenger,p=>messagePosition=p);
            ui.Button(messenger,"Свернуть связь",858,3,60,25,"−",()=>{messengerWanted=false;SyncMessenger();});
            var list=ui.Fill(messenger,"Контакты",6,38,240,464,DeskPalette.Base);
            Section(list.transform,"АВТОРЫ",10,4,216);contactsStatus=new Text[CreatorDirectory.All.Length];
            for(int i=0;i<CreatorDirectory.All.Length;i++){
                int index=i;var n=CreatorDirectory.All[i];int y=40+i*65;
                var b=ui.Button(list.transform,"ЛС "+n.Id,6,y,228,59,"",()=>{if(contactIndex!=index){contactIndex=index;outgoing.text="";DeskWidgets.Set(dmError,"");RefreshMessenger();}});
                ui.Label(b.transform,"Имя автора",9,1,209,27,n.Handle,16,true);
                contactsStatus[i]=ui.Label(b.transform,"Наличие",9,29,209,25,"",13,false,DeskPalette.Soft);
            }
            var panel=DeskWidgets.Box(messenger,"Диалог",255,39,665,461);
            inboxTitle=ui.Label(panel,"Шапка ЛС",3,0,656,38,"",23,true);
            inviteInfo=ui.Label(panel,"Состояние встречи",3,42,655,44,"",15,false,DeskPalette.Soft);
            var history=ui.Fill(panel,"Сообщения",2,92,655,178,DeskPalette.Base);
            history.gameObject.AddComponent<RectMask2D>();history.raycastTarget=true;
            var content=DeskWidgets.Box(history.transform,"Читаемая переписка",0,0,648,178);
            dialogue=ui.Label(content,"История ЛС",9,4,632,170,"",16,false,DeskPalette.White,TextAnchor.UpperLeft);
            dialogue.verticalOverflow=VerticalWrapMode.Overflow;
            var scroll=history.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.vertical=true;scroll.inertia=false;
            scroll.viewport=history.rectTransform;scroll.content=content;scroll.movementType=ScrollRect.MovementType.Clamped;
            var bg=ui.Fill(panel,"Текст личного сообщения",2,276,489,37,DeskPalette.Deep);bg.raycastTarget=true;
            var txt=ui.Label(bg.transform,"Ввод",8,1,471,34,"",16);txt.horizontalOverflow=HorizontalWrapMode.Overflow;
            outgoing=bg.gameObject.AddComponent<InputField>();outgoing.textComponent=txt;outgoing.targetGraphic=bg;outgoing.lineType=InputField.LineType.SingleLine;outgoing.characterLimit=160;
            outgoing.customCaretColor=true;outgoing.caretColor=DeskPalette.White;ui.Add(outgoing);
            var placeholder=ui.Label(bg.transform,"Пример",8,1,471,34,"Написать сообщение…",16,false,DeskPalette.Soft);outgoing.placeholder=placeholder;
            contactActions=new Button[7];
            contactActions[0]=ui.Button(panel,"Отправить личное сообщение",500,276,156,37,"Отправить",()=>{
                string text=outgoing.text.Trim();if(text.Length==0)return;
                if(career.SendCreatorMessage(Contact.Id,text)){outgoing.text="";DeskWidgets.Set(dmError,"");}else ChatError();RefreshMessenger();
            });
            contactActions[1]=ui.Button(panel,"Добавить стримера",2,324,213,37,"В друзья",()=>{if(!career.AddCreatorFriend(Contact.Id))ChatError();else DeskWidgets.Set(dmError,"");RefreshMessenger();});
            contactActions[2]=ui.Button(panel,"Пригласить поиграть",222,324,214,37,"Сыграть вместе",()=>SendInvite(false));
            contactActions[3]=ui.Button(panel,"Пригласить в эфир",442,324,214,37,"Совместный эфир",()=>SendInvite(true));
            contactActions[4]=ui.Button(panel,"Узнать ответ автора",2,369,202,37,"Проверить ответ",()=>{if(!career.ResolveCreatorInvite(Contact.Id))ChatError();else DeskWidgets.Set(dmError,"");RefreshMessenger();});
            contactActions[5]=ui.Button(panel,"Войти на встречу",212,369,254,37,"Войти на встречу",JoinInvite,true);
            contactActions[6]=ui.Button(panel,"Отменить встречу",475,369,181,37,"Отменить",()=>{if(!career.CancelCreatorInvite(Contact.Id)){ChatError();return;}if(joinedPartner==Contact.Id){joinedPartner=null;joinedSession=null;}DeskWidgets.Set(dmError,"Приглашение отменено.");RefreshMessenger();});
            dmError=ui.Label(panel,"Сообщение о встрече",2,413,651,42,"",14,false,DeskPalette.Soft);
        }
        void ChatError()=>DeskWidgets.Set(dmError,string.IsNullOrEmpty(career.LastError)?"Действие сейчас недоступно.":career.LastError);
        void SendInvite(bool stream){if(!career.SendCreatorInvite(Contact.Id,stream))ChatError();else DeskWidgets.Set(dmError,"");RefreshMessenger();}
        void JoinInvite()
        {
            var id=Contact.Id;var stage=career.Profile.GetCreatorInvite(id);
            if(stage==CreatorInviteStage.AcceptedStream&&career.Profile.CreatorSessionStarted(id)){
                if(!career.CompleteCreatorInvite(id))DeskWidgets.Set(dmError,"Заверши эфир после реального раунда или ответа чату (от 30 секунд).");else{joinedPartner=null;joinedSession=null;DeskWidgets.Set(dmError,"Встреча завершена. Это не останавливает сам эфир.");}
                RefreshMessenger();return;
            }
            if(stage==CreatorInviteStage.AcceptedPlay&&career.ActiveSession!=null){DeskWidgets.Set(dmError,"Сначала заверши эфир. Совместная тренировка проходит офлайн.");return;}
            if(!career.BeginCreatorSession(id)){ChatError();return;}
            messengerWanted=false;SyncMessenger();
            if(stage==CreatorInviteStage.AcceptedPlay){
                OpenOfflinePractice(id,career.Profile.CreatorInviteNumber(id));return;
            }
            if(stage==CreatorInviteStage.AcceptedStream&&career.ActiveSession!=null){
                joinedPartner=id;joinedSession=career.ActiveSession;wasLive=true;Show(Page.Director);return;
            }
        }
        static string StageWord(CreatorInviteStage v)
        {
            switch(v){
                case CreatorInviteStage.PendingPlay:return "Отправлено приглашение на игру.";
                case CreatorInviteStage.PendingStream:return "Отправлено приглашение на эфир.";
                case CreatorInviteStage.AcceptedPlay:return "Автор согласился сыграть партию.";
                case CreatorInviteStage.AcceptedStream:return "Автор согласился провести совместный эфир.";
                case CreatorInviteStage.Declined:return "Автор не смог присоединиться.";
                case CreatorInviteStage.Completed:return "Совместная встреча завершена.";
                default:return "Приглашений пока нет.";
            }
        }
        void RefreshMessenger()
        {
            var n=Contact;if(Time.unscaledTime>=nextInboxCheck){nextInboxCheck=Time.unscaledTime+2f;career.PollCreatorReply(n.Id);}
            var p=career.Profile;bool friend=p.IsCreatorFriend(n.Id);
            for(int i=0;i<CreatorDirectory.All.Length;i++){
                var id=CreatorDirectory.All[i].Id;
                DeskWidgets.Set(contactsStatus[i],PresenceWord(career.GetCreatorPresence(id))+(p.IsCreatorFriend(id)?"   ·   в друзьях":""));
            }
            var status=p.GetCreatorInvite(n.Id);
            DeskWidgets.Set(inboxTitle,n.Handle+"   /   "+PresenceWord(career.GetCreatorPresence(n.Id)));
            DeskWidgets.Set(inviteInfo,StageWord(status)+(friend?"":"   Добавь автора в друзья для личных сообщений."));
            var messages=p.CreatorMessages(n.Id);dmText.Clear();string clock="";
            foreach(var msg in messages){
                int minute=(int)(msg.AtMinute%1440);clock=(minute/60).ToString("00")+":"+(minute%60).ToString("00");
                if(dmText.Length>0)dmText.Append('\n');dmText.Append(clock).Append("   ").Append(msg.FromPlayer?"Ты":n.Handle).Append(": ").Append(msg.Text);
            }
            string history=dmText.Length>0?dmText.ToString():"В этой переписке ещё нет сообщений.";
            if(dialogue.text!=history){
                var sc=dialogue.GetComponentInParent<ScrollRect>();bool follow=sc==null||sc.content.rect.height<=180||sc.verticalNormalizedPosition<.10f;
                dialogue.text=history;float height=Mathf.Max(178,dialogue.preferredHeight+12);
                var c=(RectTransform)dialogue.transform.parent;c.sizeDelta=new Vector2(648,height);dialogue.rectTransform.sizeDelta=new Vector2(632,height-8);if(sc!=null&&follow)sc.verticalNormalizedPosition=0;
            }
            bool pending=status==CreatorInviteStage.PendingPlay||status==CreatorInviteStage.PendingStream;
            bool accepted=status==CreatorInviteStage.AcceptedPlay||status==CreatorInviteStage.AcceptedStream;
            outgoing.interactable=friend;contactActions[0].interactable=friend&&!string.IsNullOrWhiteSpace(outgoing.text);contactActions[1].interactable=!friend;
            contactActions[2].interactable=contactActions[3].interactable=friend&&!pending&&!accepted;
            contactActions[4].interactable=pending;contactActions[5].interactable=accepted;contactActions[6].interactable=pending||accepted;
            DeskWidgets.Set(contactActions[5].GetComponentInChildren<Text>(),status==CreatorInviteStage.AcceptedStream&&p.CreatorSessionStarted(n.Id)?"Завершить встречу":"Войти на встречу");
        }
    }
}
