using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // A presentation of the equipped gear. It cannot buy anything or write a career.
    internal sealed class StudioDevices
    {
        readonly WorkstationRig rig;
        Transform camera, controller, tower;
        Transform[] fans=Array.Empty<Transform>();
        string cameraId="camera_none", towerId="pc_starter", controllerId="controller_none";
        public Transform Lens {get;private set;}
        readonly Transform framing; StudioActor actor;
        public Transform Subject => actor && actor.Subject ? actor.Subject : framing;
        bool seated;
        public void SetPerformerSeated(bool value){seated=value;if(actor && actor.gameObject.activeSelf!=value)actor.gameObject.SetActive(value);}
        public void Animate(float dt,bool live){ if(actor && seated)actor.Animate(dt,live); }
        public StudioDevices(WorkstationRig rig)
        {
            this.rig=rig;
            framing=Point("StudioSubject",rig.transform,new Vector3(0,1.17f,-.738f));
        }
        static Transform Point(string name,Transform parent,Vector3 pos)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=pos;return t;
        }
        static Transform Make(string name,Transform parent,Vector3 pos)
        {
            var prefab=Resources.Load<GameObject>("Workstation/Gear/"+name);
            if(!prefab){Debug.LogWarning("Optional workstation model not cooked: "+name);return null;}
            var t=UnityEngine.Object.Instantiate(prefab,parent,false).transform;
            t.name=name;t.localPosition=pos;return t;
        }
        static void Remove(ref Transform t)
        {
            if(t){t.gameObject.SetActive(false);UnityEngine.Object.Destroy(t.gameObject);}
            t=null;
        }
        public void Apply(string equippedCamera,string equippedTower,string equippedController)
        {
            string c=equippedCamera??"camera_none", p=equippedTower??"pc_starter", k=equippedController??"controller_none";
            if(c!=cameraId)
            {
                Lens=null;Remove(ref camera);
                string model=c=="camera_hd"?"CameraHd":c=="camera_4k"?"Camera4K":c=="camera_cinema"?"CameraCinema":null;
                if(model!=null)
                {
                    // A bracket seat on the main display. It follows the display when the desk mat moves.
                    camera=Make(model,rig.Monitor,new Vector3(0,.452f,-.026f));
                    var lens=c=="camera_hd"?new Vector3(-.005f,.065f,-.060f):
                             c=="camera_4k"?new Vector3(0,.057f,-.025f):new Vector3(.012f,.035f,-.0385f);
                    if(camera){
                        if(!actor){var renderer=rig.Monitor.GetComponent<Renderer>();if(renderer && renderer.sharedMaterial)actor=StudioActor.Create(rig.transform,renderer.sharedMaterial);}
                        SetPerformerSeated(seated);
                        Lens=Point("StudioLens",camera,lens);
                    Lens.rotation=Quaternion.LookRotation(Subject.position-Lens.position,rig.transform.up);}
                }
                cameraId=c;
            }
            if(k!=controllerId)
            {
                Remove(ref controller);
                if(k=="controller_compact") controller=Make("SceneController",rig.transform,new Vector3(-.330f,.7402f,-.176f));
                controllerId=k;
            }
            if(p!=towerId)
            {
                fans=Array.Empty<Transform>();Remove(ref tower);
                string model=p=="pc_creator"?"PcCreator":p=="pc_performance"?"PcPerformance":p=="pc_flagship"?"PcFlagship":null;
                // Keep the original collider and audio mount stable, change only its visible assembly.
                var stock=rig.Pc.GetComponent<Renderer>();
                if(stock)stock.enabled=true;
                if(model!=null)
                {
                    tower=Make(model,rig.Pc,Vector3.zero);
                    if(stock && tower)stock.enabled=false;
                    if(tower && (p=="pc_performance" || p=="pc_flagship"))
                    {
                        var data=Resources.Load<TextAsset>("Workstation/Gear/Fans");
                        if(!data)throw new InvalidOperationException("Missing PC fan layout.");
                        var poses=JsonUtility.FromJson<FanPlan>(data.text);
                        var plan=p=="pc_flagship"?poses.flagship:poses.performance;
                        fans=new Transform[plan.Length];
                        for(int i=0;i<plan.Length;i++)
                        {
                            var axis=Point("Fan bearing",tower,V(plan[i].p));axis.localEulerAngles=V(plan[i].r);axis.localScale=V(plan[i].s);
                            fans[i]=Make("FanRotor",axis,Vector3.zero);
                        }
                    }
                }
                towerId=p;
            }
            RefreshContact();
        }
        public void RefreshContact()
        {
            if(controller){var p=controller.localPosition;p.y=.7402f+(rig.EquippedDeskMatId.StartsWith("mat_desk_",StringComparison.Ordinal)?.00305f:0f);controller.localPosition=p;}
        }
        public void Tick(float dt)
        {
            if(dt<=0 || fans.Length==0)return;
            for(int i=0;i<fans.Length;i++)if(fans[i])fans[i].Rotate(Vector3.up,520f*Mathf.Min(dt,.1f),Space.Self);
        }
        static Vector3 V(float[] f)=>new Vector3(f[0],f[1],f[2]);
#pragma warning disable CS0649
        [Serializable] sealed class FanPlan {public Fan[] flagship,performance;}
        [Serializable] sealed class Fan {public float[] p,r,s;}
#pragma warning restore CS0649
    }
}
