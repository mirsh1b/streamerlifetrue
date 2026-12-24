#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Explicit isolated native test only. Drive ordinary buttons on the actual screen, and
    // use the actual Contour simulation for a real previous-round fixture. Never fabricate a recap.
    internal static class FormatProbeJourney
    {
        internal static IEnumerator Run(DeskFormatProbeContext c)
        {
            c.Page("Studio");
            yield return c.Click("Подготовить черновик");yield return c.Click("Запустить черновик");c.Page("Live");
            var seedSession=c.Career.ActiveSession;
            c.Check("format review prerequisite actual contour stream",seedSession!=null&&seedSession.UsesFps);
            var duel=new ContourRound(462,0,c.Career.ArenaLevel);
            for(int i=0;i<35*60;i++)
            {
                c.Career.Advance(1.0/60);duel.Advance(1.0/60,0,0);
                if(duel.Done||!duel.Bots[0].Active)continue;
                var d=duel.Bots[0].Center-duel.Eye;
                double yaw=Math.Atan2(d.X,d.Z)*180/Math.PI;
                double pitch=Math.Atan2(d.Y,Math.Sqrt(d.X*d.X+d.Z*d.Z))*180/Math.PI;
                duel.Look(yaw-duel.Yaw,pitch-duel.Pitch);
                var pulse=duel.Fire();if(pulse.Fired)c.Check("actual contour pulse fixture",c.Career.RecordFpsShot(pulse.Hit,pulse.Tagged,pulse.Precision));
            }
            c.Check("actual completed contour model round",duel.Done&&c.Career.RecordFpsRound(duel.Won,0));
            c.Refresh();yield return Finish(c);
            var source=c.Career.Profile.History[0];
            c.Check("review availability from actual result",source.Recap!=null&&ResultReviewRun.IsAvailable(c.Career.Profile.History));

            c.Check("all 16 original PCM clips actually imported in Unity",new WorkshopAudioBank().AllClipsValid());
            yield return Start(c,"sound_workshop");
            var run=c.Career.ActiveSession.FormatActivity;
            c.Check("real workshop owns actual activity",run is SoundWorkshopRun&&!c.Career.ActiveSession.UsesFps&&run.Current!=null);
            var q=run.Current;double before=c.Career.ActiveSession.ElapsedSeconds;
            yield return c.Click("Без звука Вариант A");yield return c.Click("Без звука Вариант B");
            c.Check("caption-only comparison uses the actual activity",run.InspectedMask==3&&run.CanChoose&&run.Answered==0);
            int right=q.Options[0].Appropriate?0:1;
            yield return c.Click("Выбрать Вариант "+(right==0?"A":"B"));
            c.Check("one actual answer, no duplicate",run.Answered==1&&run.Correct==1&&!c.Career.ChooseFormatOption(q.Id,right));
            for(int step=0;step<4&&c.ActivePage()=="Live";step++)c.Check("pause via ordinary escape",c.Escape());c.Page("Pause");c.Advance(2);
            c.Check("workshop stopped on real pause",c.Career.ActiveSession.ElapsedSeconds==before&&run.Current.Id==q.Id);
            yield return c.Click("Продолжить эфир");c.Page("Live");c.Check("same source state across rebuilt panel",ReferenceEquals(run,c.Career.ActiveSession.FormatActivity)&&run.Answered==1);
            c.Advance(18.2);c.Check("next window on active time",run.Current!=null&&run.Current.Id!=q.Id);
            c.Advance(18.1);c.Check("actual missed choice counted once",run.Missed==1);
            int prior=c.Career.Profile.CompletedStreams;yield return Finish(c);
            c.Check("one settled workshop result",c.Career.Profile.CompletedStreams==prior+1&&c.Career.ActiveSession==null&&c.Career.Profile.History[0].Recap.FormatId=="sound_workshop");

            yield return Start(c,"result_review");var review=c.Career.ActiveSession.FormatActivity;
            c.Check("actual review activity",review is ResultReviewRun&&review.Current!=null&&!review.Current.RequiresComparison);
            var moment=review.Current;right=moment.Options[0].Appropriate?0:1;
            yield return c.Click("Выбрать "+moment.Options[right].Label);
            c.Check("review answer retains exact actual prior event and no video",review.Outcomes.Count==1&&review.Outcomes[0].SourceStreamId==source.Id&&review.Outcomes[0].SourceEventId>0&&review.Outcomes[0].Correct);
            yield return Finish(c);
            c.Check("one settled review result",c.Career.Profile.History[0].Recap.FormatId=="result_review"&&c.Career.ActiveSession==null);

            bool answered=false;
            for(int attempt=0;attempt<3&&!answered;attempt++)
            {
                yield return Start(c,"channel_questions");var questions=c.Career.ActiveSession.FormatActivity as ChannelQuestionsRun;
                c.Check("actual question activity",questions!=null&&questions.Current==null);
                while(questions.ElapsedSeconds<questions.DurationSeconds&&!answered)
                {
                    c.Advance(.4);var task=questions.Current;
                    if(task==null)continue;
                    c.Check("question has a domain-supplied viewer identity",questions.CurrentViewerId>=0);
                    right=task.Options[0].Appropriate?0:1;yield return c.Click("Выбрать "+task.Options[right].Label);
                    c.Check("actual contextual question answered",questions.Answered>=1&&questions.Outcomes[questions.Outcomes.Count-1].Correct);answered=true;
                }
                if(!answered)c.Check("real silent audience not filled with fictitious questions",questions.Answered==0&&questions.Current==null);
                yield return Finish(c);
            }
            if(!answered)Debug.Log("STL_FORMAT_QUESTION_ANSWER_NOT_EXERCISED: actual test broadcasts had no eligible live viewer; do not claim answer UI pass.");
            c.Check("format probe settled all sessions without lingering state",c.Career.ActiveSession==null);
        }
        private static IEnumerator Start(DeskFormatProbeContext c,string id)
        {
            yield return c.Click("Подготовить черновик");c.Page("Draft");yield return c.Click("Формат "+id);yield return c.Click("Запустить черновик");c.Page("Live");
            c.Check("real chosen source "+id,c.Career.ActiveSession!=null&&c.Career.ActiveSession.Draft.FormatId==id);
        }
        private static IEnumerator Finish(DeskFormatProbeContext c)
        {
            for(int step=0;step<4&&c.ActivePage()=="Live";step++)c.Check("real pause for settlement",c.Escape());
            c.Page("Pause");yield return c.Click("Закончить эфир");c.Page("Result");yield return c.Click("Студия");c.Page("Studio");
        }
    }
}
#endif
