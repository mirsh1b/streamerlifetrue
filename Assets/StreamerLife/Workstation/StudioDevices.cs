using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // A presentation of the equipped gear. It cannot buy anything or write a career.
    internal sealed class StudioDevices
    {
        // Medium wide-angle desk shot, calibrated once to the seated work area. The
        // presenter and gaze never drive the mount or FOV after installation.
        internal const float PortraitVerticalFov=74f;
        internal static Vector3 NeutralFramingPoint=>new Vector3(0,.93f,-.57f);
        // The shipped standing Cinema model sits to the right/front of the display.
        // Its prior (.330, .7401, .273) lens ray crossed the real upper-right monitor shell.
        internal static Vector3 CinemaDeskMount=>new Vector3(.392f,.7401f,.180f);
        internal const float WideMatSupport=.00305f;
        readonly WorkstationRig rig;
        Transform camera, controller, tower;
        Transform[] fans=Array.Empty<Transform>();
        string cameraId="camera_none", towerId="pc_starter", controllerId="controller_none";
        internal SceneConsolePanel Console {get;private set;}
        public Transform Lens {get;private set;}
        readonly Transform framing; StudioActor actor;
        public Transform Subject => actor && actor.Subject ? actor.Subject : framing;
        internal Transform FramingCenter=>framing;
        bool seated;
        public void SetPerformerSeated(bool value)
        {
            seated=value;bool visible=value&&camera;
            if(actor&&actor.gameObject.activeSelf!=visible)
            {if(!visible)actor.ResetMotion();actor.gameObject.SetActive(visible);}
        }
        public void Animate(float dt,StudioMotionInput pose){if(actor&&actor.isActiveAndEnabled)actor.Animate(dt,pose);}
        public StudioDevices(WorkstationRig rig)
        {
            this.rig=rig;
            framing=Point("Нейтральная рамка рабочего места",rig.transform,NeutralFramingPoint);
        }
        static Transform Point(string name,Transform parent,Vector3 pos)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=pos;return t;
        }
        static Transform Make(string name,Transform parent,Vector3 pos)
        {
            var prefab=Resources.Load<GameObject>("Workstation/Gear/"+name);
            if(!prefab)return null;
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
                    if(!camera){bool desk=c=="camera_cinema";camera=OriginalStudioCamera.Create(desk?rig.transform:rig.Monitor,c,out lens);camera.localPosition=desk?CinemaPlacement():new Vector3(0,.452f,-.026f);}
                    if(camera){
                        if(!actor){var renderer=rig.Monitor.GetComponent<Renderer>();if(renderer && renderer.sharedMaterial)actor=StudioActor.Create(rig.transform,renderer.sharedMaterial);}
                        Lens=Point("StudioLens",camera,lens);
                    Lens.rotation=Quaternion.LookRotation(framing.position-Lens.position,rig.transform.up);}
                }
                SetPerformerSeated(seated);cameraId=c;
            }
            if(k!=controllerId)
            {
                Console=null;Remove(ref controller);
                if(k=="controller_compact")
                {
                    // The editable, articulated original is shared with the store; a single baked mesh cannot depress a cap.
                    controller=OriginalDesktopHardware.Controller(rig.transform);
                    controller.localPosition=new Vector3(-.330f,.7402f,-.176f);Console=new SceneConsolePanel(controller);
                }
                controllerId=k;
            }
            if(p!=towerId)
            {
                fans=Array.Empty<Transform>();Remove(ref tower);
                string model=p=="pc_creator"?"PcCreator":p=="pc_performance"?"PcPerformance":p=="pc_studio_ultra"?"PcStudioUltra":p=="pc_flagship"?"PcFlagship":null;
                // Keep the original collider and audio mount stable, change only its visible assembly.
                var stock=rig.Pc.GetComponent<Renderer>();
                if(stock)stock.enabled=true;
                if(model!=null)
                {
                    tower=Make(model,rig.Pc,Vector3.zero);bool cooked=tower;
                    if(!tower)tower=OriginalDesktopHardware.Tower(p,rig.Pc,out fans);
                    if(stock && tower)stock.enabled=false;
                    if(cooked)fans=EquipmentPreviewMaker.MountPackedFans(tower,p);
                }
                towerId=p;
            }
            RefreshContact();
        }
        Vector3 CinemaPlacement()=>CinemaDeskMount+Vector3.up*
            (rig.EquippedDeskMatId.StartsWith("mat_desk_",StringComparison.Ordinal)?WideMatSupport:0f);
        public void RefreshContact()
        {
            if(controller){var p=controller.localPosition;p.y=.7402f+(rig.EquippedDeskMatId.StartsWith("mat_desk_",StringComparison.Ordinal)?.00305f:0f);controller.localPosition=p;}
            // Bare desk on small/no mat, wholly supported by the wide cloth otherwise.
            // Re-register the fixed lens only when offline physical support actually moves.
            if(cameraId=="camera_cinema"&&camera&&camera.parent==rig.transform){
                var at=CinemaPlacement();
                if(camera.localPosition!=at){camera.localPosition=at;
                    if(Lens)Lens.rotation=Quaternion.LookRotation(framing.position-Lens.position,rig.transform.up);}
            }
        }
        public void Tick(float dt)
        {
            Console?.Tick(dt);
            if(dt<=0 || fans.Length==0)return;
            for(int i=0;i<fans.Length;i++)if(fans[i])fans[i].Rotate(Vector3.up,520f*Mathf.Min(dt,.1f),Space.Self);
        }
    }
}
