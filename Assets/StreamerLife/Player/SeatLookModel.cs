using System;

namespace StreamerLifeTrue
{
    // Eye offsets are relative to the seated pose, never the world axes. Optical focus does
    // not overwrite them, so looking away/focusing/chatting never drops the broadcast.
    internal sealed class SeatLookModel
    {
        public const float Near=.19f, Far=-.13f;
        public float Yaw{get;private set;} public float Pitch{get;private set;}
        public float DesiredLean{get;private set;}
        static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
        static float Clamp(float x,float lo,float hi)=>Math.Max(lo,Math.Min(hi,x));
        public void Reset(){Yaw=Pitch=DesiredLean=0;}
        public void Turn(float dx,float dy,float sensitivity)
        {
            if(!Finite(dx)||!Finite(dy)||!Finite(sensitivity))return;
            var s=Clamp(sensitivity,.3f,4f);
            Yaw=Clamp(Yaw+Clamp(dx,-35,35)*s,-108,108);
            Pitch=Clamp(Pitch-Clamp(dy,-35,35)*s,-51,54);
        }
        public void Wheel(float steps)
        {
            if(Finite(steps))DesiredLean=Clamp(DesiredLean+.036f*Clamp(steps,-8,8),Far,Near);
        }
        public void BlockAt(float offset){DesiredLean=Clamp(offset,Far,Near);}
        public float Step(float current,float dt,bool instant)
        {
            if(instant)return DesiredLean;
            if(!Finite(dt)||dt<=0)return current;
            float next=DesiredLean+(current-DesiredLean)*(float)Math.Exp(-11*Math.Min(dt,.1f));
            return Math.Abs(next-DesiredLean)<.00025f?DesiredLean:next;
        }
        public static bool MayUseWheel(bool physical,bool captured,bool popup,bool typingOrUiUnderPointer,bool looking)
            =>physical&&!captured&&!popup&&(looking||!typingOrUiUnderPointer);
    }
}
