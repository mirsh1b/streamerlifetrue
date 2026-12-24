using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Projects a persisted order status into the room. One physical box across all order states.
    internal sealed class ApartmentPresentation
    {
        Transform parcelLocation;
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
        readonly Action refreshReflections;
        readonly PresentationRevision projection=new PresentationRevision();
        public int PresentationVersion=>projection.Version;
        public string Goal { get; private set; }
        bool? shownInstalled;
        ParcelPlace shownPlace;
        bool? shownEvening;

        public ApartmentPresentation(Transform parcelAnchor, ApartmentWalker player,
            WorkstationRig workstation, Action<bool> setEvening, Action<int> setWallPaint, Action<int> setFloorFinish, Action<int> setCeilingPaint, Action<int> setCurtainFinish, Action refreshReflections=null)
        {
            walker = player; rig = workstation; parcelLocation = parcelAnchor;
            evening=setEvening;this.refreshReflections=refreshReflections;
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
            using var measured=ApartmentPerf.Projection.Auto();
            var profile=service.Profile;
            bool live=service.IsBroadcastLive;
            // Keep the visual repair path if an external engine destruction removes pending parcel.
            bool missingParcel=shownPlace!=ParcelPlace.Hidden&&!parcel;
            if(!projection.Needs(profile,live,missingParcel))return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ApartmentPerf.ActualProjectionApplies++;
#endif
            Apply(new PresentationSnapshot(profile,live));
            projection.Applied(profile,live);
        }
        void Apply(PresentationSnapshot next)
        {
            Goal=next.Goal;
            if(shownEvening!=next.Evening){shownEvening=next.Evening;evening?.Invoke(next.Evening);}
            bool switched=shownInstalled!=next.Installed;
            if(switched){rig.SetMicrophoneInstalled(next.Installed);shownInstalled=next.Installed;}
            bool deskChanged=appearance.Apply(next.Wall,next.Desk,next.Live,switched,next.Floor,next.Ceiling,next.Curtain);
            bool matChanged=shownMat!=next.MatSku;
            if(matChanged){rig.SetMousepad(next.MatSku);shownMat=next.MatSku;}
            // One on-demand cube refresh for a real equipment/desk-finish save. No refresh on
            // camera motion, streaming mic animation, idle frames or unchanged settings.
            if(switched||deskChanged||matChanged)refreshReflections?.Invoke();
            var change=ParcelProjection.Decide(parcel!=null,parcelSku,shownPlace,next.ParcelSku,next.Place);
            if(change==ParcelChange.None)return;
            if(change==ParcelChange.Remove){ClearParcel();shownPlace=ParcelPlace.Hidden;return;}
            if(change==ParcelChange.Create)MakeParcel(next.ParcelSku);
            shownPlace=next.Place;bool carried=next.Place==ParcelPlace.Hands;
            parcel.SetActive(false);
            parcel.transform.SetParent(carried?walker.Eyes.transform:parcelLocation,false);
            parcel.transform.SetLocalPositionAndRotation(Vector3.zero,carried?Quaternion.identity:DockRotation());
            foreach(var collider in boxColliders)collider.enabled=!carried;
            if(carried)MoveParcel();else ShowBox(true);
            parcel.SetActive(true);Physics.SyncTransforms();
        }

        public void MoveParcel()
        {
            using var measured=ApartmentPerf.Parcel.Auto();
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

        Quaternion DockRotation()=>DeliveryCard.For(parcelSku).DockLengthwise&&parcelLocation&&
            parcelLocation.GetComponentInParent<StarterDormShell>()?Quaternion.Euler(0,90,0):Quaternion.identity;
        internal void MoveDeliveryShelf(Transform next)
        {
            parcelLocation=next;
            if (parcel && shownPlace==ParcelPlace.Door) {
                parcel.transform.SetParent(next,false);
                parcel.transform.SetLocalPositionAndRotation(Vector3.zero,DockRotation());
            }
        }
        public void Dispose()=>ClearParcel();

        public static string Hint(ApartmentAction action, CareerProfile p)
        {
            if (p == null) return null;
            switch (action)
            {
                case ApartmentAction.Workstation:
                    return p.ActiveDeliveryStatus==OrderStatus.Carried
                        ?DeliveryCard.For(p.DeliveryProductId).InstallHint
                        :"E   Сесть за компьютер";
                case ApartmentAction.TestHomeDoor:
                    return "E   Перейти в другую квартиру · бесплатно";
                case ApartmentAction.Delivery:
                    return p.ActiveDeliveryStatus==OrderStatus.AtDoor
                        ?DeliveryCard.For(p.DeliveryProductId).PickupHint : null;
                default: return null;
            }
        }
    }
}
