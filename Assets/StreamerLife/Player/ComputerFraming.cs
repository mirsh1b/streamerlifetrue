using UnityEngine;

namespace StreamerLifeTrue
{
    // Match the flat interactive display to the physical monitor rather than arbitrary FOV.
    // The persistent screen's bounds are 578×325 mm; overlay has matching 16:9 aspect and a narrow bezel.
    internal static class ComputerFraming
    {
        public static float VerticalFov(Transform screen, Vector3 seatedEye, float displayAspect)
        {
            var forward = screen.position - seatedEye;
            if (forward.sqrMagnitude < .01f || displayAspect < .1f) return 46f;
            var inverse = Quaternion.Inverse(Quaternion.LookRotation(forward,Vector3.up));
            var right = screen.right * .289f;
            var up = screen.up * (.289f * 9f / 16f);
            float slope = 0f;
            for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                {
                    var p = inverse * (forward + x * right + y * up);
                    if (p.z <= .04f) return 46f;
                    slope = Mathf.Max(slope, Mathf.Abs(p.y) / (p.z * .943f));
                    slope = Mathf.Max(slope, Mathf.Abs(p.x) / (p.z * displayAspect * .965f));
                }
            return Mathf.Clamp(2 * Mathf.Atan(slope) * Mathf.Rad2Deg, 16f, 66f);
        }
    }
}
