using System;
using System.IO;
using System.Globalization;
using StreamerLifeTrue;
internal static class HistoricalSaveWriter
{
    static void Must(bool ok,string step){if(!ok)throw new Exception(step);}
    static int Main(string[] args)
    {
        // Test-only destination supplied by check_release_save_migration.py; never use a player folder.
        string dir=args[0],tag=args[1];if(Directory.Exists(dir))throw new IOException("Writer requires a new directory");
        Directory.CreateDirectory(dir);var c=new CareerService(new CareerStore(dir));
        Must(c.StartNewCareer(false)&&c.SetWallPaint(3)&&c.SetDeskFinish(2)&&c.SetMicGain(.55),"create old profile");
        bool mat=false;
        for(int show=0;show<240;show++)
        {
            Must(c.StartStream(10237+show*371),"start historical show");
            for(int t=0;t<150;t+=2)
            {
                c.Advance(2);if(c.ActiveSession==null)break;
                if(t%6==0)c.RecordFpsShot(true,true,t%18==0);
                if(t>0&&t%42==0)c.RecordFpsRound(true);
                if(c.ActiveSession.ActiveQuestion!=null)c.AnswerQuestion();
            }
            if(c.ActiveSession!=null)Must(c.FinishStream(),"finish historical show");
            if(c.Profile.PendingDonations>=StreamRules.MinimumWithdrawalRubles)Must(c.WithdrawDonations(),"historical withdrawal");
            if(!c.Profile.UpgradedMicrophone&&c.Profile.Balance>=StreamRules.MicrophonePrice)
                Must(c.PurchaseMicrophone()&&c.PickUpMicrophone()&&c.InstallMicrophone(),"real old mic purchase/delivery");
#if RELEASE_011
            if(!mat&&c.Profile.UpgradedMicrophone&&c.PurchaseDeskMat("mat_small_ink")){Must(c.PickUpDelivery()&&c.InstallDelivery(),"real old desk mat");mat=true;}
            if(mat&&show>=8)break;
#else
            if(c.Profile.UpgradedMicrophone&&show>=8)break;
#endif
        }
        // Leave a real, not yet withdrawn payout to verify both money locations independently.
        for(int advance=0;c.Profile.PendingDonations<=0&&advance<120;advance++)
        {
            Must(c.StartStream(71713+advance*19),"retained historical payout");
            for(int t=0;t<150;t+=2)
            {
                c.Advance(2);if(c.ActiveSession==null)break;
                if(t%6==0)c.RecordFpsShot(true,true,t%18==0);
                if(t>0&&t%42==0)c.RecordFpsRound(true);
                if(c.ActiveSession.ActiveQuestion!=null)c.AnswerQuestion();
            }
            if(c.ActiveSession!=null)Must(c.FinishStream(),"retain pending"); 
        }
        var p=c.Profile;Must(p.PendingDonations>0,"nonempty original platform wallet");Must(p.UpgradedMicrophone&&p.IsValid(),"old profile and actual installed mic");
#if RELEASE_011
        Must(mat,"expected actual old mat purchase");
#endif
        string[] fields={"SYNTHETIC-STREAMER-LIFE-RELEASE-SAVE-V1",tag,p.Version.ToString(),p.CareerId,p.Revision.ToString(),p.CompletedStreams.ToString(),p.Balance.ToString(),p.PendingDonations.ToString(),p.TotalCashTransferred.ToString(),p.LifetimeFollows.ToString(),p.OrderStatus.ToString(),p.WallPaintIndex.ToString(),p.DeskFinishIndex.ToString(),p.MicGain.ToString("R",CultureInfo.InvariantCulture),mat?"mat_small_ink":"",p.ArenaWins.ToString(),p.ArenaCredits.ToString(),p.History[0].Id.ToString(),p.History[0].PayoutRubles.ToString(),p.Reputation.ToString("R",CultureInfo.InvariantCulture)};
        File.WriteAllLines(Path.Combine(dir,"historical.expected"),fields);
        Console.WriteLine(tag+": wrote schema "+p.Version+", "+p.CompletedStreams+" actual broadcasts, wallet="+p.Balance+" RUB, pending="+p.PendingDonations+", installed mic="+p.UpgradedMicrophone+", paid mat="+mat);
        return 0;
    }
}
