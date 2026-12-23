using System;
using StreamerLifeTrue;

internal static class NavigationChecks
{
    static int checks;
    static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
    static BrowserVisit Loc(string url)=>BrowserSession.Parse(url);
    static int Main()
    {
        var b=new BrowserSession();
        Check(b.Count==1&&!b.CanBack&&!b.CanForward&&b.Now.Equals(BrowserVisit.Home),"new browser");
        Check(Loc(" HTTPS://VOLNA.local/channel/ ").Value=="volna.local/channel","local address case and trailing slash");
        Check(Loc("https://lavka.local/mats/mat_desk_wave").Value=="lavka.local/mats/mat_desk_wave","exact real product SKU route");
        Check(Loc("  микрофон   ₽ ").Equals(new BrowserVisit(VisitKind.Search,"микрофон ₽")),"Russian keyword search");
        Check(Loc("как купить коврик?").Kind==VisitKind.Search,"natural Russian question, not an external URL");
        Check(Loc("цена: микрофон").Kind==VisitKind.Search&&Loc("микрофон.").Kind==VisitKind.Search,"natural punctuation in local search");
        foreach(var q in new[]{"https://example.com","file:///tmp/test","javascript:set","javascript:русский","lavka.local@elsewhere", "lavka.local/a?b=c","lavka.local/../../x","192.0.2.1","   /tmp/just-a-path","start.home:8080","https://volna.local.evil","/../../","volna.local/%20","не\nадрес","lavka.local/a<b","https://","https://lavka.local//x",new string('x',97)})
            Check(Loc(q).Kind==VisitKind.Unavailable,"unsupported address");
        BrowserVisit a=Loc("lavka.local"),c=Loc("volna.local/channel"),d=Loc("spravka.local/sound");
        b.Visit(a);b.Visit(c);Check(b.CanBack&&!b.CanForward,"visit twice");
        Check(b.Back()&&b.Now.Equals(a)&&b.Forward()&&b.Now.Equals(c),"back and forward");
        b.Back();b.Visit(d);Check(!b.CanForward&&b.Now.Equals(d),"branch drops forward stack");
        b.Visit(d);b.Back();Check(b.Now.Equals(a),"identical revisit does not grow stack");
        Check(b.ToggleBookmark()&&b.IsStarred&&b.Bookmarks.Count==1,"bookmark local site");
        Check(b.AddTab()&&b.Selected==1&&b.Now.Equals(BrowserVisit.Home),"independent new tab");
        Check(b.Select(0)&&b.Now.Equals(a)&&b.IsStarred,"old tab remains intact");
        b.AddTab();b.AddTab();Check(b.Count==4&&!b.AddTab(),"tab limit");
        b.Select(2);b.Visit(d);Check(b.Close(0)&&b.Selected==1&&b.Now.Equals(d),"closing earlier tab preserves selected site");
        Check(b.Close(1)&&b.Selected==1&&b.Now.Equals(BrowserVisit.Home),"closing active selects next");
        Check(!b.Select(90)&&!b.Close(-1),"invalid selector");
        b.Visit(Loc("https://external.com"));Check(!b.ToggleBookmark(),"blocked address cannot be bookmarked");
        foreach(var item in b.Recent)Check(item.Kind!=VisitKind.Unavailable,"external URL not recorded");
        for(int i=0;i<100;i++){b.Visit(Loc("поиск "+i));b.ToggleBookmark();}
        Check(b.Recent.Count==BrowserSession.MaxHistory&&b.Bookmarks.Count==BrowserSession.MaxBookmarks,"bounded browser memory");
        int count=0;while(b.Back())count++;Check(count==BrowserSession.MaxStack-1,"bounded per-tab stack");
        while(b.Count>1)b.Close(0);b.Close(0);Check(b.Count==1&&b.Now.Equals(BrowserVisit.Home),"closing last tab returns home");
        b.ClearHistory();Check(b.Recent.Count==0&&b.Bookmarks.Count>0,"clearing local history preserves bookmarks");
        Console.WriteLine(checks+" browser model checks passed; no engine/network used.");return 0;
    }
}
