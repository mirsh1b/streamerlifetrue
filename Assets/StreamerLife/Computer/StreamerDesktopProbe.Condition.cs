#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class StreamerDesktopProbe
    {
        IEnumerator VerifyHostCondition(Transform anchor,Camera view)
        {
            service=new CareerService(new CareerStore(Path.Combine(directory,"performer-condition")));
            Check("new rested host",service.StartNewCareer(false)&&string.IsNullOrEmpty(service.HostConditionNotice));
            for(int i=0;i<29;i++)service.AdvanceWorldTime(60);
            Check("actual in-game neglect affects host",service.FlushWorldTime()&&service.HostConditionNotice.Contains("усталость и голод"));
            desktop.Initialize(service,anchor,view);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            yield return Click("Состояние ведущего");desktop.ProbeRefresh();
            Check("actual local warning in the host's UI",TextContains(service.HostConditionNotice)&&TextContains("Самочувствие !"));
            yield return Click("Режиссёрская");yield return Click("Пуск или остановка трансляции");
            Check("depleted host can still begin a free stream",service.ActiveSession!=null&&service.ActiveSession.PresenterStrain>.95&&!service.ActiveSession.UsesFps);
            var live=service.ActiveSession;string privateNotice=service.HostConditionNotice;bool corner=false;
            for(int i=0;i<1600&&!corner;i++){
                service.Advance(.5);if(live.ActiveQuestion==null)continue;
                if(live.HostAnswerWaitSeconds>0){corner=true;break;}
                service.AnswerQuestion();
            }
            if(corner){
                yield return Click("Платформа Волна");yield return Click("Платформа Чат");desktop.ProbeRefresh();
                Check("actual answer cooldown presented rather than a fake active button",!ButtonNamed("Ответ на вопрос платформы").IsInteractable()&&TextContains("Ответ через "));
                yield return Click("Свернуть платформу");
            }else report.AppendLine("No overlapping live question during exhausted answer cooldown in this fixture; no UI cooldown claim.");
            foreach(var message in live.Chat)Check("owner health notice never copied into public chat",!message.Text.Contains(privateNotice));
            Check("food helps same live session",service.TakeFridgePortion()&&service.EatHeldPortion()&&ReferenceEquals(live,service.ActiveSession));desktop.ProbeRefresh();
            yield return Click("Состояние ведущего");Check("remaining true fatigue shown, hunger warning gone",!service.HostConditionNotice.Contains("голод")&&TextContains(service.HostConditionNotice));
            Check("sleep outside the live show recovers energy",service.FinishStream()&&service.SleepHours(8)&&service.TakeFridgePortion()&&service.EatHeldPortion()&&string.IsNullOrEmpty(service.HostConditionNotice));
        }
    }
}
#endif
