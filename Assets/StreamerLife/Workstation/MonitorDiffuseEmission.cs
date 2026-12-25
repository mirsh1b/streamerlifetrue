using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    // The physical glass illuminates nearby objects in both room and program cameras.
    // Full-pixel diffuse GI is unavailable on our baseline HDRP device; one rectangle
    // per powered panel approximates its spatially averaged visible luminance.
    // These are ordinary scene lights, not portrait layers, camera-only fills or lamps.
    internal static class MonitorDiffuseEmission
    {
        internal const float PrimaryNits=110f;
        internal const float CompanionNits=85f;
        internal const float Offset=.010f;
        internal const float Range=1.7f;
        internal const float Temperature=6400f;
        internal const string Label="Monitor spill • powered glass";

        internal static Light Mount(Transform glass,float width,float height,bool companion)
        {
            var emitter=new GameObject(Label);emitter.transform.SetParent(glass,false);
            // The physical screen/card is on the negative Z face of the housing, so
            // the source faces the chair, including the actual yaw of a side screen.
            emitter.transform.localPosition=new Vector3(0,0,-Offset);
            emitter.transform.localRotation=Quaternion.Euler(0,180,0);
            var light=emitter.AddComponent<Light>();light.type=LightType.Rectangle;
            light.lightUnit=LightUnit.Nits;
            light.color=Color.white;light.useColorTemperature=true;light.colorTemperature=Temperature;
            light.range=Range;light.areaSize=new Vector2(width*.97f,height*.97f);
            light.intensity=companion?CompanionNits:PrimaryNits;
            var hd=emitter.GetComponent<HDAdditionalLightData>()??emitter.AddComponent<HDAdditionalLightData>();
            // A bounded, low-cost diffuse spill. No separate screen capture or camera.
            // Small production game hardware uses the same physical source as the preview.
            hd.EnableShadows(false);
            return light;
        }

        internal static bool FollowsGlass(Light light,Transform glass,float width,float height,bool companion)
        {
            return light&&glass&&light.transform.parent==glass&&light.type==LightType.Rectangle&&
                light.lightUnit==LightUnit.Nits&&Mathf.Abs(light.intensity-(companion?CompanionNits:PrimaryNits))<.001f&&
                Mathf.Abs(light.range-Range)<.001f&&
                Vector2.Distance(light.areaSize,new Vector2(width*.97f,height*.97f))<.001f&&
                Vector3.SqrMagnitude(light.transform.position-(glass.position-glass.forward*Offset))<1e-8f&&
                Vector3.Dot(light.transform.forward,glass.forward)<-.9999f;
        }
    }
}
