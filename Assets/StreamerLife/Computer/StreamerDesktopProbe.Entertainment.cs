#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.IO;
using UnityEngine;

namespace StreamerLifeTrue
{
    public sealed partial class StreamerDesktopProbe
    {
        private void VerifyEntertainment(Transform anchor,Camera cam)
        {
            if(DeskEntertainmentBridge.Create==null){report.AppendLine("SKIP optional local entertainment not installed");return;}
            Check("included local entertainment supplies actual UI test",DeskEntertainmentBridge.ProbeJourney!=null);
            // Completely separate fictional wallet; never touch the user's money or any other test assertion.
            service=new CareerService(new CareerStore(Path.Combine(directory,"entertainment")));
            Check("isolated entertainment career",service.StartNewCareer(false));
            desktop.Initialize(service,anchor,cam);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            DeskEntertainmentBridge.ProbeJourney(Click,Page,desktop.HandleEscape,()=>desktop.ProbePage);
            Check("optional local app did not create an unresolved broadcast",service.ActiveSession==null);
        }
    }
}
#endif
