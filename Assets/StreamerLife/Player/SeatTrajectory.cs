using System.Collections.Generic;
using UnityEngine;
using V3 = System.Numerics.Vector3;

namespace StreamerLifeTrue
{
    // Find a genuinely clear eye path rather than lerping through the chair back or desk.
    // Small waypoint graph runs once per use. Endpoints also have to pass collision tests.
    public sealed class SeatTrajectory
    {
        const float Clearance = .095f;
        readonly List<Vector3> points;
        readonly float length;
        readonly Quaternion startFacing, endFacing;
        readonly float duration;
        float time;
        SeatTrajectory(List<Vector3> route, float distance, Quaternion from, Quaternion to, bool reducedMotion)
        {
            points = route; length = distance; startFacing = from; endFacing = to;
            duration = reducedMotion ? 0f : Mathf.Clamp(.25f + distance / 3.2f, .34f, 1.15f);
        }

        public static bool TryPlan(Transform eyes, Vector3 destination, Quaternion facing,
            Transform seat, bool reducedMotion, out SeatTrajectory result)
        {
            result = null;
            if (!SeatPathSolver.Plan(N(eyes.position),N(destination),N(seat.position),N(seat.right),N(seat.forward),
                (a,b) => SegmentClear(U(a),U(b)), out var points, out var length)) return false;
            result = new SeatTrajectory(points.ConvertAll(U), length, eyes.rotation, facing, reducedMotion);
            return true;
        }
        static V3 N(Vector3 v) => new V3(v.x,v.y,v.z);
        static Vector3 U(V3 v) => new Vector3(v.X,v.Y,v.Z);

        static bool ClearPoint(Vector3 p) => !Physics.CheckSphere(p, Clearance, ApartmentWalker.SolidMask, QueryTriggerInteraction.Ignore);
        static bool SegmentClear(Vector3 a, Vector3 b)
        {
            var diff = b - a;
            return ClearPoint(b) && (diff.sqrMagnitude < .000001f ||
                !Physics.SphereCast(a, Clearance, diff.normalized, out _, diff.magnitude,
                    ApartmentWalker.SolidMask, QueryTriggerInteraction.Ignore));
        }
        public bool Advance(Transform eyes, float delta)
        {
            // Accessibility: no very fast involuntary camera flight if the player asked for less motion.
            // The chosen endpoint and route were verified exactly as in the animated mode.
            if(duration<=0f){eyes.SetPositionAndRotation(points[points.Count-1],endFacing);return true;}
            time += delta;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / duration));
            float remaining = length * t;
            Vector3 position = points[points.Count - 1];
            for (int i = 1; i < points.Count; ++i)
            {
                float extent = Vector3.Distance(points[i - 1], points[i]);
                if (remaining <= extent && extent > .00001f)
                {
                    position = Vector3.Lerp(points[i - 1], points[i], remaining / extent); break;
                }
                remaining -= extent;
            }
            eyes.SetPositionAndRotation(position, Quaternion.Slerp(startFacing, endFacing, t));
            return time >= duration;
        }
    }
}
