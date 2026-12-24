using UnityEngine;

namespace StreamerLifeTrue
{
    public sealed partial class ApartmentGameFlow
    {
        readonly SeatLookModel seatLook=new SeatLookModel();
        bool inspecting;
        internal bool IsInspectingDesk=>inspecting;
        float currentLean;
        Transform focusAnchor,boundPanel,boundPanelRoot;
        readonly SeatedMonitorApproach approach=new SeatedMonitorApproach();
        bool enteringMonitor=>approach.Active;
        void SyncPhysicalDisplays()
        {
            var next=rig.SecondaryScreenCenter;var mesh=rig.SecondaryMonitor;
            if(next!=null&&!next.gameObject.activeInHierarchy)next=null;
            if(next==boundPanel&&(next==null||mesh==boundPanelRoot))return;
            boundPanel=next;boundPanelRoot=next!=null?mesh:null;
            // StudioHardwareBinding owns the physical canvas. The camera only clears stale focus.
            if(Mode==ApartmentMode.Computer&&focusAnchor!=null&&
               (focusAnchor==rig.ScreenCenter||focusAnchor.gameObject.activeInHierarchy))return;
            approach.Cancel();SetInspecting(false);desktop.SetSeatedLookInput(false);focusAnchor=rig.ScreenCenter;
            if(Mode==ApartmentMode.Computer)FrameComputer();
        }
        bool TargetIsMonitor=>enteringMonitor||ComputerView==ComputerViewMode.Focus;
        void FinishMonitorApproach()
        {
            if(!approach.Tick(Time.unscaledDeltaTime,prefs.ReducedMotion))return;
            desktop.SetSeatedLookInput(false);
            desktop.SetViewMode(ComputerViewMode.Focus);
        }
        Vector3 physicalBaseAngles;Quaternion focusRotation;
        void SetInspecting(bool value)
        {
            if(inspecting==value)return;
            inspecting=value;desktop.SetSeatedLookInput(value);SyncInput();
        }
        void ReadSeatedLook()
        {
            ApplySeatedControls(Input.GetMouseButtonDown(1),Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"),
                Input.mouseScrollDelta.y,desktop.HasTypingFocus);
        }
        // One mouse-down edge changes the mode. Neither releasing RMB nor clicking a normal
        // in-app text control may re-lock the cursor. Both native smoke and real input use this command.
        internal void ApplySeatedControls(bool togglePressed,float dx,float dy,float wheel,bool typingOwned)
        {
            if(!initialized||!focused||IsPaused||Mode!=ApartmentMode.Computer)return;
            bool physical=!enteringMonitor&&ComputerView==ComputerViewMode.Physical;
            bool captured=desktop.WantsPointerLock,popup=desktop.HasSystemPopup;
            bool typing=typingOwned||desktop.HasTypingFocus;
            bool next=SeatLookModel.LookAfterPress(inspecting,togglePressed,physical,captured,popup,typing);
            if(next!=inspecting){SetInspecting(next);return;}
            if(inspecting)seatLook.Turn(dx,dy,prefs.Sensitivity);
            if(wheel!=0&&SeatLookModel.MayUseWheel(physical,captured,popup,typing,inspecting))seatLook.Wheel(wheel);
        }
        void SelectAimedMonitor()
        {
            var cam=Player.Eyes;
            var ray=inspecting?new Ray(cam.transform.position,cam.transform.forward):cam.ScreenPointToRay(Input.mousePosition);
            float nearest=float.PositiveInfinity;Transform picked=null;
            ConsiderGlass(ray,rig.ScreenCenter,MonitorViewport.WidthMeters,ref nearest,ref picked);
            ConsiderGlass(ray,rig.SecondaryScreenCenter,WorkstationRig.SecondaryPanelWidth,ref nearest,ref picked);
            if(picked!=null)desktop.SelectPhysicalMonitor(picked);
            var selected=desktop.SelectedMonitorAnchor;focusAnchor=selected!=null&&selected.gameObject.activeInHierarchy?selected:rig.ScreenCenter;
        }
        static void ConsiderGlass(Ray ray,Transform center,float width,ref float nearest,ref Transform picked)
        {
            if(center==null||!center.gameObject.activeInHierarchy)return;
            var plane=new Plane(center.forward,center.position);
            if(!plane.Raycast(ray,out var t)||t<0||t>=nearest)return;
            var p=ray.GetPoint(t)-center.position;
            if(Mathf.Abs(Vector3.Dot(p,center.right))>width*.5f||Mathf.Abs(Vector3.Dot(p,center.up))>width*.5f/MonitorViewport.Aspect)return;
            if(Physics.Raycast(ray,out var hit,t-.012f,ApartmentWalker.SolidMask,QueryTriggerInteraction.Ignore)&&hit.collider!=null)
            {
                // The screen bezel may be a collider a few millimetres in front of the glass.
                // A nearer parcel/arm or wall is not transparent to a monitor selection.
                if(t-hit.distance>.045f)return;
            }
            nearest=t;picked=center;
        }
        void PlaceSeatedEyes()
        {
            // The fixed neutral eye is ~0.9 m from the main glass. Dolly only along the desk
            // axis, away from the player's free head angle. Stop at the first physical obstruction.
            var cam=Player.Eyes.transform;
            var direction=Vector3.ProjectOnPlane(rig.ScreenCenter.position-rig.SeatEye.position,Vector3.up).normalized;
            float next=seatLook.Step(currentLean,Time.unscaledDeltaTime,prefs.ReducedMotion);
            if(!Mathf.Approximately(next,currentLean))
            {
                var pos=rig.SeatEye.position+direction*next;
                if(SeatTrajectory.SegmentClear(cam.position,pos)){cam.position=pos;currentLean=next;}
                else seatLook.BlockAt(currentLean);
            }
        }
        Quaternion SeatedRotation()
        {
            if(TargetIsMonitor)return focusRotation;
            return Quaternion.Euler(Mathf.DeltaAngle(0,physicalBaseAngles.x)+seatLook.Pitch,physicalBaseAngles.y+seatLook.Yaw,0);
        }
        // Read the rendered seated eyes after LateUpdate's real rotation blend. The
        // anatomical virtual presenter may clamp/soften this world-space direction;
        // it must never instead aim at the webcam lens. A monitor anchor is the true
        // F2 focus/approach target, or a physical glass intersected by the actual gaze.
        // Do not change the desktop's selected monitor merely to pose the presenter.
        internal bool TryReadSeatedGaze(out Vector3 origin,out Vector3 direction,out Transform focusedDisplay)
        {
            origin=default;direction=default;focusedDisplay=null;
            if(!initialized||Mode!=ApartmentMode.Computer||Player==null||Player.Eyes==null)return false;
            var actual=Player.Eyes.transform;origin=actual.position;direction=actual.forward;
            if(TargetIsMonitor&&focusAnchor!=null&&focusAnchor.gameObject.activeInHierarchy)
                focusedDisplay=focusAnchor;
            else
            {
                var ray=new Ray(origin,direction);float nearest=float.PositiveInfinity;
                ConsiderGlass(ray,rig.ScreenCenter,MonitorViewport.WidthMeters,ref nearest,ref focusedDisplay);
                ConsiderGlass(ray,rig.SecondaryScreenCenter,WorkstationRig.SecondaryPanelWidth,ref nearest,ref focusedDisplay);
            }
            return true;
        }
        float PanelWidth(Transform panel)=>panel!=null&&panel==rig.SecondaryScreenCenter?WorkstationRig.SecondaryPanelWidth:MonitorViewport.WidthMeters;
    }
}
