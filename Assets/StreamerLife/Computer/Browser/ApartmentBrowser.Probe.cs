#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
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
        static IEnumerator Probe(Func<string,IEnumerator> click,Action<string> page,Func<bool> escape,Func<string> activePage)
        {
            yield return click("Открыть браузер");page("Browser");
            var b=lastMountedProbeView;if(b==null||b.host==null||!b.address)throw new InvalidOperationException("Real browser address bar did not mount.");
            var service=b.host.Career;long wallet=service.Profile.Balance;
            b.address.text="микрофон";yield return click("Открыть введённый адрес");
            if(b.session.Now.Kind!=VisitKind.Search)throw new InvalidOperationException("Address submit did not open local search.");
            const string uri="lavka.local/mic";
            string result="Результат: "+OfflineWebCatalog.Get(uri,service).Title;
            yield return b.ClickDocumentControl(result,click);
            if(b.session.Now.Value!=uri)throw new InvalidOperationException("Search result did not resolve to the real catalogue.");
            yield return click("Сохранить текущую страницу");yield return click("Системная ссылка: Открыть товар в магазине");page("Shop");
            if(!escape())throw new InvalidOperationException("Cannot return from shop to browser.");page("Browser");
            yield return click("Новая вкладка");yield return click("Закладки");yield return click("Перейти: "+uri);
            if(b.session.Count!=2||b.session.Now.Value!=uri||!b.session.IsStarred)throw new InvalidOperationException("Bookmark tab did not restore actual product.");
            yield return click("Предыдущая страница");yield return click("Следующая страница");yield return click("Обновить страницу");
            yield return click("Закрыть текущую вкладку");
            if(b.session.Count!=1||b.session.Now.Value!=uri)throw new InvalidOperationException("Closing a tab lost earlier history.");
            b.address.text="lavka.local/mats";yield return click("Открыть введённый адрес");
            const string sku="mat_desk_wave";const string matRoute="lavka.local/mats/"+sku;
            yield return b.ClickDocumentControl("Коврик: "+sku,click);
            if(b.session.Now.Value!=matRoute)throw new InvalidOperationException("Real catalogue card did not resolve.");
            yield return b.ClickDocumentControl("Системная ссылка: Открыть карточку в магазине",click);page("Mats");
            bool correctFabric=false;
            foreach(var image in UnityEngine.Object.FindObjectsByType<RawImage>(FindObjectsInactive.Exclude))
                if(image.name=="Ткань "+sku&&image.texture&&image.transform.parent!=null&&
                    image.transform.parent.name=="Карточка коврика")correctFabric=true;
            if(!correctFabric)throw new InvalidOperationException("Shop did not open the specific real material.");
            yield return click("Действие с ковриком");page("MatReview");
            if(!escape())throw new InvalidOperationException("Cannot cancel uncommitted mat preview.");page("Mats");
            if(!escape())throw new InvalidOperationException("Cannot return to exact mat in browser.");page("Browser");
            if(b.session.Now.Value!=matRoute)throw new InvalidOperationException("Returning from the shop changed the product page.");
            for(int budget=0;budget<12&&activePage()=="Browser";budget++)escape();
            page("Studio");
            if(service.Profile.Balance!=wallet)throw new InvalidOperationException("Browsing unexpectedly changed wallet.");
        }
        IEnumerator ClickDocumentControl(string name,Func<string,IEnumerator> click)
        {
            Button hit=null;
            foreach(var btn in document.GetComponentsInChildren<Button>())if(btn.name==name){hit=btn;break;}
            if(!hit)throw new InvalidOperationException("Missing actual document action "+name);
            EventSystem.current.SetSelectedGameObject(hit.gameObject);RevealKeyboardFocus();Canvas.ForceUpdateCanvases();yield return click(name);
        }
    }
}
#endif
