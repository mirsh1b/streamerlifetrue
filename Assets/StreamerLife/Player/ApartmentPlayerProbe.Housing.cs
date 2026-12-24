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
        bool AimAtReachablePackage(FoodPortionVisual food,Transform shelf)
        {
            Vector3 front=Vector3.ProjectOnPlane(shelf.forward,Vector3.up).normalized;
            Vector3 side=Vector3.ProjectOnPlane(shelf.right,Vector3.up).normalized;
            int free=0,within=0,firstHit=0;float ground=apartment.Layout.Spawn.position.y;
            var last="none";
            foreach(float depth in new[]{.64f,.74f,.84f,.94f})
                foreach(float offset in new[]{0f,-.12f,.12f,-.24f,.24f})
                {
                    Vector3 candidate=shelf.position+front*depth+side*offset;candidate.y=ground;
                    if(!ApartmentWalker.TryFreeFloor(candidate,out var safe))continue;
                    free++;
                    Vector3 delta=safe-shelf.position;if(!FridgeAccessGeometry.WithinReach(delta.x,delta.z))continue;
                    within++;
                    var point=food.transform.position;
                    Vector3 look=point-safe;look.y=0;if(look.sqrMagnitude<.00001f)continue;
                    Flow.Player.Place(safe,Quaternion.LookRotation(look).eulerAngles.y);
                    var eye=Flow.Player.Eyes.transform;eye.rotation=Quaternion.LookRotation(point-eye.position,Vector3.up);
                    Physics.SyncTransforms();
                    if(Physics.Raycast(eye.position,eye.forward,out var obstruction,1.8f,ApartmentWalker.SolidMask,QueryTriggerInteraction.Ignore))
                        last=obstruction.collider.name;
                    var hit=WorldActionTarget.Aim(Flow.Player.Eyes);
                    if(hit==null||hit.Action!=ApartmentAction.FridgeFood||hit.transform!=food.transform)continue;
                    firstHit++;
                    report.AppendLine("Reachable exact package: stance "+depth+" forward / "+offset+" side; first hit "+last);
                    return true;
                }
            report.AppendLine("Package first-hit search: free="+free+", within gameplay reach="+within+", exact hits="+firstHit+", last collider="+last);
            return false;
        }
        IEnumerator VerifySleepAndDestroyedOverlay()
        {
            // A native physical bed must open the actual choice; use the same Enter command
            // as a player. The initial isolated career is not fully rested.
            var career=Career;double before=career.WorldMinutes,energy=career.Energy01;float began=Time.realtimeSinceStartup;
            Check(energy<.97&&!career.Profile.HoldingFood,"native sleep fixture is eligible");
            bool bed=false;
            foreach(var shape in apartment.Layout.BedSide.GetComponentsInChildren<BoxCollider>())
                if(AimFor(shape.bounds.center,ApartmentAction.SleepBed,false)){bed=true;break;}
            Check(bed&&Flow.TryUseFocusedObject(),"actual first-hit bed starts duration selection");
            Check(Flow.TryConfirmSleep()&&!Flow.TryConfirmSleep(),"normal Enter starts exactly one rest gesture");
            yield return WaitForHomeState(()=>career.WorldMinutes>=before+359.9,"actual sleep midpoint adds six game hours");
            yield return SettleHomeGesture();
            double awakeBound=(Time.realtimeSinceStartup-began)*StreamRules.SimulatedMinutesPerFullStream/StreamRules.DurationSeconds+.5;
            Check(career.Profile.SavedEnergy>energy&&career.WorldMinutes<=before+360+awakeBound,
                "rest restores energy once; only actual elapsed awake clock may add time beyond six hours");
            // Deliberately exercise the actual observed teardown ordering (independent overlay
            // Canvas destroyed before GameFlow). Disable only this isolated controller first
            // so we do not create a made-up Update race in the fixture.
            Canvas owned=null;
            foreach(var item in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
                if(item.name=="Окна и подсказки квартиры"){Check(owned==null,"single owned overlay before teardown");owned=item;}
            Check(owned!=null,"actual sleep overlay was present");
            Flow.enabled=false;Destroy(owned.gameObject);yield return null;
            Check(owned==null,"Unity actually destroyed the overlay before controller teardown");
            int errors=0;Application.LogCallback observe=(condition,stack,type)=>{if(type==LogType.Exception)errors++;};
            Application.logMessageReceived+=observe;
            try{yield return Reload();}finally{Application.logMessageReceived-=observe;}
            Check(errors==0,"native teardown/reconstruction after destroyed overlay raises no Unity exception");
        }
        private IEnumerator HousingJourney()
        {
            var career=Career;var rig=Rig;var eye=Flow.Player.Eyes;
            string careerId=career.Profile.CareerId;long balance=career.Profile.Balance;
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
                    {
                        if(!AimAtReachablePackage(food,apartment.Layout.FridgeShelf))continue;
                        // Capture the actual unoccluded package, without consuming it or altering geometry.
                        yield return Capture("fridge-first-hit-"+food.transform.GetSiblingIndex());
                        // Capture can span a frame; restore a real first-hit stance before the exact E command.
                        if(AimAtReachablePackage(food,apartment.Layout.FridgeShelf)&&Flow.TryUseFocusedObject()){picked=true;break;}
                        yield return null; // one action attempt per frame, just as gameplay
                    }
                    Check(picked,"take uses first-hit reach to a real package; no direct domain grant");
                    yield return WaitForHomeState(()=>career.Profile.HoldingFood,"pickup crossed the hand/shelf contact");
                    Check(career.Profile.FridgePortions==shelfStart-1,"one package leaves shared inventory");
                    yield return WaitForHomeState(()=>Flow.Player.Eyes.GetComponentInChildren<FoodPortionVisual>()!=null,
                        "held physical portion is now parented to the actual player");
                    yield return Capture("food-held-contact");
                    yield return SettleHomeGesture();
                }
                else
                {
                    Check(career.Profile.HoldingFood&&career.Profile.FridgePortions==shelfStart-1,
                        "carrying a portion across the free door does not restock or erase it");
                    Check(Flow.TryEatFromHand()&&!Flow.TryEatFromHand(),"regular eat command cannot start twice");
                    yield return WaitForHomeState(()=>!career.Profile.HoldingFood,"actual animation crossed the bite marker");
                    var biteVisual=Flow.Player.Eyes.GetComponentInChildren<FoodPortionVisual>();
                    Check(biteVisual!=null&&biteVisual.gameObject.activeInHierarchy&&biteVisual.Spoon!=null,
                        "actual bite frame retains real physical packaging and spoon before lowering");
                    yield return Capture("food-bite-contact");
                    yield return SettleHomeGesture();
                    Check(!Flow.TryEatFromHand()&&career.Profile.FridgePortions==shelfStart-1,"finished bite cannot consume another portion");
                }
            }
            yield return VerifySleepAndDestroyedOverlay();
            Check(Career.Profile.FridgePortions==shelfStart-1&&Career.Profile.FoodEaten==1&&!Career.Profile.HoldingFood,
                "pickup/eating receipt survived actual teardown and reload");
            Check(Career.Profile.CareerId==careerId && Career.Profile.CurrentHomeId==CareerProfile.StarterHomeId &&
                apartment.Layout.Root.GetComponent<StarterDormShell>()!=null,"same saved dwelling and career after process fixture reconstruction");
        }
    }
}
#endif
