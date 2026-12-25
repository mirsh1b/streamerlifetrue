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
        IEnumerator VerifySocialJourneys(Transform anchor,Camera cam)
        {
            var store=new CareerStore(Path.Combine(directory,"social-app"));service=new CareerService(store);
            Check("isolated social app career",service.StartNewCareer(false));
            desktop.Initialize(service,anchor,cam);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            long balance=service.Profile.Balance;yield return Click("Лавка");yield return Click("Продукты из магазина");Page("Groceries");
            int food=service.Profile.FridgePortions;yield return Click("Заказать одну порцию");var check=new CareerService(store);
            Check("PC order pays once and stocks actual home fridge",check.Profile.FridgePortions==food+1&&check.Profile.Balance==balance-CareerProfile.FridgePortionPriceRubles);
            balance=service.Profile.Balance;
            yield return Click("Связь с авторами");yield return Click("ЛС nika");yield return Click("Добавить стримера");desktop.ProbeRefresh();
            var field=desktop.ProbeCanvas.GetComponentInChildren<InputField>();Check("local message input mounted",field!=null);
            field.text="Зайдёшь в игру?";desktop.ProbeRefresh();yield return Click("Отправить личное сообщение");
            Check("real private messages survive reload",new CareerService(store).Profile.CreatorMessages("nika").Count>=2);
            yield return Click("Пригласить поиграть");service.AdvanceWorldTime(12);desktop.ProbeRefresh();yield return Click("Узнать ответ автора");
            Check("real schedule accepts suitable partner",service.Profile.GetCreatorInvite("nika")==CreatorInviteStage.AcceptedPlay);
            yield return Click("Войти на встречу");Page("Practice");
            Check("accepted practice starts no channel stream",service.ActiveSession==null&&TextContains("Ника в кадре"));
            yield return Click("Начать тренировочный раунд");var actual=desktop.ProbeRound;
            Check("real local team round receives input",actual!=null&&desktop.WantsPointerLock&&actual.FriendId=="nika"&&actual.Teammate!=null&&actual.FriendInviteNumber==service.Profile.CreatorInviteNumber("nika"));
            var relative=actual.Teammate.Center-actual.Eye;actual.Look(Math.Atan2(relative.X,relative.Z)*180/Math.PI-actual.Yaw,Math.Atan2(relative.Y,Math.Sqrt(relative.X*relative.X+relative.Z*relative.Z))*180/Math.PI-actual.Pitch);
            desktop.ProbeRefresh();yield return null;yield return null;yield return null;
            Check("rendered real companion in actual team arena",desktop.ProbeActualFriend("nika")&&desktop.ProbeFriendBand("nika"));
            ReadSurface("team-practice.png");
            for(int i=0;i<12000&&!actual.Done;i++)actual.Advance(1.0/60,0,0);
            Check("round reached real game condition with independent companion actions",actual.Done&&actual.PartnerActions>0);desktop.ProbePracticeSettlement();
            Check("actual round closes exactly that invitation without money, followers or payout",service.Profile.GetCreatorInvite("nika")==CreatorInviteStage.Completed&&service.Profile.CompletedStreams==0&&service.Profile.Balance==balance);
            var result=new CareerService(store).Profile.LastCreatorTeamResult("nika");
            Check("saved player and friend scores come from actual arena",result!=null&&result.InviteNumber==actual.FriendInviteNumber&&result.PlayerPoints==actual.PlayerTags&&result.PartnerPoints==actual.FriendTags&&result.PartnerActions==actual.PartnerActions&&result.TeamWon==actual.TeamWon);
            yield return Click("Связь с авторами");yield return Click("ЛС sova");yield return Click("Добавить стримера");yield return Click("Пригласить в эфир");
            service.AdvanceWorldTime(12);desktop.ProbeRefresh();yield return Click("Узнать ответ автора");
            Check("offline creator has not read the pending invitation",service.Profile.GetCreatorInvite("sova")==CreatorInviteStage.PendingStream);
            yield return Click("ЛС nika");service.AdvanceWorldTime(55);yield return Click("Пригласить в эфир");service.AdvanceWorldTime(12);
            desktop.ProbeRefresh();yield return Click("Узнать ответ автора");yield return Click("Войти на встречу");Page("Director");
            Check("co-stream from DM opens a real free broadcast",service.ActiveSession!=null&&service.ActiveSession.IsFreeBroadcast&&TextContains("СОВМЕСТНО"));
            service.Advance(2);Check("end collaboration before waiting for another schedule",service.FinishStream());
            for(int i=0;i<100&&service.WorldMinutes<1024;i++)service.AdvanceWorldTime(60);
            yield return Click("Связь с авторами");
            Page("Result");
            Check("fresh result taskbar opens the real messenger without leaving the settled result",
                desktop.ProbeWindow("Messenger")!=null&&desktop.ProbeWindow("Messenger").gameObject.activeInHierarchy&&service.ActiveSession==null);
            yield return Click("ЛС sova");yield return Click("Узнать ответ автора");
            Check("offline invitation resolves only after real work shift",service.Profile.GetCreatorInvite("sova")==CreatorInviteStage.Declined);
        }
    }
    public sealed partial class ComputerDesktop
    {
        // The development probe advances the same ContourRound. Only the ordinary completed
        // round handler can write the invitation receipt; this cannot manufacture a result.
        internal bool ProbeActualFriend(string creator)=>arenaStage!=null&&arenaStage.ProbeFriendVisible(creator);
        internal bool ProbeFriendBand(string creator)=>arenaStage!=null&&arenaStage.ProbeFriendBandVisible(creator);
        internal void ProbePracticeSettlement(){if(InPractice&&round!=null&&round.Done)TickArena();}
    }
}
#endif
