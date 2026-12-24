using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    // Visual only: a paired silhouette above the real athlete and a cloth team band fitted to the
    // actual CC0 left forearm. It does not read match/aim data, change the athlete mesh/material,
    // load a private presenter, create colliders, or draw through walls.
    internal sealed class ContourFriendVisual : IDisposable
    {
        static readonly Color Leaf=new Color(.62f,.91f,.42f), Ivory=new Color(.94f,.97f,.92f);
        sealed class InkBank
        {
            internal Mesh Mark,Cuff;internal Material MarkWhite,MarkGreen,CuffWhite,CuffGreen;internal int Clients;
            internal void Clean()
            {
                foreach(var item in new UnityEngine.Object[]{Mark,Cuff,MarkWhite,MarkGreen,CuffWhite,CuffGreen})
                    if(item)UnityEngine.Object.Destroy(item);
            }
        }
        static InkBank shared;
        readonly InkBank bank;
        GameObject badge,band;MeshRenderer badgeRenderer;
        readonly MaterialPropertyBlock pulseBlock=new MaterialPropertyBlock();
        int shownPulse=-1;bool disposed;
        internal bool MarkerVisible=>!disposed&&badge&&badge.activeInHierarchy;
        internal bool BandVisible=>!disposed&&band&&band.activeInHierarchy;

        internal ContourFriendVisual(Transform actorRoot)
        {
            if(!actorRoot)throw new ArgumentNullException(nameof(actorRoot));
            bank=Borrow();
            try
            {
                // Two distinct V shapes remain legible even when hue is removed. The crossing
                // planes make a real, compact 3D symbol visible from any approach azimuth.
                badge=Piece(actorRoot,"Союзник • двойной шеврон",bank.Mark,bank.MarkWhite,bank.MarkGreen);
                badgeRenderer=badge.GetComponent<MeshRenderer>();
                var body=actorRoot.GetComponentInChildren<SkinnedMeshRenderer>(true);
                if(body)
                {
                    Transform elbow=null,wrist=null;
                    foreach(var joint in body.bones)
                    {
                        if(!joint)continue;
                        if(joint.name=="LeftForeArm")elbow=joint;
                        else if(joint.name=="LeftHand")wrist=joint;
                    }
                    // The authored dimensions are for the existing neutral athlete, not arbitrary
                    // characters. If its rig changes, retain the unambiguous overhead identity.
                    if(elbow&&wrist&&wrist.parent==elbow&&wrist.localPosition.magnitude>.23f&&wrist.localPosition.magnitude<.29f)
                    {
                        var axis=wrist.localPosition.normalized;
                        var right=Vector3.Cross(axis,Vector3.forward).normalized;
                        if(right.sqrMagnitude>.9f)
                        {
                            band=Piece(elbow,"Союзник • тканевый напульсник",bank.Cuff,bank.CuffWhite,bank.CuffGreen);
                            band.transform.localRotation=Quaternion.LookRotation(Vector3.Cross(right,axis),axis);
                        }
                    }
                }
                Tick(0);
            }
            catch{Dispose();throw;}
        }
        static InkBank Borrow()
        {
            if(shared==null)
            {
                var next=new InkBank();
                try
                {
                    var ink=Resources.Load<Material>("Volna/ContourInk");
                    var lit=Resources.Load<Material>("Volna/RivalClub");
                    if(!ink||!lit)throw new InvalidOperationException("Missing public Contour material.");
                    next.MarkWhite=MarkerInk(ink,"Союзник • белая метка",Ivory);
                    next.MarkGreen=MarkerInk(ink,"Союзник • салатовая метка",Leaf);
                    next.CuffWhite=ClothInk(lit,"Союзник • белая тесьма",Ivory);
                    next.CuffGreen=ClothInk(lit,"Союзник • цвет команды",Leaf);
                    next.Mark=MakeMark();next.Cuff=MakeBand();
                    shared=next;
                }
                catch{next.Clean();throw;}
            }
            shared.Clients++;return shared;
        }
        static Material MarkerInk(Material template,string name,Color c)
        {
            var m=new Material(template){name=name};m.SetColor("_UnlitColor",c);return m;
        }
        static Material ClothInk(Material template,string name,Color c)
        {
            // Deliberately use only the original shader; none of the skinned actor's atlas,
            // normal maps, skin coloration or shared material is fetched, copied or edited.
            var m=new Material(template.shader){name=name};
            m.SetColor("_BaseColor",c.linear);m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",.19f);
            HDMaterial.ValidateMaterial(m);return m;
        }
        static GameObject Piece(Transform parent,string name,Mesh mesh,Material white,Material green)
        {
            var g=new GameObject(name);g.layer=parent.gameObject.layer;g.transform.SetParent(parent,false);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=g.AddComponent<MeshRenderer>();r.sharedMaterials=new[]{white,green};
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;return g;
        }
        internal void Tick(float flash)
        {
            if(disposed||!badgeRenderer)return;
            if(float.IsNaN(flash)||float.IsInfinity(flash))flash=0;
            int level=Mathf.RoundToInt(Mathf.Clamp01(flash)*8);
            if(shownPulse==level)return;shownPulse=level;
            // A true feedback pulse brightens the lower mark, never changes its silhouette
            // or paints the athlete. The caller supplies zero for reduced-motion play.
            pulseBlock.SetColor("_UnlitColor",Color.Lerp(Leaf,Ivory,level/8f));
            badgeRenderer.SetPropertyBlock(pulseBlock,1);
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;
            if(badge){badge.SetActive(false);UnityEngine.Object.Destroy(badge);}badge=null;
            if(band){band.SetActive(false);UnityEngine.Object.Destroy(band);}band=null;
            if(--bank.Clients==0){bank.Clean();if(shared==bank)shared=null;}
        }

        sealed class Shape
        {
            internal readonly List<Vector3> Vertices=new List<Vector3>();
            internal readonly List<int>[] Triangles={new List<int>(),new List<int>()};
            internal void Quad(int material,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
            {
                int k=Vertices.Count;Vertices.Add(a);Vertices.Add(b);Vertices.Add(c);Vertices.Add(d);
                Triangles[material].AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
            }
            internal Mesh Bake(string name)
            {
                var mesh=new Mesh{name=name};mesh.SetVertices(Vertices);mesh.subMeshCount=2;
                for(int i=0;i<2;i++)mesh.SetTriangles(Triangles[i],i);
                mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
            }
            internal void Stroke(int material,Vector3 p,Vector3 q,Vector3 normal)
            {
                var along=(q-p).normalized;
                var side=Vector3.Cross(normal,along)*.013f;
                var depth=normal*.010f;
                var a=p-side-depth;var b=q-side-depth;var c=q+side-depth;var d=p+side-depth;
                var e=p-side+depth;var f=q-side+depth;var g=q+side+depth;var h=p+side+depth;
                Quad(material,d,c,b,a);Quad(material,e,f,g,h);
                Quad(material,a,b,f,e);Quad(material,b,c,g,f);Quad(material,c,d,h,g);Quad(material,d,a,e,h);
            }
        }
        static Mesh MakeMark()
        {
            var s=new Shape();
            for(int tier=0;tier<2;tier++)
            {
                float high=tier==0?2.105f:1.965f,low=high-.108f;
                foreach(var side in new[]{Vector3.right,Vector3.forward})
                {
                    var normal=Vector3.Cross(side,Vector3.up);
                    var left=Vector3.up*high-side*.195f;
                    var tip=Vector3.up*low;
                    var right=Vector3.up*high+side*.195f;
                    s.Stroke(tier,left,tip,normal);s.Stroke(tier,tip,right,normal);
                }
            }
            return s.Bake("КОНТУР • пара объёмных шевронов");
        }
        static Vector3 Oval(float y,float angle,float inward=0)
        {
            // Envelope independently measured against the actual two athlete meshes and 17
            // source poses expressed in the moving left-forearm frame (metres).
            float t=Mathf.InverseLerp(.184f,.226f,y);
            float cx=Mathf.Lerp(.0142f,.0121f,t),cz=Mathf.Lerp(-.0022f,-.0041f,t);
            float rx=Mathf.Lerp(.040f,.035f,t)-inward,rz=Mathf.Lerp(.057f,.051f,t)-inward;
            return new Vector3(cx+Mathf.Cos(angle)*rx,y,cz+Mathf.Sin(angle)*rz);
        }
        static Mesh MakeBand()
        {
            var s=new Shape();float[] edges={.184f,.192f,.218f,.226f};int[] ink={0,1,0};
            const int sides=24;
            for(int i=0;i<sides;i++)
            {
                float a=i*(2*Mathf.PI/sides),b=(i+1)*(2*Mathf.PI/sides);
                for(int row=0;row<3;row++)
                    s.Quad(ink[row],Oval(edges[row],a),Oval(edges[row+1],a),Oval(edges[row+1],b),Oval(edges[row],b));
                // Narrow closed selvages; this is a cloth band, not a solid block around a limb.
                s.Quad(0,Oval(edges[0],a),Oval(edges[0],b),Oval(edges[0],b,.0025f),Oval(edges[0],a,.0025f));
                s.Quad(0,Oval(edges[3],b),Oval(edges[3],a),Oval(edges[3],a,.0025f),Oval(edges[3],b,.0025f));
            }
            return s.Bake("КОНТУР • напульсник с двумя светлыми кромками");
        }
    }
}
