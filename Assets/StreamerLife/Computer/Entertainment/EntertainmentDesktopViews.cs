using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Only the real adapter registers an app. Missing or partial modules do not expose a decorative button.
    internal sealed partial class DesktopEntertainment : IDeskEntertainment
    {
        private readonly EntertainmentApp view=new EntertainmentApp(new CareerEntertainmentAdapter());
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            DeskEntertainmentBridge.Create=()=>new DesktopEntertainment();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DeskEntertainmentBridge.ProbeJourney=RunNativeProbe;
#endif
        }
        public void Mount(DeskEntertainmentContext ctx)
        {
            view.Mount(new EntertainmentHost(ctx.Host,ctx.UI,ctx.Career,ctx.Hint,ctx.ReducedMotion));
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            mountedProbeCareer=ctx.Career;
#endif
        }
        public void Refresh()=>view.Refresh();
        public bool Back()=>view.Back();
        public void Unmount()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            mountedProbeCareer=null;
#endif
            view.Unmount();
        }
    }

    // Real live source inside the common format dashboard (audience, questions, timer and mic stay with PC).
    internal sealed class EntertainmentFormatAdapter : IDeskFormatView
    {
        private readonly EntertainmentApp view=new EntertainmentApp(new CareerEntertainmentAdapter());
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()=>DeskFormatBridge.Register("virtual_entertainment",()=>new EntertainmentFormatAdapter());
        public void Mount(DeskFormatContext ctx)
        {
            if(ctx.Career.ActiveSession?.UsesEntertainment!=true)
                throw new InvalidOperationException("The selected live session is not the entertainment format.");
            view.Mount(new EntertainmentHost(ctx.Host,ctx.UI,ctx.Career,ctx.Hint,ctx.ReducedMotion,true,ctx.Interactive));
        }
        public void Refresh()=>view.Refresh();
        public void SetSuspended(bool suspended)=>view.SetSuspended(suspended);
        public bool HandleEscape()=>view.Back();
        public void Unmount()=>view.Unmount();
    }
}
