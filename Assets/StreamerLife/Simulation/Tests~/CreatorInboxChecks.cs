using System;
using System.IO;
using System.Linq;
using StreamerLifeTrue;
internal static partial class SimulationSmoke
{
    static readonly string[] InboxContacts={"nika","kub","sova","grom","lenta","senya"};
    static bool Incoming(CreatorInviteStage stage)=>stage==CreatorInviteStage.IncomingPlay||stage==CreatorInviteStage.IncomingStream;
    static void WaitInbox(CareerService c,double target)
    {
        while(c.WorldMinutes+1e-7<target)c.AdvanceWorldTime(Math.Min(60,(target-c.WorldMinutes)/.6));
        Check(c.FlushWorldTime(),"commit active game time only");
    }
    static string NextInbox(CareerService c)
    {
        for(int i=0;i<300;i++)
        {
            string[] offers=InboxContacts.Where(x=>Incoming(c.Profile.GetCreatorInvite(x))).ToArray();
            if(offers.Length>1)throw new Exception("Several influencers interrupt at once");
            if(offers.Length==1)return offers[0];
            c.AdvanceWorldTime(30);
        }
        return null;
    }
    static void CreatorInboxChecks()
    {
        string path=Path.Combine(Path.GetTempPath(),"streamer-inbox-"+Guid.NewGuid().ToString("N"));var store=new CareerStore(path);var c=new CareerService(store);
        Check(c.StartNewCareer(false)&&c.SetFollowedCreator("kub",true)&&c.AddCreatorFriend("nika"),"friendship and mere follow remain independent");
        WaitInbox(c,c.WorldMinutes+1440);
        Check(InboxContacts.All(x=>!Incoming(c.Profile.GetCreatorInvite(x)))&&c.Profile.CreatorInviteNumber("nika")==0,"time and clicking friend/follow alone never invent relationship or unsolicited invite");
        Check(c.SendCreatorMessage("nika","Как насчёт игры на неделе?"),"actual two-way contact starts personal initiative");
        string id=NextInbox(c);Check(id=="nika"&&c.Profile.GetCreatorInvite(id)==CreatorInviteStage.IncomingPlay,"a familiar NPC proactively offers a real party without any career broadcast");
        long n=c.Profile.CreatorInviteNumber(id);double until=c.Profile.CreatorInviteUntil(id);
        Check(!c.IsBroadcastLive&&c.GetCreatorPresence(id)==CreatorPresence.Available&&c.Profile.CreatorMessages(id).Last().FromPlayer==false&&until>c.WorldMinutes,
            "invitation from actual online friend with a concrete unexpired window; no automatic game or fake payer");
        var refused=DealCopy(store);long initial=refused.Profile.Balance;int paid=refused.Profile.PaidSubscribers;
        Check(refused.ReplyToCreatorInvitation(id,n,false)&&!refused.ReplyToCreatorInvitation(id,n,true)&&refused.Profile.Balance==initial&&refused.Profile.IsCreatorFriend(id)&&refused.Profile.PaidSubscribers==paid,"decline freely, cannot reverse an already answered packet, no monetary or social penalty");
        long declinedNumber=refused.Profile.CreatorInviteNumber(id);WaitInbox(refused,refused.WorldMinutes+1440);Check(declinedNumber==refused.Profile.CreatorInviteNumber(id),"same NPC will not spam the next day");
        var timed=DealCopy(store);WaitInbox(timed,until+1);Check(timed.Profile.GetCreatorInvite(id)==CreatorInviteStage.Declined&&!timed.ReplyToCreatorInvitation(id,n,true)&&!timed.BeginCreatorSession(id),"actual game clock expires invitation without starting anything");
        c=new CareerService(store);Check(c.Profile.GetCreatorInvite(id)==CreatorInviteStage.IncomingPlay&&c.Profile.CreatorInviteNumber(id)==n&&c.Profile.CreatorInviteUntil(id)==until,"reload consumes no invitation window");
        Check(!c.ReplyToCreatorInvitation("kub",n,true)&&!c.ReplyToCreatorInvitation(id,n+1,true)&&!c.SendCreatorInvite(id,true)&&!c.ResolveCreatorInvite(id),"other person/stale action and old outbound resolver cannot accept incoming");
        using(var held=new FileStream(Path.Combine(path,"career.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None))
        {Check(!c.ReplyToCreatorInvitation(id,n,true)&&c.Profile.GetCreatorInvite(id)==CreatorInviteStage.IncomingPlay,"failed commit does not consume invitation or add phantom reply");}
        Check(c.ReplyToCreatorInvitation(id,n,true)&&!c.ReplyToCreatorInvitation(id,n,true)&&!c.Profile.CreatorSessionStarted(id)&&!c.IsBroadcastLive,"agreement is not an automatic start");
        var missed=DealCopy(store);WaitInbox(missed,until+1);Check(!missed.BeginCreatorSession(id),"accepted but unstarted time slot expires rather than using an offline friend");
        Check(c.BeginCreatorSession(id)&&!c.IsBroadcastLive&&c.Profile.CreatorSessionStarted(id)&&!c.RecordCreatorPracticeRound(id,n,1,true),"joint play stays offline, legacy solo callback is not teammate evidence");
        Check(!c.RecordCreatorTeamRound(id,n,1,false,2,0,0)&&!c.RecordCreatorTeamRound(id,n+1,1,true,2,2,6)&&!c.RecordCreatorTeamRound(id,n,2,true,2,2,5)&&!c.RecordCreatorTeamRound(id,n,1,true,-1,0,3),"no partner activity, stale identity or invalid scores cannot finish the session");
        using(var held=new FileStream(Path.Combine(path,"career.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None))
        {Check(!c.RecordCreatorTeamRound(id,n,1,true,3,2,7)&&c.Profile.LastCreatorTeamResult(id)==null&&c.Profile.CreatorSessionStarted(id),"atomic team score receipt after failed storage");}
        WaitInbox(c,until+60);Check(c.Profile.CreatorSessionStarted(id),"a match started on time can be finished after its appointment");
        Check(c.RecordCreatorTeamRound(id,n,1,true,3,2,7)&&!c.RecordCreatorTeamRound(id,n,1,true,3,2,7),"same real match can only settle once");
        c=new CareerService(store);var result=c.Profile.LastCreatorTeamResult(id);
        Check(result!=null&&result.InviteNumber==n&&result.TeamWon&&result.PartnerPoints==2&&result.PlayerPoints==3&&result.PartnerActions==7&&
            c.Profile.CreatorMessages(id).Last().Text.Contains("мои: 2")&&c.Profile.Balance==initial&&c.Profile.Subscribers==0&&
            c.Profile.PaidSubscribers==0&&c.Profile.SuccessfulCreatorCollaborations==0,"real personal contributions survive reload without invented money or audience");
        // Six contacts have independent shifts; only actual two-way contact earns a later approach.
        foreach(string friend in InboxContacts)if(friend!="nika")
        {Check(c.AddCreatorFriend(friend)&&c.SendCreatorMessage(friend,"Привет! Когда выходишь в эфир?"),"new local friend actual DM");}
        Check(c.StartFreeStream(97),"one actual stream for creators who prefer joint broadcasting");c.Advance(42);Check(c.FinishStream(),"finish actual first program");
        bool gotStudio=false;int varied=0;
        for(int k=0;k<1600&&!gotStudio;k++)
        {
            foreach(string friend in InboxContacts)c.PollCreatorReply(friend);
            var ids=InboxContacts.Where(x=>Incoming(c.Profile.GetCreatorInvite(x))).ToArray();
            if(ids.Length>1)throw new Exception("Two simultaneous incoming cards");
            if(ids.Length==1)
            {
                string sender=ids[0];long no=c.Profile.CreatorInviteNumber(sender);var kind=c.Profile.GetCreatorInvite(sender);
                if(kind==CreatorInviteStage.IncomingStream)
                {
                    Check(c.GetCreatorPresence(sender)==CreatorPresence.Available&&c.ReplyToCreatorInvitation(sender,no,true)&&!c.IsBroadcastLive&&c.BeginCreatorSession(sender)&&c.IsBroadcastLive,"NPC-studio offer requires prior real broadcasts; opens only on explicit begin");
                    Check(c.ActiveSession.ActualCreatorId==sender&&c.ActiveSession.ActualCreatorInvite==no,"authentic partner and exact offer are attached to this one broadcast");gotStudio=true;
                }
                else {Check(c.ReplyToCreatorInvitation(sender,no,false),"independent slots allow declining a different invitation");varied++;}
            }
            if(!gotStudio)c.AdvanceWorldTime(60);
        }
        Check(gotStudio&&c.Profile.IsValid(),"bounded inbox, preferences and valid public+local state");
        Console.WriteLine("Incoming practice, team receipt 3+2 / 7 partner actions, and inbound studio invitation proved; intermediate declines: "+varied);
    }
}
