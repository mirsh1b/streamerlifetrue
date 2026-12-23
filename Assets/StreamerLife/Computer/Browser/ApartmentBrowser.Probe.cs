#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    internal sealed partial class ApartmentBrowser
    {
        static ApartmentBrowser lastMountedProbeView;
        // Only called by the opt-in -probeStreamerDesktop harness, whose PC and slot are isolated.
        // No API simulates spending, URL navigation or entering the shop. The actual controls are
        // text-edited, focused, raycast by the host and clicked using Unity's event system.
        static void Probe(Action<string> click,Action<string> page,Func<bool> escape,Func<string> activePage)
        {
            click("Открыть браузер");page("Browser");
            var b=lastMountedProbeView;if(b==null||b.host==null||!b.address)throw new InvalidOperationException("Real browser address bar did not mount.");
            var service=b.host.Career;int wallet=service.Profile.Balance;
            b.address.text="микрофон";click("Открыть введённый адрес");
            if(b.session.Now.Kind!=VisitKind.Search)throw new InvalidOperationException("Address submit did not open local search.");
            const string uri="lavka.local/mic";
            string result="Результат: "+OfflineWebCatalog.Get(uri,service).Title;
            Button hit=null;foreach(var btn in b.document.GetComponentsInChildren<Button>())if(btn.name==result){hit=btn;break;}
            if(!hit)throw new InvalidOperationException("Missing real microphone search result.");
            EventSystem.current.SetSelectedGameObject(hit.gameObject);b.RevealKeyboardFocus();Canvas.ForceUpdateCanvases();click(result);
            if(b.session.Now.Value!=uri)throw new InvalidOperationException("Search result did not resolve to the real catalogue.");
            click("Сохранить текущую страницу");click("Системная ссылка: Открыть товар в магазине");page("Shop");
            if(!escape())throw new InvalidOperationException("Cannot return from shop to browser.");page("Browser");
            click("Новая вкладка");click("Закладки");click("Перейти: "+uri);
            if(b.session.Count!=2||b.session.Now.Value!=uri||!b.session.IsStarred)throw new InvalidOperationException("Bookmark tab did not restore actual product.");
            click("Предыдущая страница");click("Следующая страница");click("Обновить страницу");
            click("Закрыть текущую вкладку");
            if(b.session.Count!=1||b.session.Now.Value!=uri)throw new InvalidOperationException("Closing a tab lost earlier history.");
            for(int budget=0;budget<6&&activePage()=="Browser";budget++)escape();
            page("Studio");
            if(service.Profile.Balance!=wallet)throw new InvalidOperationException("Browsing unexpectedly changed wallet.");
        }
    }
}
#endif
