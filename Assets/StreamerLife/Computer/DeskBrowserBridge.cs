using System;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
#endif
using UnityEngine;

namespace StreamerLifeTrue
{
    // Bounded handoff to the optional in-universe browser module. No URL opens the host browser.
    internal interface IDeskBrowser
    {
        void Mount(DeskBrowserContext context);
        void Refresh();
        bool Back();
        void Unmount();
    }
    internal static class DeskBrowserBridge
    {
        internal static Func<IDeskBrowser> Create { get; set; }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal static Func<Func<string,IEnumerator>,Action<string>,Func<bool>,Func<string>,IEnumerator> ProbeJourney { get; set; }
#endif
    }
    internal sealed class DeskBrowserContext
    {
        internal RectTransform Host;
        internal DeskWidgets UI;
        internal CareerService Career;
        internal Action OpenShop,OpenStudio,OpenJournal;
        internal Action<string> OpenDeskMat;
        internal Action<string> Hint;
        internal float TextScale;
        internal bool HighContrast,ReducedMotion;
    }

    public sealed partial class ComputerDesktop
    {
        private IDeskBrowser browser;
        private Page? browserReturnFrom;
        private void OpenBrowser()
        {
            browserReturnFrom=null;
            if(DeskBrowserBridge.Create==null){Hint("Браузер не установлен.");return;}
            if(browser==null)browser=DeskBrowserBridge.Create();
            Show(Page.Browser);
        }
        private void BuildBrowser()
        {
            if(browser==null){Show(Page.Studio);return;}
            browser.Mount(new DeskBrowserContext{
                Host=body,UI=ui,Career=career,HighContrast=largeContrast,ReducedMotion=reduced,TextScale=typeScale,
                OpenShop=()=>OpenDesktopLink(Page.Shop),OpenJournal=()=>OpenDesktopLink(Page.Journal),
                OpenStudio=()=>OpenDesktopLink(Page.Studio),OpenDeskMat=id=>{if(page==Page.Browser)ViewMat(id,true);},Hint=message=>Hint(message)
            });
            updatePage=browser.Refresh;
            footerDefault="Внутриигровые сайты работают локально. Esc: вернуться по истории или закрыть браузер.";
        }
        private void OpenDesktopLink(Page target)
        {
            if(page!=Page.Browser)return;
            if(career.ActiveSession!=null&&target==Page.Shop){Hint("Заказы доступны после эфира.");return;}
            if(career.ActiveSession!=null&&target==Page.Studio)target=Page.Live;
            browserReturnFrom=target;Cue("click");Show(target);
        }
    }
}
