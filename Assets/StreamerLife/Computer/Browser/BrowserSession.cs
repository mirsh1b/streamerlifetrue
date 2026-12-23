using System;
using System.Collections.Generic;
using System.Text;

namespace StreamerLifeTrue
{
    internal enum VisitKind { Local, Search, Unavailable }
    internal readonly struct BrowserVisit : IEquatable<BrowserVisit>
    {
        public readonly VisitKind Kind;
        public readonly string Value;
        public BrowserVisit(VisitKind kind, string value) { Kind=kind;Value=value??""; }
        public string Address => Kind==VisitKind.Unavailable ? "" : Value;
        public bool Equals(BrowserVisit o) => o.Kind==Kind && o.Value==Value;
        public static BrowserVisit Home => new BrowserVisit(VisitKind.Local,"start.home");
    }

    // Navigation data only. No OS handlers, network API, file URLs or web views. Each tab
    // owns a bounded back/forward stack; the shared recent list deliberately omits rejected URLs.
    internal sealed class BrowserSession
    {
        public const int MaxTabs=4, MaxStack=32, MaxHistory=48, MaxBookmarks=24, MaxInput=96;
        sealed class Tab
        {
            internal readonly List<BrowserVisit> Stack=new List<BrowserVisit>{BrowserVisit.Home};
            internal int At;
        }
        readonly List<Tab> tabs=new List<Tab>{new Tab()};
        readonly List<BrowserVisit> history=new List<BrowserVisit>{BrowserVisit.Home};
        readonly List<BrowserVisit> stars=new List<BrowserVisit>();
        public int Selected { get; private set; }
        Tab Current => tabs[Selected];
        public int Count => tabs.Count;
        public BrowserVisit Now => Current.Stack[Current.At];
        public BrowserVisit At(int i) => tabs[i].Stack[tabs[i].At];
        public bool CanBack => Current.At>0;
        public bool CanForward => Current.At+1<Current.Stack.Count;
        public IReadOnlyList<BrowserVisit> Recent => history;
        public IReadOnlyList<BrowserVisit> Bookmarks => stars;
        public bool IsStarred => stars.Contains(Now);

        // Accept site.local and local HTTP(S)-looking entries solely as fictional addresses;
        // never resolve DNS. Everything external, file-like or involving credentials stays out.
        public static BrowserVisit Parse(string input)
        {
            string s=(input??"").Trim();
            if(s.Length==0)return BrowserVisit.Home;
            var denied=new BrowserVisit(VisitKind.Unavailable,"");
            if(s.Length>MaxInput)return denied;
            foreach(char c in s)if(char.IsControl(c)||c=='\\'||c=='<'||c=='>'||c=='@')return denied;
            bool explicitScheme=false;
            foreach(string prefix in new[]{"https://","http://"})
                if(s.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)){s=s.Substring(prefix.Length);explicitScheme=true;break;}
            if(s.Length==0||s.StartsWith("/")||s.StartsWith("."))return denied;
            bool russian=false,hostDot=false;
            for(int i=0;i<s.Length;i++)
            {
                if(s[i]>='А'&&s[i]<='я'||s[i]=='ё'||s[i]=='Ё')russian=true;
                if(i>0&&i+1<s.Length&&s[i]=='.'&&AsciiHostChar(s[i-1])&&AsciiHostChar(s[i+1]))hostDot=true;
            }
            int colon=s.IndexOf(':');
            if(colon>=0)
            {
                bool looksScheme=colon>0;
                for(int i=0;i<colon;i++)looksScheme&=AsciiHostChar(s[i])||s[i]=='+'||s[i]=='-'||s[i]=='.';
                if(looksScheme||!russian||explicitScheme||s.Contains("/"))return denied;
            }
            if(explicitScheme||hostDot||s.Contains("/"))
            {
                string address=s.TrimEnd('/').ToLowerInvariant();
                int slash=address.IndexOf('/');
                string host=slash<0?address:address.Substring(0,slash);
                if(host!="start.home"&&host!="volna.local"&&host!="lavka.local"&&host!="spravka.local"&&host!="kontur.local")return denied;
                foreach(char c in address)if(!((c>='a'&&c<='z')||(c>='0'&&c<='9')||c=='.'||c=='/'||c=='-'||c=='_'))return denied;
                if(address.Contains("..")||address.Contains("//"))return denied;
                return new BrowserVisit(VisitKind.Local,address);
            }
            var clean=new StringBuilder();bool space=true;
            foreach(char c in s){if(char.IsWhiteSpace(c)){if(!space)clean.Append(' ');space=true;}else{clean.Append(c);space=false;}}
            return new BrowserVisit(VisitKind.Search,clean.ToString().Trim());
        }
        static bool AsciiHostChar(char c)=>(c>='a'&&c<='z')||(c>='A'&&c<='Z')||(c>='0'&&c<='9');
        public void Visit(BrowserVisit item)
        {
            if(Now.Equals(item))return;
            var t=Current;
            if(CanForward)t.Stack.RemoveRange(t.At+1,t.Stack.Count-t.At-1);
            t.Stack.Add(item);
            if(t.Stack.Count>MaxStack)t.Stack.RemoveAt(0);
            t.At=t.Stack.Count-1;Record(item);
        }
        void Record(BrowserVisit item)
        {
            if(item.Kind==VisitKind.Unavailable)return;
            history.Remove(item);history.Insert(0,item);
            if(history.Count>MaxHistory)history.RemoveAt(history.Count-1);
        }
        public bool Back(){if(!CanBack)return false;Current.At--;return true;}
        public bool Forward(){if(!CanForward)return false;Current.At++;return true;}
        public bool AddTab()
        {if(tabs.Count==MaxTabs)return false;tabs.Add(new Tab());Selected=tabs.Count-1;Record(Now);return true;}
        public bool Select(int i){if(i<0||i>=tabs.Count)return false;Selected=i;return true;}
        public bool Close(int i)
        {
            if(i<0||i>=tabs.Count)return false;
            if(tabs.Count==1){tabs[0]=new Tab();Selected=0;return true;}
            tabs.RemoveAt(i);
            if(i<Selected)Selected--;else if(Selected>=tabs.Count)Selected=tabs.Count-1;
            return true;
        }
        public bool ToggleBookmark()
        {
            var v=Now;if(v.Kind==VisitKind.Unavailable)return false;
            if(stars.Remove(v))return true;
            if(stars.Count>=MaxBookmarks)return false;
            stars.Insert(0,v);return true;
        }
        public void ClearHistory(){history.Clear();}
    }
}
