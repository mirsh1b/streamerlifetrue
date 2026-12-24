#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;
namespace StreamerLifeTrue
{
    public sealed partial class StreamerDesktopProbe
    {
        private IEnumerator VerifyFormatReviewDisplay()
        {
            // Search actual retained workshop output created by the registered real journey.
            StreamResult sample=null;
            foreach(var r in service.Profile.History)
                if(r.Recap!=null&&r.Recap.FormatId=="sound_workshop"&&r.Recap.FormatOutcomes.Count>0){sample=r;break;}
            Check("workshop probe produced actual preserved feedback",sample!=null);
            if(desktop.ProbePage!="Studio"){yield return Click("Студия");Page("Studio");}
            yield return Click("Журнал");Page("Journal");
            int index=0;
            while(index<service.Profile.History.Count&&service.Profile.History[index].Id!=sample.Id)index++;
            for(int i=0;i<index/5;i++)yield return Click("Дальше в журнале");
            yield return Click("Выпуск "+sample.Id);yield return Click("Итоги формата");Page("FormatReview");
            var first=sample.Recap.FormatOutcomes[0];
            yield return Click("Решение "+first.TaskId);
            Check("actual feedback appears in recorded detail",TextContains(first.Feedback));
            yield return Click("Студия");Page("Studio");
        }
    }
}
#endif
