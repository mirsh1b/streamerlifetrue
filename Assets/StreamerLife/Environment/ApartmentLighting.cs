using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    /// <summary>Two indoor looks with permanent blackout curtains. No simulated sun, sky portal or exterior.</summary>
    public sealed class ApartmentLighting : MonoBehaviour
    {
        private Light living, kitchen, taskStrip, desk, bounce;
        private VolumeProfile ownedProfile;
        private Exposure exposure;
        private ApartmentReflection reflections;
        private MaterialPropertyBlock block;
        private Renderer ceilingDiffuser, taskDiffuser;
        private static readonly int Emissive = Shader.PropertyToID("_EmissiveColor");
        private float timeBlend, target, practical, practicalGoal;
        private const float TransitionSeconds = 4.5f;
        public bool IsEvening => target > .5f;
        public bool LampOn => practicalGoal > .5f;

        internal void Configure(Transform lampAnchor)
        {
            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 12f;
            ownedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = ownedProfile;

            // No directional light, sky light or outdoor map: the blackout panels hide the closed window.
            var room = ownedProfile.Add<VisualEnvironment>(false);
            room.skyType.Override(0);
            exposure = ownedProfile.Add<Exposure>(false);
            exposure.mode.Override(ExposureMode.Fixed);
            var tone = ownedProfile.Add<Tonemapping>(false);
            tone.mode.Override(TonemappingMode.ACES);

            // Point units are candelas (110cd ≈ 1380 lm isotropic); rectangle units are nits.
            // Each real source is placed just below its corresponding physical shade/diffuser.
            living = Make("Living room opal pendant",LightType.Point,
                new Vector3(-.58f,2.184f,.61f),Vector3.down,LightUnit.Candela,true,5.8f);
            kitchen = Make("Kitchen opal pendant",LightType.Point,
                new Vector3(.89f,2.122f,-1.272f),Vector3.down,LightUnit.Candela,true,4.9f);
            taskStrip=Make("Undercabinet working light",LightType.Rectangle,
                new Vector3(.527f,1.473f,-2.496f),Vector3.down,LightUnit.Nits,false,2f);
            taskStrip.areaSize=new Vector2(1.18f,.031f);
            Vector3 bulb=transform.InverseTransformPoint(lampAnchor.position);
            desk=Make("Warm desk practical",LightType.Spot,bulb,new Vector3(.56f,.752f,1.65f)-bulb,
                LightUnit.Candela,true,3.1f);
            desk.spotAngle=92f;desk.innerSpotAngle=54f;desk.shadowNearPlane=.035f;
            // The real idle desktop stays on in both time states. Realtime HDRP emissive UI
            // does not spill onto neighbouring opaque geometry without ray-traced GI.
            // Approximate just that indirect 16:9 panel contribution: 23 nits across 0.18m².
            var screen = Make("Monitor spill • powered screen",LightType.Rectangle,
                new Vector3(.65f,1.0284f,1.9088f),new Vector3(0,.05234f,-.99863f),
                LightUnit.Nits,false,1.45f);
            screen.areaSize=new Vector2(.558f,.310f);
            screen.colorTemperature=6400f;screen.intensity=23f;
            // Small low-energy room return is an interior approximation of bounced lamplight,
            // not a hidden window light. It illuminates neither outdoors nor through a curtain.
            bounce=Make("Interior diffuse wall return",LightType.Rectangle,
                new Vector3(-2.31f,1.61f,-.38f),Vector3.right,LightUnit.Nits,false,4.6f);
            bounce.areaSize=new Vector2(1.55f,1.64f);
            ceilingDiffuser=transform.parent.Find("CeilingLight/GlobeGlass")?.GetComponent<Renderer>();
            taskDiffuser=transform.parent.Find("Kitchen/GlobeGlass")?.GetComponent<Renderer>();
            block=new MaterialPropertyBlock();
            var refl=new GameObject("Local room reflections (on demand)");
            refl.transform.SetParent(transform,false);refl.transform.localPosition=new Vector3(.1f,1.34f,.15f);
            reflections=refl.AddComponent<ApartmentReflection>();reflections.Configure();
            SetEvening(false,true);
        }

        public void SetEvening(bool evening, bool immediate = false)
        {
            target=evening ? 1f : 0f;
            practicalGoal=target;
            if(reflections)reflections.Request(immediate ? 0.12f : TransitionSeconds + 0.10f);
            if(immediate){timeBlend=target;practical=practicalGoal;Apply();}
        }

        internal void RefreshSurfaces() { if (reflections) reflections.Request(.28f); }

        public void SetLampOn(bool on){practicalGoal=on ? 1f : 0f; if(reflections)reflections.Request(.5f);}

        private void Update()
        {
            if(Mathf.Approximately(timeBlend,target)&&Mathf.Approximately(practical,practicalGoal))return;
            timeBlend=Mathf.MoveTowards(timeBlend,target,Time.deltaTime/TransitionSeconds);
            practical=Mathf.MoveTowards(practical,practicalGoal,Time.deltaTime*2.7f);
            Apply();
        }

        private Light Make(string name,LightType type,Vector3 position,Vector3 direction,LightUnit unit,bool shadow,float range)
        {
            var go=new GameObject(name);go.transform.SetParent(transform,false);
            go.transform.localPosition=position;
            go.transform.localRotation=Quaternion.LookRotation(direction.normalized,
                Mathf.Abs(Vector3.Dot(direction.normalized,Vector3.up))>.98f?Vector3.forward:Vector3.up);
            var light=go.AddComponent<Light>();light.type=type;
            var hd=go.GetComponent<HDAdditionalLightData>() ?? go.AddComponent<HDAdditionalLightData>();
            light.lightUnit=unit;light.color=Color.white;light.useColorTemperature=true;light.range=range;
            hd.EnableShadows(shadow);light.shadowStrength=.85f;light.shadowNearPlane=.05f;
            return light;
        }

        private void Apply()
        {
            if(!living)return;
            float t=Mathf.SmoothStep(0f,1f,timeBlend);
            living.intensity=Mathf.Lerp(106f,29f,t);living.colorTemperature=Mathf.Lerp(3950f,3250f,t);
            kitchen.intensity=Mathf.Lerp(91f,31f,t);kitchen.colorTemperature=Mathf.Lerp(3770f,3080f,t);
            taskStrip.intensity=Mathf.Lerp(1320f,760f,t);taskStrip.colorTemperature=Mathf.Lerp(4000f,3250f,t);
            bounce.intensity=Mathf.Lerp(9.3f,3.5f,t);bounce.colorTemperature=Mathf.Lerp(4000f,3300f,t);
            desk.intensity=92f*practical;desk.colorTemperature=2920f;desk.enabled=practical>.005f;
            if(ceilingDiffuser){block.Clear();block.SetVector(Emissive,Color.Lerp(new Color(36,31,24),new Color(15,10.6f,6.8f),t));ceilingDiffuser.SetPropertyBlock(block);}
            if(taskDiffuser){block.Clear();block.SetVector(Emissive,Color.Lerp(new Color(27,25,21),new Color(16,12,8),t));taskDiffuser.SetPropertyBlock(block);}
            exposure.fixedExposure.Override(Mathf.Lerp(5.35f,4.55f,t));
        }

        private void OnDestroy()
        {
            if(!ownedProfile)return;
            foreach(var c in ownedProfile.components)if(c)Destroy(c);
            Destroy(ownedProfile);
        }
    }
}
