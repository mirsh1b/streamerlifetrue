using System;
using StreamerLifeTrue;

internal static class PerformerMotionChecks
{
    internal static int Run()
    {
        int checks=0;
        void Check(bool okay,string what){checks++;if(!okay)throw new Exception("Studio motion: "+what);}
        var model=new StudioPerformerMotion();var input=new StudioMotionInput{Live=true,HasTarget=true,TargetX=0,TargetY=1.0282f,TargetZ=.1135f};
        StudioMotionFrame Frame(int n,StudioMotionInput v){var f=new StudioMotionFrame();for(int i=0;i<n;i++)f=model.Step(1f/60,v);return f;}
        var idle=Frame(120,input);Check(idle.Typing==0&&idle.KeyLift==0&&idle.Gesture==0,"idle never invents typing/cheers");
        input.Typing=true;
        var waiting=Frame(90,input);Check(waiting.Typing>.995f&&waiting.KeyLift==0,"editor focus repositions but never types alone");
        input.Edited=true;var first=model.Step(1f/60,input);input.Edited=false;
        var key=Frame(5,input);Check(key.KeyLift>.1f&&key.Finger==0&&!key.RightFinger,"accepted edit uses a left finger");
        input.Edited=true;var second=model.Step(1f/60,input);input.Edited=false;
        key=Frame(5,input);Check(key.KeyLift>.1f&&key.Finger==0&&key.RightFinger,"next edit alternates right fingers");
        key=Frame(90,input);Check(key.KeyLift==0,"no timer produces phantom keystrokes");
        input.Playing=true;key=Frame(90,input);Check(key.Typing<.001f&&key.KeyLift==0,"game capture returns mouse hand");
        input.Edited=true;key=Frame(1,input);input.Edited=false;Check(key.KeyLift==0,"capture blocks phantom editor changes");
        input.Playing=input.Typing=false;input.Live=false;input.Reaction=StudioReaction.Win;
        var off=model.Step(1f/60,input);input.Reaction=0;off=Frame(24,input);Check(off.Gesture==0,"no broadcast, no stream cheer");
        input.Live=true;input.Reaction=StudioReaction.Win;model.Step(1f/60,input);input.Reaction=0;
        var win=Frame(31,input);Check(win.Gesture>.65f&&win.HeadPitch< -2f,"real win drives short gesture and nod");
        input.Playing=true;var captured=Frame(18,input);Check(captured.Gesture<.002f,"active match ends free-hand gesture");
        input.Playing=false;
        var ended=Frame(120,input);Check(ended.Gesture<.0001f,"no repeated cheer from stale event");
        input.LookYaw=1000;input.LookPitch=-90;
        var turn=Frame(120,input);Check(Math.Abs(turn.GazeYaw-66)<.01&&turn.HeadPitch>=-35.4&&turn.HeadPitch<=-34.6,"bounded anatomical glance");
        input.LookYaw=-1000;input.LookPitch=90;turn=Frame(120,input);Check(Math.Abs(turn.GazeYaw+66)<.02&&turn.HeadPitch>=43.6&&turn.HeadPitch<=44.4,"opposite glance");
        input.Reduced=true;input.Typing=true;input.Edited=true;input.Reaction=StudioReaction.Win;var reduced=Frame(1,input);
        Check(reduced.KeyLift==0&&reduced.Gesture==0&&reduced.SpinePitch==0&&reduced.SpineRoll==0,"reduced motion disables decorative motion");
        input.LookYaw=float.NaN;input.LookPitch=float.PositiveInfinity;var bad=model.Step(float.PositiveInfinity,input);
        Check(float.IsFinite(bad.HeadPitch)&&float.IsFinite(bad.HeadYaw),"invalid inputs remain bounded");
        model.Reset();input=new StudioMotionInput{Reduced=true};var neutral=model.Step(1f/60,input);
        Check(neutral.Typing==0&&neutral.Gesture==0&&neutral.HeadPitch==0&&neutral.Finger==-1,"re-seat resets the previous broadcast's movement");
        model.Reset();StudioMotionFrame old=model.Step(1f/60,new StudioMotionInput{Live=true});
        for(int i=0;i<12000;i++){
            var next=model.Step(1f/60,new StudioMotionInput{Live=true});
            Check(Math.Abs(next.SpinePitch-old.SpinePitch)<.009&&Math.Abs(next.HeadRoll-old.HeadRoll)<.004,"no oscillator snap during a long stream");
            old=next;
        }
        return checks;
    }
}
