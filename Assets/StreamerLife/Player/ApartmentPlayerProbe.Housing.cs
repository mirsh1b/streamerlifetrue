#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using UnityEngine;

namespace StreamerLifeTrue
{
    internal sealed partial class ApartmentPlayerProbe
    {
        private IEnumerator HousingJourney()
        {
            var career=Career;var rig=Rig;var eye=Flow.Player.Eyes;
            string careerId=career.Profile.CareerId;int balance=career.Profile.Balance;
            Check(career.Profile.CurrentHomeId==CareerProfile.StarterHomeId,"new profile lives in the actual starter dorm");
            Check(apartment.Layout.Root.GetComponent<StarterDormShell>()!=null,"active interior is Warm Dorm geometry");
            yield return Capture("dorm-entry");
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
                if(comfort)yield return Capture("comfort-entry");
            }
            yield return Reload();
            Check(Career.Profile.CareerId==careerId && Career.Profile.CurrentHomeId==CareerProfile.StarterHomeId &&
                apartment.Layout.Root.GetComponent<StarterDormShell>()!=null,"same saved dwelling and career after process fixture reconstruction");
        }
    }
}
#endif
