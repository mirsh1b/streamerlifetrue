using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // Original, monochrome local-app artwork: no brand imagery, asset downloads, bonus graphics or near-miss animation.
    // The presenter supplies the already-committed result. Drawing never generates a result.
    internal sealed class EntertainmentArtwork : MaskableGraphic
    {
        internal enum Picture { Wheel, Machine, Collection }
        private Picture kind;
        private int? wheel;
        private int[] symbols;
        private int? edition;
        private string cosmeticId;
        private static readonly Color32 Ink=new Color32(16,16,16,255), Wall=new Color32(30,30,30,255);
        private static readonly Color32 Line=new Color32(82,82,82,255), Warm=new Color32(230,229,223,255);
        private static readonly Color32 Muted=new Color32(146,146,141,255), Light=new Color32(197,195,184,255);
        private static readonly int[] EuropeanOrder={0,32,15,19,4,21,2,25,17,34,6,27,13,36,11,30,8,23,10,5,24,16,33,1,20,14,31,9,22,18,29,7,28,12,35,3,26};

        internal void Display(Picture picture,int? pocket=null,int[] reels=null,int? tier=null,string itemId=null)
        {
            kind=picture; wheel=pocket;symbols=reels==null?null:(int[])reels.Clone();edition=tier;cosmeticId=itemId;
            raycastTarget=false;SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();Rect r=rectTransform.rect;float scale=Mathf.Min(r.width/600,r.height/286);
            if(scale<=0)return;Vector2 origin=r.center;var p=new Painter(v,origin,scale);
            p.Box(-284,-133,568,266,Wall);p.Outline(-284,-133,568,266,Line,1);
            // Metadata rules and outcomes are rendered in accessible native text alongside this illustration.
            p.Line(new Vector2(-266,-115),new Vector2(-244,-115),Line,1);
            p.Line(new Vector2(-266,-115),new Vector2(-266,-92),Line,1);
            p.Line(new Vector2(266,115),new Vector2(244,115),Line,1);
            p.Line(new Vector2(266,115),new Vector2(266,92),Line,1);
            switch(kind)
            {
                case Picture.Wheel:DrawWheel(p);break;
                case Picture.Machine:DrawMachine(p);break;
                case Picture.Collection:DrawCollection(p);break;
            }
        }
        private void DrawWheel(Painter p)
        {
            var c=new Vector2(-94,0);p.Disc(c,116,Ink);p.Ring(c,113,116,Line);p.Ring(c,103,105,Light);
            float step=Mathf.PI*2/EuropeanOrder.Length;
            int selected=wheel.HasValue?Array.IndexOf(EuropeanOrder,wheel.Value):-1;
            for(int i=0;i<EuropeanOrder.Length;i++)
            {
                int n=EuropeanOrder[i];float a=Mathf.PI*.5f-i*step;bool red=EntertainmentCatalog.IsRed(n);
                Color32 shade=n==0?new Color32(103,125,108,255):red?new Color32(103,77,75,255):new Color32(42,43,43,255);
                p.Arc(c,73,102,a-step*.455f,a+step*.455f,i==selected?Warm:shade,3);
                if(i==selected){var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));p.Disc(c+d*88f,3.8f,Ink);}
            }
            p.Ring(c,70,72,Line);p.Ring(c,22,24,Line);p.Disc(c,11,Muted);
            for(int i=0;i<6;i++) {float a=i*Mathf.PI/3;p.Line(c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*24,c+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*63,Line,1);}
            p.Box(64,34,142,54,Ink);p.Outline(64,34,142,54,Line,1);
            p.Line(new Vector2(75,77),new Vector2(147,77),selected<0?Muted:Warm,2);
            p.Box(64,-18,68,31,new Color32(103,77,75,255));p.Box(138,-18,68,31,new Color32(42,43,43,255));
            p.Outline(138,-18,68,31,Line,1);p.Box(64,-55,142,27,new Color32(103,125,108,255));
            p.Line(new Vector2(64,-82),new Vector2(206,-82),Line,1);
        }
        private void DrawMachine(Painter p)
        {
            p.Box(-226,-88,452,176,Ink);p.Outline(-226,-88,452,176,Light,2);
            p.Line(new Vector2(-212,73),new Vector2(211,73),Line,1);
            p.Line(new Vector2(-212,-73),new Vector2(211,-73),Line,1);
            for(int j=0;j<3;j++)
            {
                float x=(j-1)*142;var center=new Vector2(x,0);p.Box(x-66,-58,132,116,Wall);p.Outline(x-66,-58,132,116,Line,1);
                int number=symbols!=null&&j<symbols.Length?symbols[j]:-1;
                Token(p,center,number);
            }
            p.Box(-62,-112,124,3,Muted);
        }
        private static void Token(Painter p,Vector2 c,int value)
        {
            switch(value)
            {
                case 0:p.Ring(c,25,30,Warm);p.Disc(c,7,Light);break;
                case 1:p.Quad(c+new Vector2(0,30),c+new Vector2(28,0),c+new Vector2(0,-30),c+new Vector2(-28,0),Warm);p.Quad(c+new Vector2(0,15),c+new Vector2(14,0),c+new Vector2(0,-15),c+new Vector2(-14,0),Ink);break;
                case 2:p.Disc(c,28,Warm);p.Disc(c+new Vector2(13,9),25,Wall);break;
                case 3:for(int i=0;i<4;i++){float a=i*Mathf.PI*.5f;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));p.Quad(c,new Vector2(-d.y,d.x)*5+c,c+d*31,c-new Vector2(-d.y,d.x)*5,Warm);}p.Disc(c,7,Light);break;
                case 4:for(int i=0;i<4;i++){float a=i*Mathf.PI*.5f;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));p.Disc(c+d*13,13,Light);}p.Line(c+new Vector2(0,-8),c+new Vector2(0,-32),Light,5);break;
                default:p.Ring(c,24,25,Line);p.Line(c+new Vector2(-15,0),c+new Vector2(15,0),Line,2);break;
            }
        }
        private void DrawCollection(Painter p)
        {
            if(edition.HasValue)
            {
                // A fixed still of the actual awarded item, not an exaggerated reel of unattained rewards.
                p.Box(-124,-105,248,210,Ink);p.Outline(-124,-105,248,210,Light,1);
                p.Outline(-109,-91,218,182,Line,1);Badge(p,new Vector2(0,9),cosmeticId,edition.Value);
                for(int i=0;i<5;i++)p.Box(-58+i*24,-63,16,3,i<=edition.Value?Warm:Line);
                return;
            }
            // Geometric crate, chamfered metal casing in readable perspective, real authored vector shapes.
            Vector2 a=new Vector2(-160,-68),b=new Vector2(125,-68),c=new Vector2(176,-26),d=new Vector2(176,65);
            Vector2 e=new Vector2(113,108),f=new Vector2(-109,108),g=new Vector2(-162,65);
            p.Quad(a,b,c,new Vector2(-109,-26),new Color32(50,50,48,255));
            p.Quad(a,b,new Vector2(125,45),g,new Color32(37,37,36,255));
            p.Quad(b,c,d,new Vector2(125,45),new Color32(74,74,71,255));
            p.Quad(g,new Vector2(125,45),d,e,new Color32(97,97,93,255));
            p.Quad(g,e,f,new Vector2(-162,65),new Color32(97,97,93,255));
            p.Line(g,new Vector2(125,45),Warm,2);p.Line(new Vector2(125,45),d,Light,2);
            p.Outline(-145,-51,252,74,Line,1);
            for(int i=0;i<2;i++){p.Box(-109+i*157,-20,33,43,Ink);p.Outline(-109+i*157,-20,33,43,Light,1);p.Box(-104+i*157,-5,23,3,Muted);}
            for(int i=0;i<16;i++)p.Box(-34+i*3,-38,1+(i%3)*.25f,22,Muted);
        }

        private static void Badge(Painter p,Vector2 c,string id,int tier)
        {
            Color32 tint=tier==3?new Color32(211,199,169,255):
                tier==2?new Color32(177,192,199,255):tier==1?new Color32(182,185,186,255):Warm;
            switch(id)
            {
                case "badge_ink":
                    p.Disc(c,28,tint);p.Disc(c+new Vector2(6,5),18,Ink);p.Ring(c,39,41,Line);break;
                case "badge_wave":
                    for(int j=0;j<3;j++)
                    {
                        Vector2 last=c+new Vector2(-43,-14+j*14);
                        for(int i=1;i<=30;i++){float x=-43+86*i/30f;var q=c+new Vector2(x,10*Mathf.Sin(x*.07f+j*.52f)-14+j*14);p.Line(last,q,tint,3);last=q;}
                    }
                    break;
                case "badge_grid":
                    for(int x=-1;x<=1;x++)for(int y=-1;y<=1;y++){float a=c.x+x*23,b=c.y+y*23;p.Outline(a-9,b-9,18,18,tint,2);}
                    p.Disc(c,4,Warm);break;
                case "badge_aurora":
                    for(int i=0;i<3;i++)p.Arc(c+new Vector2(-5,i*6-18),24+i*8,28+i*8,.15f,2.95f,tint,36);
                    p.Box(c.x-35,c.y-30,70,2,Muted);break;
                case "badge_titan":
                    for(int i=0;i<6;i++){float a=i*Mathf.PI/3,b=a+Mathf.PI/3;p.Line(c+41*new Vector2(Mathf.Cos(a),Mathf.Sin(a)),c+41*new Vector2(Mathf.Cos(b),Mathf.Sin(b)),tint,5);}
                    p.Box(c.x-19,c.y-5,38,10,tint);break;
                case "badge_prism":
                    p.Quad(c+new Vector2(0,44),c+new Vector2(35,-25),c+new Vector2(0,-6),c+new Vector2(-35,-25),tint);
                    p.Line(c+new Vector2(42,-3),c+new Vector2(18,6),Light,2);p.Line(c+new Vector2(-42,10),c+new Vector2(-20,-2),Muted,2);break;
                case "badge_solar":
                    p.Ring(c,23,28,tint);p.Disc(c,8,tint);
                    for(int i=0;i<12;i++){float a=i*Mathf.PI/6;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));p.Line(c+d*32,c+d*(i%2==0?44:39),tint,3);}break;
                case "badge_obsidian":
                    p.Quad(c+new Vector2(0,39),c+new Vector2(34,0),c+new Vector2(0,-39),c+new Vector2(-34,0),Line);
                    p.Quad(c+new Vector2(0,39),c+new Vector2(12,-5),c+new Vector2(0,-39),c+new Vector2(-34,0),tint);
                    p.Quad(c+new Vector2(0,39),c+new Vector2(19,1),c+new Vector2(0,-39),c+new Vector2(-13,-3),Ink);break;
                default:p.Ring(c,31,33,Line);break;
            }
        }

        // Tiny triangle batch helper. No per-frame material revisions, readbacks, textures or dynamic Unity object allocation.
        private readonly struct Painter
        {
            readonly VertexHelper v;readonly Vector2 center;readonly float scale;
            internal Painter(VertexHelper v,Vector2 center,float scale){this.v=v;this.center=center;this.scale=scale;}
            private void Add(Vector2 p,Color32 col){var x=UIVertex.simpleVert;x.position=center+p*scale;x.color=col;v.AddVert(x);}
            internal void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color32 col){int i=v.currentVertCount;Add(a,col);Add(b,col);Add(c,col);Add(d,col);v.AddTriangle(i,i+1,i+2);v.AddTriangle(i,i+2,i+3);}
            internal void Box(float x,float y,float w,float h,Color32 c)=>Quad(new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+h),new Vector2(x,y+h),c);
            internal void Outline(float x,float y,float w,float h,Color32 c,float t){Box(x,y,w,t,c);Box(x,y+h-t,w,t,c);Box(x,y,t,h,c);Box(x+w-t,y,t,h,c);}
            internal void Line(Vector2 a,Vector2 b,Color32 c,float t){Vector2 q=(b-a).normalized;q=new Vector2(-q.y,q.x)*(t*.5f);Quad(a+q,b+q,b-q,a-q,c);}
            internal void Disc(Vector2 c,float r,Color32 col)=>Arc(c,0,r,0,Mathf.PI*2,col,64);
            internal void Ring(Vector2 c,float a,float b,Color32 col)=>Arc(c,a,b,0,Mathf.PI*2,col,64);
            internal void Arc(Vector2 c,float inner,float outer,float start,float end,Color32 col,int steps)
            {
                for(int i=0;i<steps;i++)
                {
                    float a=Mathf.Lerp(start,end,i/(float)steps),b=Mathf.Lerp(start,end,(i+1)/(float)steps);
                    var x=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var y=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                    Quad(c+x*inner,c+x*outer,c+y*outer,c+y*inner,col);
                }
            }
        }
    }
}
