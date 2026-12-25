using System;

namespace StreamerLifeTrue
{
    // One scalar zoom at the seated position, never a camera translation through the monitor.
    // Re-target from the actually shown value on resize/reversal; the curve cannot overshoot.
    internal sealed class SeatedViewMotion
    {
        const float Duration=.23f;
        float start,target,elapsed;
        public float Current { get; private set; }
        public bool Active { get; private set; }
        public void Aim(float displayed,float next,bool immediate)
        {
            start=displayed;target=next;elapsed=0;
            Active=!immediate&&Math.Abs(target-start)>.025f;
            Current=Active?start:target;
        }
        public float Advance(float delta,bool immediate=false)
        {
            if(!Active)return Current;
            elapsed=Math.Min(Duration,elapsed+Math.Max(0,Math.Min(.1f,delta)));
            float t=immediate?1:elapsed/Duration;
            float eased=t*t*(3-2*t);
            Current=start+(target-start)*eased;
            if(t>=1){Active=false;Current=target;}
            return Current;
        }
    }

    // Desktop layer precedence, independent of Unity key events. A captured mini-game owns Esc
    // first; active typing and the app-menu modal close before fullscreen focus; the room comes after both.
    internal enum SeatedEscape { Desktop, PhysicalView }
    internal static class SeatedViewPolicy
    {
        public static SeatedEscape Escape(bool captured,bool focusView,bool systemPopup=false,bool typing=false)
            => !captured&&!systemPopup&&!typing&&focusView?SeatedEscape.PhysicalView:SeatedEscape.Desktop;
        public static bool MayToggle(ApartmentMode mode,bool initialized,bool focused,bool paused)
            => initialized&&focused&&!paused&&mode==ApartmentMode.Computer;
    }
}
