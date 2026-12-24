using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    // Bounded local illumination; no directional sun and no global Volume can leak into the apartment.
    internal sealed class ContourLighting : IDisposable
    {
        private readonly GameObject room;
        private readonly VolumeProfile profile;
        private readonly Exposure exposure;
        private float arenaEv=8.20f;
        private const float ShowcaseEv=6.85f;
        private readonly Light key,fill,kicker;
        private bool hasState,lastRunning,lastShowcase;
        internal ContourLighting(Transform parent,int layer)
        {
            room=new GameObject("КОНТУР • освещение станции");room.layer=layer;room.transform.SetParent(parent,false);
            var box=room.AddComponent<BoxCollider>();box.isTrigger=true;box.center=new Vector3(0,8,0);box.size=new Vector3(132,110,132);
            var volume=room.AddComponent<Volume>();volume.isGlobal=false;volume.priority=36;volume.blendDistance=0;volume.weight=1;
            profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name="Локальная экспозиция КОНТУРА";volume.sharedProfile=profile;
            exposure=profile.Add<Exposure>(false);exposure.mode.Override(ExposureMode.Fixed);exposure.fixedExposure.Override(arenaEv);
            exposure.compensation.Override(0f);
            var tone=profile.Add<Tonemapping>(false);tone.mode.Override(TonemappingMode.Neutral);
            key=Spot("Косой свет",new Vector3(-13,21,-10),new Vector3(0,.4f,1),87,780000,new Color(1f,.88f,.72f),true);
            fill=Spot("Холодный рефлекс",new Vector3(9,11,5),Vector3.zero,120,93600,new Color(.68f,.84f,1f),false);
            kicker=Spot("Свет витрины",new Vector3(1.7f,23,-2),new Vector3(0,20.55f,0),87,9500,new Color(.98f,.95f,1f),false);
            Set(false,false);
        }
        private Light Spot(string title,Vector3 position,Vector3 target,float angle,float intensity,Color color,bool shadow)
        {
            var g=new GameObject(title);g.layer=room.layer;g.transform.SetParent(room.transform,false);g.transform.localPosition=position;
            g.transform.localRotation=Quaternion.LookRotation(target-position,Vector3.up);
            var light=g.AddComponent<Light>();light.type=LightType.Spot;
            var data=g.GetComponent<HDAdditionalLightData>()??g.AddComponent<HDAdditionalLightData>();
            light.range=66;light.spotAngle=angle;light.innerSpotAngle=angle*.83f;
            light.lightUnit=LightUnit.Candela;light.intensity=intensity;light.color=color;light.shadowNearPlane=.14f;
            data.EnableShadows(shadow);if(shadow)data.SetShadowResolution(512);
            return light;
        }
        internal void Tier(int level)
        {
            // Different moods within one virtual room; the two bounded local lamps never light the apartment.
            // Actual WARP RC2 showed a milky outdoor image: floor median 184/255, far
            // plaster 231/255, with highlight channels almost saturated on the local
            // game prop. Meter the key for daylight, preserve contrast by reducing
            // the non-shadowing fill to 72%, and retain more exposure at the two
            // deliberately lower-light stations. Never apply this EV to the showcase.
            float[] keyCd={780000,680000,710000,890000,660000,310000},fillCd={130000,141000,190000,119000,178000,98000};
            float[] ev={8.20f,8.10f,8.20f,8.30f,8.05f,7.50f};
            int[] warms={0xffe6c6,0xf5ebd7,0xf3ebdf,0xffdbad,0xe5f2ff,0xd3cce9},cools={0xc6deff,0xb6dfeb,0xd3e0fa,0xbfd3eb,0xd0e4ff,0xadc2ed};
            int i=Mathf.Clamp(level,0,5);key.intensity=keyCd[i];fill.intensity=fillCd[i]*.72f;
            arenaEv=ev[i];if(!lastShowcase)ApplyExposure(false);
            key.color=DeskPalette.Hex(warms[i]);fill.color=DeskPalette.Hex(cools[i]);
        }
        internal void Set(bool running,bool showcase)
        {
            if(key==null||hasState&&running==lastRunning&&showcase==lastShowcase)return;
            hasState=true;lastRunning=running;lastShowcase=showcase;
            ApplyExposure(showcase);
            key.enabled=running&&!showcase;fill.enabled=running&&!showcase;kicker.enabled=running&&showcase;
        }
        private void ApplyExposure(bool showcase)
        {
            float ev=showcase?ShowcaseEv:arenaEv;
            if(exposure.fixedExposure.value!=ev)exposure.fixedExposure.Override(ev);
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Called once after a real camera render on each station / showcase transition.
        // The logged EV is the blended HDRP camera stack, not just our desired profile.
        internal void ReportRendered(Camera camera,int tier,bool showcase)
        {
            var actual=HDCamera.GetOrCreate(camera);
            var e=actual.volumeStack.GetComponent<Exposure>();
            var t=actual.volumeStack.GetComponent<Tonemapping>();
            if(e==null||t==null){Debug.LogWarning("STL_CONTOUR_LIGHT camera stack unavailable.");return;}
            Debug.Log(FormattableString.Invariant($"STL_CONTOUR_LIGHT tier={tier} showcase={showcase} expectedEV={(showcase?ShowcaseEv:arenaEv):F2} actualEV={e.fixedExposure.value:F2} mode={e.mode.value} compensation={e.compensation.value:F2} tone={t.mode.value} exposureEnabled={actual.frameSettings.IsEnabled(FrameSettingsField.ExposureControl)} postProcess={actual.frameSettings.IsEnabled(FrameSettingsField.Postprocess)} keyCd={key.intensity:F0} fillCd={fill.intensity:F0}"));
        }
#endif
        public void Dispose()
        {
            if(room!=null){room.SetActive(false);UnityEngine.Object.Destroy(room);}
            if(profile!=null){foreach(var effect in profile.components)if(effect!=null)UnityEngine.Object.Destroy(effect);UnityEngine.Object.Destroy(profile);}
        }
    }
}
