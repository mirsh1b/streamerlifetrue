using System;
using System.IO;
using System.Linq;
using StreamerLifeTrue;

internal static class AdapterProof
{
    static int checks;
    static void Check(bool ok,string detail){checks++;if(!ok)throw new InvalidOperationException(detail);}
    static int Main()
    {
        string dir=Path.Combine(Path.GetTempPath(),"stl-entertainment-presentation-"+Guid.NewGuid().ToString("N"));
        try
        {
            var service=new CareerService(new CareerStore(dir));var adapter=new CareerEntertainmentAdapter();
            Check(service.StartNewCareer(false),"real fresh career");
            var before=service.Profile;long wallet=before.Balance;long revision=before.Revision,seq=before.NextEntertainmentId;
            for(int tab=0;tab<3;tab++)
            {
                var product=EntertainmentCatalog.Items[tab];
                var initial=adapter.Read(service,tab,null,0);
                Check(initial.Choices.Length==product.Selections.Count&&initial.Stakes.SequenceEqual(product.AllowedStakes),"all exact catalogue selections/amounts visible "+product.Id);
                foreach(var option in product.Selections)foreach(int stake in product.AllowedStakes)
                {
                    var v=adapter.Read(service,tab,option.Id,stake);
                    Check(v.Choice==option.Id&&v.Stake==stake&&v.ExpectedId==seq&&v.WalletRubles==wallet&&v.CanCommit==service.CanPlayEntertainment(product.Id,option.Id,stake,out _),"authority quote "+product.Id+"/"+option.Id+"/"+stake);
                }
            }
            var stable=adapter.Read(service,0,"red",10);
            long allocated=GC.GetAllocatedBytesForCurrentThread();bool same=true;
            for(int i=0;i<5000;i++)same&=ReferenceEquals(stable,adapter.Read(service,0,"red",10));
            long steadyBytes=GC.GetAllocatedBytesForCurrentThread()-allocated;
            Check(same&&steadyBytes<1024,"unchanged source refresh avoids history and odds allocations");
            Check(service.Profile.Revision==revision&&service.Profile.NextEntertainmentId==seq&&service.Profile.Balance==wallet,"viewing any rule doesn't spend or draw");
            Check(!adapter.Read(service,0,"unknown",7).CanCommit,"invalid choice and amount cannot resolve");
            Check(adapter.Commit(service,seq,0,"red",10,out _),"real wheel operation");
            var first=service.Profile.EntertainmentHistory[0];
            var wheel=adapter.Read(service,0,"red",10);
            Check(wheel.Wheel==first.RouletteNumber&&wheel.OutcomeTitle==first.OutcomeLabel&&wheel.WalletRubles==wallet-10+first.ReturnRubles,"actual wheel projection and wallet");
            long newSeq=service.Profile.NextEntertainmentId;long after=service.Profile.Balance;
            Check(adapter.Commit(service,seq,0,"red",10,out _)&&service.Profile.NextEntertainmentId==newSeq&&service.Profile.Balance==after,"repeat confirmed ID returns original, no duplicate debit");
            Check(!adapter.Commit(service,seq,1,"spin",10,out _)&&service.Profile.Balance==after,"stale mismatched confirmed terms rejected");
            Check(adapter.Commit(service,newSeq,2,"open",EntertainmentCatalog.CasePriceRubles,out _),"real fixed price case");
            var opened=service.Profile.EntertainmentHistory[0];var collection=adapter.Read(service,3,null,0);
            Check(collection.Collection.Single().Id==opened.CosmeticId&&collection.Collection.Single().Name==opened.CosmeticName,"actual awarded cosmetic, not tier placeholder");
            Check(adapter.Read(service,2,null,0).CosmeticId==opened.CosmeticId&&adapter.Read(service,2,null,0).Edition==opened.CosmeticTier,"correct result artwork metadata");
            var loaded=new CareerService(new CareerStore(dir));var ledger=adapter.Read(loaded,4,null,0);
            Check(ledger.Journal.Length==2&&ledger.Journal[0].Title.EndsWith(opened.OutcomeLabel)&&ledger.WalletRubles==service.Profile.Balance,"real atomic reload mirrors ledger");
            Check(loaded.SetBroadcastDraft("Игровой эфир","virtual_entertainment","none")&&loaded.StartStream(571)&&loaded.ActiveSession.UsesEntertainment,"actual local entertainment stream");
            long liveId=loaded.Profile.NextEntertainmentId;
            Check(adapter.Commit(loaded,liveId,1,"spin",10,out _),"real format activity while live");
            var live=loaded.Profile.EntertainmentHistory[0];var view=adapter.Read(loaded,1,"spin",10);
            Check(live.DuringBroadcast&&view.Reels.SequenceEqual(new[]{live.SlotA,live.SlotB,live.SlotC})&&view.SummaryLine.Contains(loaded.ActiveSession.Viewers+" зр."),"true live receipt, symbols and actual viewer display");
            Check(loaded.ActiveSession.DiaryEvents.Count(x=>x.Kind==BroadcastEventKind.EntertainmentPlayed&&x.ReferenceId==liveId)==1,"one real broadcast diary activity");
            Check(adapter.Commit(loaded,liveId,1,"spin",10,out _)&&loaded.ActiveSession.DiaryEvents.Count(x=>x.Kind==BroadcastEventKind.EntertainmentPlayed)==1,"retry no duplicate stream event");
            var stableLive=adapter.Read(loaded,1,"spin",10);
            var liveLedger=stableLive.Journal;var copyBefore=stableLive.SummaryLine;
            allocated=GC.GetAllocatedBytesForCurrentThread();same=true;
            for(int i=0;i<5000;i++)same&=ReferenceEquals(stableLive,adapter.Read(loaded,1,"spin",10));
            long liveBytes=GC.GetAllocatedBytesForCurrentThread()-allocated;
            Check(same&&liveBytes<1024,"steady live refresh avoids new ledger allocations");
            loaded.Advance(10);
            var advanced=adapter.Read(loaded,1,"spin",10);
            Check(ReferenceEquals(stableLive,advanced)&&ReferenceEquals(liveLedger,advanced.Journal)&&advanced.SummaryLine!=copyBefore,"live whole second updates only the actual summary, not the ledger");
            Console.WriteLine("Fixed-state reads: "+steadyBytes+" bytes /5000; live "+liveBytes+" bytes /5000.");
            Check(loaded.FinishStream()&&loaded.Profile.History[0].Recap.FormatId=="virtual_entertainment","real normal format settlement");
            Console.WriteLine("PASS: "+checks+" direct checks of exact playable entertainment UI adapter, game receipts, wallet, reload and live diary.");return 0;
        }
        catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
        finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
}
