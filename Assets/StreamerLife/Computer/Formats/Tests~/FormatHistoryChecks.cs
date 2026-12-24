using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StreamerLifeTrue;

internal static class FormatHistoryChecks
{
    static int checks;
    static void Check(bool yes,string message){if(!yes)throw new InvalidOperationException(message);checks++;}
    public static void Main()
    {
        string dir=Path.Combine(Path.GetTempPath(),"streamer-format-evidence-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var career=new CareerService(new CareerStore(dir));
            Check(career.StartNewCareer(false),"isolated true profile");
            Check(!ResultReviewRun.IsAvailable(career.Profile.History),"no invented replay for new career");
            Check(career.StartStream(784),"actual arena broadcast");
            Check(career.RecordFpsShot(true,true,false),"accepted actual hit/kill domain call");
            career.Advance(ArenaRules.MinimumValidRoundSeconds+.25);
            Check(career.RecordFpsRound(true,0),"accepted actual won round");
            career.Advance(1.0);Check(career.FinishStream(),"real domain settles once");
            var result=career.Profile.History[0];Check(result.Recap!=null&&result.Recap.Events.Count>=4,"stored event source");
            Check(ResultReviewRun.IsAvailable(career.Profile.History),"review real record unlocked");
            long wallet=career.Profile.Balance, pending=career.Profile.PendingDonations;long revision=career.Profile.Revision;
            var eventIds=new HashSet<int>(result.Recap.Events.Select(e=>e.Id));
            for(int seed=1;seed<=64;seed++)
            {
                var review=new ResultReviewRun(seed,career.Profile.History);
                for(int sec=0;sec<72;sec+=24)
                {
                    review.AdvanceTo(sec);var task=review.Current;Check(task!=null&&!task.RequiresComparison,"review only actual text");
                    foreach(var option in task.Options)Check(option.SourceStreamId==result.Id&&eventIds.Contains(option.SourceEventId)&&option.ClipId==null,"references real event; no pretend replay");
                    int selected=task.Options[0].Appropriate?0:1;
                    Check(review.Choose(task.Id,selected)&&!review.Choose(task.Id,selected),"one interpretation each real moment");
                    var awarded=review.Outcomes.Last();Check(awarded.SourceStreamId==result.Id&&eventIds.Contains(awarded.SourceEventId)&&awarded.Correct,"result preserves source event ID");
                }
                review.AdvanceTo(72);Check(review.IsComplete&&review.Answered==3&&review.Missed==0,"completed actual review");
            }
            // Explicit injected test identity demonstrates the pure activity cannot create a crowd by
            // itself. StreamSession owns the separate active-audience filter in the integrated game.
            var q=new ChannelQuestionsRun(36,career.Profile.History);q.AdvanceTo(5);
            Check(q.Current==null&&q.Outcomes.Count==0,"no actual viewer offer, empty source");
            Check(!q.TryOffer(-1,"зритель",false)&&!q.TryOffer(15,"\n",false),"invalid offers rejected");
            Check(q.TryOffer(17,"Локальный зритель",true),"only explicit identity creates question");
            var current=q.Current;Check(current.Prompt.Contains("Снова заглянул")&&current.Evidence.Contains("Эфир №"+result.Id),"returning context from real last recap");
            Check(!q.TryOffer(18,"Другой зритель",false)&&!q.Choose(current.Id+1,0),"concurrent/stale blocked");
            int right=current.Options[0].Appropriate?0:1;Check(q.Choose(current.Id,right)&&q.Correct==1&&!q.Choose(current.Id,right),"one real answer");
            q.WithdrawViewer(17);Check(q.Current==null&&q.Missed==0,"answered viewer leaving is not missed");
            q.AdvanceTo(9);Check(!q.TryOffer(17,"Локальный зритель",true)&&q.TryOffer(18,"Другой зритель",false),"avoid same identity repeated within one show");
            q.WithdrawViewer(18);Check(q.Missed==1&&q.Outcomes.Last().Option==-1,"departed viewer closes real window");
            q.AdvanceTo(20);Check(q.TryOffer(19,"Третий зритель",false),"next actual identity");
            q.Freeze();Check(q.Current==null&&!q.TryOffer(20,"Зритель",true)&&q.Missed==1,"early exit not fictional misses");
            Check(career.Profile.Balance==wallet&&career.Profile.PendingDonations==pending&&career.Profile.Revision==revision,"pure formats never touch wallet, revision or settlement");
            var reloaded=new CareerService(new CareerStore(dir));Check(reloaded.HasSave&&ResultReviewRun.IsAvailable(reloaded.Profile.History)&&reloaded.Profile.Revision==revision,"same actual evidence after reload");
            Console.WriteLine($"PASS {checks} actual stored-event and question-state checks; isolated real CareerStore, no Unity capture or actual audience integration claim.");
        }
        finally {Directory.Delete(dir,true);}
    }
}
