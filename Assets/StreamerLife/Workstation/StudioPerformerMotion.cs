using System;

namespace StreamerLifeTrue
{
    // Ephemeral presentation state only. No save, economy, device input, microphone audio or synthetic speech.
    internal enum StudioReaction { None=0,Answer=1,Good=2,CheckAudio=3,Win=4 }
    internal struct StudioMotionInput
    {
        internal bool Live,Typing,Playing,Reduced,Edited,HasTarget;
        internal float LookYaw,LookPitch,TargetX,TargetY,TargetZ;
        internal StudioReaction Reaction;
    }
    internal struct StudioMotionFrame
    {
        internal float SpinePitch,SpineRoll,SpineYaw,NeckYaw,HeadYaw,HeadPitch,HeadRoll,GazeYaw,Typing,Gesture,KeyLift;
        internal int Finger;internal bool RightFinger;
    }
    internal sealed class StudioPerformerMotion
    {
        float breathPhase,swayPhase,typing,yaw,pitch,reactRemaining,reactDuration,gestureHold,keyTime,keyAmount;
        int pressOrdinal=-1;StudioReaction reaction;
        static float Clamp(float x,float a,float b)=>Math.Max(a,Math.Min(b,x));
        static float Safe(float x)=>float.IsNaN(x)||float.IsInfinity(x)?0:x;
        static float Lerp(float a,float b,float t)=>a+(b-a)*t;
        static float Smooth(float a,float goal,float dt,float rate)=>Lerp(a,goal,1-(float)Math.Exp(-dt*rate));
        static float Ease(float t){t=Clamp(t,0,1);return t*t*(3-2*t);}
        internal void Reset(){breathPhase=swayPhase=typing=yaw=pitch=reactRemaining=reactDuration=gestureHold=keyTime=keyAmount=0;pressOrdinal=-1;reaction=0;}
        internal StudioMotionFrame Step(float dt,StudioMotionInput s)
        {
            dt=Clamp(Safe(dt),0,.1f);
            // Wrap each oscillator at its own continuous angular period, never snap
            // the presenter back to phase zero after an arbitrary stream timer.
            const float cycle=2*(float)Math.PI;
            breathPhase=(breathPhase+dt*1.53f)%cycle;swayPhase=(swayPhase+dt*.71f)%cycle;
            bool text=s.Typing&&!s.Playing;
            typing=Smooth(typing,text?1:0,dt,10);
            if(Math.Abs(typing-(text?1:0))<.0003f)typing=text?1:0;
            float wantedYaw=Clamp(Safe(s.LookYaw),-66,66);
            float wantedPitch=Clamp(Safe(s.LookPitch),-35,44);
            yaw=Smooth(yaw,wantedYaw,dt,9);pitch=Smooth(pitch,wantedPitch,dt,9);
            // One pulse for an actual changed local text field; focus alone never generates keystrokes.
            if(s.Edited&&text&&!s.Reduced){pressOrdinal=(pressOrdinal+1)%8;keyTime=.24f;}
            if(keyTime>0)keyTime=Math.Max(0,keyTime-dt);
            float keyGoal=text&&!s.Reduced&&keyTime>0?(float)Math.Sin(Math.PI*keyTime/.24f)*typing:0;
            keyAmount=Smooth(keyAmount,keyGoal,dt,18);
            if(keyAmount<.002f&&keyGoal==0)keyAmount=0;
            // Only a new authoritative broadcast event can start this short visual reaction.
            if(s.Reaction!=StudioReaction.None&&s.Live&&!s.Reduced)
            {
                reaction=s.Reaction;reactDuration=reaction==StudioReaction.Win?1.2f:reaction==StudioReaction.Answer?.72f:.63f;
                reactRemaining=reactDuration;
            }
            if(!s.Live||s.Reduced){reaction=0;reactRemaining=0;}
            reactRemaining=Math.Max(0,reactRemaining-dt);
            float pulse=reactDuration>0?(float)Math.Sin(Math.PI*Clamp(reactRemaining/reactDuration,0,1)):0;
            float nod=reaction==StudioReaction.Win?-5f:reaction==StudioReaction.CheckAudio?3.5f:reaction==StudioReaction.Answer?3f:2.4f;
            bool gestureAllowed=s.Live&&!s.Reduced&&!text&&!s.Playing&&typing<.06f&&
                (reaction==StudioReaction.Win||reaction==StudioReaction.Answer);
            // Both hands are needed when the player has a captured game or an active editor.
            // Never let a celebration override their real posture.
            gestureHold=Smooth(gestureHold,gestureAllowed?pulse:0,dt,(text||s.Playing)?26:16);
            if(s.Reduced||!s.Live)gestureHold=0;
            float idle=s.Reduced?0:(float)Math.Sin(breathPhase),sway=s.Reduced?0:(float)Math.Sin(swayPhase);
            return new StudioMotionFrame{SpinePitch=.32f*idle,SpineRoll=.18f*sway,
                SpineYaw=.16f*yaw,NeckYaw=.46f*yaw,HeadYaw=.38f*yaw,GazeYaw=yaw,
                HeadPitch=pitch+nod*pulse+(s.Reduced?0:.35f*idle),
                HeadRoll=(reaction==StudioReaction.CheckAudio?2.4f*pulse:0)+.3f*sway,
                Typing=typing,Gesture=Ease(gestureHold),KeyLift=text&&!s.Reduced?keyAmount:0,
                Finger=pressOrdinal<0?-1:pressOrdinal/2,RightFinger=(pressOrdinal&1)==1};
        }
    }
}
