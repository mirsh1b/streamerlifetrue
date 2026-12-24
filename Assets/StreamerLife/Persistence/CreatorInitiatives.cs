using System;
using System.Runtime.Serialization;

namespace StreamerLifeTrue
{
    [DataContract]
    public sealed class CreatorTeamResult
    {
        [DataMember] public long InviteNumber {get;private set;}
        [DataMember] public bool TeamWon {get;private set;}
        [DataMember] public int PlayerPoints {get;private set;}
        [DataMember] public int PartnerPoints {get;private set;}
        [DataMember] public int PartnerActions {get;private set;}
        [DataMember] public double AtMinute {get;private set;}
        internal CreatorTeamResult(long n,bool won,int player,int partner,int actions,double now)
        {InviteNumber=n;TeamWon=won;PlayerPoints=player;PartnerPoints=partner;PartnerActions=actions;AtMinute=now;}
        internal static bool ValidScore(int player,int partner,int actions)=>
            player>=0&&player<=10000&&partner>=0&&partner<=10000&&actions>=1&&actions<=100000;
    }

    public sealed partial class CareerProfile
    {
        public double CreatorInviteUntil(string id)=>Creator(id)?.InviteUntil??0;
        public CreatorTeamResult LastCreatorTeamResult(string id)=>Creator(id)?.TeamResult;
        internal static bool ValidInitiative(CreatorThread t,double now)
        {
            if(!StreamRules.IsFinite(t.MetAt)||!StreamRules.IsFinite(t.LastApproach)||!StreamRules.IsFinite(t.InviteUntil)||
                t.MetAt<0||t.MetAt>now+.0001||t.LastApproach<0||t.LastApproach>now+.0001||
                t.InviteUntil<0||t.InviteUntil>0&&(t.LastApproach<=0||t.InviteUntil<t.LastApproach||t.InviteUntil>t.LastApproach+180)||
                t.Trust<0||t.Trust>6||t.LastTrustDay<0||t.LastTrustDay>(long)(now/1440)+1)return false;
            if((t.Stage==CreatorInviteStage.IncomingPlay||t.Stage==CreatorInviteStage.IncomingStream)&&
                (t.Started||t.InviteUntil<=0||t.At!=t.LastApproach))return false;
            var r=t.TeamResult;
            return r==null||r.InviteNumber>0&&r.InviteNumber<=t.Number&&StreamRules.IsFinite(r.AtMinute)&&
                r.AtMinute>=0&&r.AtMinute<=now+.0001&&CreatorTeamResult.ValidScore(r.PlayerPoints,r.PartnerPoints,r.PartnerActions);
        }
    }

