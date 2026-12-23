using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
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
        internal void Circle(float x,float y,float r,Color color)
        {
            const int count=22;
            int k=vh.currentVertCount;Vert(new Vector2(x,y),color);
            for(int i=0;i<count;i++){float a=i*(Mathf.PI*2/count);Vert(new Vector2(x+Mathf.Cos(a)*r,y+Mathf.Sin(a)*r),color);}
            for(int i=0;i<count;i++)vh.AddTriangle(k,k+1+i,k+1+(i+1)%count);
        }
    }
}
