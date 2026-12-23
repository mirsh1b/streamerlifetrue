using System.Collections.Generic;
using UnityEngine;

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
            duration = reducedMotion ? .08f : Mathf.Clamp(.25f + distance / 3.2f, .34f, 1.15f);
        }

        public static bool TryPlan(Transform eyes, Vector3 destination, Quaternion facing,
            Transform seat, bool reducedMotion, out SeatTrajectory result)
        {
            result = null;
            var from = eyes.position;
            if (!ClearPoint(from) || !ClearPoint(destination)) return false;
            var nodes = new List<Vector3> { from, destination };
            // Offer routes from either side. Costs count real metres, not node count.
            var high = seat.position + Vector3.up * Mathf.Max(.48f, from.y - seat.position.y);
            nodes.Add(high);
            foreach (var sign in new[] { -1f, 1f })
            {
                nodes.Add(high + seat.right * (sign * .54f));
                nodes.Add(high + seat.right * (sign * .54f) - seat.forward * .50f);
                nodes.Add(seat.position + seat.right * (sign * .46f) + Vector3.up * .23f);
            }

            var n = nodes.Count;
            var costs = new float[n]; var visited = new bool[n]; var prev = new int[n];
            for (int i = 0; i < n; ++i) { costs[i] = float.PositiveInfinity; prev[i] = -1; }
            costs[0] = 0;
            for (int i = 0; i < n; ++i)
            {
                int next = -1;
                for (int j = 0; j < n; ++j)
                    if (!visited[j] && !float.IsInfinity(costs[j]) && (next < 0 || costs[j] < costs[next])) next = j;
                if (next < 0 || next == 1) break;
                visited[next] = true;
                for (int j = 1; j < n; ++j)
                {
                    if (visited[j] || j == next) continue;
                    float dist = Vector3.Distance(nodes[next], nodes[j]);
                    if (costs[next] + dist >= costs[j] || !SegmentClear(nodes[next], nodes[j])) continue;
                    costs[j] = costs[next] + dist; prev[j] = next;
                }
            }
            if (prev[1] < 0) return false;
            var route = new List<Vector3>();
            for (int i = 1; i >= 0; i = prev[i]) route.Add(nodes[i]);
            route.Reverse();
            result = new SeatTrajectory(route, costs[1], eyes.rotation, facing, reducedMotion);
            return true;
        }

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
