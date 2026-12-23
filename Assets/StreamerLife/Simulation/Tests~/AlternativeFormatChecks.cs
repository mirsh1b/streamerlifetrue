using System;
using System.IO;
using System.Linq;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    private static void AlternativeFormatChecks()
    {
        string directory=Path.Combine(Path.GetTempPath(),"streamer-formats-"+Guid.NewGuid().ToString("N"));
        var store=new CareerStore(directory);var c=new CareerService(store);
        Check(c.StartNewCareer(false)&&BroadcastRules.IsFormatAvailable(c.Profile,"sound_workshop",out _)&&
            BroadcastRules.IsFormatAvailable(c.Profile,"channel_questions",out _)&&
            !BroadcastRules.IsFormatAvailable(c.Profile,"result_review",out string reason)&&reason.Contains("сохранённого"),
            "sound/questions available from first career; actual recorded arena evidence required for review, no milestone");
        Check(!c.SetBroadcastDraft("Разбор","result_review","none")&&
            !c.SetBroadcastDraft("Мастерская","sound_workshop","win_round"),"invalid material/precondition rejected before save");
        Check(c.SetBroadcastDraft("Звук A/B","sound_workshop","none")&&c.StartStream(979),
            "real workshop uses common authoritative broadcast");
        var session=c.ActiveSession;var activity=session.FormatActivity;
        Check(activity is SoundWorkshopRun&&!session.UsesFps&&!session.UsesEntertainment&&
            activity.DurationSeconds==72&&activity.Current!=null&&!c.RecordFpsShot(true,true)&&!c.Sort(ParcelShape.Circle),
            "format has no hidden FPS/parcel gameplay or second timer");
        var first=activity.Current;
        int choice=first.Options[0].Appropriate?0:1;
        Check(!c.ChooseFormatOption(first.Id,choice)&&c.InspectFormatOption(first.Id,0)&&
            !c.ChooseFormatOption(first.Id,choice)&&c.InspectFormatOption(first.Id,1)&&
            c.ChooseFormatOption(first.Id,choice)&&!c.ChooseFormatOption(first.Id,choice),
            "both actual samples inspected, one validated choice in each window");
        c.Advance(0);
        Check(activity.ElapsedSeconds==0&&activity.Answered==1,"pause no separate activity time");
        c.Advance(18);
        var task2=activity.Current;
        Check(task2!=null&&task2.Id!=first.Id&&!c.ChooseFormatOption(first.Id,0),"stale choice rejected");
        // Let second task expire, select wrong third, inspect and answer correct fourth.
        c.Advance(18);
        Check(activity.Missed==1,"actual expired 18s window counted once");
        var third=activity.Current;int wrong=third.Options[0].Appropriate?1:0;
        Check(c.InspectFormatOption(third.Id,0)&&c.InspectFormatOption(third.Id,1)&&
            c.ChooseFormatOption(third.Id,wrong),"actual wrong choice");
        c.Advance(18);
        var fourth=activity.Current;int right=fourth.Options[0].Appropriate?0:1;
        Check(c.InspectFormatOption(fourth.Id,0)&&c.InspectFormatOption(fourth.Id,1)&&
            c.ChooseFormatOption(fourth.Id,right),"fourth actual choice");
        c.Advance(18);
        Check(activity.IsComplete&&activity.Answered==3&&activity.Correct==2&&activity.Missed==1&&
            c.ActiveSession==session&&session.ElapsedSeconds==72&&c.Profile.CompletedStreams==0,
            "72s activity complete does NOT separately settle common 150s broadcast");
        c.Advance(8);
        Check(activity.ElapsedSeconds==72&&session.ElapsedSeconds==80,"finished sub-activity stays frozen while real chat/stream time remains");
        Check(c.FinishStream()&&!c.FinishStream(),"one explicit common settlement");
        var recap=c.Profile.History[0];
        Check(recap.Recap.FormatId=="sound_workshop"&&recap.FormatAnswered==3&&recap.FormatCorrect==2&&
            recap.FormatMissed==1&&recap.Recap.FormatOutcomes.Count==4&&recap.FpsShots==0&&recap.CorrectSorts==0&&
            recap.Recap.Events.Any(e=>e.Kind==BroadcastEventKind.FormatTaskCorrect)&&
            recap.Recap.Events.Any(e=>e.Kind==BroadcastEventKind.FormatTaskMissed),
            "real task outcomes/feedback/timeline saved, no fabricated round or payout");
        var reloaded=new CareerService(store);
        Check(reloaded.Profile.History[0].Recap.FormatOutcomes.Count==4&&
            reloaded.Profile.History[0].Recap.FormatOutcomes[1].Option==-1,
            "format evidence and expired option persist in one diary");
        Check(reloaded.SetBroadcastDraft("Контур","contour","none")&&reloaded.StartStream(880),"switch optional real format");
        Check(reloaded.RecordFpsShot(true,true),"actual new format action");
        Check(reloaded.ActiveSession.VarietyBonusApplied&&
            reloaded.ActiveSession.DiaryEvents.Any(e=>e.Kind==BroadcastEventKind.VarietyObserved),
            "small voluntary variety observation only after real action, never selecting title");
        reloaded.Advance(35);
        Check(reloaded.RecordFpsRound(true,0)&&reloaded.FinishStream(),"save actual arena moment for review");
        Check(BroadcastRules.IsFormatAvailable(reloaded.Profile,"result_review",out _),"review becomes available from real event, not time/rank");
        int arenaId=reloaded.Profile.History[0].Id;
        Check(reloaded.SetBroadcastDraft("Разбор","result_review","none")&&reloaded.StartStream(990),"start actual saved-result review");
        var review=reloaded.ActiveSession.FormatActivity;var task=review.Current;
        Check(review is ResultReviewRun&&task.Options.All(o=>o.SourceStreamId==arenaId&&o.SourceEventId>0),
            "review options reference existing persisted arena event, never fake video");
        int chosen=task.Options[0].Appropriate?0:1;
        Check(reloaded.ChooseFormatOption(task.Id,chosen),"review answer accepted");
        reloaded.Advance(1);
        Check(reloaded.FinishStream(),"end review early freely");
        var reviewResult=reloaded.Profile.History[0];
        var evidence=reviewResult.Recap.FormatOutcomes.Single();
        Check(evidence.SourceStreamId==arenaId&&evidence.SourceEventId>0&&evidence.Correct&&
            reviewResult.FormatAnswered==1&&reviewResult.FormatMissed==0,
            "early exit doesn't invent future losses or completed tasks");
        Check(reloaded.SetBroadcastDraft("Вопросы","channel_questions","answer_questions")&&reloaded.StartStream(674),
            "start question format from actual channel history");
        var qSession=reloaded.ActiveSession;var q=(ChannelQuestionsRun)qSession.FormatActivity;
        Check(q.Current==null,"no question fabricated before real viewer offer");
        reloaded.Advance(.05);
        var offered=q.Current;
        Check(offered!=null&&q.CurrentViewerId>=0&&qSession.Viewers>0&&qSession.ActiveQuestion==null,
            "question from actual active viewer, ordinary chat question disabled");
        Check(!reloaded.InspectFormatOption(offered.Id,0)&&!reloaded.AnswerQuestion(),"no duplicate ordinary question control");
        int response=offered.Options[0].Appropriate?0:1;
        Check(reloaded.ChooseFormatOption(offered.Id,response)&&
            !reloaded.ChooseFormatOption(offered.Id,response)&&q.CurrentAnswered,
            "actual question choice accepted once");
        for(int i=0;i<600;i++)
        {
            reloaded.Advance(.1);
            if(q.Current!=null&&q.CanChoose)
            {
                int answer=q.Current.Options[0].Appropriate?0:1;
                reloaded.ChooseFormatOption(q.Current.Id,answer);
            }
        }
        Check(reloaded.FinishStream(),"one question-format settlement");
        var qResult=reloaded.Profile.History[0];
        Check(qResult.FormatQuestionAnswers==qResult.FormatAnswered&&qResult.FormatAnswered>=1&&
            qResult.FpsShots==0&&qResult.Answers==0&&
            qResult.Recap.GoalAchieved==(qResult.FormatAnswered>=2),
            "optional question plan is grounded in real addressed viewers, no fictitious ordinary answer");
        var final=new CareerService(store);
        Check(final.Profile.CompletedStreams==4&&final.Profile.Version==CareerProfile.CurrentVersion&&
            final.Profile.History[0].Recap.FormatOutcomes.Count==qResult.FormatAnswered+qResult.FormatMissed,
            "combined format history persists with schema v4");
        // Real alternative format accuracy affects reputation rather than an absent FPS score.
        double[] rep=new double[2];
        for(int i=0;i<2;i++)
        {
            var profile=CareerProfile.New();
            BroadcastRules.TryDraft("Тест качества","sound_workshop","none",out var draft);
            var practice=new StreamSession(1,1111,0,20,0,false,.55,profile.KnownViewerIds,
                profile.FollowerIds,profile.ArenaSnapshot(),draft:draft,history:profile.History);
            for(int j=0;j<4;j++)
            {
                var current=practice.FormatActivity.Current;
                int rightIndex=current.Options[0].Appropriate?0:1;
                Check(practice.InspectFormatOption(current.Id,0)&&practice.InspectFormatOption(current.Id,1)&&
                    practice.ChooseFormatOption(current.Id,i==0?rightIndex:1-rightIndex),"actual task-choice quality fixture");
                practice.Advance(18);
            }
            practice.Advance(78);
            Check(profile.ApplyFinished(practice,practice.Freeze())&&profile.IsValid(),"actual task-quality settlement");
            rep[i]=profile.Reputation;
        }
        Check(rep[0]>rep[1],"alternative-format skill contributes to real reputation while no FPS score exists");
        Console.WriteLine("Update02 domain QA: sample comparison, actual expiry, common stream, recorded review evidence, active-viewer questions, voluntary variety and save.");
    }
}
