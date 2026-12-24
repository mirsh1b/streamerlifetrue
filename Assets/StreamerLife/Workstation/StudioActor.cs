using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    // Only shown to the virtual in-game studio camera. Never touches a camera/device on the OS.
    public sealed class StudioActor : MonoBehaviour
    {
        public const int PortraitLayer=29;
        public Transform Subject {get;private set;}
        readonly Dictionary<string,Transform> joints=new Dictionary<string,Transform>(StringComparer.OrdinalIgnoreCase);
        readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
        float clock;OriginalStudioHost original;
        Transform Joint(string name)=>joints.TryGetValue(name,out var t)?t:null;
        static Vector3 Vec(float[] f)=>new Vector3(f[0],f[1],f[2]);
        static byte[] LoadLocal(string path)
        {
            using var s=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
            if(s.Length<24||s.Length>StudioActorData.MaxBytes)throw new InvalidDataException("Invalid studio actor length.");
            using var r=new BinaryReader(s);return r.ReadBytes((int)s.Length);
        }
        static bool dataChecked;
        static StudioActorData cached;
        internal static StudioActorData ReadInstalledData()
        {
            if(dataChecked)return cached;
            dataChecked=true;StudioActorData data=null;
            // Fixed local data path next to the Game executable; no scanning, code, URL or OS webcam.
            var path=Path.Combine(Path.GetDirectoryName(Application.dataPath)??"", "Avatar","Presenter.studioactor");
            try{if(File.Exists(path))data=StudioActorData.Parse(LoadLocal(path));}
            catch(Exception ex) when(ex is InvalidDataException||ex is IOException||ex is ArgumentException||ex is UnauthorizedAccessException)
            {Debug.LogWarning("Локальная модель камеры не загружена; используется стандартный ведущий.");}
            if(data==null)
            {
                var asset=Resources.Load<TextAsset>("StudioAvatar/Presenter");
                if(!asset)return null;
                try{data=StudioActorData.Parse(asset.bytes);}
                catch(InvalidDataException){Debug.LogWarning("Встроенная модель камеры повреждена; используется стандартный ведущий.");}
                catch(EndOfStreamException){Debug.LogWarning("Встроенная модель камеры повреждена; используется стандартный ведущий.");}
            }
            cached=data;return data;
        }
        public static StudioActor Create(Transform parent,Material template)
        {
            if(!parent||!template)return null;var data=ReadInstalledData();
            if(data!=null)
            {
                try{return CreateVisual(parent,template,data);}
                catch(InvalidDataException)
                {
                    // Even a bounded JPEG can fail the native decoder. No invalid personal material may prevent gameplay.
                    cached=null;Debug.LogWarning("Текстура локальной модели повреждена; используется стандартный ведущий.");
                }
            }
            return CreateVisual(parent,template,null);
        }
        static StudioActor CreateVisual(Transform parent,Material template,StudioActorData data)
        {
            var go=new GameObject("Ведущий виртуальной студии");go.SetActive(false);go.transform.SetParent(parent,false);
            var actor=go.AddComponent<StudioActor>();
            try{if(data!=null)actor.Build(data,template);else{actor.original=go.AddComponent<OriginalStudioHost>();actor.original.Assemble();actor.Subject=actor.original.Subject;}go.SetActive(true);return actor;}
            catch{actor.DisposeVisuals();Destroy(go);throw;}
        }
        void Build(StudioActorData data,Material template)
        {
            gameObject.layer=PortraitLayer;
            var bones=new Transform[data.Bones.Length];var bind=new Matrix4x4[bones.Length];
            for(int i=0;i<bones.Length;i++)
            {
                var d=data.Bones[i];var b=new GameObject(d.Name).transform;b.gameObject.layer=PortraitLayer;
                b.SetParent(d.Parent<0?transform:bones[d.Parent],false);
                b.localPosition=Vec(d.Pos)-(d.Parent<0?Vector3.zero:Vec(data.Bones[d.Parent].Pos));
                bones[i]=b;joints.Add(d.Name,b);bind[i]=b.worldToLocalMatrix*transform.localToWorldMatrix;
            }
            foreach(var part in data.Parts)
            {
                var go=new GameObject("Одежда и тело");go.layer=PortraitLayer;go.transform.SetParent(transform,false);
                int n=part.VertexCount;var pos=new Vector3[n];var nor=new Vector3[n];var uv=new Vector2[n];var weights=new BoneWeight[n];
                using var r=new BinaryReader(new MemoryStream(part.Vertices,false));
                for(int i=0;i<n;i++)
                {
                    pos[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    nor[i]=new Vector3(r.ReadInt16(),r.ReadInt16(),r.ReadInt16()).normalized;
                    uv[i]=new Vector2(r.ReadUInt16()/65535f,r.ReadUInt16()/65535f);
                    weights[i]=new BoneWeight{boneIndex0=r.ReadByte(),boneIndex1=r.ReadByte(),boneIndex2=r.ReadByte(),boneIndex3=r.ReadByte(),
                        weight0=r.ReadByte()/255f,weight1=r.ReadByte()/255f,weight2=r.ReadByte()/255f,weight3=r.ReadByte()/255f};
                }
                int[] ix=new int[part.IndexCount];for(int i=0;i<ix.Length;i++)ix[i]=part.Triangles[i*2]|part.Triangles[i*2+1]<<8;
                var mesh=new Mesh{name="Studio presenter body"};owned.Add(mesh);mesh.vertices=pos;mesh.normals=nor;mesh.uv=uv;mesh.triangles=ix;mesh.boneWeights=weights;mesh.bindposes=bind;mesh.RecalculateBounds();
                var mat=new Material(template.shader){name="Studio fabric and skin"};owned.Add(mat);
                StudioSurfaceMaterial.Apply(part,mat,mesh,owned.Add,.25f);
                var sr=go.AddComponent<SkinnedMeshRenderer>();sr.sharedMesh=mesh;sr.sharedMaterial=mat;sr.bones=bones;sr.rootBone=Joint("Hips");
                sr.localBounds=new Bounds(Vector3.up*.80f,new Vector3(2f,2.3f,2.2f));sr.updateWhenOffscreen=false;sr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var hips=Joint("Hips");hips.localPosition=new Vector3(0,.585f,-.742f);
            SeatLeg("Left",-1);SeatLeg("Right",1);
            SeatArm("Left",new Vector3(-.160f,.775f,-.208f));SeatArm("Right",new Vector3(.261f,.779f,-.188f));
            var head=Joint("Head");Subject=new GameObject("StudioEyeLine").transform;Subject.SetParent(head,false);Subject.gameObject.layer=PortraitLayer;
            // Head joints are near the base of the skull; this targets the eyes instead of the hair.
            Subject.localPosition=new Vector3(0,.095f,.055f);
        }
        void SeatLeg(string side,float sign)
        {
            var thigh=Joint(side+"UpLeg");var shin=Joint(side+"Leg");var foot=Joint(side+"Foot");var toe=Joint(side+"ToeBase");
            if(!thigh||!shin||!foot)return;
            Aim(thigh,shin,transform.TransformDirection(new Vector3(sign*.09f,-.17f,1f)));
            Aim(shin,foot,transform.TransformDirection(new Vector3(sign*.03f,-1f,-.09f)));
            if(toe)Aim(foot,toe,transform.TransformDirection(new Vector3(sign*.10f,-.18f,1f)));
        }
        void SeatArm(string side,Vector3 handPoint)
        {
            var arm=Joint(side+"Arm");var elbow=Joint(side+"ForeArm");var hand=Joint(side+"Hand");if(!arm||!elbow||!hand)return;
            var origin=arm.position;var goal=transform.TransformPoint(handPoint);var direction=(goal-origin).normalized;
            float a=Vector3.Distance(origin,elbow.position),b=Vector3.Distance(elbow.position,hand.position);
            float l=Mathf.Clamp(Vector3.Distance(origin,goal),Mathf.Abs(a-b)+.001f,a+b-.001f);
            float x=(a*a-b*b+l*l)/(2*l);float y=Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            var back=transform.TransformDirection(new Vector3(side=="Left"?-.30f:.30f,-1f,-.4f));
            var bend=Vector3.ProjectOnPlane(back,direction).normalized;
            var targetElbow=origin+direction*x+bend*y;
            Aim(arm,elbow,targetElbow-origin);Aim(elbow,hand,origin+direction*l-elbow.position);
        }
        static void Aim(Transform bone,Transform child,Vector3 target)
        {
            var current=child.position-bone.position;
            if(current.sqrMagnitude>1e-8f&&target.sqrMagnitude>1e-8f)bone.rotation=Quaternion.FromToRotation(current,target)*bone.rotation;
        }
        public void Animate(float dt,bool live)
        {
            if(dt<=0)return;if(original){original.Animate(dt,live);return;}clock+=Mathf.Min(dt,.1f);
            var neck=Joint("Neck");if(neck)neck.localRotation=Quaternion.Euler(2f+Mathf.Sin(clock*.90f)*.65f,Mathf.Sin(clock*.43f)*(live?8f:3f),0);
            var head=Joint("Head");if(head)head.localRotation=Quaternion.Euler(Mathf.Sin(clock*.73f)*1.2f,Mathf.Sin(clock*.28f)*2f,0);
        }
        void DisposeVisuals(){foreach(var o in owned)if(o)Destroy(o);owned.Clear();}
        void OnDestroy()=>DisposeVisuals();
    }
}
