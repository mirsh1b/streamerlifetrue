using UnityEngine;
using UnityEngine.UI;
namespace StreamerLifeTrue
{
    // Original tessellated light-field wallpaper. No Windows artwork or texture packages.
    internal sealed class DeskWallpaper : MaskableGraphic
    {
        static Color Sample(float u,float v)
        {
            float glow=Mathf.Exp(-((u-.31f)*(u-.31f)*7+(v-.18f)*(v-.18f)*12));
            float q=v-(.68f+.14f*Mathf.Sin(u*5.2f)-u*.29f);
            float ribbon=Mathf.Exp(-q*q*115)*(.4f+.6f*u);
            float rim=Mathf.Exp(-(q+.07f)*(q+.07f)*750)*.42f;
            var bg=new Color(.045f,.055f,.073f);
            return new Color(bg.r+glow*.075f+ribbon*.10f+rim*.12f,bg.g+glow*.083f+ribbon*.13f+rim*.14f,bg.b+glow*.10f+ribbon*.16f+rim*.16f,1);
        }
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();var r=GetPixelAdjustedRect();
            const int nx=48,ny=30;
            for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++){
                float u=x/(float)nx,w=y/(float)ny;
                v.AddVert(new Vector2(r.xMin+r.width*u,r.yMax-r.height*w),Sample(u,w),Vector2.zero);
            }
            for(int y=0;y<ny;y++)for(int x=0;x<nx;x++){
                int i=y*(nx+1)+x;v.AddTriangle(i,i+1,i+nx+2);v.AddTriangle(i,i+nx+2,i+nx+1);
            }
        }
    }
}
