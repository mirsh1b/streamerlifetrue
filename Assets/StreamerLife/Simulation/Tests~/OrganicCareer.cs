using System;
using System.Linq;
using StreamerLifeTrue;
internal static partial class SimulationSmoke
{
    static void OrganicCareer(string[] args)
    {
        // Time here is seconds a person spends playing, NOT minutes on the accelerated in-world clock.
        int duration=int.Parse(args[Array.IndexOf(args,"--organic-career")+1]);
        string mode=args[Array.IndexOf(args,"--organic-career")+2];
        int hours=args.Length>4?int.Parse(args[4]):30;
        foreach(var seedText in args[Array.IndexOf(args,"--organic-career")+3].Split(','))
        {
            int seed=int.Parse(seedText);var p=CareerProfile.New();int spent=0,peak=0,clock=0,lastCheckpoint=0,maxSubs=0,losing=0;
            long visits=0,viaFeed=0;int sleeps=0;
            bool audited=Array.IndexOf(args,"--audit-catalog")>=0;
            string[] shopping=audited?
                new[]{EquipmentCatalog.LegacyMic,"camera_hd",EquipmentCatalog.SecondMonitor,"controller_compact","pc_creator","camera_4k","mic_broadcast","camera_cinema","pc_performance","pc_studio_ultra","pc_flagship"}.Where(x=>EquipmentCatalog.Get(x)!=null).ToArray():
                new[]{EquipmentCatalog.LegacyMic,"camera_hd","controller_compact","pc_creator","camera_cinema","pc_performance","pc_flagship"};
            int shoppingIndex=0;
            for(int n=0;clock+duration<=hours*3600;n++)
            {
                int id=p.CompletedStreams+1;string mic=p.EquippedEquipmentId(EquipmentCategory.Microphone);double gain=mode=="clip"?1:mode=="quiet"?.39:.55;
                // The improving performer still has a genuinely bad mix in occasional episodes.
                if(mode=="varied" && (n+seed)%47==0)gain=.99;
                var s=new StreamSession(id,unchecked(seed*1000003+n*17),p.Subscribers,p.Reputation,
                    p.TotalStreamSeconds,p.UpgradedMicrophone,gain,p.KnownViewerIds,p.FollowerIds,p.ArenaSnapshot(),
                    draft:BroadcastRules.FreeDraft("Эфир"),history:p.History,microphoneId:mic,memberships:p.MembershipsSnapshot(),
                    membershipStart:(long)p.SavedMembershipClock,anonymousFollowers:p.AnonymousFollowers,groupMemberships:p.GroupPassSnapshot());
                bool play=mode!="idle"&&mode!="talk"&&(mode!="varied"||n%3!=0);if(play)s.SetFreeGame(true);
                for(int sec=0;sec<duration;sec+=2)
                {
                    double elapsedHomeMinutes=sec*(double)StreamRules.SimulatedMinutesPerFullStream/StreamRules.DurationSeconds;
                    s.SetHostNeeds(CareerProfile.Unit(p.SavedEnergy-elapsedHomeMinutes/960.0),CareerProfile.Unit(p.SavedHunger+elapsedHomeMinutes/720.0));
                    s.Advance(Math.Min(2,duration-sec));
                    if(mode!="idle" && s.ActiveQuestion!=null && (n+sec+seed)%9!=0)s.AnswerQuestion();
                    if(play && sec%6==0)
                    {
                        bool hit=((n*13+sec+seed)%7)!=0;bool kill=hit&&((sec/6+n+seed)%3!=0);
                        s.RecordFpsShot(hit,kill,kill&&sec%18==0);
                    }
                    if(play&&sec%40==0&&sec>0)s.RecordFpsRound((sec/40+n+seed)%4!=0,0);
                }
                var r=s.Freeze();int last=p.Subscribers;
                visits+=r.RecommendedVisits;viaFeed+=r.RecommendationFollows;
                int prep=duration/5;
                var before=p;p=p.Copy();p.WorldPrepared=false;
                p.PrepareWorld(before,(duration+prep)*(double)StreamRules.SimulatedMinutesPerFullStream/StreamRules.DurationSeconds);
                if(!p.ApplyFinished(s,r))throw new Exception("settlement "+n+" "+p.Balance+" "+p.PendingDonations);
                if(p.Subscribers<last)losing++;
                peak=Math.Max(peak,r.PeakViewers);maxSubs=Math.Max(maxSubs,p.Subscribers);
                if(p.PendingDonations>=StreamRules.MinimumWithdrawalRubles)
                {if(!p.Withdraw()&&audited)throw new Exception("withdraw failed despite model plan: "+p.Balance+" + "+p.PendingDonations);}

                if((mode=="varied"||audited&&mode=="talk") && shoppingIndex<shopping.Length)
                {
                    string item=shopping[shoppingIndex];int price=EquipmentCatalog.Get(item).PriceRubles;
                    if(p.Balance>=price+255&&p.PurchaseStudioEquipment(item))
                    {
                        if(!p.PickUpDelivery()||!p.InstallDelivery())throw new Exception("install "+item);
                        spent+=price;shoppingIndex++;if(audited)Console.WriteLine($"BUY seed={seed} style={mode} hours={(clock+duration+prep)/3600.0:F2} {item} {price} RUB");
                    }
                }
                if(mode!="idle")
                {
                    if(p.SavedEnergy<.28){p.Sleep(6);sleeps++;}
                    while(p.SavedHunger>.62)
                    {
                        if(p.FridgePortions==0&&!p.BuyFood())break;
                        if(!p.TakeFood()||!p.EatFood())throw new Exception("food");
                    }
                }
                p.WorldPrepared=false;clock+=duration+prep;
                if(!p.IsValid())throw new Exception("career "+n);
                if(clock/18000>lastCheckpoint || clock+duration>hours*3600)
                {lastCheckpoint=clock/18000;Console.WriteLine($"seed={seed} mode={mode} show={duration}s hours={clock/3600.0:F2} followers={p.Subscribers} peak={peak} maxFollowers={maxSubs} lossShows={losing} paidNow={p.PaidSubscribers} spent={spent} cash={p.Balance} supplies={shoppingIndex} shows={p.CompletedStreams} viaFeed={viaFeed} recVisits={visits} meals={p.FoodEaten} sleeps={sleeps} grossDonations={p.TotalGrossDonations} grossPaid={p.TotalGrossPaidSubscriptions} platformFees={p.TotalPlatformFees} transferFees={p.TotalTransferFees} foodRub={p.FoodSpentRubles} pending={p.PendingDonations}");}
                if(mode=="idle"&&(p.Subscribers>0||p.TotalCashTransferred>0))throw new Exception("idle mint");
            }
            if(Array.IndexOf(args,"--persist")>=0)
            {
                string dir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"streamer-organic-late-"+Guid.NewGuid().ToString("N"));
                var store=new CareerStore(dir);if(!store.Commit(p,null,CareerLoadStatus.Missing,true,out string why))throw new Exception("organic save: "+why);
                long bytes=new System.IO.FileInfo(store.SavePath).Length;var reloaded=new CareerService(store);
                if(!reloaded.HasSave||reloaded.Profile.Subscribers!=p.Subscribers||reloaded.Profile.PaidSubscribers!=p.PaidSubscribers||
                    reloaded.Profile.Balance!=p.Balance||reloaded.Profile.CompletedStreams!=p.CompletedStreams||!reloaded.StartFreeStream(221)||!reloaded.FinishStream())
                    throw new Exception("organic reload or continuation");
                Console.WriteLine("ORGANIC-SAVE seed="+seed+" followers="+p.Subscribers+" paid="+p.PaidSubscribers+" bytes="+bytes+" continued=true");
            }
        }
    }
}
