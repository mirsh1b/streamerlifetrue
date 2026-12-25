using System;
using UnityEngine;
namespace StreamerLifeTrue
{
    // One bridge between persisted ownership, the physical desk, and the two independent UI canvases.
    // Hardware state is never inferred from purchase balance, a pending parcel or user settings.
    internal sealed class StudioHardwareBinding : IDisposable
    {
        const string SecondDisplay="monitor_second_21";
        static readonly EquipmentProduct SideProduct=EquipmentCatalog.Get(SecondDisplay);
        readonly WorkstationRig rig;readonly ComputerDesktop desktop;readonly Camera eyes;readonly bool hadPortraitBit;
        CareerProfile last;long revision=long.MinValue;bool? wasSeated;bool? wasSide;Transform lastSide,lastLens,lastSubject;
        Vector3 roomPoint;Quaternion roomRotation;bool seenRoom;
        public StudioHardwareBinding(WorkstationRig rig,ComputerDesktop desktop,Camera eyes)
        {
            this.rig=rig;this.desktop=desktop;this.eyes=eyes;
            if(eyes){int bit=1<<StudioActor.PortraitLayer;hadPortraitBit=(eyes.cullingMask&bit)!=0;eyes.cullingMask&=~bit;}
        }
        public void Sync(CareerProfile p,bool seated)
        {
            if(!rig||!desktop||p==null)return;
            bool moved=!seenRoom||Vector3.SqrMagnitude(rig.transform.position-roomPoint)>1e-6f||
                Mathf.Abs(Quaternion.Dot(rig.transform.rotation,roomRotation))<.999999f;
            bool profileChanged=!ReferenceEquals(p,last)||p.Revision!=revision;
            if(!moved && !profileChanged && wasSeated==seated)return;
            if(moved && seenRoom){desktop.SetStudioCamera(null);desktop.SetCompanionScreen(null);lastLens=null;lastSubject=null;lastSide=null;}
            roomPoint=rig.transform.position;roomRotation=rig.transform.rotation;seenRoom=true;
            // Older catalogues do not contain this SKU: they continue to present one honest monitor.
            bool side=SideProduct!=null && p.IsEquipmentOwned(SecondDisplay) &&
                string.Equals(p.EquippedEquipmentId(SideProduct.Category),SecondDisplay,StringComparison.Ordinal);
            rig.SetStudioEquipment(p.EquippedEquipmentId(EquipmentCategory.Camera),p.EquippedEquipmentId(EquipmentCategory.PC),p.EquippedEquipmentId(EquipmentCategory.Controller));
            rig.SetStudioMicrophone(p.EquippedEquipmentId(EquipmentCategory.Microphone));
            if(wasSide!=side){rig.SetSecondaryMonitorInstalled(side);wasSide=side;}
            rig.SceneConsole?.SetScene(p.SceneSelection);
            rig.SetPerformerSeated(seated);
            var sideCenter=side&&rig.SecondaryScreenCenter&&rig.SecondaryScreenCenter.gameObject.activeInHierarchy?rig.SecondaryScreenCenter:null;
            var lens=rig.StudioLens&&rig.StudioLens.gameObject.activeInHierarchy?rig.StudioLens:null;
            var subject=lens?rig.StudioSubject:null;
            if(moved||lastSide!=sideCenter){desktop.SetCompanionScreen(sideCenter,sideCenter?rig.SecondaryMonitor:null);lastSide=sideCenter;}
            if(moved||lastLens!=lens||lastSubject!=subject){desktop.SetStudioCamera(lens,subject);lastLens=lens;lastSubject=subject;}
            last=p;revision=p.Revision;wasSeated=seated;
        }
        public void Dispose()
        {
            if(desktop){desktop.SetStudioCamera(null);desktop.SetCompanionScreen(null);}
            if(rig)rig.SetPerformerSeated(false);
            if(eyes&&hadPortraitBit)eyes.cullingMask|=1<<StudioActor.PortraitLayer;
        }
    }
}
