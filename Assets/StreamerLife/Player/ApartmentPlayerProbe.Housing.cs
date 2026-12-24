#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;

namespace StreamerLifeTrue
{
    internal sealed partial class ApartmentPlayerProbe
    {
        IEnumerator WaitForHomeState(System.Func<bool> predicate,string reason)
        {
            int frames=0;float deadline=Time.realtimeSinceStartup+12f;
            while(!predicate()&&(frames<32||Time.realtimeSinceStartup<deadline)){frames++;yield return null;}
            Check(predicate(),reason);
        }
        IEnumerator SettleHomeGesture()
        {
            float elapsed=0;while(elapsed<3f){yield return null;elapsed+=Mathf.Clamp(Time.unscaledDeltaTime,0,.1f);}
        }
        private IEnumerator HousingJourney()
        {
            var career=Career;var rig=Rig;var eye=Flow.Player.Eyes;
            string careerId=career.Profile.CareerId;int balance=career.Profile.Balance;
            Check(career.Profile.CurrentHomeId==CareerProfile.StarterHomeId,"new profile lives in the actual starter dorm");
            Check(apartment.Layout.Root.GetComponent<StarterDormShell>()!=null,"active interior is Warm Dorm geometry");
            yield return Capture("dorm-entry");
            int shelfStart=career.Profile.FridgePortions;
            foreach(bool comfort in new[]{true,false}){
                var former=apartment.Layout;
                Check(AimFor(former.Door.position+Vector3.up*1.13f,ApartmentAction.TestHomeDoor,false),"actual nearby entrance panel first-hit");
                Check(Flow.TryUseFocusedObject(),"real E command enters the other apartment");
                Check(!Flow.TryUseFocusedObject(),"same E cannot bounce back on the same frame");
                yield return null;yield return null;
                Check(ReferenceEquals(career,Career)&&ReferenceEquals(rig,Rig)&&ReferenceEquals(eye,Flow.Player.Eyes),
                    "identical career, rig and main camera across door");
                Check((Career.Profile.CurrentHomeId==CareerProfile.ComfortHomeId)==comfort &&
                    !former.Root.gameObject.activeSelf && apartment.Layout.Root.gameObject.activeSelf,"exactly the destination is presented");
                Check(Career.Profile.CareerId==careerId && Career.Profile.Balance==balance,"free passage retains identity and balance");
                Check(Flow.Mode==ApartmentMode.Walking && ApartmentWalker.TryFreeFloor(Flow.Player.transform.position,out _),
                    "player arrived at clear destination floor");
                Check(Flow.Player.GetComponentsInChildren<AudioListener>(true).Length==1 &&
                    Rig.transform.IsChildOf(apartment.Layout.Desk),"single listener and retained workstation on destination mount");
                Check(apartment.Layout.BedSide.GetComponentInChildren<BoxCollider>()!=null &&
                    apartment.Layout.FridgeDoor.GetComponentInChildren<BoxCollider>()!=null,"real physical bed and fridge door available");
                var bed=apartment.Layout.BedSide.GetComponent<WorldActionTarget>();
                var door=apartment.Layout.FridgeDoor.GetComponent<WorldActionTarget>();
                Check(bed!=null&&bed.Action==ApartmentAction.SleepBed&&door!=null&&door.Action==ApartmentAction.FridgeDoor,
                    "active home binds the real bed and its real fridge hinge");
                if(comfort)
                {
                    yield return Capture("comfort-entry");
                    var panel=apartment.Layout.FridgeDoor.GetComponentInChildren<BoxCollider>();var closed=door.transform.localRotation;
                    Check(AimFor(panel.bounds.center,ApartmentAction.FridgeDoor,false)&&Flow.TryUseFocusedObject(),
                        "real reachable fridge leaf accepts the same E as the player");
                    yield return WaitForHomeState(()=>Quaternion.Angle(closed,door.transform.localRotation)>72f,"fridge opened on its pivot");
                    var shelf=apartment.Layout.FridgeShelf.GetComponentsInChildren<FoodPortionVisual>();
                    Check(shelf.Length==shelfStart,"visible packages match the inventory in the necessary fixture");
                    bool picked=false;
                    foreach(var food in shelf)
                        if(AimFor(food.transform.position,ApartmentAction.FridgeFood,false)&&Flow.TryUseFocusedObject()){picked=true;break;}
                    Check(picked,"take uses first-hit reach to a real package; no direct domain grant");
                    yield return WaitForHomeState(()=>career.Profile.HoldingFood,"pickup crossed the hand/shelf contact");
                    Check(career.Profile.FridgePortions==shelfStart-1,"one package leaves shared inventory");
                    yield return WaitForHomeState(()=>Flow.Player.Eyes.GetComponentInChildren<FoodPortionVisual>()!=null,
                        "held physical portion is now parented to the actual player");
                    yield return SettleHomeGesture();
                }
                else
                {
                    Check(career.Profile.HoldingFood&&career.Profile.FridgePortions==shelfStart-1,
                        "carrying a portion across the free door does not restock or erase it");
                    Check(Flow.TryEatFromHand()&&!Flow.TryEatFromHand(),"regular eat command cannot start twice");
                    yield return WaitForHomeState(()=>!career.Profile.HoldingFood,"actual animation crossed the bite marker");
                    yield return SettleHomeGesture();
                    Check(!Flow.TryEatFromHand()&&career.Profile.FridgePortions==shelfStart-1,"finished bite cannot consume another portion");
                }
            }
            yield return Reload();
            Check(Career.Profile.CareerId==careerId && Career.Profile.CurrentHomeId==CareerProfile.StarterHomeId &&
                apartment.Layout.Root.GetComponent<StarterDormShell>()!=null,"same saved dwelling and career after process fixture reconstruction");
        }
    }
}
#endif
