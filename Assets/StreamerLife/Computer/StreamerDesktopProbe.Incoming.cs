#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace StreamerLifeTrue
{
    public sealed partial class StreamerDesktopProbe
    {
        IEnumerator VerifyCreatorIncoming(Transform anchor,Camera view)
        {
            var store=new CareerStore(Path.Combine(directory,"real-incoming-creator"));service=new CareerService(store);
            Check("separate inbox career",service.StartNewCareer(false)&&service.AddCreatorFriend("nika"));
            double tomorrow=service.WorldMinutes+1440;
            while(service.WorldMinutes+1e-7<tomorrow)service.AdvanceWorldTime(Math.Min(60,(tomorrow-service.WorldMinutes)/.6));
            Check("a friend click alone does not invent proactive request",service.FlushWorldTime()&&service.Profile.GetCreatorInvite("nika")==CreatorInviteStage.None);
            Check("actual local acquaintance",service.SendCreatorMessage("nika","Как насчёт игры на неделе?"));
            for(int i=0;i<300&&service.Profile.GetCreatorInvite("nika")!=CreatorInviteStage.IncomingPlay;i++)service.AdvanceWorldTime(30);
            Check("NPC genuinely sends an inbound invitation based on game time",service.Profile.GetCreatorInvite("nika")==CreatorInviteStage.IncomingPlay&&service.Profile.CreatorInviteUntil("nika")>service.WorldMinutes&&!service.IsBroadcastLive);
            long ticket=service.Profile.CreatorInviteNumber("nika");long originalMoney=service.Profile.Balance;
            desktop.Initialize(service,anchor,view);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            yield return Click("Уведомления станции");Check("real incoming invitation in taskbar notifications",TextContains("Приглашения и встречи: 1"));
            yield return Click("Связь из уведомлений");Check("actual sender's message and offer controls",TextContains("Друг предлагает командный Контур.")&&TextContains("Принять"));
            yield return Click("Узнать ответ автора");
            var p=new CareerService(store).Profile;
            Check("acceptance saves exact invitation but launches nothing",p.GetCreatorInvite("nika")==CreatorInviteStage.AcceptedPlay&&p.CreatorInviteNumber("nika")==ticket&&!p.CreatorSessionStarted("nika")&&!service.IsBroadcastLive&&p.Balance==originalMoney);
            yield return Click("Войти на встречу");Page("Practice");
            yield return Click("Начать тренировочный раунд");
            var real=desktop.ProbeRound;Check("explicit begin opens same invited local teammate",real!=null&&real.FriendId=="nika"&&real.FriendInviteNumber==ticket&&real.Teammate!=null&&!service.IsBroadcastLive);
            for(int i=0;i<12000&&!real.Done;i++)real.Advance(1.0/60,0,0);
            desktop.ProbePracticeSettlement();
            Check("incoming gameplay completes one real team result with no payment",service.Profile.GetCreatorInvite("nika")==CreatorInviteStage.Completed&&service.Profile.LastCreatorTeamResult("nika")?.InviteNumber==ticket&&real.PartnerActions>0&&service.Profile.Balance==originalMoney);
        }
    }
}
#endif
