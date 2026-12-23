using System;
using StreamerLifeTrue;

// Executes the same pure transition struct used by ApartmentLighting. No Unity runtime,
// graphics capture, light evaluation or native reflection performance is claimed here.
internal static class LightTransitionChecks
{
    private static int checks;
    private static void Check(bool yes, string title)
    {
        if (!yes) throw new InvalidOperationException(title);
        ++checks;
    }

    public static void Main()
    {
        var state = new ApartmentLightTransition();
        Check(!state.IsEvening && state.Blend == 0f, "initial daylight");
        Check(state.Select(false, true) == ApartmentLightChange.Settled, "initial lighting and reflection");
        Check(state.Select(false, false) == ApartmentLightChange.None, "same target does not refresh");
        Check(state.Select(true, false) == ApartmentLightChange.None, "request evening but do not claim readiness");
        Check(state.IsEvening, "evening target exposed");
        Check(state.Advance(.9f) == ApartmentLightChange.Moving, "fade starts");
        Check(state.Blend > .19f && state.Blend < .21f, "linear transition blend");
        // A simulated user selects surfaces here; its independent reflection request may have
        // rendered early. It cannot consume the transition's future Settled event.
        float held = state.Blend;
        Check(state.Advance(0f) == ApartmentLightChange.None && state.Blend == held, "paused frame does not finish lighting");
        Check(state.Select(true, false) == ApartmentLightChange.None, "repeated target does not postpone completion");
        Check(state.Advance(1.0f) == ApartmentLightChange.Moving, "intermediate light never emits final update");
        Check(state.Advance(2.7f) == ApartmentLightChange.Settled && state.Blend == 1f, "guaranteed final reflection after last actual frame");
        for (int i=0;i<30;i++) Check(state.Advance(.016f) == ApartmentLightChange.None, "stable light never refreshes each frame");
        Check(state.Select(false, false) == ApartmentLightChange.None, "reverse transition starts");
        Check(state.Advance(1.5f) == ApartmentLightChange.Moving && state.Blend < .67f && state.Blend > .66f, "reverse fades from current value");
        Check(state.Select(true, false) == ApartmentLightChange.None, "mid-flight target reversal");
        Check(state.Advance(1.6f) == ApartmentLightChange.Settled && state.Blend == 1f, "reversal reaches only current target");
        Check(state.Select(false, true) == ApartmentLightChange.Settled && state.Blend == 0f, "explicit reset immediately applies final light");
        Check(state.Select(true, false) == ApartmentLightChange.None, "queued change");
        Check(state.Select(false, false) == ApartmentLightChange.Settled && state.Blend == 0f, "cancel before first frame restores final reflection");

        foreach (float hz in new[] { 10f, 30f, 60f, 144f })
        {
            state.Select(false, true);
            state.Select(true, false);
            int settled = 0;
            float seconds = 0f, end = 0f;
            for (int i=0;i<(int)(hz*5f);i++)
            {
                seconds += 1f/hz;
                if (state.Advance(1f/hz) == ApartmentLightChange.Settled) { ++settled; end=seconds; }
            }
            Check(settled == 1, "one and only one final request after " + hz + " steps/s");
            Check(Math.Abs(end-ApartmentLightTransition.Duration) <= 1f/hz+.002f, "frame-rate transition duration at " + hz);
        }
        Console.WriteLine("PASS: " + checks + " real apartment transition-state checks (managed, not rendered).");
    }
}
