using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Projects a persisted order status into the room. One physical box across all order states.
    internal sealed class ApartmentPresentation
    {
        readonly Transform parcelLocation;
        readonly ApartmentWalker walker;
        readonly WorkstationRig rig;
        GameObject parcel;
        Collider[] boxColliders;
        Renderer[] boxRenderers;
        Vector3 boxCenter, boxHalf;
        string parcelSku, shownMat;
        bool rendered = true;
        readonly Action<bool> evening;
        readonly StudioAppearanceBinding appearance;
        bool? shownInstalled;
        ParcelPlace shownPlace;
        bool? shownEvening;

        public ApartmentPresentation(Transform parcelAnchor, ApartmentWalker player,
            WorkstationRig workstation, Action<bool> setEvening, Action<int> setWallPaint, Action<int> setFloorFinish, Action<int> setCeilingPaint, Action<int> setCurtainFinish)
        {
            walker = player; rig = workstation; parcelLocation = parcelAnchor;
            evening=setEvening;
            appearance = new StudioAppearanceBinding(setWallPaint, i => rig.SetDeskFinish(i), live => rig.SetStreamingMicPose(live), setFloorFinish, setCeilingPaint, setCurtainFinish);
            WorldActionTarget.Bind(rig.Chair, ApartmentAction.Workstation);
            WorldActionTarget.Bind(rig.DeskSurface, ApartmentAction.Workstation);
            WorldActionTarget.Bind(rig.Monitor, ApartmentAction.Workstation);
            WorldActionTarget.Bind(rig.Keyboard, ApartmentAction.Workstation);
            WorldActionTarget.Bind(rig.Mouse, ApartmentAction.Workstation);
            WorldActionTarget.Bind(rig.OldMicrophone, ApartmentAction.Workstation);
            WorldActionTarget.Bind(rig.NewMicrophone, ApartmentAction.Workstation);
        }

        // The currently pending product chooses the actual package dimensions and product artwork.
        // Disposal always deactivates colliders first; a transition can never leave two usable boxes.
        void ClearParcel()
        {
            if(parcel!=null){parcel.SetActive(false);UnityEngine.Object.Destroy(parcel);}
            parcel=null;parcelSku=null;boxColliders=null;boxRenderers=null;
        }
        void MakeParcel(string sku)
        {
            ClearParcel();
            parcel=rig.CreateDeliveryBox(parcelLocation,sku);
            if(!parcel)throw new InvalidOperationException("Не удалось подготовить посылку.");
            parcelSku=sku;rendered=true;
            WorldActionTarget.Bind(parcel.transform,ApartmentAction.Delivery);
            boxColliders=parcel.GetComponentsInChildren<Collider>(true);
            boxRenderers=parcel.GetComponentsInChildren<Renderer>(true);
            var shape=parcel.GetComponent<BoxCollider>();
            if(!shape)throw new InvalidOperationException("Посылка должна иметь собственную физическую форму.");
            var scale=parcel.transform.lossyScale;
            boxCenter=Vector3.Scale(shape.center,scale);
            boxHalf=Vector3.Scale(shape.size*.5f,scale)+Vector3.one*.006f;
            parcel.SetActive(false);
        }

        public void Sync(CareerService service)
        {
            var profile=service.Profile;
            if (profile == null) return;
            bool lightingChanged=shownEvening != profile.Evening;
            if (lightingChanged) { shownEvening = profile.Evening; evening?.Invoke(profile.Evening); }
            bool installed=profile.UpgradedMicrophone, switched=shownInstalled!=installed;
            if(switched){rig.SetMicrophoneInstalled(installed);shownInstalled=installed;}
            // A paused or unfocused ACTIVE live session holds its pose. A finished session waiting for
            // a disk retry is NOT on air and retracts the mic once, without re-paying any settlement.
            appearance.Apply(profile.WallPaintIndex,profile.DeskFinishIndex,service.IsBroadcastLive,switched,profile.FloorFinishIndex,profile.CeilingPaintIndex,profile.CurtainFinishIndex);
            if(shownMat!=profile.EquippedDeskMatId)
            {rig.SetMousepad(profile.EquippedDeskMatId);shownMat=profile.EquippedDeskMatId;}
            string sku=profile.PendingDeliveryKind!=DeliveryKind.None?profile.DeliveryProductId:null;
            var order=profile.ActiveDeliveryStatus;
            var place=string.IsNullOrEmpty(sku)?ParcelPlace.Hidden:
                order==OrderStatus.AtDoor?ParcelPlace.Door:order==OrderStatus.Carried?ParcelPlace.Hands:ParcelPlace.Hidden;
            var change=ParcelProjection.Decide(parcel!=null,parcelSku,shownPlace,sku,place);
            if(change==ParcelChange.None)return;
            if(change==ParcelChange.Remove){ClearParcel();shownPlace=ParcelPlace.Hidden;return;}
            if(change==ParcelChange.Create)MakeParcel(sku);
            shownPlace=place;
            bool carried=place==ParcelPlace.Hands;
            // The same package follows door → hands. Installing removes it on the committed save.
            parcel.SetActive(false);
            parcel.transform.SetParent(carried ? walker.Eyes.transform : parcelLocation, false);
            parcel.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var collider in boxColliders) collider.enabled = !carried;
            if (carried) MoveParcel(); else ShowBox(true);
            parcel.SetActive(true);
            Physics.SyncTransforms();
        }

        public void MoveParcel()
        {
            if (shownPlace != ParcelPlace.Hands || !parcel) return;
            var eye = walker.Eyes.transform;
            // Start the whole physical box near the player's chest and sweep its real oriented dimensions
            // to the comfortable lower-right holding pose. A tiny sphere from the eye clips wide corners.
            var rotation=eye.rotation*Quaternion.Euler(4f,-13f,-3f);
            Vector3 start=eye.position-walker.transform.up*.40f;
            float holdDepth=Mathf.Max(.52f,boxHalf.z+.30f);
            float holdSide=Mathf.Clamp(.36f-boxHalf.x*.7f,.06f,.20f);
            Vector3 desired=eye.TransformPoint(new Vector3(holdSide,-.34f,holdDepth))+rotation*boxCenter;
            const int mask=ApartmentWalker.SolidMask;
            if(Physics.CheckBox(start,boxHalf,rotation,mask,QueryTriggerInteraction.Ignore))
            {
                // Be conservative in a very tight corner; never render a parcel through a wall.
                rotation=walker.transform.rotation;
                if(Physics.CheckBox(start,boxHalf,rotation,mask,QueryTriggerInteraction.Ignore)){ShowBox(false);return;}
            }
            var travel=desired-start;float length=travel.magnitude;
            if(length>.001f&&Physics.BoxCast(start,boxHalf,travel/length,out var hit,rotation,length,mask,QueryTriggerInteraction.Ignore))
                desired=start+travel/length*Mathf.Max(0,hit.distance-.008f);
            if(Physics.CheckBox(desired,boxHalf,rotation,mask,QueryTriggerInteraction.Ignore))desired=start;
            parcel.transform.SetPositionAndRotation(desired-rotation*boxCenter,rotation);
            ShowBox(true);
        }
        void ShowBox(bool value)
        {
            if(rendered==value)return;rendered=value;
            foreach(var renderer in boxRenderers)renderer.enabled=value;
        }

        public void Dispose()=>ClearParcel();

        public static string Hint(ApartmentAction action, CareerProfile p)
        {
            if (p == null) return null;
            switch (action)
            {
                case ApartmentAction.Workstation:
                    return p.ActiveDeliveryStatus==OrderStatus.Carried
                        ?(p.PendingDeliveryKind==DeliveryKind.DeskMat?"E   Положить новый коврик":"E   Установить микрофон")
                        :"E   Сесть за компьютер";
                case ApartmentAction.Delivery:
                    return p.ActiveDeliveryStatus==OrderStatus.AtDoor
                        ?(p.PendingDeliveryKind==DeliveryKind.DeskMat?"E   Взять посылку с ковриком":"E   Взять микрофон") : null;
                default: return null;
            }
        }
    }
}
