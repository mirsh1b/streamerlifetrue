using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    // Entirely authored portrait geometry and pigments, with no imported likeness or asset.
    // Coordinates are metres around the neck/head pivot; +Z is the neutral anatomical gaze.
    internal static class NeutralPortraitSculpt
    {
        struct Section
        {
            internal float Y,X,Z,Center;
            internal Section(float y,float x,float z,float center){Y=y;X=x;Z=z;Center=center;}
        }
        static readonly Section[] sections={
            new Section(-.096f,.020f,.033f,.030f),new Section(-.084f,.046f,.049f,.020f),
            new Section(-.066f,.063f,.061f,.010f),new Section(-.043f,.075f,.073f,.004f),
            new Section(-.017f,.082f,.078f,0),new Section(.013f,.085f,.079f,-.002f),
            new Section(.041f,.084f,.079f,-.005f),new Section(.067f,.079f,.078f,-.009f),
            new Section(.091f,.067f,.066f,-.011f),new Section(.111f,.047f,.051f,-.012f),
            new Section(.125f,.020f,.027f,-.010f),new Section(.130f,.0025f,.0035f,-.009f)};
        const float Bottom=-.096f,Top=.130f;
        static float Bell(float x,float y,float a,float b,float sx,float sy)
        {
            float u=(x-a)/sx,v=(y-b)/sy;return Mathf.Exp(-(u*u+v*v));
        }
        static float Spline(float a,float b,float c,float d,float t)
            =>.5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);
        static Section At(float y)
        {
            y=Mathf.Clamp(y,Bottom,Top);int i=0;
            while(i<sections.Length-2&&y>sections[i+1].Y)i++;
            var a=sections[Mathf.Max(0,i-1)];var b=sections[i];var c=sections[i+1];var d=sections[Mathf.Min(sections.Length-1,i+2)];
            float t=Mathf.InverseLerp(b.Y,c.Y,y);
            return new Section(y,Mathf.Max(.001f,Spline(a.X,b.X,c.X,d.X,t)),Mathf.Max(.001f,Spline(a.Z,b.Z,c.Z,d.Z,t)),Spline(a.Center,b.Center,c.Center,d.Center,t));
        }
        static float Relief(float x,float y)
        {
            float ax=Mathf.Abs(x);
            // Long continuous nasal bridge/tip and wings, recessed orbits, brow and cheekbone,
            // nasolabial volume, restrained lip/chin surface. The skin remains a single manifold.
            return .012f*Bell(x,y,0,.015f,.011f,.030f)+.022f*Bell(x,y,0,-.010f,.011f,.012f)
                +.006f*Bell(ax,y,.011f,-.014f,.006f,.008f)
                -.0065f*Bell(ax,y,.033f,.021f,.019f,.011f)
                +.0035f*Bell(ax,y,.034f,.037f,.023f,.009f)
                +.0054f*Bell(ax,y,.050f,-.006f,.019f,.020f)
                -.0022f*Bell(ax,y,.034f,-.030f,.013f,.024f)
                +.0038f*Bell(x,y,0,-.040f,.025f,.0065f)
                +.0031f*Bell(x,y,0,-.052f,.022f,.007f)
                -.0022f*Bell(x,y,0,-.061f,.018f,.005f)
                +.0030f*Bell(x,y,0,-.076f,.027f,.012f);
        }
        static Vector3 Surface(float a,float y)
        {
            var s=At(y);float x=s.X*Mathf.Cos(a),front=Mathf.Sin(a);
            return new Vector3(x,y,s.Center+s.Z*front+Mathf.SmoothStep(0,1,Mathf.Max(0,front))*Relief(x,y));
        }
        static float FaceZ(float x,float y)
        {
            var s=At(y);float f=Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow(x/s.X,2)));
            return s.Center+s.Z*f+Mathf.SmoothStep(0,1,f)*Relief(x,y);
        }
        internal static void Build(SmallPropMesh b,Transform parent,Material skin,Material hair,Material brow,Material lip,Material skinPlain)
        {
            // Pigments are evaluated from the same surface that supplies the UVs. A small
            // linear-light shader reads the ordinary sRGB texture; no baked lighting or face photo.
            Texture2D pigments=new Texture2D(256,256,TextureFormat.RGB24,true,false){name="Original neutral facial pigments",filterMode=FilterMode.Trilinear};
            var pixels=new Color32[256*256];
            for(int v=0;v<256;v++)for(int u=0;u<256;u++){
                float y=Mathf.Lerp(Bottom,Top,(v+.5f)/256f),a=2*Mathf.PI*(u+.5f)/256f;
                var p=Surface(a,y);float front=Mathf.SmoothStep(0,1,Mathf.Max(0,Mathf.Sin(a)));
                float blush=.20f*front*Bell(Mathf.Abs(p.x),y,.053f,-.010f,.020f,.027f);
                float mouth=front*.52f*Bell(p.x,y,0,-.044f,.025f,.008f);
                float crease=front*.65f*Bell(p.x,y,0,-.0455f+.055f*Mathf.Pow(Mathf.Abs(p.x),1.15f),.023f,.0016f);
                float orbit=front*.13f*Bell(Mathf.Abs(p.x),y,.035f,.019f,.022f,.013f);
                float nostril=front*.34f*Bell(Mathf.Abs(p.x),y,.010f,-.018f,.0045f,.0033f);
                float grain=((unchecked((uint)((u+29)*73856093^(v+13)*19349663))&255u)/255f-.5f)*.022f;
                var c=Color.Lerp(new Color(.724f,.526f,.425f),new Color(.68f,.405f,.35f),blush);
                c=Color.Lerp(c,new Color(.49f,.255f,.24f),mouth);c=Color.Lerp(c,new Color(.27f,.125f,.10f),crease);
                c=Color.Lerp(c,new Color(.39f,.27f,.24f),orbit+nostril);
                c+=new Color(grain,grain*.68f,grain*.44f,0);c.a=1;pixels[v*256+u]=c;
            }
            pigments.SetPixels32(pixels);pigments.Apply(true,true);b.Own(pigments);
            skin.SetColor("_BaseColor",Color.white);skin.SetTexture("_BaseColorMap",pigments);HDMaterial.ValidateMaterial(skin);
            BuildFace(b,parent,skin);BuildHair(b,parent,hair);
            // Ears sit around the outer skull with a concha/helix, not detached flat discs.
            foreach(int side in new[]{-1,1}){
                b.Oval(parent,"Ухо",skinPlain,new Vector3(side*.079f,.003f,-.011f),new Vector3(.013f,.026f,.016f),24);
                b.Oval(parent,"Ушная раковина",lip,new Vector3(side*.087f,.001f,-.003f),new Vector3(.004f,.013f,.007f),18);
                Brow(b,parent,brow,side);
            }
        }
        static void BuildFace(SmallPropMesh b,Transform parent,Material skin)
        {
            const int slices=80,rings=56,stride=slices+1;
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
            for(int j=0;j<=rings;j++)for(int i=0;i<=slices;i++){
                float v=(float)j/rings,u=(float)i/slices;
                vertices.Add(Surface(Mathf.PI*2*u,Mathf.Lerp(Bottom,Top,v)));uv.Add(new Vector2(u,v));
                if(j==0||i==0)continue;
                int a=(j-1)*stride+i-1;ix.AddRange(new[]{a,a+stride,a+1,a+stride,a+stride+1,a+1});
            }
            int low=vertices.Count;vertices.Add(new Vector3(0,Bottom,At(Bottom).Center));uv.Add(new Vector2(.5f,0));
            int high=vertices.Count;vertices.Add(new Vector3(0,Top+.0002f,At(Top).Center));uv.Add(new Vector2(.5f,1));
            for(int i=0;i<slices;i++){int x=rings*stride+i;ix.AddRange(new[]{low,i,i+1,high,x+1,x});}
            var go=b.MeshObject(parent,"Оригинальная непрерывная поверхность головы",vertices.ToArray(),ix.ToArray(),uv.ToArray(),skin);
            var mesh=go.GetComponent<MeshFilter>().sharedMesh;var n=mesh.normals;
            for(int j=0;j<=rings;j++){int left=j*stride,right=left+slices;var normal=(n[left]+n[right]).normalized;n[left]=n[right]=normal;}
            mesh.normals=n;
        }
        static float Hairline(float a)
        {
            float front=Mathf.Sin(a),face=Mathf.SmoothStep(0,1,Mathf.Max(0,front));
            float temple=.015f*Mathf.Exp(-Mathf.Pow((Mathf.Abs(Mathf.Cos(a))-.70f)/.22f,2))*Mathf.Max(0,front);
            return Mathf.Lerp(.010f,.060f,face)+temple+.003f*Mathf.Sin(3*a+.4f);
        }
        static void BuildHair(SmallPropMesh b,Transform parent,Material hair)
        {
            const int slices=80,rings=23,stride=slices+1;
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();
            for(int j=0;j<=rings;j++)for(int i=0;i<=slices;i++){
                float t=(float)j/rings,u=(float)i/slices,a=Mathf.PI*2*u;
                float y=Mathf.Lerp(Hairline(a),Top,t);var p=Surface(a,y);var s=At(y);
                float edge=Mathf.SmoothStep(0,1,Mathf.Min(1,t*11));
                float strands=.0012f*Mathf.Sin(39*a+7*t)+.0006f*Mathf.Sin(71*a-3*t);
                float thick=Mathf.Lerp(.0007f,.0054f,edge)+strands*edge;
                var radial=new Vector3(p.x/Mathf.Max(.020f,s.X),t*t*.85f,(p.z-s.Center)/Mathf.Max(.025f,s.Z)).normalized;
                p+=radial*thick;vertices.Add(p);uv.Add(new Vector2(u,t));
                if(j==0||i==0)continue;int k=(j-1)*stride+i-1;ix.AddRange(new[]{k,k+stride,k+1,k+stride,k+stride+1,k+1});
            }
            int top=vertices.Count;vertices.Add(new Vector3(0,Top+.0054f,-.009f));uv.Add(new Vector2(.5f,1));
            for(int i=0;i<slices;i++){int k=rings*stride+i;ix.AddRange(new[]{top,k+1,k});}
            var go=b.MeshObject(parent,"Плавная линия коротких волос",vertices.ToArray(),ix.ToArray(),uv.ToArray(),hair);
            var mesh=go.GetComponent<MeshFilter>().sharedMesh;var n=mesh.normals;
            for(int j=0;j<=rings;j++){int left=j*stride,right=left+slices;var normal=(n[left]+n[right]).normalized;n[left]=n[right]=normal;}mesh.normals=n;
        }
        static void Brow(SmallPropMesh b,Transform parent,Material mat,int side)
        {
            var positions=new Vector3[26];var triangles=new List<int>();
            for(int i=0;i<13;i++){
                float t=i/12f,x=side*(.0165f+.037f*t),y=.036f+.004f*Mathf.Sin(Mathf.PI*t)-.0031f*t;
                for(int q=0;q<2;q++){float yy=y+(q==0?-1:1)*(.0011f+.0012f*Mathf.Sin(Mathf.PI*t));positions[i*2+q]=new Vector3(x,yy,FaceZ(x,yy)+.0011f);}
                if(i==0)continue;int a=(i-1)*2;int[] f={a,a+2,a+1,a+1,a+2,a+3};if(side<0)Array.Reverse(f);triangles.AddRange(f);
            }
            b.MeshObject(parent,"Естественная линия брови",positions,triangles.ToArray(),null,mat);
        }
        internal sealed class Eye
        {
            internal Transform Aperture, Iris, Upper;
            internal void Pose(float micro,float blink)
            {
                Aperture.localScale=new Vector3(1,Mathf.Lerp(1,.035f,blink),1);
                var p=Iris.localPosition;p.x=micro;Iris.localPosition=p;
                Upper.localPosition=new Vector3(0,-.0072f*blink,0);
            }
        }
        // Almond-shaped exposed sclera follows the recess of the continuous head surface.
        // Iris and pupil move inside it: the eyelids and the entire eyeball do not slide sideways.
        internal static Eye CreateEye(SmallPropMesh b,Transform head,int side,Material sclera,Material iris,Material rim,Material pupil,Material lid)
        {
            float center=side*.033f,y=.021f;
            var anchor=new GameObject(side<0?"Левая глазница":"Правая глазница").transform;anchor.SetParent(head,false);anchor.localPosition=new Vector3(center,y,0);
            var aperture=new GameObject("Видимая поверхность глаза").transform;aperture.SetParent(anchor,false);
            const int sx=24,sy=12,stride=sx+1;var p=new List<Vector3>();var ix=new List<int>();
            for(int j=0;j<=sy;j++)for(int i=0;i<=sx;i++){
                float u=i/(float)sx*2-1,v=j/(float)sy*2-1;
                float x=u*.0144f,k=Mathf.Sqrt(Mathf.Max(.004f,1-u*u));
                float yy=v*k*(v<0?.0042f:.0054f);
                float z=FaceZ(center+x,y+yy)+.0013f+.0041f*k*(1-v*v);
                p.Add(new Vector3(x,yy,z));
                if(j==0||i==0)continue;int at=(j-1)*stride+i-1;ix.AddRange(new[]{at,at+1,at+stride,at+1,at+stride+1,at+stride});
            }
            b.MeshObject(aperture,"Склера",p.ToArray(),ix.ToArray(),null,sclera);
            var inner=new GameObject("Радужка и зрачок").transform;inner.SetParent(aperture,false);
            float zc=FaceZ(center,y)+.0057f;
            Disc(b,inner,rim,zc,.0056f,.00065f,"Лимбальное кольцо");
            Disc(b,inner,iris,zc+.00055f,.0049f,.0005f,"Радужка");
            Disc(b,inner,pupil,zc+.0010f,.00205f,.00029f,"Зрачок");
            var upper=new GameObject("Верхнее веко").transform;upper.SetParent(anchor,false);
            Lid(b,upper,lid,center,y,true);Lid(b,anchor,lid,center,y,false);
            return new Eye{Aperture=aperture,Iris=inner,Upper=upper};
        }
        static void Disc(SmallPropMesh b,Transform at,Material m,float z,float r,float dome,string name)
        {
            const int N=32;var p=new Vector3[N+1];int[] ix=new int[3*N];p[0]=new Vector3(0,0,z+dome);
            for(int i=0;i<N;i++){float a=i/(float)N*Mathf.PI*2;p[i+1]=new Vector3(Mathf.Cos(a)*r,Mathf.Sin(a)*r,z);ix[3*i]=0;ix[3*i+1]=i+1;ix[3*i+2]=(i+1)%N+1;}
            b.MeshObject(at,name,p,ix,null,m);
        }
        static void Lid(SmallPropMesh b,Transform at,Material m,float center,float y,bool upper)
        {
            const int N=24;var p=new Vector3[2*(N+1)];var f=new List<int>();
            for(int i=0;i<=N;i++){
                float u=i/(float)N*2-1,x=.0144f*u,k=Mathf.Sqrt(Mathf.Max(0,1-u*u));float yy=(upper?.0054f:-.0042f)*k;
                float edge=yy+(upper?1:-1)*(.0007f+.0028f*k);
                p[2*i]=new Vector3(x,yy,FaceZ(center+x,y+yy)+.0020f);
                p[2*i+1]=new Vector3(x,edge,FaceZ(center+x,y+edge)+.0008f);
                if(i==0)continue;int a=2*i-2;int[] q={a,a+2,a+1,a+1,a+2,a+3};if(!upper)Array.Reverse(q);f.AddRange(q);
            }
            b.MeshObject(at,upper?"Линия верхнего века":"Линия нижнего века",p,f.ToArray(),null,m);
        }
    }
}
