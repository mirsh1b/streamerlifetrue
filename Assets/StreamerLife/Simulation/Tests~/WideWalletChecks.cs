using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Security.Cryptography;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    private static CareerStore WideFixture(string name,long cash,long pending,bool audience=false)
    {
        var store=new CareerStore(Path.Combine(Path.GetTempPath(),"streamer-wide-"+name+"-"+Guid.NewGuid().ToString("N")));
        var p=CareerProfile.New();p.Balance=cash;p.PendingDonations=pending;
        p.TotalCashTransferred=cash-p.InitialSavingsRubles;p.TotalGrossDonations=checked(p.TotalCashTransferred+pending);
        if(audience){p.AnonymousFollowers=5000000;p.LifetimeFollows=5000000;p.Reputation=85;}
        Check(p.IsValid()&&store.Commit(p,null,CareerLoadStatus.Missing,true,out _),"explicit valid wide-money boundary fixture");
        return store;
    }
    private static void VerifyWalletV5(string source)
    {
        var e=File.ReadAllLines(Path.Combine(source,"historical-wallet-v5.expected"));
        if(e.Length!=17||e[0]!="SYNTHETIC-V5-WALLET-2026"||e[1]!="aa20915e9856de7ebf3dd83990936825b5cba6de")
            throw new Exception("Explicit synthetic v5 fixture required");
        string dir=Path.Combine(Path.GetTempPath(),"streamer-v5-wallet-migration-"+Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(dir);var st=new CareerStore(dir);File.Copy(Path.Combine(source,"career.json"),st.SavePath);
            var c=new CareerService(st);var p=c.Profile;long L(int i)=>long.Parse(e[i]);
            Check(c.HasSave&&p.Version==6&&p.CareerId==e[2]&&p.Revision==L(3)&&p.Balance==L(4)&&p.PendingDonations==L(5)&&
                p.TotalGrossDonations==L(6)&&p.TotalGrossPaidSubscriptions==L(7)&&p.TotalPlatformFees==L(8)&&p.TotalCashTransferred==L(9),
                "literal historical v5 JSON integers become v6 unchanged");
            var recap=p.History[0].Recap;
            Check(p.CompletedStreams==L(10)&&p.MicrophonePaidRubles==L(11)&&p.FoodSpentRubles==L(12)&&
                p.EntertainmentHistory[0].BalanceAfterRubles==L(13)&&recap.PendingAfterSettlementRubles==L(14)&&
                recap.WithdrawalFeeAtSettlementRubles==L(15)&&recap.WithdrawableAfterSettlementRubles==L(16),
                "equipment, food, old purchase receipt and all three historical settlement numbers remain exact");
            long revision=p.Revision,oldPending=p.PendingDonations;Check(c.WithdrawDonations(150,revision)&&!c.WithdrawDonations(150,revision)&&c.Profile.PendingDonations==oldPending-150,
                "old real v5 account persists new partial intent exactly once");
            c=new CareerService(st);Check(c.HasSave&&c.Profile.Version==6&&c.Profile.Balance==L(4)+127&&c.Profile.PendingDonations==L(5)-150&&c.Profile.IsValid(),
                "v6 rewrite and reopen preserves former career");
            File.WriteAllText(st.SavePath,"broken isolated current copy");
            c=new CareerService(st);Check(c.LoadStatus==CareerLoadStatus.Recovered&&c.Profile.CareerId==e[2]&&c.Profile.Balance==L(4)&&c.Profile.PendingDonations==L(5),
                "backup remains old v5 historical slot; recover without inventing a second transfer");
            Console.WriteLine("Actual v5 -> v6 complete historical monetary values and backup recovery PASS.");
        }
        finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
    private static void WideWalletChecks()
    {
        // Formula at true numeric boundaries, independently comparing decimal arithmetic.
        foreach(long sample in new[]{0L,149L,150L,172L,1000000000L,2147483647L,2147483648L,9007199254740993L,long.MaxValue})
        {
            long expected=sample<150?0:20+(long)Math.Round((decimal)sample*19/1000,MidpointRounding.AwayFromZero);
            Check(StreamRules.WithdrawalFee(sample)==expected,"whole-ruble fee exact, even beyond double's integer range");
        }
        Check(StreamRules.MinimumPendingForPrice(1850,1999)==172&&StreamRules.MinimumPendingForPrice(long.MaxValue-20,long.MaxValue)==150&&
            StreamRules.MinimumPendingForPrice(0,long.MaxValue)==-1,"minimum withdrawal uses monotone wide search and no overflow");
        Check(StreamRules.MaximumWithdrawal(1850,long.MaxValue)==long.MaxValue&&StreamRules.MaximumWithdrawal(long.MaxValue-126,1000)==0,
            "full/none at actual Int64 limits and minimum transfer");
        long partial=StreamRules.MaximumWithdrawal(long.MaxValue-300,10000);
        Check(partial-StreamRules.WithdrawalFee(partial)<=300&&partial+1-StreamRules.WithdrawalFee(partial+1)>300&&
            StreamRules.MaximumWithdrawal(1500,10000,long.MaxValue-127,long.MaxValue-23)==150,"partial width and both lifetime ledgers included");

        var near=WideFixture("cross-billion",1850,999999999,true);var c=new CareerService(near);long pending=c.Profile.PendingDonations;
        Check(c.StartFreeStream(4813)&&c.SetMicGain(.55)&&c.SetFreeStreamGame(true),"old red fixture starts real free show");
        for(int sec=0;sec<600;sec+=2)
        {c.Advance(2);if(sec%6==0)c.RecordFpsShot(true,true);if(sec%40==0&&sec>0)c.RecordFpsRound(true);if(c.ActiveSession.ActiveQuestion!=null)c.AnswerQuestion();}
        var actual=c.ActiveSession.Freeze();long due=checked(pending+actual.PayoutRubles);
        Check(actual.PayoutRubles>1&&due>1000000000,"real above-old-cap receipt");
        string lockFile=Path.Combine(Path.GetDirectoryName(near.SavePath),"career.lock");
        using(var held=new FileStream(lockFile,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
        {Check(!c.FinishStream()&&c.Profile.PendingDonations==pending&&c.HasPendingSettlement,"storage failure neither loses nor credits the high balance");}
        Check(c.FinishStream()&&!c.FinishStream()&&c.Profile.PendingDonations==due&&c.Profile.History[0].Recap.PendingAfterSettlementRubles==due&&
            c.Profile.History[0].Recap.WithdrawalFeeAtSettlementRubles==StreamRules.WithdrawalFee(due),"same frozen episode settles exactly once past one billion, matching diary");
        c=new CareerService(near);Check(c.HasSave&&c.Profile.PendingDonations==due&&c.Profile.History[0].PayoutRubles==actual.PayoutRubles,"post-billion exact reload");
        long revision=c.Profile.Revision,amount=500000000L,fee=StreamRules.WithdrawalFee(amount);
        var stale=new CareerService(near);
        Check(!c.WithdrawDonations(149,revision)&&!c.WithdrawDonations(due+1,revision)&&!c.WithdrawDonations(-1,revision),"range checks before fee/debit");
        using(var held=new FileStream(lockFile,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
        {Check(!c.WithdrawDonations(amount,revision)&&c.Profile.PendingDonations==due&&c.Profile.Revision==revision,"locked withdrawal preserves full ledger");}
        Check(c.WithdrawDonations(amount,revision)&&c.Profile.PendingDonations==due-amount&&c.Profile.Balance==1850+amount-fee&&
            !c.WithdrawDonations(amount,revision)&&!stale.WithdrawDonations(amount,revision),"partial, fee exact; same and stale-process attempts cannot repeat debit");
        c=new CareerService(near);Check(c.Profile.PendingDonations==due-amount&&!c.WithdrawDonations(amount,revision),"old confirmation rejected after restart");
        long before=c.Profile.Balance,r=c.Profile.PendingDonations;
        Check(c.WithdrawDonations()&&!c.WithdrawDonations()&&c.Profile.Balance==before+r-StreamRules.WithdrawalFee(r)&&c.Profile.PendingDonations==0,"legacy no-arg withdraw all exactly once");

        var high=WideFixture("int32",2147483650L,3000000000L);
        c=new CareerService(high);before=c.Profile.Balance;
        Check(c.BuyFridgePortion(1)&&c.BuyFridgePortion(1)&&c.Profile.Balance==before-85,"ordinary food and stable id at Int32 overflow");
        Check(c.PurchaseEquipment("pc_creator")&&c.PickUpDelivery()&&c.InstallDelivery()&&!c.PurchaseEquipment("pc_creator"),"real expensive installed equipment with Int64 wallet");
        before=c.Profile.Balance;
        var receipt=c.PlayEntertainment(c.Profile.NextEntertainmentId,"cases","open",299);
        Check(receipt!=null&&receipt.BalanceAfterRubles==before-299&&c.Profile.Balance==receipt.BalanceAfterRubles,"existing offline cosmetic receipt uses exact wide integer");
        before=c.Profile.Balance;r=c.Profile.PendingDonations;Check(c.WithdrawDonations()&&c.Profile.Balance==before+r-StreamRules.WithdrawalFee(r)&&c.Profile.Balance>int.MaxValue,"ordinary payout crosses Int32 on both accounts");
        c=new CareerService(high);
        Check(c.Profile.EntertainmentHistory[0].BalanceAfterRubles==receipt.BalanceAfterRubles&&c.Profile.IsValid()&&StreamRules.Rubles(c.Profile.Balance).Contains(" "),"wide receipt and display digits survive reload");

        // A recomputed envelope hash does not make an impossible historical v5 integer valid.
        string corruptDir=Path.Combine(Path.GetTempPath(),"streamer-invalid-v5-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(corruptDir);
        var badStore=new CareerStore(corruptDir);var env=JsonNode.Parse(File.ReadAllText(high.SavePath)).AsObject();
        var body=JsonNode.Parse(env["Data"].GetValue<string>()).AsObject();body["Version"]=5;
        string encoded=body.ToJsonString();env["Data"]=encoded;env["Checksum"]=Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(encoded)));
        File.WriteAllText(badStore.SavePath,env.ToJsonString());
        Check(badStore.Load().Status==CareerLoadStatus.Invalid,"invalid above-billion historical version is not silently legitimised by migration");
        var maximum=WideFixture("numeric-bound",long.MaxValue-100,1000);
        c=new CareerService(maximum);Check(c.Profile.MaximumWithdrawalRubles==0&&!c.WithdrawDonations(),"actual numeric limit safe and prior funds retained");
        Check(c.BuyFridgePortion(1)&&c.Profile.MaximumWithdrawalRubles>=150,"ordinary purchase creates room for partial transfer");
        before=c.Profile.Balance;r=c.Profile.PendingDonations;long selected=c.Profile.MaximumWithdrawalRubles;fee=StreamRules.WithdrawalFee(selected);
        Check(c.WithdrawDonations()&&c.Profile.PendingDonations==r-selected&&c.Profile.Balance==before+selected-fee&&c.Profile.Balance<=long.MaxValue,
            "at signed long edge, preserve all untransferred funds and charge only actual transfer fee");
        c=new CareerService(maximum);Check(c.HasSave&&c.Profile.IsValid()&&c.Profile.PendingDonations==r-selected,"numeric edge reload does not reinterpret money as int/double");
        Check(StreamRules.Rubles(long.MaxValue)=="9 223 372 036 854 775 807 ₽","19-digit exact format no scientific notation");
        Console.WriteLine("Wide money: old pending="+pending+", actual settled="+actual.PayoutRubles+", new pending="+due+"; full/partial verified, no hidden money loss, Int32/Int64 plus fee boundaries.");
    }
}
