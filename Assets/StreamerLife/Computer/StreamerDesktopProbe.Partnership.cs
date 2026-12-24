#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System;
using System.IO;
using UnityEngine;

namespace StreamerLifeTrue
{
    public sealed partial class StreamerDesktopProbe
    {
        static void AimFixture(ContourRound r)
        {
            var d=r.Bots[0].Center-r.Eye;double yaw=Math.Atan2(d.X,d.Z)*180/Math.PI;
            double pitch=Math.Atan2(d.Y,Math.Sqrt(d.X*d.X+d.Z*d.Z))*180/Math.PI;
            r.Look(yaw-r.Yaw,pitch-r.Pitch);
        }
        IEnumerator VerifyPartnershipJourneys(Transform anchor,Camera view)
        {
            var store=new CareerStore(Path.Combine(directory,"optional-studio-deal"));service=new CareerService(store);
            Check("fresh optional-deal profile",service.StartNewCareer(false));
            desktop.Initialize(service,anchor,view);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            yield return Click("Платформа Волна");yield return Click("Платформа Зрители");Check("new creator has no invented regulars",TextContains("Пока нет знакомых зрителей"));
            yield return Click("Платформа Предложения");Check("new career not assigned a fake sponsor",TextContains("Входящие пока пусты")&&service.Profile.StudioOffer==null);
            yield return Click("Свернуть платформу");
            // Build the eligibility on the actual local co-stream model, in the isolated fixture.
            Check("real local friend",service.AddCreatorFriend("nika"));
            for(int i=0;i<2;i++){
                Check("legitimate invitation",service.SendCreatorInvite("nika",true));service.AdvanceWorldTime(12);
                Check("accepted co-stream with explicit game",service.ResolveCreatorInvite("nika")&&service.BeginCreatorSession("nika")&&service.SetFreeStreamGame(true));
                service.Advance(10);
                var duel=new ContourRound(462,0,_=>0);AimFixture(duel);var shot=duel.Fire();
                Check("recorded pulse from actual co-stream fixture",shot.Fired&&shot.Hit&&service.RecordFpsShot(shot.Hit,shot.Tagged,shot.Precision));
                duel.Advance(.4,0,0);AimFixture(duel);shot=duel.Fire();
                Check("second pulse from same round",shot.Fired&&shot.Hit);service.Advance(.5);service.RecordFpsShot(shot.Hit,shot.Tagged,shot.Precision);
                service.Advance(31);
                Check("co-stream must be settled once",service.FinishStream()&&service.CompleteCreatorInvite("nika")&&!service.CompleteCreatorInvite("nika"));
                if(i==0)service.AdvanceWorldTime(44);
            }
            desktop.Initialize(service,anchor,view);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            long cash=service.Profile.Balance;yield return Click("Платформа Волна");yield return Click("Платформа Предложения");
            var offer=service.Profile.StudioOffer;
            Check("earned invitation reads actual domain terms and no reward for viewing",offer!=null&&offer.Stage==StudioDealStage.Offered&&service.Profile.Balance==cash&&TextContains(offer.Partner));
            yield return Click("Выбрать второе окно");Check("window agreement saved",new CareerService(store).Profile.StudioOffer.Slot==2&&!service.IsBroadcastLive);
            yield return Click("Выбрать первое окно");Check("one move persists and is not a second invitation",new CareerService(store).Profile.StudioOffer.Moved&&service.Profile.StudioOffer.Slot==1);
            Check("integration cannot be disclosed offline",!ButtonNamed("Маркировать интеграцию").IsInteractable());
            yield return Click("Свернуть платформу");yield return Click("Режиссёрская");yield return Click("Пуск или остановка трансляции");
            Check("optional integration never starts a match",service.ActiveSession!=null&&!service.ActiveSession.UsesFps);
            yield return Click("Платформа Волна");yield return Click("Платформа Предложения");
            yield return Click("Маркировать интеграцию");
            Check("real advertising label only once in active local chat",service.ActiveSession.DisclosedStudioOfferId==offer.Id&&!ButtonNamed("Маркировать интеграцию").IsInteractable()&&service.Profile.Balance==cash);
            Check("switch optional stream source",service.SetFreeStreamGame(true));
            // Use an actual completed Contour round from the shared simulation, not a free reward.
            var round=new ContourRound(711,0,_=>0);
            for(int i=0;i<12000&&!round.Done;i++)round.Advance(1.0/60,0,0);
            service.Advance(42);
            Check("one actual completed round",round.Done&&service.RecordFpsRound(round.Won)&&service.FinishStream());
            var saved=new CareerService(store);
            Check("base contract pays without bonus or second platform fee",saved.Profile.StudioOffer.Stage==StudioDealStage.Paid&&saved.Profile.Balance==cash+offer.BaseRubles&&saved.Profile.StudioReceipts.Count==1&&saved.Profile.StudioReceipts[0].BonusRubles==0);
            desktop.ProbeRefresh();yield return Click("Квитанции прямых договоров");Check("receipt UI uses saved offer identity and separate payment",TextContains("Договор №"+offer.Id)&&TextContains("Гонорар "+StreamRules.Rubles(offer.BaseRubles)));
        }
    }
}
#endif
