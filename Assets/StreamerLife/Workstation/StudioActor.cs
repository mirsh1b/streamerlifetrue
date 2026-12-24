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
        float clock,seatPitch;OriginalStudioHost original;
        Transform Joint(string name)=>joints.TryGetValue(name,out var t)?t:null;
        static Vector3 Vec(float[] f)=>new Vector3(f[0],f[1],f[2]);
        static Vector3 Vec(System.Numerics.Vector3 v)=>new Vector3(v.X,v.Y,v.Z);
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
                catch(Exception ex) when(ex is InvalidDataException||ex is IOException||ex is ArgumentException)
                {Debug.LogWarning("Модель студии повреждена; используется стандартный ведущий.");}
            }
            cached=data;return data;
        }
        public static StudioActor Create(Transform parent,Material template)
        {
            if(!parent||!template)return null;var data=ReadInstalledData();
            StudioActor Allocate(){
                var go=new GameObject("Ведущий виртуальной студии");go.SetActive(false);go.transform.SetParent(parent,false);return go.AddComponent<StudioActor>();}
            var actor=Allocate();
            try{
                if(data!=null){
                    try{actor.Build(data,template);actor.gameObject.SetActive(true);return actor;}
                    catch(InvalidDataException){cached=null;Destroy(actor.gameObject);actor=Allocate();Debug.LogWarning("Текстура персонажа не читается. Показан стандартный ведущий.");}
                }
                actor.original=actor.gameObject.AddComponent<OriginalStudioHost>();actor.original.Assemble();actor.Subject=actor.original.Subject;
                actor.gameObject.SetActive(true);return actor;
            }
            catch{Destroy(actor.gameObject);throw;}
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
            var support=new StudioChairSupport(data.Bones[Array.FindIndex(data.Bones,b=>b.Name.Equals("Hips",StringComparison.OrdinalIgnoreCase))].Pos[1]);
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
                        weight0=r.ReadByte()/255f,weight1=r.ReadByte()/255f,weight2=r.ReadByte()/255f,weight3=r.ReadByte()/255f};support.Add(pos[i],weights[i]);
                }
                int[] ix=new int[part.IndexCount];for(int i=0;i<ix.Length;i++)ix[i]=part.Triangles[i*2]|part.Triangles[i*2+1]<<8;
                var mesh=new Mesh{name="Studio presenter body"};owned.Add(mesh);mesh.vertices=pos;mesh.normals=nor;mesh.uv=uv;mesh.triangles=ix;mesh.boneWeights=weights;mesh.bindposes=bind;mesh.RecalculateBounds();
                var tex=new Texture2D(2,2,TextureFormat.RGB24,true,false);owned.Add(tex);if(!ImageConversion.LoadImage(tex,part.Jpeg,true))throw new InvalidDataException("Invalid studio texture.");
                tex.anisoLevel=2;var mat=new Material(template.shader){name="Studio fabric and skin"};owned.Add(mat);
                mat.SetColor("_BaseColor",Color.white);mat.SetTexture("_BaseColorMap",tex);mat.SetFloat("_Metallic",0);mat.SetFloat("_Smoothness",.25f);
                HDMaterial.ValidateMaterial(mat);
                var sr=go.AddComponent<SkinnedMeshRenderer>();sr.sharedMesh=mesh;sr.sharedMaterial=mat;sr.bones=bones;sr.rootBone=Joint("Hips");
                sr.quality=SkinQuality.Bone4;sr.localBounds=new Bounds(Vector3.up*.80f,new Vector3(2f,2.3f,2.2f));sr.updateWhenOffscreen=false;sr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var hips=Joint("Hips");var neck=Joint("Neck");
            float pelvisY=StudioDeskFit.SeatY,la=StudioDeskFit.GroundAnkleY(data,false),ra=StudioDeskFit.GroundAnkleY(data,true);
            StudioDeskFit fit=null;
            for(int pass=0;pass<4;pass++){
                fit=StudioDeskFit.Solve(data,pelvisY);seatPitch=fit.Pitch;
                hips.localPosition=new Vector3(0,pelvisY,StudioDeskFit.SeatZ+fit.Slide);
                if(fit.Spine!=null)Joint(fit.Spine).localRotation=Quaternion.AngleAxis(seatPitch,Vector3.right);
                if(neck)neck.localRotation=Quaternion.Euler(-.85f*seatPitch,0,0);
                SeatLeg("Left",-1,la);SeatLeg("Right",1,ra);
                if(pass==3||!support.TrySurface(transform,bones,bind,out float y)||Mathf.Abs(.490f-y)<.0025f)break;
                pelvisY=Mathf.Clamp(pelvisY+Mathf.Clamp(.490f-y,-.13f,.13f),.49f,.82f);
            }
            SeatArm("Left",Vec(fit.Left),data.HandFrame(false));SeatArm("Right",Vec(fit.Right),data.HandFrame(true));
            var head=Joint("Head");Subject=new GameObject("StudioEyeLine").transform;Subject.SetParent(head,false);Subject.gameObject.layer=PortraitLayer;
            // Head joints are near the base of the skull; this targets the eyes instead of the hair.
            Subject.localPosition=new Vector3(0,.095f,.055f);
        }
        void SeatLeg(string side,float sign,float ankleY)
        {
            var thigh=Joint(side+"UpLeg");var shin=Joint(side+"Leg");var foot=Joint(side+"Foot");
            if(!thigh||!shin||!foot)return;
            // Reset before each fitting pass. The knee points forward; keep the source shoe's
            // original sole parallel to the floor instead of aiming the toe joint at a guessed pitch.
            thigh.localRotation=shin.localRotation=foot.localRotation=Quaternion.identity;
            Bend(thigh,shin,foot,transform.TransformPoint(new Vector3(sign*.148f,ankleY,-.365f)),
                transform.TransformDirection(new Vector3(sign*.15f,0,1)));
            foot.rotation=transform.rotation*Quaternion.Euler(0,sign*5f,0);
        }
        static void Bend(Transform start,Transform middle,Transform end,Vector3 goal,Vector3 hint)
        {
            var origin=start.position;var direction=(goal-origin).normalized;
            float a=Vector3.Distance(origin,middle.position),b=Vector3.Distance(middle.position,end.position);
            if(a<.002f||b<.002f||direction.sqrMagnitude<.01f)return;
            float l=Mathf.Clamp(Vector3.Distance(origin,goal),Mathf.Abs(a-b)+.001f,a+b-.001f);
            float x=(a*a-b*b+l*l)/(2*l);float y=Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            var bend=Vector3.ProjectOnPlane(hint,direction).normalized;
            var target=origin+direction*x+bend*y;
            Aim(start,middle,target-origin);Aim(middle,end,origin+direction*l-middle.position);
        }
        void SeatArm(string side,Vector3 handPoint,StudioHandFrame palm)
        {
            var arm=Joint(side+"Arm");var elbow=Joint(side+"ForeArm");var hand=Joint(side+"Hand");if(!arm||!elbow||!hand)return;
            Bend(arm,elbow,hand,transform.TransformPoint(handPoint),transform.TransformDirection(new Vector3(side=="Left"?-.30f:.30f,-1f,-.4f)));
            if(palm!=null){
                // Anatomical forward means fingers, not the forearm. Keep the dorsal side upwards
                // even when the source arm was vertical, then lower fingertips slightly onto the keys.
                var rest=Quaternion.LookRotation(Vec(palm.Axis),Vec(palm.Back));
                var reach=Quaternion.LookRotation(new Vector3(side=="Left"?.025f:.075f,-.07f,1f),Vector3.up);
                hand.rotation=transform.rotation*reach*Quaternion.Inverse(rest);
            }
        }
        static void Aim(Transform bone,Transform child,Vector3 target)
        {
            var current=child.position-bone.position;
            if(current.sqrMagnitude>1e-8f&&target.sqrMagnitude>1e-8f)bone.rotation=Quaternion.FromToRotation(current,target)*bone.rotation;
        }
        public void Animate(float dt,bool live)
        {
            if(dt<=0)return;if(original){original.Animate(dt,live);return;}clock+=Mathf.Min(dt,.1f);
            var neck=Joint("Neck");if(neck)neck.localRotation=Quaternion.Euler(-.85f*seatPitch+2f+Mathf.Sin(clock*.90f)*.65f,Mathf.Sin(clock*.43f)*(live?8f:3f),0);
            var head=Joint("Head");if(head)head.localRotation=Quaternion.Euler(Mathf.Sin(clock*.73f)*1.2f,Mathf.Sin(clock*.28f)*2f,0);
        }
        void OnDestroy(){foreach(var o in owned)if(o)Destroy(o);owned.Clear();}
    }
}
