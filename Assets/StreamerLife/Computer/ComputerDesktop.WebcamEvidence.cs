#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        // Read-only window into the app's own live in-world render output. No secondary
        // camera, synthetic image, screenshot substitution or OS device in the probe.
        internal RenderTexture ProbeActualWebcamFrame=>virtualFeed?.Frame as RenderTexture;
        internal int ProbeActualWebcamRenderedFrames=>virtualFeed?.RenderedFrames??0;
        internal bool ProbeActualWebcamShown=>hostFeed!=null&&hostFeed.isActiveAndEnabled&&hostFeed.texture!=null&&hostFeed.texture==virtualFeed?.Frame;
    }
}
#endif
