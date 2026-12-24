// Compiled against the historical v5 source, NOT current game assembly.
using System;
using System.IO;
using System.Globalization;
using StreamerLifeTrue;

internal static class WalletV5Writer
{
    public static int Main(string[] args)
    {
        if(args.Length!=1||CareerProfile.CurrentVersion!=5||Directory.Exists(args[0]))return 2;
        var store=new CareerStore(args[0]);var p=CareerProfile.New();
        p.Balance=998900000;p.PendingDonations=100000;
        p.TotalCashTransferred=p.Balance-p.InitialSavingsRubles;
        p.TotalGrossDonations=p.TotalCashTransferred+p.PendingDonations;
        p.AnonymousFollowers=5000000;p.LifetimeFollows=5000000;p.Reputation=85;
        if(!store.Commit(p,null,CareerLoadStatus.Missing,true,out _))return 3;
        var c=new CareerService(store);
        var caseReceipt=c.PlayEntertainment(c.Profile.NextEntertainmentId,"cases","open",299);
        if(caseReceipt==null||!c.BuyFridgePortion(1)||!c.PurchaseEquipment(EquipmentCatalog.LegacyMic)||!c.PickUpDelivery()||!c.InstallDelivery()||
            !c.StartFreeStream(4813)||!c.SetMicGain(.55)||!c.SetFreeStreamGame(true))return 4;
        for(int sec=0;sec<150;sec+=2)
        {
            c.Advance(2);if(sec%6==0)c.RecordFpsShot(true,true);if(sec%40==0&&sec>0)c.RecordFpsRound(true);
            if(c.ActiveSession.ActiveQuestion!=null)c.AnswerQuestion();
        }
        if(!c.FinishStream())return 5;
        p=c.Profile;var recap=p.History[0].Recap;
        File.WriteAllLines(Path.Combine(args[0],"historical-wallet-v5.expected"),new[]{
            "SYNTHETIC-V5-WALLET-2026","aa20915e9856de7ebf3dd83990936825b5cba6de",p.CareerId,
            p.Revision.ToString(),p.Balance.ToString(),p.PendingDonations.ToString(),p.TotalGrossDonations.ToString(),
            p.TotalGrossPaidSubscriptions.ToString(),p.TotalPlatformFees.ToString(),p.TotalCashTransferred.ToString(),p.CompletedStreams.ToString(),
            p.MicrophonePaidRubles.ToString(),p.FoodSpentRubles.ToString(),caseReceipt.BalanceAfterRubles.ToString(),
            recap.PendingAfterSettlementRubles.ToString(),recap.WithdrawalFeeAtSettlementRubles.ToString(),recap.WithdrawableAfterSettlementRubles.ToString()
        });
        Console.WriteLine("Original v5 writer: wallet "+p.Balance+", pending "+p.PendingDonations+", actual historical receipt and recap.");return 0;
    }
}
