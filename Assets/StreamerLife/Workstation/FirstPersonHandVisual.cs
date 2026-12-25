using System;
using System.Collections.Generic;
using UnityEngine;
namespace StreamerLifeTrue
{
    // Wrist pivot, dorsal +Y, fingers +Z in both hands. Hands are static skinned-source rest geometry;
    // grasping, wrist travel and bite timing are driven by the gameplay animation, not OS motion input.
    public static class FirstPersonHandVisual
    {
        public static GameObject Create(Transform parent,bool right)
        {
            if(!parent)throw new ArgumentNullException(nameof(parent));
            var go=new GameObject(right?"Правая кисть":"Левая кисть");go.transform.SetParent(parent,false);
            var b=go.AddComponent<SmallPropMesh>();
            var d=StudioActor.ReadInstalledData();bool drawn=false;
            if(d!=null){
                foreach(var part in d.Parts){
                    var indices=StudioHandSelection.Indices(d,part,right,out int wrist,out int elbow);
                    if(indices.Length<3)continue;
                    var w=V(d.Bones[wrist].Pos);var forward=(w-V(d.Bones[elbow].Pos)).normalized;
                    var up=Vector3.ProjectOnPlane(Vector3.up,forward).normalized;if(up.sqrMagnitude<.01f)up=Vector3.forward;
                    var frame=d.HandFrame(right);
                    if(frame!=null){forward=new Vector3(frame.Axis.X,frame.Axis.Y,frame.Axis.Z);up=new Vector3(frame.Back.X,frame.Back.Y,frame.Back.Z);}
                    var rot=Quaternion.Inverse(Quaternion.LookRotation(forward,up));
                    var pos=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var map=new Dictionary<int,int>();
                    byte[] bytes=part.Vertices;
                    for(int i=0;i<indices.Length;i++){
                        int old=indices[i];
                        if(!map.TryGetValue(old,out int local)){local=pos.Count;map.Add(old,local);int j=old*30;
                            var p=new Vector3(BitConverter.ToSingle(bytes,j),BitConverter.ToSingle(bytes,j+4),BitConverter.ToSingle(bytes,j+8));
                            var n=new Vector3(BitConverter.ToInt16(bytes,j+12),BitConverter.ToInt16(bytes,j+14),BitConverter.ToInt16(bytes,j+16)).normalized;
                            pos.Add(rot*(p-w));normals.Add(rot*n);uv.Add(new Vector2(BitConverter.ToUInt16(bytes,j+18)/65535f,BitConverter.ToUInt16(bytes,j+20)/65535f));}
                        indices[i]=local;
                    }
                    var m=b.Surface("Ткань и кожа",Color.white,0,.22f);
                    var partMesh=b.MeshObject(go.transform,"Кисть и предплечье",pos.ToArray(),indices,uv.ToArray(),m,normals.ToArray());
                    try
                    {
                        StudioSurfaceMaterial.Apply(part,m,partMesh.GetComponent<MeshFilter>().sharedMesh,b.Own,.22f);drawn=true;
                    }
                    catch(System.IO.InvalidDataException)
                    {
                        partMesh.SetActive(false); // A corrupted personal texture cannot obscure the real original fallback.
                    }
                }
            }
            if(!drawn){OriginalGlovedHand(go.transform,b,right);b.MergeChildren(go.transform);}
            return go;
        }
        static Vector3 V(float[] v)=>new Vector3(v[0],v[1],v[2]);
        static void OriginalGlovedHand(Transform root,SmallPropMesh b,bool right)
        {
            // A fully original fingerless dark glove used only if a licensed presenter is not installed.
            var jersey=b.Surface("Рукав графит",new Color(.18f,.19f,.205f),0,.23f);
            var glove=b.Surface("Мягкая ткань перчатки",new Color(.22f,.23f,.23f),0,.17f);
            var skin=b.Surface("Кожа пальцев",new Color(.70f,.51f,.41f),0,.25f);
            float sign=right?1:-1;
            b.Oval(root,"Рукав",jersey,new Vector3(0,-.002f,-.070f),new Vector3(.038f,.028f,.100f),20);
            b.Oval(root,"Манжета",jersey,Vector3.zero,new Vector3(.033f,.022f,.021f),20);
            b.Oval(root,"Ладонь",glove,new Vector3(0,0,.044f),new Vector3(.042f,.018f,.052f),20);
            float[] xs={-.028f,-.009f,.011f,.029f},length={.069f,.078f,.070f,.050f};
            for(int i=0;i<4;i++){
                float x=sign*xs[i],l=length[i];var basePt=new Vector3(x,0,.081f);
                var finger=b.Oval(root,"Палец",skin,basePt+new Vector3(0,-.007f,l*.35f),new Vector3(.008f,.0085f,l*.38f),12);
                finger.transform.RotateAround(root.TransformPoint(basePt),root.right,12f);
                var tip=b.Oval(root,"Подушечка пальца",skin,new Vector3(x,-.019f,.081f+l*.75f),new Vector3(.0075f,.008f,l*.21f),12);
                tip.transform.RotateAround(root.TransformPoint(basePt+new Vector3(0,-.019f,l*.60f)),root.right,25f);
            }
            var thumb=b.Oval(root,"Большой палец",skin,new Vector3(-sign*.041f,-.006f,.050f),new Vector3(.012f,.013f,.034f),14);
            thumb.transform.RotateAround(root.TransformPoint(new Vector3(-sign*.027f,0,.035f)),root.up,-sign*30f);
        }
    }
}
