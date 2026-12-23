using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    /// <summary>Vector artwork driven by actual ordered parcels, scaled without a sprite atlas.</summary>
    internal sealed class ParcelConveyorGraphic : MaskableGraphic
    {
        internal StreamSession Session;
        internal bool ReducedMotion;
        private float clock;
        private float feedback, throwFrom;
        private ParcelShape throwShape, destination;
        private bool throwSuccess;
        private float lastDraw;

        internal void MarkSort(float at, ParcelShape shape, ParcelShape lane, bool success)
        {
            feedback = 1; throwFrom = Mathf.Clamp01(at); throwShape = shape; destination=lane; throwSuccess = success;
            SetVerticesDirty();
        }
        private void Update()
        {
            if (!isActiveAndEnabled) return;
            float dt = Time.unscaledDeltaTime;
            if (feedback > 0) feedback = Mathf.Max(0,feedback - dt * 2.1f);
            if (Session == null) return;
            clock = (float)Session.ElapsedSeconds;
            if (Mathf.Abs(lastDraw - clock) > (ReducedMotion ? .10f : .033f) || feedback > 0)
            { lastDraw = clock; SetVerticesDirty(); }
        }

        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();
            var r = GetPixelAdjustedRect();
            float w = r.width, h = r.height;
            if (w < 1 || h < 1) return;
            var g = new DeskMesh(v, r);
            g.Quad(0,0,w,h,DeskPalette.Hex(0x242a34));
            // Architectural sidelight and repeated posts give the line depth without noisy animation.
            for (int i=0;i<8;i++) {
                float x=w*(i+.1f)/8f;
                g.Quad(x,h*.1f,w*.074f,h*.34f,DeskPalette.Hex(0x313947));
                g.Quad(x+2,h*.11f,w*.068f,2,DeskPalette.Hex(0x495161));
                g.Quad(x+w*.037f,h*.11f,2,h*.32f,DeskPalette.Hex(0x262b35));
            }
            float start=w*.07f, end=w*.91f, begin=Mathf.Lerp(start,end,(float)StreamRules.WorkZoneStart);
            float deck=h*.56f, thick=Mathf.Max(4,h*.065f);
            // Three permanently labelled receiving hoppers. Shape + position remain readable without colour.
            for(int i=0;i<3;i++){
                float mid=(i+.5f)*w/3,ww=w*.254f,top=h*.79f;
                Color rim=feedback>0&&(int)destination==i?(throwSuccess?DeskPalette.Mint:DeskPalette.Salmon):DeskPalette.Hex(0x596370);
                g.Face(new Vector2(mid-ww*.54f,top),new Vector2(mid+ww*.54f,top),new Vector2(mid+ww*.43f,h*.975f),new Vector2(mid-ww*.43f,h*.975f),DeskPalette.Ink);
                g.Quad(mid-ww*.51f,top,ww*1.02f,3,rim);
                g.Mark(mid,h*.886f,Mathf.Max(3,h*.045f),(ParcelShape)i);
            }
            g.Quad(0,deck-6,w,thick+12,DeskPalette.Ink);
            g.Quad(0,deck,w,thick,DeskPalette.Hex(0x46505c));
            float step=w/16, offset=ReducedMotion?0:(clock*14)%step;
            for(float x=offset-step;x<w;x+=step) {
                float xx=Mathf.Max(x,0);
                if (xx + 3 < w) g.Quad(xx,deck+1,3,thick-2,DeskPalette.Hex(0x66707a));
            }
            g.Quad(begin,deck-5,end-begin,3,DeskPalette.Mint);
            g.Quad(begin,deck-20,2,16,DeskPalette.Mint);
            g.Quad(end-2,deck-20,2,16,DeskPalette.Mint);
            float sz=Mathf.Min(h*.34f,60);
            if (Session==null)
            {
                DrawParcel(g,start+w*.08f,deck-6,sz*.78f,ParcelShape.Triangle);
                DrawParcel(g,start+w*.36f,deck-6,sz*.9f,ParcelShape.Square);
                DrawParcel(g,start+w*.66f,deck-6,sz,ParcelShape.Circle);
            }
            else
            {
                var parcels=Session.Parcels;
                for(int i=parcels.Count-1;i>=0;i--)
                {
                    float p=(float)parcels[i].Progress;
                    DrawParcel(g,Mathf.Lerp(start,end,p),deck-6,sz,parcels[i].Shape);
                }
            }
            if (feedback>0 && !ReducedMotion)
            {
                float t=1-feedback;
                float px=Mathf.Lerp(Mathf.Lerp(start,end,throwFrom),((int)destination+.5f)*w/3,Mathf.SmoothStep(0,1,t));
                float py=Mathf.Lerp(deck-6,h*.91f,t)-Mathf.Sin(t*Mathf.PI)*h*.18f;
                DrawParcel(g,px,py,sz*(.36f+.64f*feedback),throwShape);
            }
            if (feedback>0) g.Quad(0,h-4,w,4,throwSuccess?DeskPalette.Mint:DeskPalette.Salmon);
        }

        private static void DrawParcel(DeskMesh g,float x,float bottom,float s,ParcelShape shape)
        {
            float l=x-s*.5f, top=bottom-s*.75f, d=s*.16f;
            g.Quad(l,top,s,s*.75f,DeskPalette.Hex(0xd0a47d));
            g.Face(new Vector2(l,top),new Vector2(l+d,top-d),new Vector2(l+s+d,top-d),new Vector2(l+s,top),DeskPalette.Hex(0xf0c9a1));
            g.Face(new Vector2(l+s,top),new Vector2(l+s+d,top-d),new Vector2(l+s+d,bottom-d),new Vector2(l+s,bottom),DeskPalette.Hex(0x997256));
            g.Quad(l+s*.13f,top,s*.13f,s*.24f,DeskPalette.Hex(0xa58467));
            float m=s*.38f;
            g.Quad(x-m*.62f,top+s*.13f,m*1.25f,m*1.25f,DeskPalette.Ink);
            g.Mark(x,top+s*.13f+m*.625f,m*.43f,shape);
        }
    }

    internal readonly struct DeskMesh
    {
        private readonly VertexHelper vh;
        private readonly Rect rect;
        internal DeskMesh(VertexHelper v, Rect r){vh=v;rect=r;}
        private Vector2 V(Vector2 p)=>new Vector2(rect.xMin+p.x,rect.yMax-p.y);
        private void Vert(Vector2 p,Color color)=>vh.AddVert(V(p),color,Vector2.zero);
        internal void Face(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)
        {
            int k=vh.currentVertCount; Vert(a,color);Vert(b,color);Vert(c,color);Vert(d,color);
            vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);
        }
        internal void Tri(Vector2 a,Vector2 b,Vector2 c,Color color)
        {
            int k=vh.currentVertCount;Vert(a,color);Vert(b,color);Vert(c,color);vh.AddTriangle(k,k+1,k+2);
        }
        internal void Quad(float x,float y,float w,float h,Color c)=>Face(new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+h),new Vector2(x,y+h),c);
        internal void Mark(float x,float y,float r,ParcelShape shape)
        {
            if(shape==ParcelShape.Triangle){Tri(new Vector2(x,y-r),new Vector2(x+r,y+r*.8f),new Vector2(x-r,y+r*.8f),DeskPalette.Peach);return;}
            if(shape==ParcelShape.Square){Quad(x-r*.83f,y-r*.83f,r*1.66f,r*1.66f,DeskPalette.Iris);return;}
            Circle(x,y,r,DeskPalette.Mint);
        }
        internal void Circle(float x,float y,float r,Color color)
        {
            const int count=22;
            int k=vh.currentVertCount;Vert(new Vector2(x,y),color);
            for(int i=0;i<count;i++){float a=i*(Mathf.PI*2/count);Vert(new Vector2(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r),color);}
            for(int i=0;i<count;i++)vh.AddTriangle(k,k+1+i,k+1+(i+1)%count);
        }
    }
}
