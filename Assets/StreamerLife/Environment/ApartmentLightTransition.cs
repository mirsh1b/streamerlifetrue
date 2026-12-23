using System;

namespace StreamerLifeTrue
{
    // Pure state for the real light rig. Reflection requests belong to the instant the final
    // interpolated values have actually been applied, not to an estimated wall-clock deadline.
    internal enum ApartmentLightChange { None, Moving, Settled }

    internal struct ApartmentLightTransition
    {
        internal const float Duration = 4.5f;
        private float target;
        internal float Blend { get; private set; }
        internal bool IsEvening => target > .5f;

        internal ApartmentLightChange Select(bool evening, bool immediate)
        {
            float next = evening ? 1f : 0f;
            if (immediate)
            {
                target = next;
                Blend = target;
                return ApartmentLightChange.Settled;
            }
            if (target == next) return ApartmentLightChange.None;
            target = next;
            return Blend == target ? ApartmentLightChange.Settled : ApartmentLightChange.None;
        }

        internal ApartmentLightChange Advance(float seconds)
        {
            if (Blend == target || seconds <= 0f) return ApartmentLightChange.None;
            float amount = seconds / Duration;
            Blend = target > Blend ? Math.Min(target, Blend + amount) : Math.Max(target, Blend - amount);
            return Blend == target ? ApartmentLightChange.Settled : ApartmentLightChange.Moving;
        }
    }
}
