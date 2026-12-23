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
        private readonly Light key,fill,kicker;
        internal ContourLighting(Transform parent,int layer)
        {
            room=new GameObject("КОНТУР • освещение станции");room.layer=layer;room.transform.SetParent(parent,false);
            var box=room.AddComponent<BoxCollider>();box.isTrigger=true;box.center=new Vector3(0,8,0);box.size=new Vector3(132,110,132);
            var volume=room.AddComponent<Volume>();volume.isGlobal=false;volume.priority=36;volume.blendDistance=0;volume.weight=1;
            profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name="Локальная экспозиция КОНТУРА";volume.sharedProfile=profile;
            var dynamicRange=profile.Add<Exposure>(false);dynamicRange.mode.Override(ExposureMode.Fixed);dynamicRange.fixedExposure.Override(6.85f);
            var tone=profile.Add<Tonemapping>(false);tone.mode.Override(TonemappingMode.Neutral);
            key=Spot("Косой свет",new Vector3(-13,21,-10),new Vector3(0,.4f,1),87,780000,new Color(1f,.88f,.72f),true);
            fill=Spot("Холодный рефлекс",new Vector3(9,11,5),Vector3.zero,120,130000,new Color(.68f,.84f,1f),false);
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
        internal void Set(bool running,bool showcase)
        {
            if(key==null)return;
            key.enabled=running&&!showcase;fill.enabled=running&&!showcase;kicker.enabled=running&&showcase;
        }
        public void Dispose()
        {
            if(room!=null){room.SetActive(false);UnityEngine.Object.Destroy(room);}
            if(profile!=null){foreach(var effect in profile.components)if(effect!=null)UnityEngine.Object.Destroy(effect);UnityEngine.Object.Destroy(profile);}
        }
    }
}
