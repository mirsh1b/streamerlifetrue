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
        readonly Action<bool> evening, lamp;
        OrderStatus? shownOrder;
        bool? shownEvening, shownLamp;

        public ApartmentPresentation(Transform parcelAnchor, Transform lightSwitch, ApartmentWalker player,
            WorkstationRig workstation, Action<bool> setEvening, Action<bool> setLamp)
        {
            walker = player; rig = workstation; parcelLocation = parcelAnchor;
            evening = setEvening; lamp = setLamp;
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
            parcel.SetActive(false);
        }

        public void Sync(CareerProfile profile)
        {
            if (profile == null) return;
            if (shownEvening != profile.Evening) { shownEvening = profile.Evening; evening?.Invoke(profile.Evening); }
            if (shownLamp != profile.LampOn) { shownLamp = profile.LampOn; lamp?.Invoke(profile.LampOn); }
            var order = profile.OrderStatus;
            if (shownOrder == order) return;
            shownOrder = order;
            rig.SetMicrophoneInstalled(order == OrderStatus.Installed);
            bool carried = order == OrderStatus.Carried;
            // Keep the unpacked equipment a single object, never instantiate on every reload or frame.
            parcel.SetActive(false);
            parcel.transform.SetParent(carried ? walker.Eyes.transform : parcelLocation, false);
            parcel.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (var collider in boxColliders) collider.enabled = !carried;
            if (carried) MoveParcel();
            parcel.SetActive(carried || order == OrderStatus.AtDoor);
            Physics.SyncTransforms();
        }

        public void MoveParcel()
        {
            if (shownOrder != OrderStatus.Carried) return;
            var eye = walker.Eyes.transform;
            // Lower right corner, no floating parcel across the entire field of view.
            Vector3 offset = new Vector3(.20f, -.34f, .52f);
            var delta = eye.TransformVector(offset); float length = delta.magnitude;
            if (Physics.SphereCast(eye.position, .155f, delta.normalized, out var hit, length,
                ApartmentWalker.SolidMask, QueryTriggerInteraction.Ignore))
                length = Mathf.Max(.12f, hit.distance - .025f);
            parcel.transform.SetPositionAndRotation(eye.position + delta.normalized * length,
                eye.rotation * Quaternion.Euler(4f, -13f, -3f));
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
