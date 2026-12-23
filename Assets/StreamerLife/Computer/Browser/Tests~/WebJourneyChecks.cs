using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using StreamerLifeTrue;

// Traverses the actual career-backed fixture; tests never touch Unity PlayerPrefs or the real career.
internal static class WebJourneyChecks
{
    static int checks;
    static void Check(bool test,string message){if(!test)throw new Exception(message);checks++;}
    static int Main()
    {
        string tmp=Path.Combine(Path.GetTempPath(),"streamer-browser-"+Guid.NewGuid().ToString("N"));
        try
        {
            var service=new CareerService(new CareerStore(tmp));Check(service.StartNewCareer(false),"isolated career");
            var session=new BrowserSession();
            var visited=new HashSet<string>();var queue=new Queue<string>();queue.Enqueue(BrowserVisit.Home.Value);
            var appRoutes=new HashSet<string>();var oldBalance=service.Profile.Balance;
            while(queue.Count>0)
            {
                string route=queue.Dequeue();if(!visited.Add(route))continue;
                BrowserVisit v=BrowserSession.Parse(route);Check(v.Kind==VisitKind.Local&&v.Value==route,"page route not executable");
                session.Visit(v);var page=OfflineWebCatalog.Get(session.Now.Value,service);Check(page!=null&&page.Title.Length>0&&page.Site.Length>0,"real published site");
                if(page.AppAction!=null){Check(new[]{"shop","studio","journal","deskmat"}.Contains(page.AppAction)&&!string.IsNullOrEmpty(page.ActionLabel),"bounded concrete PC action");appRoutes.Add(page.AppAction);}
                foreach(var link in page.Links){Check(!string.IsNullOrEmpty(link.Label)&&link.Route!=route,"meaningful cross-link");queue.Enqueue(link.Route);}
            }
            Check(visited.Count==20&&appRoutes.Count==4,"all twenty pages reachable and real application actions used");
            session.Visit(BrowserSession.Parse("микрофон"));var results=OfflineWebCatalog.Search(session.Now.Value);
            Check(results.Contains("lavka.local/mic"),"Russian search reaches actual microphone");
            session.AddTab();session.Visit(BrowserSession.Parse("https://lavka.local/mic"));session.ToggleBookmark();
            var product=OfflineWebCatalog.Get(session.Now.Value,service);Check(product.AppAction=="shop"&&product.Facts.Any(f=>f.Contains("₽")),"real ruble product");
            session.Select(0);Check(session.Now.Kind==VisitKind.Search,"search tab survives app and tab change");
            session.Select(1);Check(session.IsStarred&&session.Now.Value=="lavka.local/mic","bookmark and product tab restored");
            foreach(var item in DeskMatCatalog.Items)
            {
                string route="lavka.local/mats/"+item.Id;Check(visited.Contains(route),"real product page reachable");
                var pad=OfflineWebCatalog.Get(route,service);
                Check(pad.ProductId==item.Id&&pad.AppAction=="deskmat"&&DeskMatCatalog.Get(pad.ProductId)==item,"same SKU and object used by real shop");
                Check(pad.Facts.Any(f=>f.Contains(StreamRules.Rubles(item.PriceRubles))),"product page displays actual price");
            }
            Check(oldBalance==service.Profile.Balance&&service.Profile.CompletedStreams==0,"browsing never purchases, pays or starts a fake stream");
            Check(OfflineWebCatalog.Get("not-a-site",service)==null,"unknown local page is not fabricated");
            Console.WriteLine(checks+" actual browser–career journey checks; "+visited.Count+" sites/pages reachable without network.");return 0;
        }
        finally {if(Directory.Exists(tmp))Directory.Delete(tmp,true);}
    }
}
