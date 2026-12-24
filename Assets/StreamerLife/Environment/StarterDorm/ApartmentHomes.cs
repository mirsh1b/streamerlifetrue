using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    // Only the active dwelling presents; destinations are enabled synchronously long enough
    // to physics-check the real spawn BEFORE changing wallet/save/player. No restart and no
    // duplicated simulation, desktop, camera, audio listener, workstation or holdings.
    internal sealed class ApartmentHomes
    {
        private readonly Transform parent;
        private readonly ApartmentLayout comfort;
        private readonly WorkstationRig rig;
        private readonly Action<ApartmentLayout> assign;
        private ApartmentLayout dorm;
        internal ApartmentLayout Active {get;private set;}
        internal bool InDorm => dorm!=null && ReferenceEquals(Active,dorm);
        internal ApartmentHomes(Transform parent, ApartmentLayout comfort, WorkstationRig rig, Action<ApartmentLayout> assign)
        {
            this.parent=parent;this.comfort=comfort;this.rig=rig;this.assign=assign;
            Active=comfort;WorldActionTarget.Bind(comfort.Door,ApartmentAction.TestHomeDoor);
        }
        // Probe and populate all resources up front; do not allow save failures to move the
        // player or leave two lit rooms behind. Caller finalizes movement at the returned floor.
        internal bool Choose(bool wantDorm,Func<bool> persist,out Vector3 floor,out string error)
        {
            floor=default;error=null;ApartmentLayout next=null;
            try {
                if(wantDorm && dorm==null){
                    dorm=ApartmentFactory.BuildDorm(parent);
                    WorldActionTarget.Bind(dorm.Door,ApartmentAction.TestHomeDoor);
                }
                next=wantDorm?dorm:comfort;next.Root.gameObject.SetActive(true);
                Physics.SyncTransforms();
                if(!ApartmentWalker.TryFreeFloor(next.Spawn.position,out floor)){
                    error="У двери нет свободного места.";return false;
                }
                if(persist!=null && !persist())return false;
                if(next!=Active){
                    // The desktop's canvases, screens, colliders and any installed equipment
                    // already reference these same child Transforms. Do not recreate them.
                    rig.transform.SetParent(next.Desk,false);
                    rig.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                    var prior=Active;Active=next;assign(next);prior.Root.gameObject.SetActive(false);
                }
                return true;
            }
            catch(Exception ex) {error="Не удалось подготовить комнату.";Debug.LogException(ex);return false;}
            finally {if(next!=null&&next!=Active)next.Root.gameObject.SetActive(false);}
        }
    }
}
