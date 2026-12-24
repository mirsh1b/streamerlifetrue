#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class StreamerDesktopProbe
    {
        private IEnumerator VerifyEntertainmentLive(Transform anchor,Camera cam)
        {
            if(!DeskFormatBridge.Has("virtual_entertainment")){report.AppendLine("SKIP optional virtual entertainment live source absent");yield break;}
            string local=Path.Combine(directory,"entertainment-live");
            service=new CareerService(new CareerStore(local));Check("fresh isolated virtual-format career",service.StartNewCareer(false));
            desktop.Initialize(service,anchor,cam);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            yield return Click("Подготовить черновик");Page("Draft");yield return Click("Формат virtual_entertainment");
            yield return Click("Запустить черновик");Page("Live");
            var session=service.ActiveSession;
            Check("real selected virtual format, not a reskinned FPS",session!=null&&session.UsesEntertainment&&!session.UsesFps&&session.Draft.FormatId=="virtual_entertainment");
            service.Advance(.4);desktop.ProbeRefresh();
            Check("compact source preserves shared chat/mixer",desktop.ProbeCanvas.GetComponentInChildren<Slider>()!=null&&ButtonNamed("Ответ в чат")!=null);
            long wallet=service.Profile.Balance;long expected=service.Profile.NextEntertainmentId;
            yield return Click("Выбрать условие");yield return Click("Вариант red");yield return Click("Игровая сумма 10");
            yield return Click("Проверить цену");
            Check("live fictional quote has no debit",service.Profile.NextEntertainmentId==expected&&service.Profile.Balance==wallet);
            yield return Click("Отменить действие");
            Check("cancel live fictional quote has no debit",service.Profile.NextEntertainmentId==expected&&service.Profile.Balance==wallet);
            yield return Click("Проверить цену");yield return Click("Окончательное подтверждение");
            var entry=service.Profile.EntertainmentHistory[0];
            Check("actual confirmed receipt belongs to the stream",entry.Id==expected&&entry.DuringBroadcast&&entry.ProductId=="roulette"&&entry.SelectionId=="red"&&entry.StakeRubles==10);
            Check("actual outcome/virtual wallet reconciled",entry.ReturnRubles==10*EntertainmentCatalog.RouletteMultiplier("red",entry.RouletteNumber)&&service.Profile.Balance==wallet-10+entry.ReturnRubles&&service.Profile.NextEntertainmentId==expected+1);
            int linked=0;foreach(var e in session.DiaryEvents)
                if(e.Kind==BroadcastEventKind.EntertainmentPlayed&&e.ReferenceId==entry.Id)linked++;
            Check("actual receipt recorded once in meaningful timeline",linked==1&&session.FpsRounds==0);
            desktop.ProbeRefresh();
            Check("shared stream controls still present after source rebuild",desktop.ProbeCanvas.GetComponentInChildren<Slider>()!=null&&ButtonNamed("Ответ в чат")!=null);
            for(int i=0;i<5&&desktop.ProbePage=="Live";i++)desktop.HandleEscape();
            Page("Pause");long afterReceipt=service.Profile.Balance;
            yield return Click("Закончить эфир");Page("Result");
            var profile=service.Profile;linked=0;
            foreach(var e in profile.History[0].Recap.Events)
                if(e.Kind==BroadcastEventKind.EntertainmentPlayed&&e.ReferenceId==entry.Id)linked++;
            Check("single settled broadcast kept receipt event and didn't charge it twice",service.ActiveSession==null&&profile.CompletedStreams==1&&linked==1&&profile.Balance==afterReceipt&&profile.NextEntertainmentId==expected+1);
            var reloaded=new CareerService(new CareerStore(local));
            Check("actual receipt and broadcast survive reload",reloaded.Profile.EntertainmentHistory[0].Id==entry.Id&&reloaded.Profile.History[0].Recap.FormatId=="virtual_entertainment"&&reloaded.Profile.Balance==afterReceipt);
        }
    }
}
#endif
