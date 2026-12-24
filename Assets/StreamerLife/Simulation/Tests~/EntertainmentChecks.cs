using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    private static void EntertainmentChecks()
    {
        var products=EntertainmentCatalog.Items;
        Check(products.Count==3&&products[0].Id=="roulette"&&products[1].Id=="slot_machine"&&
            products[2].Id=="cases"&&products[0].Selections.Count==43&&products[0].AllowedStakes.Count==6,
            "three fictional apps use real catalog options, not decorative choices");
        // Enumerate the finite odds exactly; payouts are gross and all selection classes have 36/37 RTP.
        foreach(var selection in products[0].Selections)
        {
            int sum=Enumerable.Range(0,37).Sum(n=>EntertainmentCatalog.RouletteMultiplier(selection.Id,n));
            Check(sum==36,"roulette expected return 36/37 of virtual stake, including zero and straight number");
        }
        Check(EntertainmentCatalog.RouletteMultiplier("number_0",0)==36&&
            EntertainmentCatalog.RouletteMultiplier("black",0)==0&&EntertainmentCatalog.RouletteMultiplier("even",0)==0,
            "zero is neither colour pair nor even/odd payout");
        int triple=0,pair=0,loss=0,sumSlots=0;
        for(int a=0;a<5;a++)for(int b=0;b<5;b++)for(int z=0;z<5;z++)
        {
            int n=EntertainmentCatalog.SlotMultiplier(a,b,z);sumSlots+=n;
            if(n==10)triple++;else if(n==1)pair++;else if(n==0)loss++;
        }
        Check(triple==5&&pair==60&&loss==60&&sumSlots==110,
            "complete 125-outcome slot table: exactly 88% expected gross return, no hidden guaranteed profit");
        int[] tiers=new int[4];var counts=new Dictionary<string,int>();
        for(int i=0;i<1000;i++)
        {
            var choice=EntertainmentCatalog.CosmeticAt(i);tiers[choice.Tier]++;
            counts.TryGetValue(choice.Id,out int previous);counts[choice.Id]=previous+1;
        }
        Check(tiers.SequenceEqual(new[]{650,270,70,10})&&counts.Count==8&&
            EntertainmentCatalog.Cosmetics.All(c=>counts[c.Id]==c.Weight),
            "complete case weight space, all eight collectible IDs and exact displayed odds");
        int[] numbers=new int[37];
        string sampleKey="0123456789abcdef0123456789abcdef";
        for(int id=1;id<=37000;id++)
        {
            var outcome=EntertainmentReceipt.Resolve(sampleKey,id,products[0],"red",50);
            Check(outcome.ReturnRubles==50*EntertainmentCatalog.RouletteMultiplier("red",outcome.RouletteNumber),
                "seeded outcome corresponds to exact paytable");
            numbers[outcome.RouletteNumber]++;
        }
        Check(numbers.All(n=>n>820&&n<1180),"deterministic 37k simulation reaches every number with plausible frequency");

        string dir=Path.Combine(Path.GetTempPath(),"streamer-virtual-entertainment-"+Guid.NewGuid().ToString("N"));
        var store=new CareerStore(dir);var c=new CareerService(store);
        Check(c.StartNewCareer(false)&&c.Profile.EntertainmentTransactions==0&&
            c.Profile.EntertainmentHistory.Count==0&&c.Profile.EntertainmentCollection.Count==0,
            "new career has empty fictional ledger/collection");
        long cash=c.Profile.Balance;long revision=c.Profile.Revision;
        Check(!c.CanPlayEntertainment("missing","spin",10,out _)&&
            !c.CanPlayEntertainment("roulette","number_37",10,out _)&&
            !c.CanPlayEntertainment("roulette","red",11,out _)&&
            !c.CanPlayEntertainment("cases","open",298,out _)&&
            c.PlayEntertainment(3,"roulette","red",10)==null&&c.Profile.Revision==revision&&c.Profile.Balance==cash,
            "unknown options, invalid virtual stake and future action ID never touch wallet");
        Check(c.CanPlayEntertainment("cases","open",299,out _),"fixed-price case can actually be bought");
        long id1=c.Profile.NextEntertainmentId;
        var opened=c.PlayEntertainment(id1,"cases","open",299);
        Check(opened!=null&&opened.ReturnRubles==0&&opened.NetRubles==-299&&opened.CosmeticCountAfter==1&&
            c.Profile.Balance==cash-299&&c.Profile.EntertainmentCasesOpened==1&&
            c.Profile.EntertainmentCollection.Single().CosmeticId==opened.CosmeticId&&
            c.Profile.EntertainmentCollection.Single().DuplicateCount==0,
            "one saved collectible and real fictional wallet debit, not monetary reward");
        long afterFirst=c.Profile.Revision;
        Check(c.PlayEntertainment(id1,"cases","open",299)?.Id==id1&&c.Profile.Revision==afterFirst&&
            c.Profile.EntertainmentTransactions==1&&c.PlayEntertainment(id1,"roulette","red",10)==null,
            "same request id + terms returns original receipt; different request rejects");
        var loaded=new CareerService(store);
        Check(loaded.Profile.EntertainmentHistory.Single().CosmeticId==opened.CosmeticId&&
            loaded.Profile.EntertainmentCollection.Single().Count==1&&loaded.Profile.NextEntertainmentId==2,
            "receipt/collection/sequence survive atomic file reload");
        long id2=loaded.Profile.NextEntertainmentId;
        var expected=EntertainmentReceipt.Resolve(loaded.Profile.CareerId,id2,products[0],"number_17",25);
        using(var held=new FileStream(Path.Combine(dir,"career.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None))
        {
            Check(loaded.PlayEntertainment(id2,"roulette","number_17",25)==null&&
                loaded.Profile.NextEntertainmentId==id2&&loaded.Profile.Balance==cash-299,
                "failed atomic save exposes no outcome and no debit/increment");
        }
        var roulette=loaded.PlayEntertainment(id2,"roulette","number_17",25);
        Check(roulette!=null&&roulette.RouletteNumber==expected.RouletteNumber&&roulette.ReturnRubles==expected.ReturnRubles&&
            loaded.Profile.Balance==cash-299-25+roulette.ReturnRubles,
            "retry exactly same deterministic draw and one settlement");
        Check(c.PlayEntertainment(id2,"roulette","number_17",25)==null,
            "stale separate service cannot overwrite another saved operation");
        var live=new CareerService(store);
        Check(live.SetBroadcastDraft("Свободный вечер","virtual_entertainment","none")&&
            !live.SetBroadcastDraft("bad","virtual_entertainment","win_round")&&
            live.StartStream(571)&&live.ActiveSession.UsesEntertainment&&!live.ActiveSession.UsesFps&&
            !live.RecordFpsShot(true,true)&&!live.RecordFpsRound(true,0)&&!live.Sort(ParcelShape.Circle),
            "real shared session for optional virtual entertainment, no fictional arena/parcel commands");
        var session=live.ActiveSession;
        long tx=live.Profile.NextEntertainmentId;long before=live.Profile.Balance;
        var slots=live.PlayEntertainment(tx,"slot_machine","spin",10);
        Check(slots!=null&&slots.DuringBroadcast&&slots.ReturnRubles==10*EntertainmentCatalog.SlotMultiplier(slots.SlotA,slots.SlotB,slots.SlotC)&&
            live.Profile.Balance==before+slots.NetRubles&&
            session.DiaryEvents.Count(x=>x.Kind==BroadcastEventKind.EntertainmentPlayed&&x.ReferenceId==slots.Id)==1,
            "actual virtual live outcome and receipt-linked timeline once");
        Check(live.PlayEntertainment(tx,"slot_machine","spin",10)?.Id==tx&&
            session.DiaryEvents.Count(x=>x.Kind==BroadcastEventKind.EntertainmentPlayed)==1,
            "duplicate receipt never adds another audience action");
        live.Advance(40);
        Check(live.FinishStream()&&live.Profile.History[0].Recap.FormatId=="virtual_entertainment"&&
            live.Profile.History[0].Recap.Events.Any(e=>e.Kind==BroadcastEventKind.EntertainmentPlayed&&e.ReferenceId==slots.Id)&&
            live.Profile.History[0].FpsShots==0&&live.Profile.History[0].CorrectSorts==0&&
            live.Profile.Balance==before+slots.NetRubles&&live.Profile.EntertainmentTransactions==tx,
            "finishing live stream does not pay or debit virtual entertainment twice");
        Check(live.StartStream(572),"another voluntary virtual stream");
        tx=live.Profile.NextEntertainmentId;
        var persisted=live.PlayEntertainment(tx,"slot_machine","spin",10);
        Check(persisted!=null,"live virtual transaction saved before exit");
        var crashed=new CareerService(store);
        Check(crashed.Profile.EntertainmentTransactions==tx&&crashed.Profile.CompletedStreams==1&&
            crashed.ActiveSession==null&&crashed.PlayEntertainment(tx,"slot_machine","spin",10)?.Id==tx,
            "exit before stream settlement cannot reroll an already committed virtual outcome");

        // Bounded receipt history while lifetime ledger remains exact.
        var profile=CareerProfile.New();long spent=0,gross=0;
        for(int i=0;i<80;i++)
        {
            var r=profile.ApplyEntertainment(profile.NextEntertainmentId,products[1],"spin",10,false);
            Check(r!=null,"bounded wallet fixture accepts affordable 10-ruble virtual plays");
            spent+=r.StakeRubles;gross+=r.ReturnRubles;
            Check(profile.IsValid(),"virtual ledger and full career invariant after actual outcome");
        }
        Check(profile.EntertainmentHistory.Count==40&&profile.EntertainmentHistory[0].Id==80&&
            profile.EntertainmentHistory.Last().Id==41&&profile.EntertainmentSpentRubles==spent&&
            profile.EntertainmentReturnedRubles==gross&&profile.Balance==StreamRules.InitialBalance-spent+gross,
            "bounded receipt history preserves exact lifetime spent/returned and no extra income");
        // Generate deterministic case duplicates without inventing inventory. Outer test returns
        // new career per short collection run; actual wallet funds all purchases.
        bool duplicateSeen=false;
        for(int i=0;i<4;i++)
        {
            var p=CareerProfile.New();p.CareerId="0123456789abcdef0123456789abcde"+i.ToString("x");
            for(int j=0;j<6;j++)
            {
                var r=p.ApplyEntertainment(p.NextEntertainmentId,products[2],"open",299,false);
                Check(r!=null&&p.IsValid(),"case funded from actual profile balance");
                if(r.CosmeticCountAfter>1)duplicateSeen=true;
            }
            Check(p.EntertainmentCollection.Sum(x=>x.Count)==6&&p.Balance==56&&
                p.EntertainmentReturnedRubles==0,"actual case ownership counts include duplicate, no cash return");
        }
        Check(duplicateSeen,"repeated cosmetic represented (deterministic actual draws)");

        // Upgrade a v2 empty virtual ledger while retaining all existing diary data.
        string oldDir=Path.Combine(Path.GetTempPath(),"streamer-virtual-v2-"+Guid.NewGuid().ToString("N"));
        var oldStore=new CareerStore(oldDir);var old=new CareerService(oldStore);
        Check(old.StartNewCareer(false)&&old.StartStream(15),"v2 migration fixture actual stream");
        old.Advance(150);
        var envelope=JsonNode.Parse(File.ReadAllText(oldStore.SavePath)).AsObject();
        var body=JsonNode.Parse(envelope["Data"].GetValue<string>()).AsObject();
        body["Version"]=2;
        foreach(string name in new[]{"EntertainmentHistory","EntertainmentCollection","EntertainmentTransactions","EntertainmentSpentRubles","EntertainmentReturnedRubles","EntertainmentCasesOpened"})
            body.Remove(name);
        string data=body.ToJsonString();envelope["Data"]=data;
        envelope["Checksum"]=Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(data)));
        File.WriteAllText(oldStore.SavePath,envelope.ToJsonString());
        var upgraded=new CareerService(oldStore);
        Check(upgraded.HasSave&&upgraded.Profile.Version==CareerProfile.CurrentVersion&&upgraded.Profile.EntertainmentTransactions==0&&
            upgraded.Profile.CompletedStreams==1&&upgraded.Profile.History[0].Recap!=null&&
            upgraded.Profile.BroadcastWeeks[0].CompletedStreams==1,
            "v2→v3 retains real diary and starts empty virtual ledger");
        Check(upgraded.PlayEntertainment(1,"slot_machine","spin",10)!=null&&
            new CareerService(oldStore).Profile.EntertainmentTransactions==1,
            "migrated virtual receipt saved with verified v3 schema");
        Console.WriteLine("Virtual entertainment QA: exact finite odds, 37,000 seeded roulette outputs, atomic request id/retry, live common session, crash reload, collection duplicates, v2→v3.");
    }
}
