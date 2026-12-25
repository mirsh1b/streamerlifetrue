using System;using System.IO;using StreamerLifeTrue;
internal static partial class SimulationSmoke
{
    static StreamResult NeedShow(int seed,double energy,double hunger,out int waits)
    {
        waits=0;var s=new StreamSession(190,seed,2000000,78,90000,true,.55,null,null,
            draft:BroadcastRules.FreeDraft("Эфир без сценария"),microphoneId:"mic_broadcast",anonymousFollowers:2000000);
        s.SetHostNeeds(energy,hunger);s.SetFreeGame(true);
        for(int i=0;i<480;i+=2)
        {
            s.Advance(2);
            if(s.ActiveQuestion!=null){if(s.HostAnswerWaitSeconds>0)waits++;s.AnswerQuestion();}
            if(i%8==0)s.RecordFpsShot(true,true,i%32==0);
            if(i%48==0&&i>0)s.RecordFpsRound(i%96!=0,0);
        }
        return s.Freeze();
    }
    static void PresenterNeedsChecks()
    {
        var full=CareerProfile.New();Check(full.TakeFood()&&full.EatFood(),"real portion reduces appetite");double afterFirst=full.SavedEnergy;
        Check(full.SavedHunger==0&&full.TakeFood()&&full.EatFood()&&full.SavedEnergy==afterFirst,"repeated meals after satiety do not substitute unlimited energy for sleep");
        double good=0,bad=0;int restedAnswers=0,tiredAnswers=0,waits=0,lower=0;
        foreach(int seed in new[]{13,71,209,887,1103,7907})
        {
            var rested=NeedShow(seed,.88,.18,out int w1);var middle=NeedShow(seed,.24,.77,out int midWait);var drained=NeedShow(seed,.00,.99,out int w2);
            Check(rested.AverageViewers==middle.AverageViewers&&rested.NewSubscribers==middle.NewSubscribers&&rested.PayoutRubles==middle.PayoutRubles&&w1==0&&midWait==0,"normal working range has zero stats, answer or income penalty");
            Console.WriteLine($"paired seed {seed}: avg {rested.AverageViewers:F0}/{drained.AverageViewers:F0}, answers {rested.Answers}/{drained.Answers}");
            Check(drained.PeakViewers>0&&drained.AverageViewers>0&&drained.AppliedMicrophoneId==rested.AppliedMicrophoneId&&drained.NormalSoundFraction==rested.NormalSoundFraction,"actual same-seed reduction in retention, not damage to good hardware or guaranteed forced shutdown");
            Check(drained.FpsRounds==rested.FpsRounds&&drained.FpsKills==rested.FpsKills&&drained.FpsWins==rested.FpsWins&&drained.GrossPaidSubscriptionsRubles==drained.NewPaidSubscriptions*PaidMemberships.PriceRubles&&drained.PlatformFeeRubles==StreamRules.PlatformFee(drained.GrossDonationsRubles+drained.GrossPaidSubscriptionsRubles),"real arena actions unchanged; no hidden monetary multiplier");
            if(drained.AverageViewers<rested.AverageViewers)lower++;good+=rested.AverageViewers;bad+=drained.AverageViewers;restedAnswers+=rested.Answers;tiredAnswers+=drained.Answers;waits+=w2;
        }
        Check(waits>0&&lower>=5&&tiredAnswers<restedAnswers&&bad/good<.92,"slower verified responses and retained audience for identical inputs at severe deprivation");
        var dir=Path.Combine(Path.GetTempPath(),"streamer-presentation-"+Guid.NewGuid().ToString("N"));var store=new CareerStore(dir);var c=new CareerService(store);
        Check(c.StartNewCareer(false)&&String.IsNullOrEmpty(c.HostConditionNotice),"healthy start no nuisance warning");
        for(int i=0;i<29;i++)c.AdvanceWorldTime(60);
        Check(c.FlushWorldTime()&&c.StartFreeStream(456)&&c.ActiveSession.PresenterStrain>.95&&c.HostConditionNotice.Contains("усталость и голод")&&c.ActiveSession.HostConditionNotice==c.HostConditionNotice,"actual in-world depletion warns locally; stream still starts");
        long wallet=c.Profile.Balance;Check(c.TakeFridgePortion()&&c.EatHeldPortion()&&!c.ActiveSession.HostConditionNotice.Contains("голод")&&c.ActiveSession.HostConditionNotice.Contains("усталость")&&c.ActiveSession.PresenterStrain>0,"real food restores hunger while still live; only true remaining fatigue is shown");
        Check(!c.SleepHours(8)&&c.FinishStream()&&c.SleepHours(8)&&c.TakeFridgePortion()&&c.EatHeldPortion()&&String.IsNullOrEmpty(c.HostConditionNotice)&&c.Profile.Balance==wallet,"sleep plus food recovers with no fee/hard earnings penalty");
        var recovered=new CareerService(store);Check(recovered.StartFreeStream(456)&&recovered.ActiveSession.PresenterStrain==0&&recovered.ActiveSession.HostConditionNotice==string.Empty,"restored ability survives real save/reopen, no offline aging");
        // Playable path out of a genuinely depleted low-cash save; no seed money or magic recovery item.
        string brokeDir=Path.Combine(Path.GetTempPath(),"streamer-poor-recovery-"+Guid.NewGuid().ToString("N"));
        var brokeStore=new CareerStore(brokeDir);var poor=CareerProfile.New();
        for(int i=0;i<21;i++)
        {if(poor.FridgePortions>=CareerProfile.FridgeCapacity){poor.TakeFood();poor.EatFood();}Check(poor.BuyFood(),"legitimate food purchases");}
        while(poor.FridgePortions>0){poor.TakeFood();poor.EatFood();}
        var hungry=poor.Copy();hungry.PrepareWorld(poor,1800);hungry.WorldPrepared=false;
        Check(hungry.Balance==65&&hungry.FridgePortions==0&&hungry.SavedEnergy==0&&hungry.SavedHunger==1&&hungry.IsValid()&&brokeStore.Commit(hungry,null,CareerLoadStatus.Missing,true,out _),"actual spent savings, empty fridge and no synthetic grant");
        var down=new CareerService(brokeStore);Check(down.SleepHours(8)&&down.Hunger01==1&&!down.BuyFridgePortion(down.Profile.NextFoodPurchaseId),"free rest helps even if player cannot afford food, no negative balance");
        long revisionBefore=down.Profile.Revision;string budget=down.FoodBudgetNotice;
        Check(budget.Contains(StreamRules.Rubles(20))&&budget.Contains(StreamRules.Rubles(150))&&down.Profile.Revision==revisionBefore&&down.Profile.Balance==65,
            "actual low-wallet difference, correct transfer minimum when pending zero, read-only advice");
        int needed=0;bool showedReady=false;
        while(down.Profile.Balance<CareerProfile.FridgePortionPriceRubles&&needed<160)
        {
            Check(down.StartFreeStream(71557+needed*83)&&down.SetFreeStreamGame(true)&&down.SetMicGain(.55),"hungry novice can start a regular uncapped show");
            for(int sec=0;sec<150;sec+=2){down.Advance(2);if(sec%6==0)down.RecordFpsShot(true,true);if(sec>0&&sec%40==0)down.RecordFpsRound(true);if(down.ActiveSession.ActiveQuestion!=null)down.AnswerQuestion();}
            Check(down.FinishStream(),"no forced cancellation");
            if(down.Profile.PendingDonations>=StreamRules.MinimumWithdrawalRubles)
            {
                Check(down.FoodBudgetNotice.Contains("после вывода")&&down.Profile.Balance==65,"advice changes only once real pending balance can pay the shortage");
                var liveSameBalance=new CareerService(brokeStore);
                Check(liveSameBalance.StartFreeStream(4813)&&liveSameBalance.FoodBudgetNotice.Contains("после завершения эфира")&&
                    !liveSameBalance.WithdrawDonations()&&liveSameBalance.Profile.Balance==65,
                    "same real pending funds, but live advice never promises withdrawal before the broadcast ends");
                showedReady=true;down.WithdrawDonations();
            }
            needed++;
        }
        Check(showedReady&&down.FoodBudgetNotice.Contains(StreamRules.Rubles(CareerProfile.FridgePortionPriceRubles))&&down.Profile.Balance>=CareerProfile.FridgePortionPriceRubles&&down.BuyFridgePortion(down.Profile.NextFoodPurchaseId)&&down.TakeFridgePortion()&&down.EatHeldPortion()&&down.Hunger01<.8,"verified active exit from low-money hunger without loan, gifted equipment, platform ad or cheat");
        Console.WriteLine("65 RUB and an empty fridge: recovered via "+needed+" active test broadcasts, ordinary platform withdrawal and an 85 RUB portion.");
        Console.WriteLine($"Same six seeds / 8 min, 2M following, identical hardware/arena: rested average viewers {good/6:F0}, deprived {bad/6:F0}; successful actual answers {restedAnswers} vs {tiredAnswers} across the six paired streams.");
    }
}