    public sealed partial class CareerService
    {
        private static readonly string[] InitiativeCreators={"nika","kub","sova","grom","lenta","senya"};
        private static readonly string[] PracticeInvitations={
            "Есть время на «Контур»? Сыграли бы сегодня за одну команду.",
            "Освободился до следующего эфира. Залетаешь со мной в командный «Контур»?",
            "Я у компьютера. Как насчёт одной тихой партии вдвоём?",
            "Собираю команду на «Контур». Есть слот, пойдёшь?",
            "У меня перерыв между делами. Составишь пару в «Контуре»?",
            "Я уже в игровом настроении. Заходим вдвоём в «Контур»?"};
        private static readonly string[] StudioInvitations={
            "Я сейчас у студии. Проведём эфир вдвоём?",
            "Хочешь сегодня обсудить прошлый матч в прямом эфире?",
            "Есть тихое окно на разговорный эфир. Подключишься?",
            "Можем вместе выйти в эфир. Как тебе такое на сегодня?",
            "Освободился микрофон. Давай соберём общий эфир?",
            "Я на связи до следующего дела. Устроим совместный стрим?"};
        private static bool IsIncoming(CreatorInviteStage s)=>s==CreatorInviteStage.IncomingPlay||s==CreatorInviteStage.IncomingStream;
        private static bool IsAvailableForIncoming(string id,bool stream,double now)
        {var p=CreatorPresenceAt(id,now);return p==CreatorPresence.Available||!stream&&p==CreatorPresence.Playing;}
        private static void StrengthenContact(CreatorThread t,double now)
        {
            long day=(long)(now/1440)+1;
            if(t.LastTrustDay==day)return;
            t.LastTrustDay=day;t.Trust=Math.Min(6,t.Trust+1);
        }
        // This runs with an otherwise necessary atomic career save on advancing *game* time;
        // no timer/network, no modal UI, no extra writes, no rolls when the contact window opens.
        private static void AdvanceCreatorInitiatives(CareerProfile c)
        {
            double now=c.SavedWorldMinutes,lastGlobal=0;bool busy=false;
            foreach(var id in InitiativeCreators)
            {
                var t=c.Creator(id);if(t==null)continue;
                lastGlobal=Math.Max(lastGlobal,t.LastApproach);
                if(t.InviteUntil>0&&!t.Started&&now>t.InviteUntil&&
                    (IsIncoming(t.Stage)||t.Stage==CreatorInviteStage.AcceptedPlay||t.Stage==CreatorInviteStage.AcceptedStream))
                {
                    t.Stage=CreatorInviteStage.Declined;t.Add("Наше окно уже прошло. Как-нибудь в другой раз!",false,now);
                }
                busy|=t.Stage==CreatorInviteStage.AcceptedPlay||t.Stage==CreatorInviteStage.AcceptedStream||
                    t.Stage==CreatorInviteStage.PendingPlay||t.Stage==CreatorInviteStage.PendingStream||IsIncoming(t.Stage);
            }
            if(busy||lastGlobal>0&&now-lastGlobal<24*60)return;
            long day=(long)Math.Floor(now/1440);
            CreatorThread choice=null;bool chooseStream=false;double chooseEnd=0,bestSlot=double.MaxValue;
            for(int i=0;i<InitiativeCreators.Length;i++)
            {
                var id=InitiativeCreators[i];var t=c.Creator(id);
                if(t==null||t.Number>=1000000000||now-t.MetAt<180||
                    (t.Trust==0&&t.Stage!=CreatorInviteStage.Completed)||
                    (t.Number>0&&now-t.At<4*60)||(t.LastApproach>0&&now-t.LastApproach<3*1440))continue;
                // Deterministic, per-career contact availability. Two small windows within the
                // creator's normal working shift, not an all-day invitation from an offline NPC.
                // Include yesterday: an evening creator can still be available after midnight.
                for(long workDay=Math.Max(0,day-1);workDay<=day;workDay++)
                {
                    uint seed=unchecked((uint)StableSeed(c.CareerId,unchecked((int)(workDay*19+i*239+421))));
                    int shift=CreatorShiftStart[i]*60;double slot=workDay*1440+shift+((seed&1)==0?24:240)+(seed>>1)%8;
                    double end=workDay*1440+shift+((seed&1)==0?119:299);
                    if(now<slot||now>end-14||slot<t.MetAt+180||slot>=bestSlot)continue;
                    bool likesStudio=i==0||i==2||i==4;
                    bool stream=c.CompletedStreams>0&&(likesStudio?(seed%4!=0):(t.Trust>=2&&seed%4==0));
                    if(!IsAvailableForIncoming(id,stream,now))continue;
                    choice=t;chooseStream=stream;chooseEnd=end;bestSlot=slot;
                }
            }
            if(choice==null)return;
            choice.Number++;choice.At=now;choice.LastApproach=now;choice.InviteUntil=chooseEnd;
            choice.Started=false;choice.Session=0;choice.StartSeconds=0;choice.Evidence=0;
            choice.Stage=chooseStream?CreatorInviteStage.IncomingStream:CreatorInviteStage.IncomingPlay;
            int author=CareerProfile.CreatorIndex(choice.Id);choice.Add(chooseStream?StudioInvitations[author]:PracticeInvitations[author],false,now);
        }

        public bool ReplyToCreatorInvitation(string id,long inviteNumber,bool accept)
        {
            var row=Profile.Creator(id);
            if(!CanUseMessenger||row==null||row.Number!=inviteNumber||!IsIncoming(row.Stage))return false;
            bool stream=row.Stage==CreatorInviteStage.IncomingStream;
            if(WorldMinutes>row.InviteUntil||!IsAvailableForIncoming(id,stream,WorldMinutes))
                return Fail("Это окно уже закончилось.");
            var c=HouseholdCandidate();var t=c.Creator(id);
            t.Stage=accept?(stream?CreatorInviteStage.AcceptedStream:CreatorInviteStage.AcceptedPlay):CreatorInviteStage.Declined;
            t.Add(accept?(stream?"Давай, открою студию.":"Я за. Зайду в командное лобби."):"Не сегодня, спасибо за приглашение.",true,WorldMinutes);
            // Agreement never opens an app, starts a stream or pays the player.
            return Save(c);
        }

        // One genuine finished team round, never an independent player's solo practice.
        // The arcade caller validates its physical actor identity and Done before this boundary.
        public bool RecordCreatorTeamRound(string id,long inviteNumber,int roundNumber,bool teamWon,int playerPoints,int partnerPoints,int partnerActions)
        {
            var row=Profile.Creator(id);
            if(!CanUseMessenger||row==null||row.Stage!=CreatorInviteStage.AcceptedPlay||!row.Started||
                row.Number!=inviteNumber||roundNumber!=1||!CreatorTeamResult.ValidScore(playerPoints,partnerPoints,partnerActions))return false;
            var c=HouseholdCandidate();var t=c.Creator(id);
            t.TeamResult=new CreatorTeamResult(inviteNumber,teamWon,playerPoints,partnerPoints,partnerActions,WorldMinutes);
            t.Stage=CreatorInviteStage.Completed;t.Started=false;StrengthenContact(t,WorldMinutes);
            t.Add((teamWon?"Сработались! Команда победила.":"Не дожали в этот раз.")+
                " Твои очки: "+playerPoints+", мои: "+partnerPoints+".",false,WorldMinutes);
            return Save(c);
        }
    }
}
