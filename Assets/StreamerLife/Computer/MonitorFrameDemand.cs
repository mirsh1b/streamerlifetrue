using UnityEngine;

namespace StreamerLifeTrue
{
    // Actual eye and actual in-world monitor anchor, not a guessed player-facing direction.
    // No allocations, secondary camera, GPU readback, occlusion query, simulation pause or UI input changes.
    internal static class MonitorFrameDemand
    {
        internal static bool PotentiallyVisible(Camera camera,Transform screen,float width,float height,bool direct)
        {
            if(direct||!camera||!camera.isActiveAndEnabled||!screen||!screen.gameObject.activeInHierarchy||
                width<=0||height<=0||float.IsNaN(width)||float.IsNaN(height)||float.IsInfinity(width)||float.IsInfinity(height))return true;
            float x=width*.5f,y=height*.5f;
            // Exactly the active physical canvas plane, including its established -2mm offset.
            return MonitorDemandPolicy.MightBeVisible(false,true,camera.nearClipPlane,
                Project(camera,screen,-x,-y),Project(camera,screen,-x,y),Project(camera,screen,x,y),Project(camera,screen,x,-y));
        }
        static GlassProjectionPoint Project(Camera camera,Transform screen,float x,float y)
        {
            var v=camera.WorldToViewportPoint(screen.TransformPoint(new Vector3(x,y,-.002f)));
            return new GlassProjectionPoint(v.x,v.y,v.z);
        }
    }
}
