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
        readonly GameObject parcel;
        readonly Collider[] boxColliders;
        readonly Renderer[] boxRenderers;
        readonly Vector3 boxCenter, boxHalf;
        bool rendered = true;
        readonly Action<bool> evening, lamp;
        readonly StudioAppearanceBinding appearance;
        bool? shownInstalled;
        OrderStatus? shownOrder;
        bool? shownEvening, shownLamp;

        public ApartmentPresentation(Transform parcelAnchor, Transform lightSwitch, ApartmentWalker player,
            WorkstationRig workstation, Action<bool> setEvening, Action<bool> setLamp, Action<int> setWallPaint, Action<int> setFloorFinish, Action<int> setCeilingPaint, Action<int> setCurtainFinish)
        {
            walker = player; rig = workstation; parcelLocation = parcelAnchor;
            evening = setEvening; lamp = setLamp;
            appearance = new StudioAppearanceBinding(setWallPaint, i => rig.SetDeskFinish(i), live => rig.SetStreamingMicPose(live), setFloorFinish, setCeilingPaint, setCurtainFinish);
            WorldActionTarget.Bind(rig.Chair, ApartmentAction.Workstation);
            WorldActionTarget.Bind(rig.DeskSurface, ApartmentAction.Workstation);
            WorldActionTarget.Bind(rig.Monitor, ApartmentAction.Workstation);
            WorldActionTarget.Bind(rig.Keyboard, ApartmentAction.Workstation);
            WorldActionTarget.Bind(rig.Mouse, ApartmentAction.Workstation);
            WorldActionTarget.Bind(rig.OldMicrophone, ApartmentAction.Workstation);
            WorldActionTarget.Bind(rig.NewMicrophone, ApartmentAction.Workstation);
            WorldActionTarget.Bind(lightSwitch, ApartmentAction.Lamp);

            parcel = rig.CreateDeliveryBox(parcelAnchor);
            WorldActionTarget.Bind(parcel.transform, ApartmentAction.Delivery);
            boxColliders = parcel.GetComponentsInChildren<Collider>(true);
            boxRenderers = parcel.GetComponentsInChildren<Renderer>(true);
            var shape = parcel.GetComponent<BoxCollider>();
            // Source parcel origin is the bottom of its packaging; casts must use the centre and full size.
            boxCenter = shape != null ? shape.center : new Vector3(0,.125f,0);
            boxHalf = (shape != null ? shape.size * .5f : new Vector3(.189f,.124f,.128f)) + Vector3.one * .006f;
            parcel.SetActive(false);
        }

        public void Sync(CareerService service)
        {
            var profile=service.Profile;
            if (profile == null) return;
            bool lightingChanged=shownEvening != profile.Evening;
            if (lightingChanged) { shownEvening = profile.Evening; evening?.Invoke(profile.Evening); }
            // The authored day/evening look sets a practical-light default. The save is authoritative.
            if (lightingChanged || shownLamp != profile.LampOn) { shownLamp = profile.LampOn; lamp?.Invoke(profile.LampOn); }
            var order = profile.OrderStatus;
            bool installed=order==OrderStatus.Installed, switched=shownInstalled!=installed;
            if(switched){rig.SetMicrophoneInstalled(installed);shownInstalled=installed;}
            // A paused or unfocused ACTIVE live session holds its pose. A finished session waiting for
            // a disk retry is NOT on air and retracts the mic once, without re-paying any settlement.
            appearance.Apply(profile.WallPaintIndex,profile.DeskFinishIndex,service.IsBroadcastLive,switched,profile.FloorFinishIndex,profile.CeilingPaintIndex,profile.CurtainFinishIndex);
            if (shownOrder == order) return;
            shownOrder = order;
            bool carried = order == OrderStatus.Carried;
            // Keep the unpacked equipment a single object, never instantiate on every reload or frame.
            parcel.SetActive(false);
            parcel.transform.SetParent(carried ? walker.Eyes.transform : parcelLocation, false);
            parcel.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var collider in boxColliders) collider.enabled = !carried;
            if (carried) MoveParcel(); else ShowBox(true);
            parcel.SetActive(carried || order == OrderStatus.AtDoor);
            Physics.SyncTransforms();
        }

        public void MoveParcel()
        {
            if (shownOrder != OrderStatus.Carried) return;
            var eye = walker.Eyes.transform;
            // Start the whole physical box near the player's chest and sweep its real oriented dimensions
            // to the comfortable lower-right holding pose. A tiny sphere from the eye clips wide corners.
            var rotation=eye.rotation*Quaternion.Euler(4f,-13f,-3f);
            Vector3 start=eye.position-walker.transform.up*.40f;
            Vector3 desired=eye.TransformPoint(new Vector3(.20f,-.34f,.52f))+rotation*boxCenter;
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

        public static string Hint(ApartmentAction action, CareerProfile p)
        {
            if (p == null) return null;
            switch (action)
            {
                case ApartmentAction.Workstation:
                    return p.OrderStatus == OrderStatus.Carried ? "E   Установить микрофон" : "E   Сесть за компьютер";
                case ApartmentAction.Delivery:
                    return p.OrderStatus == OrderStatus.AtDoor ? "E   Взять посылку" : null;
                case ApartmentAction.Lamp: return p.LampOn ? "E   Выключить лампу" : "E   Включить лампу";
                default: return null;
            }
        }
    }
}
