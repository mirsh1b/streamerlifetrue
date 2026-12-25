using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace StreamerLifeTrue
{
    public enum CreatorPresence { Offline, Available, Playing, Streaming }
    public enum CreatorInviteStage { None, PendingPlay, PendingStream, Declined, AcceptedPlay, AcceptedStream, Completed, IncomingPlay, IncomingStream }

    [DataContract]
    public sealed class CreatorMessage
    {
        [DataMember(IsRequired=true)] public string Text {get;private set;}
        [DataMember(IsRequired=true)] public bool FromPlayer {get;private set;}
        [DataMember(IsRequired=true)] public double AtMinute {get;private set;}
        internal CreatorMessage(string text,bool mine,double at){Text=text;FromPlayer=mine;AtMinute=at;}
    }

    [DataContract]
    internal sealed class CreatorThread
    {
        [DataMember] internal string Id;
        [DataMember] internal CreatorInviteStage Stage;
        [DataMember] internal long Number;
        [DataMember] internal double At,LastPlayerLine;
        [DataMember] internal bool Started,AwaitingReply;
        [DataMember] internal int Session;
        [DataMember] internal double StartSeconds;
        [DataMember] internal long Evidence;
        [DataMember(EmitDefaultValue=false)] internal double MetAt,LastApproach,InviteUntil;
        [DataMember(EmitDefaultValue=false)] internal int Trust;
        [DataMember(EmitDefaultValue=false)] internal long LastTrustDay;
        [DataMember(EmitDefaultValue=false)] internal CreatorTeamResult TeamResult;
        [DataMember] internal List<CreatorMessage> Lines=new List<CreatorMessage>();
        internal CreatorThread Copy(){var n=(CreatorThread)MemberwiseClone();n.Lines=new List<CreatorMessage>(Lines);return n;}
        internal void Add(string text,bool mine,double at){Lines.Add(new CreatorMessage(text,mine,at));if(Lines.Count>16)Lines.RemoveAt(0);}
    }

    public sealed partial class CareerProfile
    {
        // Fixed local story characters; no real account lookup or presence service.
        private static readonly string[] CreatorIds={"nika","kub","sova","grom","lenta","senya"};
        [DataMember(Name="FollowedCreators",EmitDefaultValue=false)] private int _followedCreatorMask;
        public bool FollowsCreator(string id){int i=CreatorIndex(id);return i>=0&&(_followedCreatorMask&(1<<i))!=0;}
        internal void ChangeCreatorFollow(string id,bool yes){int bit=1<<CreatorIndex(id);if(yes)_followedCreatorMask|=bit;else _followedCreatorMask&=~bit;}
        internal static int CreatorIndex(string id)=>Array.IndexOf(CreatorIds,id);
        [DataMember(Name="CreatorFriends",EmitDefaultValue=false)] private List<CreatorThread> _creatorThreads;
        internal CreatorThread Creator(string id)=>_creatorThreads?.Find(x=>x.Id==id);
        internal CreatorThread AddCreator(string id){if(_creatorThreads==null)_creatorThreads=new List<CreatorThread>();var row=new CreatorThread{Id=id};_creatorThreads.Add(row);return row;}
        internal void CopyCreators(CareerProfile copy)
        {if(_creatorThreads==null)return;copy._creatorThreads=new List<CreatorThread>();foreach(var row in _creatorThreads)copy._creatorThreads.Add(row.Copy());}
        public bool IsCreatorFriend(string id)=>Creator(id)!=null;
        public CreatorInviteStage GetCreatorInvite(string id)=>Creator(id)?.Stage??CreatorInviteStage.None;
        public double CreatorInviteAt(string id)=>Creator(id)?.At??0;
        public long CreatorInviteNumber(string id)=>Creator(id)?.Number??0;
        public IReadOnlyList<CreatorMessage> CreatorMessages(string id)
        {var row=Creator(id);return row==null?(IReadOnlyList<CreatorMessage>)Array.Empty<CreatorMessage>():row.Lines.AsReadOnly();}
        public bool CreatorSessionStarted(string id)=>Creator(id)?.Started??false;
        internal static bool IsCreatorText(string text)
        {
            if(string.IsNullOrWhiteSpace(text)||text.Length>160)return false;
            foreach(char ch in text)if(char.IsControl(ch)||ch=='<'||ch=='>')return false;
            return true;
        }
        internal bool ValidCreators()
        {
            if(_followedCreatorMask<0||_followedCreatorMask>=1<<CreatorIds.Length)return false;
            if(_creatorThreads==null)return true;if(_creatorThreads.Count>6)return false;
            var ids=new HashSet<string>();int started=0;
            foreach(var c in _creatorThreads)
            {
                if(c==null||CreatorIndex(c.Id)<0||!ids.Add(c.Id)||!Enum.IsDefined(typeof(CreatorInviteStage),c.Stage)||
                    c.Number<0||c.Number>1000000000||(c.Stage==CreatorInviteStage.None)!=(c.Number==0)||
                    !StreamRules.IsFinite(c.At)||c.At<0||c.At>SavedWorldMinutes+.0001||
                    !StreamRules.IsFinite(c.StartSeconds)||c.StartSeconds<0||c.Session<0||c.Evidence<0||
                    !StreamRules.IsFinite(c.LastPlayerLine)||c.LastPlayerLine<0||c.LastPlayerLine>SavedWorldMinutes+.0001||
                    c.Lines==null||c.Lines.Count>16)return false;
                if(!ValidInitiative(c,SavedWorldMinutes))return false;
                if(c.Started)
                {
                    started++;
                    if(c.Stage!=CreatorInviteStage.AcceptedPlay&&c.Stage!=CreatorInviteStage.AcceptedStream)return false;
                    if(c.Stage==CreatorInviteStage.AcceptedStream&&c.Session==0)return false;
                }
                double prev=0;
                foreach(var m in c.Lines)
                {
                    if(m==null||!IsCreatorText(m.Text)||!StreamRules.IsFinite(m.AtMinute)||m.AtMinute<prev||m.AtMinute>SavedWorldMinutes+.0001)return false;
                    prev=m.AtMinute;
                }
            }
            return started<=1;
        }
    }

    public sealed partial class CareerService
    {
        // Start-of-day availability varies by creator, so two apps always show one shared schedule.
        private static readonly int[] CreatorShiftStart={8,11,17,14,7,18};
        public CreatorPresence GetCreatorPresence(string id)=>CreatorPresenceAt(id,WorldMinutes);
        private static CreatorPresence CreatorPresenceAt(string id,double minute)
        {
            int idx=CareerProfile.CreatorIndex(id);if(idx<0||!StreamRules.IsFinite(minute)||minute<0)return CreatorPresence.Offline;
            int hour=(int)((long)(minute/60)%24);int elapsed=(24+hour-CreatorShiftStart[idx])%24;
            if(elapsed>=9)return CreatorPresence.Offline;
            if(elapsed==2||elapsed==3)return CreatorPresence.Playing;
            if(elapsed==5||elapsed==6)return CreatorPresence.Streaming;
            return CreatorPresence.Available;
        }
        private bool CanUseMessenger=>HasSave&&!HasPendingSettlement;
        public bool SetFollowedCreator(string id,bool followed)
        {
            if(!CanUseMessenger||CareerProfile.CreatorIndex(id)<0)return Fail("Неизвестный канал.");
            if(Profile.FollowsCreator(id)==followed)return Success();
            var c=Profile.Copy();c.ChangeCreatorFollow(id,followed);return Save(c);
        }
        public bool AddCreatorFriend(string id)
        {
            if(!CanUseMessenger||CareerProfile.CreatorIndex(id)<0)return Fail("Неизвестный канал.");
            if(Profile.IsCreatorFriend(id))return Success();
            var c=HouseholdCandidate();c.AddCreator(id).MetAt=WorldMinutes;return Save(c);
        }
        private static string ReplyToCreatorDm(string text,CreatorPresence status)
        {
            if(text.IndexOf("эфир",StringComparison.OrdinalIgnoreCase)>=0||text.IndexOf("стрим",StringComparison.OrdinalIgnoreCase)>=0)
                return status==CreatorPresence.Streaming?"Я сейчас в эфире. Пришли приглашение, отвечу отдельно.":"Если захочешь эфир вместе, кинь отдельный инвайт.";
            if(text.IndexOf("игр",StringComparison.OrdinalIgnoreCase)>=0)
                return "Давай сверим время. Приглашение на партию увижу во входящих.";
            return status==CreatorPresence.Playing?"Увидел сообщение, я сейчас в игре.":"Привет! Я на связи, сообщение вижу.";
        }
        public bool SendCreatorMessage(string id,string text)
        {
            var row=Profile.Creator(id);text=text?.Trim();
            if(!CanUseMessenger||row==null||!CareerProfile.IsCreatorText(text))return Fail("Введите сообщение до 160 символов для своего контакта.");
            if(WorldMinutes-row.LastPlayerLine<.25 && row.Lines.Count>0)return Fail("Сообщение только что отправлено.");
            var c=HouseholdCandidate();var t=c.Creator(id);double now=WorldMinutes;
            t.Add(text,true,now);t.LastPlayerLine=now;var status=GetCreatorPresence(id);
            t.AwaitingReply=status==CreatorPresence.Offline;
            if(!t.AwaitingReply){t.Add(ReplyToCreatorDm(text,status),false,now);StrengthenContact(t,now);}
            return Save(c);
        }
        public bool PollCreatorReply(string id)
        {
            var row=Profile.Creator(id);if(!CanUseMessenger||row==null||!row.AwaitingReply||GetCreatorPresence(id)==CreatorPresence.Offline)return false;
            var last=row.Lines.FindLast(m=>m.FromPlayer);if(last==null)return false;
            var c=HouseholdCandidate();var t=c.Creator(id);t.Add(ReplyToCreatorDm(last.Text,GetCreatorPresence(id)),false,WorldMinutes);t.AwaitingReply=false;StrengthenContact(t,WorldMinutes);return Save(c);
        }
        public bool SendCreatorInvite(string id,bool coStream)
        {
            var row=Profile.Creator(id);
            if(!CanUseMessenger||row==null||row.Number>=1000000000)return Fail("Сначала добавьте канал в контакты.");
            var s=row.Stage;
            if(IsIncoming(s)||s==CreatorInviteStage.PendingPlay||s==CreatorInviteStage.PendingStream||s==CreatorInviteStage.AcceptedPlay||s==CreatorInviteStage.AcceptedStream)
                return Fail("Одно приглашение уже открыто.");
            if(s!=CreatorInviteStage.None&&WorldMinutes-row.At<30)return Fail("Дайте собеседнику время перед следующим приглашением.");
            var c=HouseholdCandidate();var t=c.Creator(id);
            t.Number++;t.At=WorldMinutes;t.InviteUntil=0;t.Started=false;t.Session=0;t.Evidence=0;t.StartSeconds=0;
            t.Stage=coStream?CreatorInviteStage.PendingStream:CreatorInviteStage.PendingPlay;
            t.Add(coStream?"Приглашаю на совместный эфир.":"Сыграем партию в «Контур»?",true,WorldMinutes);
            return Save(c);
        }
        public bool ResolveCreatorInvite(string id)
        {
            var row=Profile.Creator(id);bool stream=row?.Stage==CreatorInviteStage.PendingStream;
            if(!CanUseMessenger||row==null||!stream&&row.Stage!=CreatorInviteStage.PendingPlay)return false;
            double due=row.At+2+CareerProfile.CreatorIndex(id)%3;if(WorldMinutes<due)return false;
            // Evaluate the scheduled reaction time, never the frame or instant the player polls.
            var status=CreatorPresenceAt(id,due);bool stale=false;
            if(status==CreatorPresence.Offline)
            {
                int idx=CareerProfile.CreatorIndex(id);
                double next=Math.Floor(due/1440)*1440+CreatorShiftStart[idx]*60;
                if(next<=due)next+=1440;
                stale=next-due>120;due=next+2+idx%3;
                if(WorldMinutes<due)return false; // unread offline, no omniscient immediate refusal
                status=CreatorPresenceAt(id,due);
            }
            bool accepts=!stale&&(status==CreatorPresence.Available||(!stream&&status==CreatorPresence.Playing));
            var c=HouseholdCandidate();var t=c.Creator(id);
            t.Stage=accepts?(stream?CreatorInviteStage.AcceptedStream:CreatorInviteStage.AcceptedPlay):CreatorInviteStage.Declined;
            t.Add(accepts?(stream?"Договорились. Подключусь, когда начнёшь эфир.":"Давай. Запускай «Контур», я зайду в лобби."):
                (stale?"Только увидел приглашение: меня тогда не было. Если ещё актуально, позови снова.":"У меня уже есть планы на этот слот."),false,WorldMinutes);
            return Save(c);
        }
        public bool BeginCreatorSession(string id)
        {
            var row=Profile.Creator(id);
            if(!CanUseMessenger||row==null||row.Stage!=CreatorInviteStage.AcceptedPlay&&row.Stage!=CreatorInviteStage.AcceptedStream)return false;
            bool play=row.Stage==CreatorInviteStage.AcceptedPlay;
            if(!row.Started&&row.InviteUntil>0&&(WorldMinutes>row.InviteUntil||
                !IsAvailableForIncoming(id,!play,WorldMinutes)))return Fail("Друг уже занят. Проверьте новое сообщение в личке.");
            if(row.Started && (play||ActiveSession?.Id==row.Session&&ActiveSession.ActualCreatorId==id&&ActiveSession.ActualCreatorInvite==row.Number))return Success();
            foreach(string other in new[]{"nika","kub","sova","grom","lenta","senya"})
                if(other!=id && Profile.CreatorSessionStarted(other))return Fail("Уже идёт другая совместная сессия.");
            bool opened=false;
            if(!play && ActiveSession==null){if(!StartFreeStream(title:"Совместный эфир"))return false;opened=true;}
            if(!play&&!ActiveSession.IsFreeBroadcast)return Fail("Совместный эфир использует свободную студию.");
            var c=HouseholdCandidate();var t=c.Creator(id);t.Started=true;
            t.Session=play?0:ActiveSession.Id;t.StartSeconds=play?0:ActiveSession.ElapsedSeconds;t.Evidence=play?0:ActiveSession.CreatorEvidence;
            t.Add(play?"Я в лобби. Считаем первую законченную партию.":"Я в студии. Давай дадим чату слово.",false,WorldMinutes);
            if(Save(c)){if(!play)ActiveSession.SetActualGuest(id,row.Number);return true;}
            if(opened)ActiveSession=null;return false;
        }
        public bool RecordCreatorPracticeRound(string id,long inviteNumber,int roundNumber,bool won)
        {
            // Older solo clients supplied no companion evidence. They can still run practice,
            // but cannot mark a team match completed or fabricate a historical teammate.
            return false;
        }
        private bool FinishCreator(string id,string text,bool live=false)
        {var c=HouseholdCandidate();var t=c.Creator(id);t.Stage=CreatorInviteStage.Completed;t.Started=false;t.Add(text,false,WorldMinutes);StrengthenContact(t,WorldMinutes);if(live)c.CompleteStudioCollaboration();return Save(c);}
        public bool CompleteCreatorInvite(string id)
        {
            var row=Profile.Creator(id);if(!CanUseMessenger||row==null||!row.Started||row.Stage!=CreatorInviteStage.AcceptedStream)return false;
            // Completion is based on the settled same-ID broadcast, not opening the messenger.
            foreach(var b in Profile.History)if(b.Id==row.Session)
            {
                long evidence=(long)b.Answers+b.FpsKills+b.FpsRounds+b.FormatAnswered;
                if(b.GuestCreatorId!=id||b.GuestInviteNumber!=row.Number||b.ElapsedSeconds-row.StartSeconds<30||evidence<=row.Evidence)return false;
                return FinishCreator(id,"Спасибо за совместный эфир. Будет что вспомнить!",true);
            }
            return false;
        }
        public bool CancelCreatorInvite(string id)
        {
            var row=Profile.Creator(id);if(row!=null&&IsIncoming(row.Stage))return ReplyToCreatorInvitation(id,row.Number,false);
            if(!CanUseMessenger||row==null||row.Stage==CreatorInviteStage.None||row.Stage==CreatorInviteStage.Completed||row.Stage==CreatorInviteStage.Declined)return false;
            var c=HouseholdCandidate();var t=c.Creator(id);t.Started=false;t.Stage=CreatorInviteStage.Declined;t.Add("Отменяю приглашение. В другой раз.",true,WorldMinutes);if(!Save(c))return false;
            if(ActiveSession?.ActualCreatorId==id&&ActiveSession.ActualCreatorInvite==row.Number)ActiveSession.SetActualGuest(null,0);return true;
        }
    }
}
