#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StreamerLifeTrue
{
    internal sealed partial class ApartmentPlayerProbe
    {
        IEnumerator EquipmentJourney()
        {
            // New isolated fixture: actual deterministic simulated tips fund real purchases.
            // These accelerated QA-only seeds are not used in the ordinary runtime and are not
            // represented as a played or rendered FPS match.
            Flow.StartCareer(true);yield return null;yield return Seat();
            Check(Career.Profile.HasSatAtDesk,"physical seat records real persisted milestone");
            Check(Career.ActiveSession==null&&Career.Profile.History.Count==0,
                "fresh career after the previous live result has no inherited broadcast");
            yield return SettleView();
            Canvas.ForceUpdateCanvases();
            var fresh=DesktopCanvas();
            var start=ButtonNamed(fresh,"Начать эфир");
            var stand=ButtonNamed(fresh,"Назад");
            Check(start.IsInteractable()&&TopHit(fresh,start,PointerFor(fresh,start)),
                "new career shows actual clickable Studio start rather than old recap");
            Check(stand.IsInteractable()&&TopHit(fresh,stand,PointerFor(fresh,stand)),
                "new career presents actual unoccluded stand action");
            Check(Flow.RequestStandAtComputer(),"player can leave physical monitor; mode="+Flow.Mode+
                ", paused="+Flow.IsPaused+", projection="+Flow.ComputerView+", live="+Career.IsBroadcastLive);
            yield return WaitMode(ApartmentMode.Walking);
            foreach(int seed in new[]{403,7674,10498,15007}) EarnFixture(seed);
            Check(Career.WithdrawDonations()&&Career.Profile.Balance>=StreamRules.MicrophonePrice+DeskMatCatalog.Get("mat_small_ink").PriceRubles,
                "isolated real simulation and withdrawal fund the dual delivery fixture");
            long wallet=Career.Profile.Balance;
            Check(Career.PurchaseMicrophone(),"real domain order for the physical microphone");
            Check(!Career.PurchaseDeskMat("mat_small_ink")&&Career.Profile.Balance==wallet-StreamRules.MicrophonePrice,
                "one pending order blocks a second purchase without extra debit");
            yield return null;
            var micPackage=OnlyParcel();
            Check(Career.Profile.PendingDeliveryKind==DeliveryKind.Microphone,"door parcel is actual ordered microphone");
            var micSize=BoxSize(micPackage);
            yield return PickUp(micPackage);
            yield return PerformanceWindow("carried-idle",48);
            Check(Career.Profile.ActiveDeliveryStatus==OrderStatus.Carried,"real E pickup persists Carried");
            yield return Reload();
            Check(Career.Profile.PendingDeliveryKind==DeliveryKind.Microphone&&Career.Profile.ActiveDeliveryStatus==OrderStatus.Carried,
                "reloaded actual career retains carried microphone");
            Check(OnlyParcel().transform.IsChildOf(Flow.Player.Eyes.transform),"reloaded physical box is in hands, not at door");
            yield return InstallAtDesk();
            Check(Career.Profile.UpgradedMicrophone&&Rig.NewMicrophone.gameObject.activeSelf&&!Rig.OldMicrophone.gameObject.activeSelf,
                "real installation swaps physical microphone only");
            Check(Career.Profile.EquippedDeskMatId==DeskMatCatalog.StarterId&&ParcelCount()==0,"mic order leaves original mat and no parcel");

            Check(Career.PurchaseDeskMat("mat_small_ink"),"another real product order once delivery slot is free");
            yield return null;
            var small=OnlyParcel();var smallSize=BoxSize(small);
            Check(smallSize.y<micSize.y*.8f,"small mat has its own smaller physical package");
            yield return PickUp(small);yield return InstallAtDesk();
            Check(Career.Profile.UpgradedMicrophone&&Career.Profile.EquippedDeskMatId=="mat_small_ink"&&
                Rig.EquippedDeskMatId=="mat_small_ink"&&ParcelCount()==0,"small fabric installed without disturbing mic");
            Check(Career.Profile.Balance==wallet-StreamRules.MicrophonePrice-DeskMatCatalog.Get("mat_small_ink").PriceRubles,
                "exact two actual purchase debits after both physical installations");
            yield return Reload();
            Check(Career.Profile.UpgradedMicrophone&&Rig.NewMicrophone.gameObject.activeSelf&&
                Career.Profile.EquippedDeskMatId=="mat_small_ink"&&Rig.EquippedDeskMatId=="mat_small_ink"&&ParcelCount()==0,
                "real reconstruction retains both physical purchased goods");

            Flow.StartCareer(true);yield return null;
            const string wide="mat_desk_wave";
            float before=Rig.ScreenCenter.position.y;
            Check(Career.PurchaseDeskMat(wide),"wide mat purchase from a new isolated career");
            yield return null;
            var large=OnlyParcel();var largeSize=BoxSize(large);
            Check(largeSize.x>smallSize.x*1.35f&&largeSize.y<micSize.y,
                "large mat uses differently proportioned physical package");
            yield return PickUp(large);yield return InstallAtDesk();
            Check(Rig.EquippedDeskMatId==wide&&Career.Profile.EquippedDeskMatId==wide&&!Career.Profile.UpgradedMicrophone,
                "wide real cloth installed with old mic retained");
            Check(Rig.ScreenCenter.position.y-before>.0025f,"installed desk cloth raises the real monitor anchor");
            yield return Seat();yield return SettleView();
            CheckProjection(false,Flow.Player.Eyes.transform.position);
            yield return Capture("wide-mat-seated");
            Check(Flow.RequestStandAtComputer(),"standing after whole-desk mat remains safe");
            yield return WaitMode(ApartmentMode.Walking);
            yield return Reload();
            Check(Career.Profile.EquippedDeskMatId==wide&&Rig.EquippedDeskMatId==wide&&ParcelCount()==0,
                "wide physical mat retained after actual scene rebuild");
        }
        void EarnFixture(int seed)
        {
            Check(Career.StartStream(seed)&&Career.SetMicGain(.55),"QA-only real simulated earnings seed");
            for(int step=0;step<1500&&Career.ActiveSession!=null;step++)
            {
                Career.Advance(.1);var session=Career.ActiveSession;if(session==null)break;
                if(step%5==0)Career.RecordFpsShot(true,step%15==0,step%25==0);
                if((step+1)%350==0)Career.RecordFpsRound(true,0);
                if(session.ActiveQuestion!=null)Career.AnswerQuestion();
            }
            Check(Career.ActiveSession==null,"QA stream settlement actually persisted");
        }
        IEnumerator Reload()
        {
            var former=apartment;
            Check(string.Equals(former.IsolatedSaveDirectory,preparedSlot,StringComparison.OrdinalIgnoreCase),
                "reload destroys only the isolated test composition");
            Destroy(former.gameObject);yield return null;yield return null;
            var root=new GameObject("STL isolated reload");root.SetActive(false);
            apartment=root.AddComponent<ApartmentBootstrap>();apartment.IsolatedSaveDirectory=preparedSlot;
            root.SetActive(true);yield return null;
            yield return Focused();VerifyComposition(true);
            Flow.ContinuePlay();yield return null;
            Check(Flow.Mode==ApartmentMode.Walking&&!Flow.IsPaused,"real Continue loads the isolated saved world");
        }
        IEnumerable<Vector3> ApproachCandidates(Vector3 point,bool desk)
        {
            if(desk)yield return Rig.StandExit.position;
            float ground=apartment.Layout.Spawn.position.y;
            foreach(float radius in new[]{.72f,.95f,1.15f})
                for(int direction=0;direction<8;direction++)
                {
                    float angle=direction*Mathf.PI/4;
                    yield return new Vector3(point.x+radius*Mathf.Cos(angle),ground,point.z+radius*Mathf.Sin(angle));
                }
        }
        bool AimFor(Vector3 point,ApartmentAction action,bool desk)
        {
            foreach(var candidate in ApproachCandidates(point,desk))
            {
                if(!ApartmentWalker.TryFreeFloor(candidate,out var safe))continue;
                Vector3 look=point-safe;look.y=0;
                if(look.sqrMagnitude<.00001f)continue;
                float yaw=Quaternion.LookRotation(look).eulerAngles.y;
                // Only arrange the isolated test player's starting pose. Actual gameplay action below
                // still uses the real collision-bound first-hit ray, distance and current state.
                Flow.Player.Place(safe,yaw);
                var dir=point-Flow.Player.Eyes.transform.position;
                Flow.Player.Eyes.transform.rotation=Quaternion.LookRotation(dir,Vector3.up);
                Physics.SyncTransforms();
                var hit=WorldActionTarget.Aim(Flow.Player.Eyes);
                if(hit!=null&&hit.Action==action)return true;
            }
            return false;
        }
        IEnumerator Seat()
        {
            yield return Focused();
            Check(Flow.Mode==ApartmentMode.Walking,"seat request originates while walking");
            Check(AimFor(Rig.Keyboard.position+Vector3.up*.02f,ApartmentAction.Workstation,true),"actual nearby workstation collider aim");
            Check(Flow.TryUseFocusedObject(),"real E path starts seating");
            Check(!Flow.TryUseFocusedObject(),"one frame cannot trigger same physical action twice");
            yield return WaitMode(ApartmentMode.Computer);
            Check(Vector3.Distance(Flow.Player.Eyes.transform.position,Rig.SeatEye.position)<.075f,"real collision-aware seated eye arrives at chair");
        }
        IEnumerator WaitMode(ApartmentMode mode)
        {
            float timeout=Time.realtimeSinceStartup+5f;
            while(Flow.Mode!=mode&&Time.realtimeSinceStartup<timeout)yield return null;
            Check(Flow.Mode==mode,"real transition completes: "+mode);
            yield return null;
        }
        int ParcelCount()
        {
            int count=0;
            foreach(var target in UnityEngine.Object.FindObjectsByType<WorldActionTarget>(FindObjectsInactive.Exclude))
                if(target.Action==ApartmentAction.Delivery)count++;
            return count;
        }
        WorldActionTarget OnlyParcel()
        {
            WorldActionTarget parcel=null;
            foreach(var target in UnityEngine.Object.FindObjectsByType<WorldActionTarget>(FindObjectsInactive.Exclude))
                if(target.Action==ApartmentAction.Delivery)
                {
                    if(parcel!=null)throw new InvalidOperationException("Duplicate live delivery bodies.");
                    parcel=target;
                }
            Check(parcel!=null,"one real visible delivery body");return parcel;
        }
        static Vector3 BoxSize(WorldActionTarget parcel)
        {
            var box=parcel.GetComponent<BoxCollider>();
            if(!box)throw new InvalidOperationException("Actual delivery is missing box collider.");
            return Vector3.Scale(box.size,box.transform.lossyScale);
        }
        IEnumerator PickUp(WorldActionTarget parcel)
        {
            yield return Focused();
            var box=parcel.GetComponent<BoxCollider>();
            Check(box&&box.enabled&&AimFor(box.bounds.center,ApartmentAction.Delivery,false),"real door package collision and sight");
            Check(Flow.TryUseFocusedObject(),"E picks up actual physical parcel");
            Check(!Flow.TryUseFocusedObject(),"duplicate same-frame E cannot pick up/consume again");
            yield return null;
            Check(Career.Profile.ActiveDeliveryStatus==OrderStatus.Carried&&OnlyParcel()==parcel&&
                parcel.transform.IsChildOf(Flow.Player.Eyes.transform)&&!box.enabled,"same parcel moves to carried pose with own collision disabled");
        }
        IEnumerator InstallAtDesk()
        {
            yield return Focused();
            Check(Career.Profile.ActiveDeliveryStatus==OrderStatus.Carried,"actual carried state required");
            Check(AimFor(Rig.Keyboard.position+Vector3.up*.02f,ApartmentAction.Workstation,true),"actual desk interaction while carrying");
            Check(Flow.TryUseFocusedObject(),"E installs actual ordered product at desk");
            Check(!Flow.TryUseFocusedObject(),"duplicate same-frame install cannot seat/charge/consume again");
            yield return null;
            Check(Flow.Mode==ApartmentMode.Walking&&Career.Profile.PendingDeliveryKind==DeliveryKind.None&&ParcelCount()==0,
                "installation consumes only real pending parcel and keeps player on floor");
        }
    }
}
#endif
