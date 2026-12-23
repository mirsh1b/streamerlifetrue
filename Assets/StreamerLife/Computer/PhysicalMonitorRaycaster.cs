using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // Reject only hits belonging to this Canvas. The coarse outer collider on the real monitor
    // encloses its own glass; treating it as normal 3D blocking would make every button inaccessible.
    internal sealed class PhysicalMonitorRaycaster : GraphicRaycaster
    {
        internal Transform ExemptMonitor;
        private readonly RaycastHit[] obstacles=new RaycastHit[24];
        public override void Raycast(PointerEventData data,List<RaycastResult> results)
        {
            int start=results.Count;
            base.Raycast(data,results);
            if(results.Count==start || ExemptMonitor==null)return;
            var cam=eventCamera;if(cam==null)return; // direct screen is not part of room physics.
            var result=results[start];
            // Use the display-relative screen coordinates and exact plane distance already computed
            // by uGUI, including camera clip plane, tilted glass and non-primary display handling.
            var ray=cam.ScreenPointToRay(result.screenPosition);
            float travel=result.distance-.0005f;if(travel<=0)return;
            var scene=gameObject.scene.GetPhysicsScene();if(!scene.IsValid())return;
            int n=scene.Raycast(ray.origin,ray.direction,obstacles,travel,cam.cullingMask&Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            bool blocked=n>=obstacles.Length;
            for(int i=0;i<n&&!blocked;i++){
                var hit=obstacles[i].collider;if(hit==null)continue;var t=hit.transform;
                if(t!=ExemptMonitor&&!t.IsChildOf(ExemptMonitor))blocked=true;
            }
            if(blocked)results.RemoveRange(start,results.Count-start);
        }
    }
}
