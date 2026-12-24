using System;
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
        Text inboxTitle,inviteInfo,dmError;
        DeskConversationView conversation;
        Button[] contactRows;
        Text[] contactsStatus;
        Button[] contactActions;
        string incomingShown;long incomingTicketShown;
        
        CreatorChannel Contact=>CreatorDirectory.All[contactIndex];
        string CoHost
        {
            get{string guest=career?.ActiveSession?.ActualCreatorId;if(string.IsNullOrEmpty(guest))return null;
                foreach(var c in CreatorDirectory.All)if(c.Id==guest)return c.Handle;return null;}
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
        void SyncMessenger()
        {
            if(messenger==null)return;
            if(messenger.parent!=pageRoot)messenger.SetParent(pageRoot,false);
            bool visible=messengerWanted&&!captured&&page!=Page.RetrySave&&page!=Page.Pause;messenger.gameObject.SetActive(visible);
            ui.FocusOrder.RemoveAll(v=>!v||v.transform.IsChildOf(messenger));
            if(visible){messenger.SetAsLastSibling();foreach(var c in messenger.GetComponentsInChildren<Selectable>())ui.Add(c);RefreshMessenger();}
            RefreshWindowGates();
        }
        void DropMessenger()
        {
            if(messenger!=null){ui.FocusOrder.RemoveAll(v=>!v||v.transform.IsChildOf(messenger));messenger.gameObject.SetActive(false);Destroy(messenger.gameObject);}
            messenger=null;messengerWanted=false;contactIndex=0;incomingShown=null;incomingTicketShown=0;
        }
        void BuildMessenger()
        {
            messenger=BuildAppWindow(pageRoot,"СВЯЗЬ   /   СТРИМЕРЫ",messagePosition.x,-messagePosition.y,928,510,false);
            messenger.GetComponentInChildren<DeskWindowDrag>().Configure(messenger,p=>messagePosition=p,this);
            ChromeButton(messenger,"Развернуть связь",760,3,46,25,15,messenger.GetComponent<DeskWindowPose>().Toggle);
            ChromeButton(messenger,"Свернуть связь",813,3,46,25,14,()=>{messengerWanted=false;SyncMessenger();});
            ChromeButton(messenger,"Закрыть связь",866,3,52,25,16,()=>{DropMessenger();Deselect();RefreshWindowGates();});
            var list=ui.Fill(messenger,"Контакты",6,38,240,464,DeskPalette.Hex(0x1f2531));
            Section(list.transform,"АВТОРЫ",10,4,216);contactsStatus=new Text[CreatorDirectory.All.Length];contactRows=new Button[CreatorDirectory.All.Length];
            for(int i=0;i<CreatorDirectory.All.Length;i++){
                int index=i;var n=CreatorDirectory.All[i];int y=40+i*65;
                var b=ui.Button(list.transform,"ЛС "+n.Id,6,y,228,59,"",()=>{if(contactIndex!=index){contactIndex=index;outgoing.text="";DeskWidgets.Set(dmError,"");RefreshMessenger();}});
                contactRows[i]=b;
                var avatar=DeskShellSkin.RoundedPanel(ui.Fill(b.transform,"Инициалы автора",8,8,41,41,DeskPalette.Hex(0x465572)));
                ui.Label(avatar.transform,"Инициалы",0,0,41,41,n.Handle.Substring(0,1),20,true,DeskPalette.White,TextAnchor.MiddleCenter);
                ui.Label(b.transform,"Имя автора",60,1,160,27,n.Handle,16,true);
                contactsStatus[i]=ui.Label(b.transform,"Наличие",60,29,160,25,"",12,false,DeskPalette.Soft);
            }
            var panel=DeskWidgets.Box(messenger,"Диалог",255,39,665,461);
            inboxTitle=ui.Label(panel,"Шапка ЛС",3,0,656,38,"",23,true);
            inviteInfo=ui.Label(panel,"Состояние встречи",3,42,655,44,"",15,false,DeskPalette.Soft);
            conversation=new DeskConversationView(ui,panel,2,92,655,178);
            var bg=DeskShellSkin.RoundedPanel(ui.Fill(panel,"Текст личного сообщения",2,276,489,37,DeskPalette.Hex(0x242c3b)));bg.raycastTarget=true;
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
            contactActions[4]=ui.Button(panel,"Узнать ответ автора",2,369,202,37,"Проверить ответ",()=>{if(IsIncomingStage(career.Profile.GetCreatorInvite(Contact.Id))){ReplyIncoming(true);return;}if(!career.ResolveCreatorInvite(Contact.Id))ChatError();else DeskWidgets.Set(dmError,"");RefreshMessenger();});
            contactActions[5]=ui.Button(panel,"Войти на встречу",212,369,254,37,"Войти на встречу",JoinInvite,true);
            contactActions[6]=ui.Button(panel,"Отменить встречу",475,369,181,37,"Отменить",()=>{if(IsIncomingStage(career.Profile.GetCreatorInvite(Contact.Id))){ReplyIncoming(false);return;}if(!career.CancelCreatorInvite(Contact.Id)){ChatError();return;}DeskWidgets.Set(dmError,"Приглашение отменено.");RefreshMessenger();});
            dmError=ui.Label(panel,"Сообщение о встрече",2,413,651,42,"",14,false,DeskPalette.Soft);
        }
        void ChatError()=>DeskWidgets.Set(dmError,string.IsNullOrEmpty(career.LastError)?"Действие сейчас недоступно.":career.LastError);
        void SendInvite(bool stream){if(!career.SendCreatorInvite(Contact.Id,stream))ChatError();else DeskWidgets.Set(dmError,"");RefreshMessenger();}
        void JoinInvite()
        {
            var id=Contact.Id;var stage=career.Profile.GetCreatorInvite(id);
            if(stage==CreatorInviteStage.AcceptedStream&&career.Profile.CreatorSessionStarted(id)){
                if(!career.CompleteCreatorInvite(id))DeskWidgets.Set(dmError,"Заверши эфир после реального раунда или ответа чату (от 30 секунд).");else{DeskWidgets.Set(dmError,"Встреча завершена. Это не останавливает сам эфир.");}
                RefreshMessenger();return;
            }
            if(stage==CreatorInviteStage.AcceptedPlay&&career.ActiveSession!=null){DeskWidgets.Set(dmError,"Сначала заверши эфир. Совместная тренировка проходит офлайн.");return;}
            if(!career.BeginCreatorSession(id)){ChatError();return;}
            messengerWanted=false;SyncMessenger();
            if(stage==CreatorInviteStage.AcceptedPlay){
                OpenOfflinePractice(id,career.Profile.CreatorInviteNumber(id));return;
            }
            if(stage==CreatorInviteStage.AcceptedStream&&career.ActiveSession!=null){
                wasLive=true;Show(Page.Director);return;
            }
        }
        static bool IsIncomingStage(CreatorInviteStage stage)=>stage==CreatorInviteStage.IncomingPlay||stage==CreatorInviteStage.IncomingStream;
        string InviteDeadline(double end)
        {
            if(end<=0)return "";
            int minute=(int)(end%1440);return " · До "+(minute/60).ToString("00")+":"+(minute%60).ToString("00");
        }
        void ReplyIncoming(bool accept)
        {
            if(Contact.Id!=incomingShown||incomingTicketShown<=0||!career.ReplyToCreatorInvitation(incomingShown,incomingTicketShown,accept)){ChatError();return;}
            DeskWidgets.Set(dmError,accept?"Принято. Встречу запускаешь отдельно.":"Приглашение отклонено.");RefreshMessenger();
        }
        static string StageWord(CreatorInviteStage v)
        {
            switch(v){
                case CreatorInviteStage.IncomingPlay:return "Друг предлагает командный Контур.";
                case CreatorInviteStage.IncomingStream:return "Друг зовёт на совместный эфир.";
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
                var id=CreatorDirectory.All[i].Id;var tone=contactRows[i].colors;
                tone.normalColor=i==contactIndex?DeskPalette.Hex(0x3a465e):DeskPalette.Hex(0x292f3c);contactRows[i].colors=tone;
                DeskWidgets.Set(contactsStatus[i],IsIncomingStage(p.GetCreatorInvite(id))?"Новое приглашение!":PresenceWord(career.GetCreatorPresence(id))+(p.IsCreatorFriend(id)?"   ·   в друзьях":""));
            }
            var status=p.GetCreatorInvite(n.Id);
            DeskWidgets.Set(inboxTitle,n.Handle+"   /   "+PresenceWord(career.GetCreatorPresence(n.Id)));
            bool unread=(status==CreatorInviteStage.PendingPlay||status==CreatorInviteStage.PendingStream)&&career.GetCreatorPresence(n.Id)==CreatorPresence.Offline;
            bool inbound=IsIncomingStage(status);
            bool replyable=inbound&&career.WorldMinutes<=p.CreatorInviteUntil(n.Id)&&(career.GetCreatorPresence(n.Id)==CreatorPresence.Available||(status==CreatorInviteStage.IncomingPlay&&career.GetCreatorPresence(n.Id)==CreatorPresence.Playing));
            incomingShown=inbound?n.Id:null;incomingTicketShown=inbound?p.CreatorInviteNumber(n.Id):0;
            var result=p.LastCreatorTeamResult(n.Id);
            string meeting=unread?"Не прочитано. Автор ответит в свою смену.":StageWord(status);
            if(inbound&&!replyable)meeting="Окно приглашения уже недоступно.";
            if(inbound||status==CreatorInviteStage.AcceptedPlay||status==CreatorInviteStage.AcceptedStream)meeting+=InviteDeadline(p.CreatorInviteUntil(n.Id));
            if(status==CreatorInviteStage.Completed&&result!=null&&result.InviteNumber==p.CreatorInviteNumber(n.Id))
                meeting=(result.TeamWon?"Победа команды":"Команда без победы")+"   ·   Ты: "+result.PlayerPoints+"   ·   Друг: "+result.PartnerPoints+"   ·   Действий: "+result.PartnerActions;
            DeskWidgets.Set(inviteInfo,meeting+(friend?"":"   Добавь автора в друзья для личных сообщений."));
            conversation.Sync(n.Id,n.Handle,p.CreatorMessages(n.Id));
            bool pending=status==CreatorInviteStage.PendingPlay||status==CreatorInviteStage.PendingStream;
            bool accepted=status==CreatorInviteStage.AcceptedPlay||status==CreatorInviteStage.AcceptedStream;
            outgoing.interactable=friend;contactActions[0].interactable=friend&&!string.IsNullOrWhiteSpace(outgoing.text);contactActions[1].interactable=!friend;
            contactActions[2].interactable=contactActions[3].interactable=friend&&!pending&&!accepted&&!inbound;
            contactActions[4].interactable=pending||replyable;contactActions[5].interactable=accepted;contactActions[6].interactable=pending||accepted||replyable;
            DeskWidgets.Set(contactActions[4].GetComponentInChildren<Text>(),inbound?"Принять":"Проверить ответ");
            DeskWidgets.Set(contactActions[6].GetComponentInChildren<Text>(),inbound?"Отклонить":"Отменить");
            if(status==CreatorInviteStage.AcceptedStream&&p.CreatorSessionStarted(n.Id)&&career.ActiveSession!=null)contactActions[5].interactable=false;
            DeskWidgets.Set(contactActions[5].GetComponentInChildren<Text>(),status==CreatorInviteStage.AcceptedStream&&p.CreatorSessionStarted(n.Id)?career.ActiveSession!=null?"Эфир ещё идёт":"Подтвердить итог":"Войти на встречу");
        }
    }
}
