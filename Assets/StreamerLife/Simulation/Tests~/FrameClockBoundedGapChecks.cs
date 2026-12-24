using System;
using System.IO;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    // Actual career/household, not a Unity frame simulation or a made-up payout.
    // Compare the rendered frame policy with explicit accepted durations/events.
    static void FrameClockBoundedGapChecks()
    {
        string root=Path.Combine(Path.GetTempPath(),"streamer-clock-bound-"+Guid.NewGuid().ToString("N"));
        try
        {
            CareerService Create(string name)
            {
                var store=new CareerStore(Path.Combine(root,name));
                var p=CareerProfile.New();
                p.AnonymousFollowers=5000000;p.LifetimeFollows=5000000;p.Reputation=85;
                Check(p.IsValid()&&store.Commit(p,null,CareerLoadStatus.Missing,true,out _),"valid isolated mature audience clock fixture");
                var c=new CareerService(store);
                Check(c.StartFreeStream(601)&&c.SetFreeStreamGame(true),"actual live stream starts in both frame-clock fixtures");return c;
            }
            var rendered=Create("rendered");var accepted=Create("accepted");
            var actualSession=rendered.ActiveSession;var expectedSession=accepted.ActiveSession;
            double baseWorld=rendered.WorldMinutes,credited=0;
            // Heavy active frames still accept ≤1 second; the gap, paused and lost-focus
            // ticks accept zero, with no later backlog. Real interactions only follow
            // the same accepted progress on both independent careers.
            var frames=new[]{
                (wall:.016f,seconds:.016f,focus:true,menu:false,pc:false),
                (wall:1.15f,seconds:1f,focus:true,menu:false,pc:false),
                (wall:2.6f,seconds:1f,focus:true,menu:false,pc:false),
                (wall:4.99f,seconds:1f,focus:true,menu:false,pc:false),
                (wall:5f,seconds:0f,focus:true,menu:false,pc:false),
                (wall:9f,seconds:0f,focus:true,menu:false,pc:false),
                (wall:.3f,seconds:0f,focus:false,menu:false,pc:false),
                (wall:.7f,seconds:0f,focus:true,menu:true,pc:false),
                (wall:.6f,seconds:0f,focus:true,menu:false,pc:true),
                (wall:.4f,seconds:.4f,focus:true,menu:false,pc:false)};
            for(int cycle=0;cycle<180;cycle++)
                foreach(var frame in frames)
                {
                    var policy=new ApartmentInputPolicy(ApartmentMode.Computer,frame.focus,frame.menu,false,false,frame.pc);
                    float actual=policy.AllowStreamTime?ApartmentInputPolicy.ActiveFrameSeconds(frame.wall):0f;
                    Check(actual==frame.seconds,"frame policy matches explicit active duration, including pause/focus boundaries");
                    if(actual>0f){rendered.AdvanceWorldTime(actual);rendered.Advance(actual);}
                    if(frame.seconds>0f){accepted.AdvanceWorldTime(frame.seconds);accepted.Advance(frame.seconds);}
                    credited+=frame.seconds;
                    if(cycle>=30&&frame.seconds>=1f)
                        Check(rendered.RecordFpsShot(true,true)==accepted.RecordFpsShot(true,true),"same actual active performance opportunities, no gap actions");
                    Check(ReferenceEquals(actualSession,rendered.ActiveSession)&&actualSession.ElapsedSeconds==expectedSession.ElapsedSeconds&&
                        Math.Abs(rendered.WorldMinutes-accepted.WorldMinutes)<1e-7,"one live clock and one household clock follow explicit accepted time");
                }
            Check(actualSession.ElapsedSeconds<=credited&&credited-actualSession.ElapsedSeconds<1.0/StreamRules.TickRate+.00001&&
                Math.Abs(rendered.WorldMinutes-baseWorld-credited*StreamRules.SimulatedMinutesPerFullStream/StreamRules.DurationSeconds)<.00001,
                "both clocks reflect only actual accepted seconds, without duplicated time");
            Check(actualSession.GrossDonationsRubles+actualSession.GrossPaidSubscriptionsRubles>0&&
                actualSession.GrossDonationsRubles==expectedSession.GrossDonationsRubles&&
                actualSession.GrossPaidSubscriptionsRubles==expectedSession.GrossPaidSubscriptionsRubles&&
                actualSession.NewSubscribers==expectedSession.NewSubscribers&&actualSession.NewPaidSubscriptions==expectedSession.NewPaidSubscriptions,
                "real earning fixture proves slow/gapped frames did not duplicate support or membership");
            Check(rendered.FinishStream()&&!rendered.FinishStream()&&accepted.FinishStream()&&!accepted.FinishStream()&&
                rendered.Profile.PendingDonations==accepted.Profile.PendingDonations&&rendered.Profile.Balance==accepted.Profile.Balance&&
                rendered.Profile.CompletedStreams==1&&accepted.Profile.CompletedStreams==1,
                "actual ledger settles one matching payout despite irregular multi-second frames");
        }
        finally{if(Directory.Exists(root))Directory.Delete(root,true);}
    }
}
