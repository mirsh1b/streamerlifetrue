using UnityEngine;

namespace StreamerLifeTrue
{
    // Original public performer. Imported, separately authorized skin data may still replace it.
    // The original body uses real articulated contact pivots, not a camera-facing prop.
    internal sealed class OriginalStudioHost : MonoBehaviour
    {
        Transform hips,spine,neck,head;float elapsed;WorkstationRig rig;
        NeutralPortraitSculpt.Eye[] eyes;
        Arm left,right;
        public Transform Subject {get;private set;}
        internal Transform GazeEye {get;private set;}
        static readonly Vector3 HipAt=new Vector3(0,.585f,-.742f);
        static readonly Vector3 NeckAt=new Vector3(0,1.085f,-.722f);
        static readonly Vector3 HeadAt=new Vector3(0,1.175f,-.714f);
        static readonly Vector3 LeftRest=new Vector3(-.150f,.799f,-.208f),RightRest=new Vector3(.299f,.799f,-.188f);
        static Transform Point(Transform parent,string label,Vector3 p)
        {var t=new GameObject(label).transform;t.SetParent(parent,false);t.localPosition=p;return t;}
        static Color C(float r,float g,float b)=>new Color(r,g,b);
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        internal void Assemble()
        {
            rig=GetComponentInParent<WorkstationRig>();
            var b=gameObject.AddComponent<SmallPropMesh>();
            var skin=b.Surface("Тон кожи",C(.724f,.526f,.425f),0,.32f);
            var facial=b.Surface("Кожа лица • исходные пигменты",Color.white,0,.33f);
            var warm=b.Surface("Тёплые оттенки кожи",C(.58f,.37f,.31f),0,.30f);
            var textile=b.Surface("Плотный серо-синий хлопок",C(.25f,.285f,.31f),0,.23f);
            var seam=b.Surface("Трикотаж швов и манжет",C(.195f,.216f,.24f),0,.18f);
            var trousers=b.Surface("Потёртая тёмная джинса",C(.27f,.28f,.30f),0,.22f);
            var shoe=b.Surface("Тёмная обувь",C(.19f,.18f,.175f),0,.32f);
            var sole=b.Surface("Матовая резиновая подошва",C(.30f,.28f,.255f),0,.15f);
            var hair=b.Surface("Каштановые волосы",C(.235f,.168f,.123f),0,.37f);
            var brow=b.Surface("Короткие брови",C(.26f,.19f,.14f),0,.33f);
            var sclera=b.Surface("Естественный цвет белка",C(.74f,.715f,.665f),0,.46f);
            var iris=b.Surface("Каряя радужка",C(.29f,.24f,.17f),0,.45f);
            var rim=b.Surface("Внешнее кольцо радужки",C(.17f,.145f,.12f),0,.44f);
            var pupil=b.Surface("Зрачок",C(.085f,.075f,.065f),0,.48f);

            hips=Point(transform,"Hips",HipAt);
            var lower=Point(hips,"Ноги и опора кресла",Vector3.zero);
            // Pelvis support meets the actual 0.492m chair cushion (2mm fabric compression).
            b.Form(lower,"Посадка на подушке",trousers,new[]{V(0,.490f,-.747f)-HipAt,V(0,.505f,-.745f)-HipAt,
                V(0,.546f,-.735f)-HipAt,V(0,.586f,-.741f)-HipAt,V(0,.617f,-.741f)-HipAt},
                new[]{.083f,.135f,.153f,.149f,.115f},new[]{.064f,.102f,.120f,.112f,.089f},36,.94f);
            foreach(int side in new[]{-1,1}){
                // Femur surface clears the measured cushion instead of sinking through it.
                var thigh=V(side*.103f,.585f,-.731f)-HipAt;
                var knee=V(side*.112f,.548f,-.337f)-HipAt;
                var ankle=V(side*.119f,.091f,-.360f)-HipAt;
                Segment(b,lower,trousers,thigh,knee,.094f,.072f);
                Segment(b,lower,trousers,knee,ankle,.074f,.047f);
                b.Oval(lower,"Матовая обувь",shoe,ankle+V(0,-.024f,.053f),V(.051f,.048f,.119f),22);
                b.Oval(lower,"Резиновая подошва",sole,ankle+V(0,-.066f,.053f),V(.051f,.015f,.121f),22);
                Point(hips,side<0?"LeftFoot":"RightFoot",ankle+V(0,-.081f,.053f));
            }
            b.MergeChildren(lower);
            spine=Point(hips,"Spine",Vector3.zero);
            var shirt=Point(spine,"Корпус толстовки",Vector3.zero);
            Vector3[] shape={V(0,.536f,-.742f),V(0,.587f,-.742f),V(0,.669f,-.738f),V(0,.758f,-.731f),
                V(0,.858f,-.725f),V(0,.929f,-.725f),V(0,.979f,-.729f),V(0,1.015f,-.725f),V(0,1.044f,-.722f),V(0,1.063f,-.720f)};
            for(int i=0;i<shape.Length;i++)shape[i]-=HipAt;
            b.Form(shirt,"Плавно сформированный корпус",textile,shape,
                new[]{.143f,.155f,.158f,.161f,.173f,.187f,.207f,.183f,.105f,.066f},
                new[]{.112f,.118f,.123f,.121f,.111f,.110f,.099f,.081f,.068f,.058f},48,.94f);
            b.Form(shirt,"Воротник",seam,new[]{V(0,1.028f,-.722f)-HipAt,V(0,1.049f,-.721f)-HipAt,
                V(0,1.061f,-.720f)-HipAt},new[]{.081f,.073f,.060f},new[]{.068f,.065f,.053f},32);
            // Two shallow garment folds/shoulder drapes: no disconnected tube at the armpit.
            foreach(int side in new[]{-1,1}){
                b.Oval(shirt,"Мягкое плечо",textile,V(.164f*side,.975f,-.730f)-HipAt,V(.067f,.073f,.084f),24);
            }
            b.MergeChildren(shirt);
            neck=Point(spine,"Neck",NeckAt-HipAt);
            b.Form(neck,"Шейный переход",skin,new[]{V(0,-.040f,-.004f),V(0,-.012f,-.001f),V(0,.025f,.004f),V(0,.054f,.008f)},
                new[]{.057f,.051f,.044f,.043f},new[]{.054f,.047f,.041f,.041f},32);
            head=Point(neck,"Head",HeadAt-NeckAt);
            var face=Point(head,"Лицо и волосы",Vector3.zero);
            NeutralPortraitSculpt.Build(b,face,facial,hair,brow,warm,skin);
            b.MergeChildren(face);
            eyes=new[]{NeutralPortraitSculpt.CreateEye(b,head,-1,sclera,iris,rim,pupil,skin),
                       NeutralPortraitSculpt.CreateEye(b,head,1,sclera,iris,rim,pupil,skin)};
            GazeEye=Point(head,"Анатомическая ось взгляда",V(0,.021f,.075f));
            Point(head,"StudioCrown",V(0,.1355f,-.009f));
            // Fixed calibrated optical midpoint, not attached to the turning anatomy.
            Subject=Point(transform,"Нейтральная рамка камеры",HeadAt+V(0,-.078f,.074f));

            left=Arm.Build(b,spine,transform,0,V(-.166f,.976f,-.731f),V(-.233f,.765f,-.500f),LeftRest,textile,seam,skin);
            right=Arm.Build(b,spine,transform,1,V(.166f,.976f,-.731f),V(.233f,.765f,-.500f),RightRest,textile,seam,skin);
            ApplyPose(0,new StudioMotionFrame(),true);
            foreach(var tr in GetComponentsInChildren<Transform>(true))tr.gameObject.layer=StudioActor.PortraitLayer;
        }
        static void Segment(SmallPropMesh b,Transform parent,Material mat,Vector3 a,Vector3 z,float ra,float rz)
        {
            var delta=z-a;float l=delta.magnitude;
            var part=b.Form(parent,"Одежда по объёму конечности",mat,new[]{Vector3.up*(-.012f),Vector3.up*l*.14f,Vector3.up*l*.58f,
                Vector3.up*l*.84f,Vector3.up*(l+.010f)},new[]{ra*.85f,ra,Mathf.Lerp(ra,rz,.42f),rz*1.07f,rz*.85f},
                new[]{ra*.90f,ra*.98f,Mathf.Lerp(ra,rz,.42f)*.91f,rz*1.01f,rz*.9f},24);
            part.transform.localPosition=a;part.transform.localRotation=Quaternion.FromToRotation(Vector3.up,delta/l);
        }
        sealed class Arm
        {
            Transform root,upper,fore,hand;
            Transform[] digits;
            float a,b;Vector3 neutralElbow;
            internal static Arm Build(SmallPropMesh mesh,Transform spine,Transform root,int side,Vector3 shoulder,Vector3 elbow,Vector3 wrist,
                Material cloth,Material cuff,Material skin)
            {
                string name=side==0?"Left":"Right";
                var arm=new Arm{root=root,a=Vector3.Distance(shoulder,elbow),b=Vector3.Distance(elbow,wrist),neutralElbow=elbow};
                arm.upper=Point(spine,name+"Arm",shoulder-HipAt);
                Segment(mesh,arm.upper,cloth,Vector3.zero,Vector3.up*arm.a,.064f,.050f);
                mesh.Oval(arm.upper,"Плотный верх рукава",cloth,Vector3.zero,V(.055f,.064f,.060f),22);
                arm.fore=Point(arm.upper,name+"ForeArm",Vector3.up*arm.a);
                mesh.Oval(arm.fore,"Складка сгиба локтя",cloth,Vector3.zero,V(.052f,.061f,.050f),22);
                Segment(mesh,arm.fore,cloth,Vector3.zero,Vector3.up*arm.b,.051f,.037f);
                mesh.Form(arm.fore,"Манжета",cuff,new[]{Vector3.up*(arm.b-.045f),Vector3.up*(arm.b-.016f),Vector3.up*(arm.b+.001f)},
                    new[]{.038f,.036f,.033f},new[]{.037f,.035f,.032f},24);
                arm.hand=Point(arm.fore,name+"Hand",Vector3.up*arm.b);
                var palm=Point(arm.hand,"Ладонь",Vector3.zero);
                mesh.Oval(palm,"Объём тыльной кисти",skin,V(0,.001f,.028f),V(.039f,.015f,.045f),24);
                mesh.Oval(palm,"Большой палец",skin,V(side==0?.037f:-.037f,-.004f,.035f),V(.014f,.013f,.025f),18);
                mesh.MergeChildren(palm);
                arm.digits=new Transform[4];
                float[] lengths={.046f,.053f,.051f,.039f};
                for(int i=0;i<4;i++){
                    float x=(i-1.5f)*.0182f;float length=lengths[side==0?3-i:i];
                    var digit=Point(arm.hand,"Фаланги "+i,V(x,.002f,.054f-.10f*Mathf.Abs(x)));
                    arm.digits[i]=digit;
                    float width=.0087f-(i==0||i==3?.0012f:0);
                    mesh.Oval(digit,"Проксимальная",skin,V(0,0,length*.24f),V(width,.0082f,length*.26f),18);
                    mesh.Oval(digit,"Средняя",skin,V(0,-.004f,length*.60f),V(width*.88f,.0075f,length*.23f),18);
                    mesh.Oval(digit,"Дистальная",skin,V(0,-.0075f,length*.87f),V(width*.78f,.0065f,length*.18f),18);
                    mesh.MergeChildren(digit);
                }
                arm.Pose(wrist,0,0,0,0,-1);
                return arm;
            }
            internal void Pose(Vector3 rest,float pitch,float yaw,float roll,float key,int selected=-1)
            {
                var goal=root.TransformPoint(rest);var origin=upper.position;var delta=goal-origin;
                float distance=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
                Vector3 axis=delta.normalized;
                var natural=Vector3.ProjectOnPlane(root.TransformPoint(neutralElbow)-origin,axis).normalized;
                if(natural.sqrMagnitude<.01f)natural=Vector3.ProjectOnPlane(-root.up,axis).normalized;
                float len=(a*a-b*b+distance*distance)/(2*distance);
                var elbow=origin+axis*len+natural*Mathf.Sqrt(Mathf.Max(0,a*a-len*len));
                upper.rotation=Quaternion.FromToRotation(Vector3.up,(elbow-origin).normalized);
                fore.rotation=Quaternion.FromToRotation(Vector3.up,(origin+axis*distance-elbow).normalized);
                hand.rotation=root.rotation*Quaternion.Euler(pitch,yaw,roll);
                for(int i=0;i<digits.Length;i++)digits[i].localRotation=Quaternion.Euler(3f+(selected==i?-8f*key:0),0,0);
            }
        }
        internal void ApplyPose(float dt,StudioMotionFrame pose,bool reduced)
        {
            elapsed+=Mathf.Clamp(dt,0,.1f);
            // Small chest sway follows the existing real motion input; the skull keeps
            // its requested *absolute* room direction so the shoulder movement cannot double yaw.
            spine.localRotation=Quaternion.Euler(.65f*pose.SpinePitch,.56f*pose.SpineYaw,.6f*pose.SpineRoll);
            neck.localRotation=Quaternion.Euler(.12f*pose.HeadPitch,.23f*pose.NeckYaw,0);
            head.rotation=transform.rotation*Quaternion.Euler(pose.HeadPitch,pose.GazeYaw,pose.HeadRoll);
            float t=pose.Typing,g=pose.Gesture,arc=.021f*Mathf.Sin(Mathf.PI*t);
            // These neutral wrists use the real keyboard/mouse and cushion heights,
            // not the former placeholder's position which put the new palm into the keys.
            float keyLift=rig&&rig.Keyboard?rig.transform.InverseTransformPoint(rig.Keyboard.position).y-.7403f:0;
            var l=LeftRest+Vector3.up*(Mathf.Clamp(keyLift,0,.012f)+(pose.RightFinger?0:.0018f*pose.KeyLift));
            var r=new Vector3(Mathf.Lerp(RightRest.x,.035f,t)-.070f*g,RightRest.y+Mathf.Clamp(keyLift,0,.012f)*t+arc+.145f*g+
                (pose.RightFinger?.0018f*pose.KeyLift:0),RightRest.z-.036f*t-.105f*g);
            left.Pose(l,3f,1.5f,-2f,pose.KeyLift,pose.RightFinger?-1:pose.Finger);
            right.Pose(r,Mathf.Lerp(5,3,t)-24*g,Mathf.Lerp(5,-2,t)-7*g,Mathf.Lerp(4,1,t)+6*g,pose.KeyLift,pose.RightFinger?pose.Finger:-1);
            float blink=reduced?0:Mathf.Clamp01(1-Mathf.Abs(Mathf.Repeat(elapsed+1.3f,4.46f)-.11f)/.095f);
            float micro=reduced?0:.00065f*Mathf.Sin(elapsed*.91f);
            foreach(var eye in eyes)eye.Pose(micro,blink);
        }
    }
}
