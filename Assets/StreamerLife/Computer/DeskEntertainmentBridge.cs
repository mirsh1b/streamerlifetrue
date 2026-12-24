using System;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
#endif
using UnityEngine;

namespace StreamerLifeTrue
{
    // Optional fictional local app; there is no entry in the desktop unless a real implementation
    // registers a factory. State and any in-game currency are owned by CareerService.
    internal interface IDeskEntertainment
    {
        void Mount(DeskEntertainmentContext context);
        void Refresh();
        bool Back();
        void Unmount();
    }
    internal static class DeskEntertainmentBridge
    {
        internal static Func<IDeskEntertainment> Create { get; set; }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal static Func<Func<string,IEnumerator>,Action<string>,Func<bool>,Func<string>,IEnumerator> ProbeJourney {get;set;}
#endif
    }
    internal sealed class DeskEntertainmentContext
    {
        internal RectTransform Host;
        internal DeskWidgets UI;
        internal CareerService Career;
        internal Action<string> Hint;
        internal Action BackToStudio;
        internal float TextScale;
        internal bool HighContrast,ReducedMotion;
    }

    public sealed partial class ComputerDesktop
    {
        private IDeskEntertainment entertainment;
        private void OpenEntertainment()
        {
            if(career.ActiveSession!=null||DeskEntertainmentBridge.Create==null)return;
            entertainment??=DeskEntertainmentBridge.Create();
            if(entertainment!=null){Cue("click");Show(Page.Entertainment);}
        }
        private void BuildEntertainment()
        {
            if(entertainment==null){Show(Page.Studio);return;}
            entertainment.Mount(new DeskEntertainmentContext{Host=body,UI=ui,Career=career,
                Hint=text=>Hint(text),BackToStudio=()=>Show(Page.Studio),TextScale=typeScale,
                HighContrast=largeContrast,ReducedMotion=reduced});
            updatePage=entertainment.Refresh;
            footerDefault="Внутриигровое приложение. Работает локально, без реальных платежей.";
        }
    }
}
