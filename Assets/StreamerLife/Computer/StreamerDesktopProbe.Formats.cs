#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using System;
using System.IO;
using UnityEngine;

namespace StreamerLifeTrue
{
    internal sealed class DeskFormatProbeContext
    {
        internal CareerService Career;
        internal Func<string,IEnumerator> Click;
        internal Action<string> Page;
        internal Func<bool> Escape;
        internal Func<string> ActivePage;
        internal Action<double> Advance;
        internal Action Refresh;
        internal Action<string,bool> Check;
    }
    public sealed partial class StreamerDesktopProbe
    {
        private IEnumerator VerifyFormatJourneys(Transform anchor,Camera cam)
        {
            if(!DeskFormatBridge.Has("sound_workshop")&&!DeskFormatBridge.Has("result_review")&&!DeskFormatBridge.Has("channel_questions")){
                report.AppendLine("SKIP optional editorial format activities not installed");yield break;
            }
            Check("included editorial format app provides real UI journey",DeskFormatBridge.ProbeJourney!=null);
            // Separate save; actual UI commands and actual service clock, with no writes to the
            // owner's normal profile and no speculative events from a decorative UI.
            service=new CareerService(new CareerStore(Path.Combine(directory,"editorial-formats")));
            Check("isolated editorial activity career",service.StartNewCareer(false));
            desktop.Initialize(service,anchor,cam);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            yield return DeskFormatBridge.ProbeJourney(new DeskFormatProbeContext{
                Career=service,Click=Click,Page=Page,Escape=desktop.HandleEscape,ActivePage=()=>desktop.ProbePage,
                Advance=dt=>{if(!desktop.StreamPaused&&service.ActiveSession!=null)service.Advance(dt);desktop.ProbeRefresh();},
                Refresh=desktop.ProbeRefresh,Check=Check
            });
            Check("format test left no unresolved broadcast",service.ActiveSession==null);
        }
    }
    public sealed partial class ComputerDesktop
    {
        // Use the ordinary state transition/update method and actual UI refresh, not a second
        // career timer or hidden route. Caller is the explicit disposable development journey.
        internal void ProbeRefresh(){refreshAt=0;Update();Canvas.ForceUpdateCanvases();}
    }
}
#endif
