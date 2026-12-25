using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public enum ComputerViewMode { Physical, Focus }

    public sealed partial class ComputerDesktop
    {
        private ComputerViewMode viewMode;
        private Transform screenAnchor;
        private Camera roomCamera;
        private Transform exemptMonitor;
        public void ConfigurePhysicalMonitorOcclusion(Transform monitorRoot)
        {
            exemptMonitor=monitorRoot;
            var caster=overlay!=null?overlay.GetComponent<PhysicalMonitorRaycaster>():null;
            if(caster!=null)caster.ExemptMonitor=monitorRoot;
        }
        private Image matte;
        private Text modeCaption;
        public ComputerViewMode ViewMode=>viewMode;
        public bool IsDirectMonitor=>viewMode==ComputerViewMode.Focus;
        public event Action ToggleViewRequested;
        public event Action<ComputerViewMode> MonitorViewChanged;

        public void SetViewMode(ComputerViewMode mode)
        {
            if(mode!=ComputerViewMode.Physical && mode!=ComputerViewMode.Focus)return;
            if(overlay==null || viewMode==mode || (!seated&&mode==ComputerViewMode.Focus))return;
            // Captured mouse belongs ONLY to an explicit arena play request. No accidental shot or
            // hidden mouse after switching to another projection. Preserve round, session and controls.
            CloseAppMenu(false);Capture(false);lookingAway=false;viewMode=mode;ApplyCanvasMode();UpdateViewCaption();
            MonitorViewChanged?.Invoke(mode);
        }
        private void ToggleMonitor()
        {
            if(!seated||suspended)return;
            Cue("click");
            if(ToggleViewRequested!=null)ToggleViewRequested();
            else SetViewMode(IsDirectMonitor?ComputerViewMode.Physical:ComputerViewMode.Focus);
        }
        private void ApplyCanvasMode()
        {
            var root=(RectTransform)overlay.transform;
            if(IsDirectMonitor&&!DirectSide){
                root.SetParent(null,false);
                overlay.renderMode=RenderMode.ScreenSpaceOverlay;overlay.worldCamera=null;
                root.localRotation=Quaternion.identity;root.localScale=Vector3.one;overlay.sortingOrder=30;
            }else{
                overlay.renderMode=RenderMode.WorldSpace;overlay.worldCamera=roomCamera;
                root.SetParent(screenAnchor,false);root.anchorMin=root.anchorMax=root.pivot=new Vector2(.5f,.5f);
                root.sizeDelta=new Vector2(1152,648);
                root.localPosition=new Vector3(0,0,-.002f);root.localRotation=Quaternion.identity;
                root.localScale=Vector3.one*(.578f/1152f);overlay.sortingOrder=0;
            }
            matte.gameObject.SetActive(IsDirectMonitor&&!DirectSide);ArrangeCompanion();GateInput();
            Fit();Canvas.ForceUpdateCanvases();
        }
        private void UpdateViewCaption()=>DeskWidgets.Set(modeCaption,IsDirectMonitor?"К монитору   F2":"Во весь экран   F2");
    }
}
