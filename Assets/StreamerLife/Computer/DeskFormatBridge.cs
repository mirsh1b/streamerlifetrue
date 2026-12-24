using System;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
#endif
using System.Collections.Generic;
using UnityEngine;

namespace StreamerLifeTrue
{
    internal interface IDeskFormatView
    {
        void Mount(DeskFormatContext context);
        void Refresh();
        void SetSuspended(bool suspended);
        bool HandleEscape();
        void Unmount();
    }
    internal sealed class DeskFormatContext
    {
        internal RectTransform Host;
        internal DeskWidgets UI;
        internal CareerService Career;
        internal Action<string> Hint;
        internal Func<bool> Interactive;
        internal float TextScale;
        internal bool HighContrast,ReducedMotion;
    }
    internal static class DeskFormatBridge
    {
        private static readonly Dictionary<string,Func<IDeskFormatView>> Factories=new Dictionary<string,Func<IDeskFormatView>>(StringComparer.Ordinal);
        internal static void Register(string id,Func<IDeskFormatView> create)
        {if(!string.IsNullOrEmpty(id)&&create!=null&&id!="contour")Factories[id]=create;}
        internal static bool Has(string id)=>!string.IsNullOrEmpty(id)&&Factories.ContainsKey(id);
        internal static IDeskFormatView Create(string id)=>Has(id)?Factories[id]():null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal static Func<DeskFormatProbeContext,IEnumerator> ProbeJourney {get;set;}
#endif
    }
    public sealed partial class ComputerDesktop
    {
        private IDeskFormatView formatView;
        private static bool HasFormat(string id)=>id=="contour"||DeskFormatBridge.Has(id);
        private bool CanUseFormat(string id,out string reason)
        {
            if(!HasFormat(id)){reason="Этот источник не установлен.";return false;}
            return BroadcastRules.IsFormatAvailable(career.Profile,id,out reason);
        }
        // GameFlow may call this before switching a direct monitor back to the physical one.
        // A local confirmation or modal must consume Escape before a lower projection layer.
        public bool TryDismissTopLayer()
        {
            if(!seated||suspended)return false;
            if(DismissApplications())return true;
            if(IsTyping){Deselect();return true;}
            if(!DirectSide&&DismissFloatingWindow())return true;
            if(page==Page.Live&&formatView!=null&&formatView.HandleEscape())return true;
            if(page==Page.Entertainment&&entertainment!=null&&entertainment.Back())return true;
            return false;
        }
        private void DropFormatView(){formatView?.Unmount();formatView=null;}
        private void BuildFormatSource(string id)
        {
            formatView=DeskFormatBridge.Create(id);
            if(formatView==null){
                ui.Label(body,"Источник недоступен",12,110,665,144,"Источник эфира отсутствует. Заверши эфир через паузу; новый запуск этого формата заблокирован.",22,true);
                return;
            }
            var host=DeskWidgets.Box(body,"Источник формата",0,54,688,448);
            formatView.Mount(new DeskFormatContext{Host=host,UI=ui,Career=career,Hint=text=>Hint(text),
                Interactive=()=>seated&&!suspended&&page==Page.Live&&career.ActiveSession!=null&&!career.ActiveSession.IsComplete&&career.ActiveSession.Draft.FormatId==id,
                TextScale=typeScale,HighContrast=largeContrast,ReducedMotion=reduced});
            formatView.SetSuspended(suspended);
        }
    }
}
