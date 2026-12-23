using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    // One finite box for the interior, not an always-updating cubemap and not a sky substitute.
    internal sealed class ApartmentReflection : MonoBehaviour
    {
        private HDAdditionalReflectionData data;
        private float refreshAfter;
        private bool dirty;
        internal void Configure()
        {
            var probe=gameObject.AddComponent<ReflectionProbe>();
            probe.size=new Vector3(4.86f,2.72f,5.66f);probe.resolution=128;
            probe.nearClipPlane=.075f;probe.farClipPlane=7.6f;probe.boxProjection=true;
            data=gameObject.GetComponent<HDAdditionalReflectionData>() ?? gameObject.AddComponent<HDAdditionalReflectionData>();
            data.mode=ProbeSettings.Mode.Realtime;
            data.realtimeMode=ProbeSettings.RealtimeMode.OnDemand;
            data.influenceVolume.shape=InfluenceShape.Box;
            data.influenceVolume.boxSize=probe.size;
            // Set the HDRP source of truth as well as the legacy ReflectionProbe component.
            // This must not depend on its import/migration version or capture the PC's isolated arena.
            ref var settings=ref data.settingsRaw;
            settings.proxySettings.useInfluenceVolumeAsProxyVolume=true;
            settings.cubeResolution.useOverride=true;
            settings.cubeResolution.@override=CubeReflectionResolution.CubeReflectionResolution128;
            settings.cameraSettings.frustum.nearClipPlaneRaw=.075f;
            settings.cameraSettings.frustum.farClipPlaneRaw=7.6f;
            settings.cameraSettings.culling.cullingMask=~(1 << 30);
            settings.cameraSettings.volumes.layerMask=~(1 << 30);
            data.PrepareCulling();
            Request(.12f);
        }
        internal void Request(float delay)
        {
            dirty=true;refreshAfter=Time.unscaledTime+delay;
        }
        private void LateUpdate()
        {
            if(!dirty||!data||Time.unscaledTime<refreshAfter)return;
            dirty=false;data.RequestRenderNextUpdate();
        }
    }
}
