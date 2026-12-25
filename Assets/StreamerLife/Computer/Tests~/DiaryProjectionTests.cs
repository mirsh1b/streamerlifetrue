using System;
using System.IO;
using StreamerLifeTrue;

internal static class DiaryProjectionTests
{
    internal static void Run(Action<bool,string> check)
    {
        void Page(int total,int requested,int page,int pages,int start,int end){
            var s=new DiaryPageSlice(total,requested,5);
            check(s.Page==page&&s.Pages==pages&&s.Start==start&&s.End==end,"actual diary pager "+total+"/"+requested);
        }
        Page(0,20,0,1,0,0);Page(1,-8,0,1,0,1);Page(6,1,1,2,5,6);
        Page(20,0,0,4,0,5);Page(20,1,1,4,5,10);Page(20,2,2,4,10,15);Page(20,3,3,4,15,20);Page(20,int.MaxValue,3,4,15,20);
        string temporary=Path.Combine(Path.GetTempPath(),"volna-diary-projection-"+Guid.NewGuid().ToString("N"));
        try{
            var c=new CareerService(new CareerStore(temporary));check(c.StartNewCareer(false),"real fresh diary");
            check(DeskDiaryProjection.LatestSource(c.Profile.History,1)==null,"no fictitious source on empty week");
            long wallet=c.Profile.Balance;
            for(int i=0;i<22;i++){
                check(c.SetBroadcastDraft("Запись "+(i+1),"contour","none")&&c.StartStream(i+843),"actual optional draft and start");
                c.Advance(.4);
                check(c.FinishStream(),"actual tiny stream result settled");
            }
            var p=c.Profile;
            check(p.History.Count==20&&p.History[0].Id==22&&p.History[19].Id==3,"last 20 real records");
            var source=DeskDiaryProjection.LatestSource(p.History,p.BroadcastWeeks[0].WeekIndex);
            check(source==p.History[0]&&source.Recap!=null,"latest retained source selected from actual weekly ledger");
            check(DeskDiaryProjection.LatestSource(p.History,999999)==null,"no manufactured source for absent/expired week");
            int evidence=DeskDiaryProjection.EvidencePage(source.Recap,1);
            check(evidence==source.Recap.Events.Count-1&&source.Recap.Events[evidence].Id==source.Recap.InsightEventId,"actual short-stream insight resolves to recorded ending event");
            for(int i=0;i<6;i++)DeskDiaryProjection.LatestSource(c.Profile.History,source.Recap.WeekIndex);
            check(p.Balance==wallet&&p.CompletedStreams==22&&c.ActiveSession==null,"viewing diary cannot earn, charge or settle");
            var loaded=new CareerService(new CareerStore(temporary));
            check(loaded.Profile.History.Count==20&&loaded.Profile.BroadcastWeeks[0].CompletedStreams==22&&DeskDiaryProjection.LatestSource(loaded.Profile.History,1).Id==22,"projection survived file-backed reload");

            // A real free broadcast must produce both kinds of income before checking the displayed rows.
            var high=CareerProfile.New();
            high.AnonymousFollowers=5000000;high.LifetimeFollows=5000000;high.Reputation=85;
            var highStore=new CareerStore(Path.Combine(temporary,"large"));
            check(highStore.Commit(high,null,CareerLoadStatus.Missing,true,out _),"isolated large-channel calibration");
            var live=new CareerService(highStore);
            check(live.StartFreeStream(4813)&&live.SetMicGain(.55)&&live.SetFreeStreamGame(true),"real streamed game for weekly platform breakdown");
            for(int sec=0;sec<600;sec+=2){
                live.Advance(2);if(sec%6==0)live.RecordFpsShot(true,true);
                if(sec%40==0&&sec>0)live.RecordFpsRound(true);
                if(live.ActiveSession.ActiveQuestion!=null)live.AnswerQuestion();
            }
            check(live.FinishStream(),"settled once before reading week");
            live=new CareerService(highStore);var week=live.Profile.BroadcastWeeks[0];var episode=live.Profile.History[0];
            check(week.GrossDonationsRubles>0&&week.GrossPaidSubscriptionsRubles>0&&
                episode.GrossDonationsRubles==week.GrossDonationsRubles&&episode.GrossPaidSubscriptionsRubles==week.GrossPaidSubscriptionsRubles&&
                episode.PlatformFeeRubles==week.PlatformFeeRubles&&episode.PayoutRubles==week.PayoutRubles&&
                week.GrossDonationsRubles+week.GrossPaidSubscriptionsRubles-week.PlatformFeeRubles==live.Profile.PendingDonations,
                "positive donations plus paid memberships minus single platform fee reconcile to actual credited amount");
            check(DeskDiaryProjection.WeekSettlement(week)=="Донаты: "+StreamRules.Rubles(episode.GrossDonationsRubles)+"\n"+
                "Платные подписки: "+StreamRules.Rubles(episode.GrossPaidSubscriptionsRubles)+"\n"+
                "Комиссия платформы: "+StreamRules.Rubles(episode.PlatformFeeRubles)+"\n"+
                "Начислено на счёт: "+StreamRules.Rubles(episode.PayoutRubles),"weekly breakdown labels every actual movement");
            check(episode.AnonymousPeakViewers>0&&DeskDiaryProjection.WeekKnownVisits(week)=="Визиты известных зрителей: новые "+
                episode.Recap.NewViewers+", повторные "+episode.Recap.ReturningViewers+".",
                "anonymous audience is not falsely included in identified visits");
            Console.WriteLine("Weekly platform journal: "+week.GrossDonationsRubles+" + "+week.GrossPaidSubscriptionsRubles+
                " - "+week.PlatformFeeRubles+" = "+week.PayoutRubles+" RUB, actual persisted settlement.");
        }finally{if(Directory.Exists(temporary))Directory.Delete(temporary,true);}
    }
}
