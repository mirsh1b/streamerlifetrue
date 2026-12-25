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
        float seatPitch;OriginalStudioHost original;
        readonly StudioPerformerMotion motion=new StudioPerformerMotion();
        Transform[] poseSpines=Array.Empty<Transform>();float[] spineBase=Array.Empty<float>();Transform poseNeck,poseHead,gazeEye;Vector3 leftRest,rightRest;
        StudioHandFrame leftPalm,rightPalm;
        readonly FingerChain[,] fingers=new FingerChain[2,5];
        sealed class FingerChain
        {
            readonly Transform[] bones;readonly Vector3[] flex;
            float lastCurl=-1,lastLift=-1;
            internal FingerChain(Transform[] bones,Vector3 back)
            {
                this.bones=bones;flex=new Vector3[bones.Length];
                for(int i=0;i<bones.Length;i++)
                {
                    var direction=(i+1<bones.Length?bones[i+1].localPosition:bones[i].localPosition).normalized;
                    flex[i]=Vector3.Cross(direction,-back).normalized;
                }
            }
            internal void Pose(float curl,float lift)
            {
                if(Mathf.Abs(lastCurl-curl)<.002f&&Mathf.Abs(lastLift-lift)<.002f)return;
                lastCurl=curl;lastLift=lift;
                // A relaxed arc of true phalanges supports the knuckles. A real edit lifts
                // just that finger and lets it return, rather than splaying a hand flat.
                for(int i=0;i<bones.Length;i++)if(flex[i].sqrMagnitude>.5f)
                    bones[i].localRotation=Quaternion.AngleAxis((i==0?7:i==1?10:5)*curl-(i==0?7: i==1?6:3)*lift,flex[i]);
            }
        }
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
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        static bool cachedLocal;
#endif
        internal static StudioActorData ReadInstalledData()
        {
            if(dataChecked)return cached;
            dataChecked=true;StudioActorData data=null;
            // One fixed private file; no directory scan, OS device, cloud account or network.
            try{var path=StudioAvatarPath.ForNormalPlay(Environment.GetCommandLineArgs(),Application.dataPath);
                if(path!=null&&File.Exists(path)){
                    data=StudioActorData.Parse(LoadLocal(path));
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
                    cachedLocal=data!=null;
#endif
                }}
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
            if(data!=null)
            {
                try{
                    var instance=CreateVisual(parent,template,data);
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
                    // Normal Development start only. A privacy-safe proof after actual
                    // mesh/skin/material creation, not just a successful file parse.
                    // Never log filename, person, transforms, textures, data or paths.
                    if(cachedLocal&&instance&&instance.Subject&&instance.GetComponentInChildren<SkinnedMeshRenderer>(true))
                        Debug.Log("STL_OPTIONAL_STUDIOACTOR_READY "+Application.version);
#endif
                    return instance;
                }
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
            try{if(data!=null)actor.Build(data,template);else{actor.original=go.AddComponent<OriginalStudioHost>();actor.original.Assemble();actor.Subject=actor.original.Subject;actor.gazeEye=actor.original.GazeEye;}go.SetActive(true);return actor;}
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
                var mat=new Material(template.shader){name="Studio fabric and skin"};owned.Add(mat);
                StudioSurfaceMaterial.Apply(part,mat,mesh,owned.Add,.25f);
                var sr=go.AddComponent<SkinnedMeshRenderer>();sr.sharedMesh=mesh;sr.sharedMaterial=mat;sr.bones=bones;sr.rootBone=Joint("Hips");
                sr.quality=SkinQuality.Bone4;sr.localBounds=new Bounds(Vector3.up*.80f,new Vector3(2f,2.3f,2.2f));sr.updateWhenOffscreen=false;sr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            var hips=Joint("Hips");var neck=Joint("Neck");
            float pelvisY=StudioDeskFit.SeatY,la=StudioDeskFit.GroundAnkleY(data,false),ra=StudioDeskFit.GroundAnkleY(data,true);
            StudioDeskFit fit=null;
            for(int pass=0;pass<4;pass++){
                fit=StudioDeskFit.Solve(data,pelvisY);seatPitch=fit.Pitch;
                hips.localPosition=new Vector3(0,pelvisY,StudioDeskFit.SeatZ+fit.Slide);
                hips.localRotation=Quaternion.Euler(StudioDeskFit.PelvisTilt,0,0);
                for(int i=0;i<fit.SpineChain.Length;i++)Joint(fit.SpineChain[i]).localRotation=Quaternion.Euler(fit.SpineAngles[i],0,0);
                if(neck)neck.localRotation=Quaternion.Euler(-.70f*seatPitch,0,0);
                RelaxShoulders();
                SeatLeg("Left",-1,la);SeatLeg("Right",1,ra);
                if(pass==3||!support.TrySurface(transform,bones,bind,out float y)||Mathf.Abs(.490f-y)<.0025f)break;
                pelvisY=Mathf.Clamp(pelvisY+Mathf.Clamp(.490f-y,-.13f,.13f),.49f,.82f);
            }
            poseSpines=Array.ConvertAll(fit.SpineChain,Joint);spineBase=fit.SpineAngles;
            poseNeck=neck;poseHead=Joint("Head");
            leftRest=Vec(fit.Left);rightRest=Vec(fit.Right);leftPalm=data.HandFrame(false);rightPalm=data.HandFrame(true);
            SeatArm("Left",leftRest,leftPalm);SeatArm("Right",rightRest,rightPalm);
            BindFingers(0,"Left",leftPalm);BindFingers(1,"Right",rightPalm);
            for(int side=0;side<2;side++)for(int finger=0;finger<5;finger++)
                fingers[side,finger]?.Pose(side==0?.75f:1.20f,0);
            gazeEye=new GameObject("Анатомическая ось взгляда").transform;gazeEye.SetParent(poseHead,false);gazeEye.gameObject.layer=PortraitLayer;
            gazeEye.localPosition=new Vector3(0,.095f,.055f);
            Subject=new GameObject("StudioEyeLine").transform;Subject.SetParent(transform,false);Subject.gameObject.layer=PortraitLayer;
            // Mount a constant optical framing point from the neutral seated eye-line.
            // A cheap webcam does not magically chase every natural movement of the skull.
            Subject.localPosition=transform.InverseTransformPoint(gazeEye.position)-Vector3.up*.100f;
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
        void SeatArm(string side,Vector3 handPoint,StudioHandFrame palm,float pitch=4f,float yaw=float.NaN,float roll=0)
        {
            var arm=Joint(side+"Arm");var elbow=Joint(side+"ForeArm");var hand=Joint(side+"Hand");if(!arm||!elbow||!hand)return;
            // Always solve from the rig's own rest lengths. A previous gesture must not
            // accumulate numerical twist in the forearm as the player types or turns.
            arm.localRotation=elbow.localRotation=Quaternion.identity;
            Bend(arm,elbow,hand,transform.TransformPoint(handPoint),transform.TransformDirection(new Vector3(side=="Left"?-.24f:.24f,-.72f,-.85f)));
            if(palm!=null){
                // Anatomical forward means fingers, not the forearm. Keep the dorsal side upwards
                // even when the source arm was vertical, then lower fingertips slightly onto the keys.
                var rest=Quaternion.LookRotation(Vec(palm.Axis),Vec(palm.Back));
                var reach=Quaternion.Euler(pitch,float.IsNaN(yaw)?(side=="Left"?1.43f:4.29f):yaw,roll);
                hand.rotation=transform.rotation*reach*Quaternion.Inverse(rest);
            }
        }
        static void Aim(Transform bone,Transform child,Vector3 target)
        {
            var current=child.position-bone.position;
            if(current.sqrMagnitude>1e-8f&&target.sqrMagnitude>1e-8f)bone.rotation=Quaternion.FromToRotation(current,target)*bone.rotation;
        }
        void BindFingers(int side,string prefix,StudioHandFrame palm)
        {
            if(palm==null)return;var labels=new[]{"Index","Middle","Ring","Pinky","Thumb"};
            for(int i=0;i<labels.Length;i++)
            {
                var chain=new Transform[3];
                for(int j=0;j<3;j++)chain[j]=Joint(prefix+"Hand"+labels[i]+(j+1));
                if(chain[0]&&chain[1]&&chain[2]&&chain[1].parent==chain[0]&&chain[2].parent==chain[1])
                    fingers[side,i]=new FingerChain(chain,Vec(palm.Back));
            }
        }
        internal void ResetMotion()=>motion.Reset();
        public void Animate(float dt,bool live)=>Animate(dt,new StudioMotionInput{Live=live});
        void RelaxShoulders()
        {
            Transform left=Joint("LeftShoulder"),right=Joint("RightShoulder");
            if(left)left.localRotation=Quaternion.Euler(0,5,5);
            if(right)right.localRotation=Quaternion.Euler(0,-5,-5);
        }
        void ShapeSpine(StudioMotionFrame f,float twist)
        {
            int n=poseSpines.Length;
            for(int i=0;i<n;i++)if(poseSpines[i])
            {
                float weight=n==1?1:(i==n-1?.68f:i==n-2?.32f:0);
                poseSpines[i].localRotation=Quaternion.Euler(spineBase[i]+f.SpinePitch/n,twist*weight,f.SpineRoll/n);
            }
            RelaxShoulders();
        }
        float Reach(string side,Vector3 wrist)
        {
            var arm=Joint(side+"Arm");var e=Joint(side+"ForeArm");var h=Joint(side+"Hand");
            if(!arm||!e||!h)return 0;
            return Vector3.Distance(arm.position,transform.TransformPoint(wrist))/
                Mathf.Max(.001f,e.localPosition.magnitude+h.localPosition.magnitude);
        }
        internal void Animate(float dt,StudioMotionInput input)
        {
            if(dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
            if(input.HasTarget&&gazeEye)
            {
                // The virtual player's eye and this rig are not at the same height or depth.
                // Aim from the actual moving anatomical eye to the selected physical glass.
                var delta=new Vector3(input.TargetX,input.TargetY,input.TargetZ)-transform.InverseTransformPoint(gazeEye.position);
                if(delta.sqrMagnitude>.0025f){
                    input.LookYaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
                    input.LookPitch=-Mathf.Atan2(delta.y,new Vector2(delta.x,delta.z).magnitude)*Mathf.Rad2Deg;
                }
            }
            var f=motion.Step(dt,input);
            if(original){original.ApplyPose(dt,f,input.Reduced);return;}
            float t=f.Typing,arc=.026f*Mathf.Sin(Mathf.PI*t),g=f.Gesture;
            var l=leftRest+Vector3.up*(f.RightFinger?0:.0018f*f.KeyLift);
            float curlKeyboard=leftPalm!=null&&fingers[0,0]!=null?.75f:0;
            bool rightDigits=fingers[1,0]!=null;
            var r=new Vector3(Mathf.Lerp(rightRest.x,.035f,t)-.080f*g,
                rightRest.y-(rightDigits?.019f:.011f)*t+arc+.172f*g+(f.RightFinger?.0018f*f.KeyLift:0),
                rightRest.z-.045f*t-.105f*g);
            float bodyYaw=f.SpineYaw;
            for(int i=0;i<3;i++){
                ShapeSpine(f,bodyYaw);
                if(Mathf.Max(Reach("Left",l),Reach("Right",r))<=.984f||i==2)break;
                bodyYaw*=.5f;
            }
            // The chest follows with modest yaw, the neck shares the turn, then the skull
            // aims in world-relative actor coordinates. A pre-lean is never counted twice.
            if(poseNeck)poseNeck.localRotation=Quaternion.Euler(-.70f*seatPitch+.38f*f.HeadPitch, f.NeckYaw,0);
            if(poseHead)
            {
                var aim=transform.rotation*Quaternion.Euler(f.HeadPitch,f.GazeYaw,f.HeadRoll);
                var desired=Quaternion.Inverse(poseHead.parent.rotation)*aim;
                poseHead.localRotation=Quaternion.RotateTowards(Quaternion.identity,desired,43f);
            }
            SeatArm("Left",l,leftPalm,3f,1.5f,-2f);
            SeatArm("Right",r,rightPalm,Mathf.Lerp(6,3,t)-32*g,Mathf.Lerp(6f,-1.2f,t)-7*g,Mathf.Lerp(5,1,t)+6*g);
            for(int side=0;side<2;side++)for(int finger=0;finger<5;finger++)
            {
                float c=side==0?curlKeyboard:Mathf.Lerp(1.35f+.12f*finger,.75f,t);
                if(finger==4)c*=.55f;
                if(side==1)c=Mathf.Lerp(c,.45f,g);
                fingers[side,finger]?.Pose(c,f.Finger==finger&&f.RightFinger==(side==1)?f.KeyLift:0);
            }
        }
        void DisposeVisuals(){foreach(var o in owned)if(o)Destroy(o);owned.Clear();}
        void OnDestroy()=>DisposeVisuals();
    }
}
