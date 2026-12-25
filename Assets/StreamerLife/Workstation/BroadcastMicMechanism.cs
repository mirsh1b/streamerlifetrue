using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    /// <summary>Desktop mic slides around the mouse; studio arm pivots at the real clamped joints and counter-rotates its heavy head.</summary>
    internal sealed class BroadcastMicMechanism
    {
#pragma warning disable CS0649
        [Serializable] private sealed class Plan
        {
            public WorkstationSkin.Run[] runs; public WorkstationSkin.Guide[] budgetGuide,studioGuide;
            public Vector3[] pivots,budgetGuideTravel;public Vector2[] budgetPath; public Vector3 axis; public float[] angles;
        }
#pragma warning restore CS0649
        private readonly Plan spec;
        private readonly Transform old,swivel,lift,reach,capsule;
        private readonly Transform[] guides;
        private readonly Mesh[] owned;
        readonly SkinnedMeshRenderer stand;
        Transform broadcast;Mesh broadcastArm;bool equippedBroadcast;
        public void SetBroadcastCapsule(bool value)
        {
            if(equippedBroadcast==value)return;
            if(value && !broadcast){
                broadcastArm=BroadcastCapsuleVisual.ArmOnly(owned[0],spec.runs);
                broadcast=BroadcastCapsuleVisual.Create(capsule);
            }
            if(broadcast)broadcast.gameObject.SetActive(value);
            stand.sharedMesh=value?broadcastArm:owned[0];equippedBroadcast=value;
        }
        private readonly Vector3 home;private readonly Quaternion orientation;
        private bool target;private float phase,velocity;
        private Func<Vector2,float> supportHeight;
        public void SetSupport(Func<Vector2,float> lookup){supportHeight=lookup;RefreshSupport();}
        public void RefreshSupport(){PoseAt(phase);}
        public float Pose => phase;
        public Transform Capsule => capsule;

        public BroadcastMicMechanism(Transform table,Transform low,Transform high,Transform lowCable,Transform highCable)
        {
            var data=Resources.Load<TextAsset>("Workstation/MicrophoneMechanism");
            if(!data)throw new InvalidOperationException("Missing physical microphone mechanism.");
            spec=JsonUtility.FromJson<Plan>(data.text);old=low;home=old.localPosition;orientation=old.localRotation;
            swivel=Child(high,"Поворот в зажиме",spec.pivots[0]);lift=Child(swivel,"Нижняя ось",Vector3.zero);
            reach=Child(lift,"Локоть пантографа",spec.pivots[1]-spec.pivots[0]);
            capsule=Child(reach,"Подвес капсюля",spec.pivots[2]-spec.pivots[1]);
            guides=new Transform[3];
            for(int i=0;i<guides.Length;i++)guides[i]=Child(table,"Петля кабеля "+i,Vector3.zero);
            var highBones=new[]{high,lift,reach,capsule};
            owned=new[]{
                WorkstationSkin.Rigid(high,highBones,spec.runs),
                WorkstationSkin.Flexible(highCable,new[]{table,lift,reach,capsule},spec.studioGuide),
                WorkstationSkin.Flexible(lowCable,new[]{table,low,guides[0],guides[1],guides[2]},spec.budgetGuide)
            };
            stand=high.GetComponentInChildren<SkinnedMeshRenderer>(true);
        }
        private static Transform Child(Transform parent,string label,Vector3 p)
        { var t=new GameObject(label).transform;t.SetParent(parent,false);t.localPosition=p;return t; }

        public void SetStreaming(bool live){target=live;}
        public void Tick(float seconds)
        {
            float end=target?1:0;if(phase==end && velocity==0)return;
            phase=Mathf.SmoothDamp(phase,end,ref velocity,.245f,8,Mathf.Clamp(seconds,0,.1f));
            if(Mathf.Abs(phase-end)<.0006f && Mathf.Abs(velocity)<.007f){phase=end;velocity=0;}
            PoseAt(phase);
        }
        private void PoseAt(float t)
        {
            Vector2 xz=AlongPath(spec.budgetPath,t);
            old.localPosition=new Vector3(xz.x,home.y+(supportHeight?.Invoke(xz)??0f)+(.009f*Mathf.Sin(t*Mathf.PI)),xz.y);
            old.localRotation=orientation*Quaternion.Euler(0,20*t,0);
            for(int i=0;i<guides.Length;i++)guides[i].localPosition=spec.budgetGuideTravel[i]*t;
            // The jaw and the lower socket do not slide. Each rod is rigid and conserves its length.
            var a=spec.angles;
            swivel.localRotation=Quaternion.AngleAxis(a[0]*t,Vector3.up);
            lift.localRotation=Quaternion.AngleAxis(a[1]*t,spec.axis);
            reach.localRotation=Quaternion.AngleAxis((a[2]-a[1])*t,spec.axis);
            capsule.localRotation=Quaternion.Inverse(lift.localRotation*reach.localRotation)*
                Quaternion.AngleAxis(a[3]*t,Vector3.up);
        }
        private static Vector2 AlongPath(Vector2[] p,float t)
        {
            float f=Mathf.Clamp01(t)*3;int k=Mathf.Min(2,(int)f),i=k*3;f-=k;
            float a=1-f;return a*a*a*p[i]+3*a*a*f*p[i+1]+3*a*f*f*p[i+2]+f*f*f*p[i+3];
        }
        public void Dispose()
        {
            if(broadcastArm){if(Application.isPlaying)UnityEngine.Object.Destroy(broadcastArm);else UnityEngine.Object.DestroyImmediate(broadcastArm);}
            foreach(var mesh in owned)if(mesh)
            { if(Application.isPlaying)UnityEngine.Object.Destroy(mesh);else UnityEngine.Object.DestroyImmediate(mesh); }
        }
    }
}
