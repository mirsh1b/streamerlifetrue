using System;
using System.IO;
using StreamerLifeTrue;

internal static class CreatorAppBoundaryTests
{
    static void Expect(bool ok,string label){if(!ok)throw new Exception("PC creator app: "+label);}
    public static void Run()
    {
        var dir=Path.Combine(Path.GetTempPath(),"sl-private-creator-ui-"+Guid.NewGuid().ToString("N"));
        try{
            var store=new CareerStore(dir);var service=new CareerService(store);Expect(service.StartNewCareer(false),"isolated save");
            int start=service.Profile.Balance;Expect(service.SetFollowedCreator("nika",true)&&!service.Profile.IsCreatorFriend("nika")&&service.Profile.Subscribers==0,"watch list independent of friendship, followers and money");
            Expect(service.AddCreatorFriend("nika")&&service.SendCreatorInvite("nika",false),"invite scheduled NPC");
            service.AdvanceWorldTime(12);Expect(service.ResolveCreatorInvite("nika")&&service.BeginCreatorSession("nika")&&!service.IsBroadcastLive,"real offline practice");
            var round=new ContourRound(17,0,_=>0);long id=service.Profile.CreatorInviteNumber("nika");
            Expect(!CreatorPracticeReceipt.Record(service,"nika",id,round),"unfinished round cannot settle");
            for(int i=0;i<12000&&!round.Done;i++)round.Advance(1.0/60,0,0);
            Expect(round.Done&&!CreatorPracticeReceipt.Record(service,"nika",id+1,round),"wrong invitation refused even with complete match");
            Expect(CreatorPracticeReceipt.Record(service,"nika",id,round)&&!CreatorPracticeReceipt.Record(service,"nika",id,round),"one real result, one receipt");
            var one=new LocalChannelMatch();var two=new LocalChannelMatch();
            one.Observe(3,711.05);one.Observe(3,711.27);two.Observe(3,711.27);
            Expect(one.Match.Tags==two.Match.Tags&&one.Match.RivalTags==two.Match.RivalTags&&one.Match.Cells==two.Match.Cells&&Math.Abs(one.Match.Yaw-two.Match.Yaw)<1e-6,"reopening shows actual same simulated moment");
            one.Observe(3,710.1);two=new LocalChannelMatch();two.Observe(3,710.1);
            Expect(Math.Abs(one.Match.Yaw-two.Match.Yaw)<1e-6&&one.Match.Cells==two.Match.Cells,"seek/reopen before previous position starts deterministic match");
            var reload=new CareerService(store);
            Expect(reload.Profile.FollowsCreator("nika")&&reload.Profile.GetCreatorInvite("nika")==CreatorInviteStage.Completed
                &&reload.Profile.Balance==start&&reload.Profile.CompletedStreams==0&&!reload.IsBroadcastLive,"viewing and practice do not force a live stream, payment or external application");
            Expect(!reload.SendChannelMessage("Добрый вечер!")&&reload.StartFreeStream(110,"Общение"),"public input is offline until a real live session");
            var s=reload.ActiveSession;var q=s.ActiveQuestion;int before=s.Chat.Count;
            Expect(!reload.SendChannelMessage("/ban nika")&&reload.SendChannelMessage("Добрый вечер!")&&!reload.SendChannelMessage("Добрый вечер!"),"public channel rejects commands and duplicate messages");
            var post=s.Chat[s.Chat.Count-1];Expect(s.Chat.Count==before+1&&post.ViewerId==-1&&post.Text=="Добрый вечер!"&&ReferenceEquals(q,s.ActiveQuestion)&&s.GrossDonationsRubles==0&&reload.Profile.Balance==start,"real host post creates neither fake viewers nor payments or question completion");
            Console.WriteLine("Creator apps: same-time spectator playback, persistent follows, real offline match, no duplicate result: PASS.");
        }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
}
