#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class StreamerDesktopProbe
    {
        private IEnumerator VerifyOptionalDraft()
        {
            long wallet=service.Profile.Balance;int before=service.Profile.CompletedStreams;
            Check("no required planning milestone in new profile",service.Profile.BroadcastDraft.GoalId=="none");
            yield return Click("Подготовить черновик");Page("Draft");
            var editor=desktop.ProbeCanvas.GetComponentInChildren<InputField>();
            Check("one real editable title exists",editor!=null&&editor.characterLimit==BroadcastRules.MaxTitleLength);
            editor.text="Вечер, проверяем звук";
            yield return Click("Цель clean_audio");Page("Draft");
            Check("draft title preserved while choosing plan",desktop.ProbeCanvas.GetComponentInChildren<InputField>().text=="Вечер, проверяем звук");
            yield return Click("Цель none");
            Check("close dirty draft saves it without starting",desktop.HandleEscape());Page("Studio");
            Check("no earnings or mandatory event from saving plan",service.Profile.Balance==wallet&&service.Profile.CompletedStreams==before&&service.ActiveSession==null&&service.Profile.BroadcastDraft.GoalId=="none");
            yield return Click("Подготовить черновик");Check("saved title survives reopen",desktop.ProbeCanvas.GetComponentInChildren<InputField>().text=="Вечер, проверяем звук");
            desktop.ProbeCanvas.GetComponentInChildren<InputField>().text="Временный текст";
            yield return Click("Черновик отменить");Page("Studio");
            Check("cancel restores saved draft",service.Profile.BroadcastDraft.Title=="Вечер, проверяем звук");
        }
        private IEnumerator VerifySettledDiary()
        {
            var profile=service.Profile;long before=profile.Balance,pending=profile.PendingDonations;
            var result=profile.History[0];var recap=result.Recap;
            Check("actual settled immutable recap/title",recap!=null&&recap.Title=="Вечер, проверяем звук"&&recap.GoalId=="none");
            Check("only real timeline includes start and end",recap.Events.Count>=2&&recap.Events[0].Kind==BroadcastEventKind.Started&&recap.Events[recap.Events.Count-1].Kind==BroadcastEventKind.Ended);
            yield return Click("Подробности эфира");Page("ResultDetail");
            yield return Click("Событие "+recap.Events[0].Id);Check("timeline detail shows real selected event",TextContains(recap.Events[0].Text));
            yield return Click("Назад");Page("Result");
            yield return Click("Журнал");yield return Click("Открыть недели");Page("DiaryWeek");
            Check("real aggregate from settled count",profile.BroadcastWeeks.Count==1&&profile.BroadcastWeeks[0].CompletedStreams==1&&TextContains("Эфиры: 1"));
            yield return Click("Открыть источник недели");Page("ResultDetail");yield return Click("Назад");Page("Result");
            Check("viewing journal and source has no transaction",service.Profile.Balance==before&&service.Profile.PendingDonations==pending&&service.Profile.CompletedStreams==1);
        }
        private IEnumerator VerifyDiaryPagination(Transform anchor,Camera cam)
        {
            var location=Path.Combine(directory,"diary-paging");
            service=new CareerService(new CareerStore(location));Check("fresh isolated diary slot",service.StartNewCareer(false));
            // Actual very short finished broadcasts. No direct history injection or viewer ledger edits.
            string longest=new string('Ш',BroadcastRules.MaxTitleLength);
            for(int i=0;i<22;i++){
                Check("save real draft "+i,service.SetBroadcastDraft(i==21?longest:"Запись "+(i+1),"contour","none"));
                Check("start actual short broadcast "+i,service.StartStream(9000+i));
                service.Advance(.4);
                Check("settle actual short broadcast "+i,service.FinishStream());
            }
            var profile=service.Profile;Check("history latest twenty real records",profile.History.Count==20&&profile.History[0].Id==22&&profile.History[19].Id==3);
            desktop.Initialize(service,anchor,cam);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            yield return Click("Журнал");Check("newest journal row exists",ButtonNamed("Выпуск 22")!=null);
            Check("oversize title gets deliberate ellipsis in compact row",TextContains("…"));
            yield return Click("Выпуск 22");yield return Click("Подробности эфира");Check("details preserve every character of long title",TextContains(longest));yield return Click("Журнал");Page("Journal");
            for(int i=0;i<3;i++)yield return Click("Дальше в журнале");
            Check("last page displays the true retained oldest result",ButtonNamed("Выпуск 3")!=null&&!ButtonNamed("Дальше в журнале").IsInteractable());
            long before=profile.Balance;yield return Click("Выпуск 3");Page("Result");yield return Click("Подробности эфира");Page("ResultDetail");
            Check("oldest retained result has real recorded title",TextContains("Запись 3"));
            Check("opening a prior result cannot settle or debit again",service.Profile.Balance==before&&service.Profile.CompletedStreams==22);
            var reloaded=new CareerService(new CareerStore(location));
            Check("twenty real recap records and aggregate persisted",reloaded.Profile.History.Count==20&&reloaded.Profile.BroadcastWeeks[0].CompletedStreams==22);
        }
    }
}
#endif
