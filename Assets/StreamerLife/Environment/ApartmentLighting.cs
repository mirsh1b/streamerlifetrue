using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace StreamerLifeTrue
{
    /// <summary>Two indoor looks with permanent blackout curtains. No simulated sun, sky portal or exterior.</summary>
    public sealed class ApartmentLighting : MonoBehaviour
    {
        private Light living, kitchen, taskStrip, bounce, ceilingReturn;
        private float wallReflectance=1f,ceilingReflectance=1f,floorReflectance=1f;
        private bool starterDorm;
        private VolumeProfile ownedProfile;
        private Exposure exposure;
        private ApartmentReflection reflections;
        private MaterialPropertyBlock block;
        private Renderer ceilingDiffuser, taskDiffuser;
        private static readonly int Emissive = Shader.PropertyToID("_EmissiveColor");
        private ApartmentLightTransition transition;
        public bool IsEvening => transition.IsEvening;
        public bool LampOn => false; // Compatibility with old save/build callers; no separate lamp remains.

        internal void Configure(bool dorm = false)
        {
            starterDorm=dorm;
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
            // Keep the higher indoor exposure from smearing bright surfaces or monitor lettering.
            ownedProfile.Add<Bloom>(false).intensity.Override(.045f);
            ownedProfile.Add<MotionBlur>(false).intensity.Override(0f);

            // Point units are candelas; rectangle units are nits. Put the emitting points at
            // the measured centres of the opal diffusers, not beneath opaque shadow discs.
            // WARP 51647251001 showed a hard rectangular self-shadow/contact hotspot
            // from the point inside the flush dorm fixture. Its physical diffuser emits
            // downward, unlike the comfort pendant which hangs clear of the ceiling.
            // A wide cone below the actual diffuser retains furniture shadows without
            // six-point shadow projections or a second visible lamp.
            living = Make("Living room opal pendant",dorm?LightType.Spot:LightType.Point,
                dorm ? new Vector3(0,2.385f,-.08f) : new Vector3(-.58f,2.292f,.61f),Vector3.down,LightUnit.Candela,true,5.8f);
            living.shapeRadius=dorm?.105f:.085f;
            if(dorm){living.spotAngle=166f;living.innerSpotAngle=145f;}
            // The other room's real kitchen pendant is replaced in the dorm by bounded
            // *reflected* floor luminance, not a lamp. It softly illuminates ceiling and
            // upper plaster where the down-facing luminaire should not emit directly.
            kitchen = Make(dorm?"Dorm diffuse floor return":"Kitchen opal pendant",dorm?LightType.Rectangle:LightType.Point,
                dorm ? new Vector3(0,.12f,-.04f) : new Vector3(.89f,2.239f,-1.272f),dorm?Vector3.up:Vector3.down,
                dorm?LightUnit.Nits:LightUnit.Candela,!dorm,4.9f);
            kitchen.shapeRadius=.095f;
            if(dorm)kitchen.areaSize=new Vector2(3.25f,3.15f);
            taskStrip=Make("Undercabinet working light",LightType.Rectangle,
                new Vector3(.527f,1.473f,-2.496f),Vector3.down,LightUnit.Nits,false,2f);
            taskStrip.areaSize=new Vector2(1.18f,.031f);
            if (dorm) taskStrip.enabled=false;
            // The real idle desktop stays on in both time states. Realtime HDRP emissive UI
            // does not spill onto neighbouring opaque geometry without ray-traced GI.
            // Approximate just that indirect 16:9 panel contribution: 23 nits across 0.18m².
            var screen = Make("Monitor spill • powered screen",LightType.Rectangle,
                dorm ? new Vector3(1.59f,1.0284f,-.14f) : new Vector3(.65f,1.0284f,1.9088f),
                dorm ? new Vector3(-.99863f,.05234f,0) : new Vector3(0,.05234f,-.99863f),
                LightUnit.Nits,false,1.45f);
            screen.areaSize=new Vector2(.558f,.310f);
            screen.colorTemperature=6400f;screen.intensity=23f;
            // HDRP without baked GI sees direct lamps and almost no diffuse room return. Use
            // only broad, low-luminance reflected indoor light, not another visible lamp or sun.
            bounce=Make("Interior diffuse wall return",LightType.Rectangle,
                dorm ? new Vector3(-1.84f,1.48f,-.21f) : new Vector3(-2.31f,1.61f,-.38f),Vector3.right,LightUnit.Nits,false,4.6f);
            bounce.areaSize=new Vector2(1.55f,1.64f);
            ceilingReturn=Make("Interior diffuse ceiling return",LightType.Rectangle,
                dorm ? new Vector3(.02f,2.44f,.16f) : new Vector3(-.08f,2.61f,.06f),Vector3.down,LightUnit.Nits,false,5.1f);
            ceilingReturn.areaSize=dorm ? new Vector2(3.45f,3.5f) : new Vector2(3.9f,4.22f);
            ceilingDiffuser=transform.parent.Find("CeilingLight/GlobeGlass")?.GetComponent<Renderer>();
            taskDiffuser=transform.parent.Find("Kitchen/GlobeGlass")?.GetComponent<Renderer>();
            // Real opal shades transmit their own light. An opaque shadow from the visual
            // proxy mesh gave two large black ceiling discs in the actual Windows player.
            // Keep the separate metal/cable housing's shadows; only the emitter shell is exempt.
            if(ceilingDiffuser)ceilingDiffuser.shadowCastingMode=ShadowCastingMode.Off;
            if(taskDiffuser)taskDiffuser.shadowCastingMode=ShadowCastingMode.Off;
            block=new MaterialPropertyBlock();
            var refl=new GameObject("Local room reflections (on demand)");
            refl.transform.SetParent(transform,false);refl.transform.localPosition=new Vector3(.1f,1.34f,.15f);
            reflections=refl.AddComponent<ApartmentReflection>();reflections.Configure(dorm ? new Vector3(3.85f,2.50f,3.85f) : new Vector3(4.86f,2.72f,5.66f));
            SetEvening(false,true);
        }

        public void SetEvening(bool evening, bool immediate = false)
        {
            ApplyChange(transition.Select(evening, immediate));
        }

        internal void RefreshSurfaces() { if (reflections) reflections.Request(.28f); }

        internal void UpdateDiffuseReturns(float wall, float ceiling,float floor = 1f)
        {
            wallReflectance=Mathf.Clamp(wall,.08f,1.18f);
            ceilingReflectance=Mathf.Clamp(ceiling,.08f,1.18f);
            floorReflectance=Mathf.Clamp(floor,.08f,1.65f);
            Apply();RefreshSurfaces();
        }

        public void SetLampOn(bool on) { /* Legacy call: the desk lamp was removed. */ }

        private void Update()
        {
            ApplyChange(transition.Advance(Time.deltaTime));
        }

        private void ApplyChange(ApartmentLightChange change)
        {
            if(change==ApartmentLightChange.None)return;
            Apply();
            // A tint request may occur mid-fade, and the frame clock can be suspended or slow.
            // Always refresh again after the actual final illuminated state, not before it.
            if(change==ApartmentLightChange.Settled && reflections)reflections.Request(.12f);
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
            float t=Mathf.SmoothStep(0f,1f,transition.Blend);
            // Calibrated against the real 0.1.0 Windows/WARP room (not the DCC preview).
            // Day 290/175 cd = about 3640/2200 lm; evening 180/110 cd = 2260/1380 lm.
            // The broad ceiling return adds only ~930 lm / ~620 lm at neutral finish,
            // approximating indirect light that is absent without realtime/baked diffuse GI.
            living.intensity=starterDorm?Mathf.Lerp(308f,192f,t):Mathf.Lerp(290f,180f,t);living.colorTemperature=Mathf.Lerp(4250f,3550f,t);
            kitchen.intensity=starterDorm?floorReflectance*Mathf.Lerp(9.5f,6.3f,t):Mathf.Lerp(175f,110f,t);kitchen.colorTemperature=Mathf.Lerp(4100f,3450f,t);
            taskStrip.intensity=Mathf.Lerp(1650f,1090f,t);taskStrip.colorTemperature=Mathf.Lerp(4200f,3550f,t);
            bounce.intensity=wallReflectance*Mathf.Lerp(21f,14f,t);bounce.colorTemperature=Mathf.Lerp(4200f,3650f,t);
            ceilingReturn.intensity=ceilingReflectance*Mathf.Lerp(18f,12f,t);ceilingReturn.colorTemperature=Mathf.Lerp(4200f,3600f,t);
            if(ceilingDiffuser){block.Clear();block.SetVector(Emissive,Color.Lerp(new Color(48,43,35),new Color(32,26,19),t));ceilingDiffuser.SetPropertyBlock(block);}
            if(taskDiffuser){block.Clear();block.SetVector(Emissive,Color.Lerp(new Color(36,33,28),new Color(22,18,12),t));taskDiffuser.SetPropertyBlock(block);}
            // Fixed physical exposure avoids an adapting camera changing brightness when a player
            // approaches a black or white wall. This is +1.55/+1.45 stops over previous no-lamp values.
            exposure.fixedExposure.Override(Mathf.Lerp(3.8f,3.1f,t));
        }

        private void OnDestroy()
        {
            if(!ownedProfile)return;
            foreach(var c in ownedProfile.components)if(c)Destroy(c);
            Destroy(ownedProfile);
        }
    }
}
