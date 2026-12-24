using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace StreamerLifeTrue
{
    // One static mesh per station, four shared batches (paint, cast concrete, plaster and
    // exposed metal). No per-panel instances or per-frame material/texture work.
    internal sealed class ContourArchitectureView : IDisposable
    {
        private Mesh mesh;
        private Texture2D palette;
        private readonly Material[] finishes=new Material[4];

        internal ContourArchitectureView(GameObject target,ContourArchitecture data,Material seed)
        {
            try
            {
                var inks=new Dictionary<int,int>();
                var colors=new List<Color32>();
                foreach(var face in data.Faces)
                {
                    if(inks.ContainsKey(face.Color))continue;
                    inks.Add(face.Color,colors.Count);
                    colors.Add(new Color32((byte)(face.Color>>16),(byte)(face.Color>>8),(byte)face.Color,255));
                }
                int width=Mathf.NextPowerOfTwo(Mathf.Max(1,colors.Count));
                while(colors.Count<width)colors.Add(colors[colors.Count-1]);
                palette=new Texture2D(width,1,TextureFormat.RGBA32,false,false)
                {
                    name="Контур • цвета нанесённой краски", filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
                };
                palette.SetPixels32(colors.ToArray());
                palette.Apply(false,true);
                CreateMaterials(data,seed);

                int n=data.Faces.Count;
                var vertices=new Vector3[n*4]; var normals=new Vector3[n*4];
                var uv=new Vector2[n*4]; var uv2=new Vector2[n*4]; var tangents=new Vector4[n*4];
                var batches=new List<int>[finishes.Length];
                for(int s=0;s<batches.Length;s++)batches[s]=new List<int>();
                for(int i=0;i<n;i++)
                {
                    var face=data.Faces[i];
                    int k=i*4;
                    vertices[k]=P(face.A); vertices[k+1]=P(face.B);
                    vertices[k+2]=P(face.C); vertices[k+3]=P(face.D);
                    var normal=Vector3.Cross(vertices[k+1]-vertices[k],vertices[k+2]-vertices[k]).normalized;
                    // Project world axes on each face. This also produces orthogonal, unit
                    // tangents on the bevels, rather than pretending sloped faces are flat.
                    float ax=Mathf.Abs(normal.x),ay=Mathf.Abs(normal.y),az=Mathf.Abs(normal.z);
                    bool floor=ay>=ax&&ay>=az,front=!floor&&az>=ax;
                    var U=floor||front?Vector3.right:Vector3.forward;
                    var V=floor?Vector3.forward:Vector3.up;
                    var tangent=(U-Vector3.Dot(U,normal)*normal).normalized;
                    float handedness=Vector3.Dot(Vector3.Cross(normal,tangent),V)<0?-1:1;
                    var tangent4=new Vector4(tangent.x,tangent.y,tangent.z,handedness);
                    bool physical=face.Surface==ContourArchitecture.Finish.Concrete||face.Surface==ContourArchitecture.Finish.Plaster;
                    float scale=face.Surface==ContourArchitecture.Finish.Plaster?.46f:.52f;
                    Vector2 ink=new Vector2((inks[face.Color]+.5f)/width,.5f);
                    for(int j=0;j<4;j++)
                    {
                        var v=vertices[k+j];
                        var plane=new Vector2(Vector3.Dot(v,U),Vector3.Dot(v,V))*scale;
                        normals[k+j]=normal; tangents[k+j]=tangent4;
                        uv[k+j]=physical?plane:ink;
                        uv2[k+j]=plane;
                    }
                    var indices=batches[(int)face.Surface];
                    indices.Add(k);indices.Add(k+1);indices.Add(k+2);
                    indices.Add(k);indices.Add(k+2);indices.Add(k+3);
                }
                mesh=new Mesh{name="КОНТУР • промышленный двор"};
                mesh.indexFormat=vertices.Length<=ushort.MaxValue?IndexFormat.UInt16:IndexFormat.UInt32;
                mesh.vertices=vertices;mesh.normals=normals;mesh.tangents=tangents;mesh.uv=uv;mesh.uv2=uv2;
                mesh.subMeshCount=finishes.Length;
                for(int s=0;s<batches.Length;s++)mesh.SetTriangles(batches[s],s,false);
                mesh.RecalculateBounds();mesh.UploadMeshData(true);
                target.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=target.AddComponent<MeshRenderer>();
                r.sharedMaterials=finishes;r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;
            }
            catch { Dispose();throw; }
        }

        private void CreateMaterials(ContourArchitecture data,Material seed)
        {
            var paint=finishes[(int)ContourArchitecture.Finish.Ink]=new Material(seed){name="КОНТУР • матовая эмаль и маркировка"};
            paint.SetTexture("_BaseColorMap",palette);paint.SetColor("_BaseColor",Color.white);
            var detail=Resources.Load<Texture2D>("Volna/ContourConcrete");
            if(detail==null)throw new InvalidOperationException("Не найдена фактура площадки.");
            paint.SetTexture("_DetailMap",detail);paint.SetFloat("_UVDetail",1);
            paint.SetFloat("_LinkDetailsWithBase",0);paint.SetVector("_UVDetailsMappingMask",new Vector4(0,1,0,0));
            paint.SetFloat("_DetailAlbedoScale",.43f);paint.SetFloat("_DetailNormalScale",.19f);paint.SetFloat("_DetailSmoothnessScale",.15f);
            paint.EnableKeyword("_DETAIL_MAP");
            var deck=finishes[(int)ContourArchitecture.Finish.Concrete]=Copy("Volna/DepotConcrete","Бетон пола");
            deck.SetColor("_BaseColor",Color.Lerp(Color.white,DeskPalette.Hex(data.FloorTint),.29f));
            var plaster=finishes[(int)ContourArchitecture.Finish.Plaster]=Copy("ApartmentArt/Materials/Plaster","Окрашенная штукатурка");
            plaster.SetColor("_BaseColor",Color.Lerp(Color.white,DeskPalette.Hex(data.WallTint),.51f));
            var steel=finishes[(int)ContourArchitecture.Finish.Metal]=new Material(paint){name="КОНТУР • оцинкованные профили"};
            steel.SetFloat("_Metallic",.61f);steel.SetFloat("_Smoothness",.47f);
            steel.SetFloat("_DetailAlbedoScale",.27f);steel.SetFloat("_DetailNormalScale",.12f);
        }

        private static Material Copy(string resource,string title)
        {
            var source=Resources.Load<Material>(resource);
            if(source==null)throw new InvalidOperationException("Не найден материал площадки: "+resource);
            return new Material(source){name="КОНТУР • "+title};
        }
        private static Vector3 P(ContourPoint p)=>new Vector3((float)p.X,(float)p.Y,(float)p.Z);
        public void Dispose()
        {
            if(mesh!=null)UnityEngine.Object.Destroy(mesh);
            for(int i=0;i<finishes.Length;i++)
            {
                if(finishes[i]!=null)UnityEngine.Object.Destroy(finishes[i]);
                finishes[i]=null;
            }
            if(palette!=null)UnityEngine.Object.Destroy(palette);
            mesh=null;palette=null;
        }
    }
}
