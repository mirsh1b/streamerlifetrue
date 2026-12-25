using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace StreamerLifeTrue
{
    /// <summary>Local audio only. No microphone, network or platform services.</summary>
    public sealed class ApartmentAudio : MonoBehaviour
    {
        public static ApartmentAudio Instance { get; private set; }
        public bool IsMicTestPlaying => mic && mic.isPlaying;
        public float MicTestMeter { get; private set; }
        public float MasterVolume { get; private set; }
        public float RoomVolume { get; private set; }
        public float UiVolume { get; private set; }
        private const string Prefix="StreamerLife.Audio.";
        private const string Root="StreamerAudio/";
        private readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>(StringComparer.Ordinal);
        private readonly Dictionary<string,int> variants=new Dictionary<string,int>(StringComparer.Ordinal);
        private readonly float[] meterBuffer=new float[128];
        private AudioSource fan,windowBed,mic; private Transform sourcePc;
        private float encoderHeat;
        private bool encoderActive;
        private AudioSource[] roomVoices,uiVoices;
        private AudioMixer mixer;
        private AudioMixerGroup roomGroup,uiGroup;
        private int roomVoice,uiVoice;
        private float micGain, nextFootAt, saveAfter;
        private bool settingsDirty, busesReady, persistPreferences, mixerCanSet;

        public static ApartmentAudio Create(Transform pc,Transform window,bool persistPreferences = true)
        {
            if(Instance)
            {
                if(Instance.persistPreferences!=persistPreferences)
                    throw new InvalidOperationException("The existing audio scene uses a different preference store. Dispose it before creating an isolated session.");
                return Instance;
            }
            var go=new GameObject("Звук квартиры");var audio=go.AddComponent<ApartmentAudio>();
            audio.persistPreferences=persistPreferences; audio.Init(pc,window);
            return audio;
        }

        private void Init(Transform pc,Transform window)
        {
            Instance=this; sourcePc=pc;
            mixer=Resources.Load<AudioMixer>(Root+"ApartmentMix");
            if(mixer)
            {
                var rooms=mixer.FindMatchingGroups("Master/Room");var uis=mixer.FindMatchingGroups("Master/UI");
                if(rooms.Length>0 && uis.Length>0){roomGroup=rooms[0];uiGroup=uis[0];}
            }
            foreach(var clip in Resources.LoadAll<AudioClip>(Root)) clips[clip.name]=clip;
            roomVoices=MakePool(8,true);uiVoices=MakePool(4,false);
            mic=MakeSource("Контроль микрофона",false);
            fan=Loop("fan",pc ? pc.TransformPoint(new Vector3(0,.27f,.10f)):transform.position,.30f,.65f);
            windowBed=Loop("window",window ? window.position:transform.position,.36f,.85f);
            MasterVolume=Gain(persistPreferences?PlayerPrefs.GetFloat(Prefix+"master",.84f):.84f,.84f);
            RoomVolume=Gain(persistPreferences?PlayerPrefs.GetFloat(Prefix+"room",.76f):.76f,.76f);
            UiVolume=Gain(persistPreferences?PlayerPrefs.GetFloat(Prefix+"ui",.77f):.77f,.77f);
            ApplyVolumes();
        }

        internal void MoveRoomSources(Transform window)
        {
            if(fan && sourcePc)fan.transform.position=sourcePc.TransformPoint(new Vector3(0,.27f,.10f));
            if(windowBed && window)windowBed.transform.position=window.position;
        }

        // Unity may refuse exposed AudioMixer values during Awake. Set again in Start, after DSP initialization.
        private void Start(){ mixerCanSet=true; ApplyVolumes(); }
        private AudioSource[] MakePool(int count,bool spatial)
        { var pool=new AudioSource[count];for(int i=0;i<pool.Length;i++)pool[i]=MakeSource((spatial?"Предмет ":"Интерфейс ")+i,spatial);return pool; }
        private AudioSource MakeSource(string label,bool spatial)
        {
            var obj=new GameObject(label);obj.transform.SetParent(transform,false);
            var src=obj.AddComponent<AudioSource>();src.playOnAwake=false;src.loop=false;
            src.spatialBlend=spatial?1:0;src.ignoreListenerPause=!spatial;src.dopplerLevel=0;src.rolloffMode=AudioRolloffMode.Logarithmic;
            src.minDistance=spatial ? .56f : 1f;src.maxDistance=10;src.priority=spatial?150:60;
            src.outputAudioMixerGroup=spatial?roomGroup:uiGroup;
            return src;
        }
        private AudioSource Loop(string clip,Vector3 position,float volume,float minDistance)
        {
            var s=MakeSource(clip,true);s.transform.position=position;s.loop=true;s.volume=volume;s.minDistance=minDistance;
            if(clips.TryGetValue(clip,out var c)){s.clip=c;s.Play();} return s;
        }

        public void UsePortableVolumes(float master,float room,float ui)
        {
            // Portable presentation owns serialization; a legacy preference is only read during migration.
            persistPreferences=false;settingsDirty=false;SetVolumes(master,room,ui);
        }
        public void SetVolumes(float master,float room,float ui)
        {
            MasterVolume=Gain(master,MasterVolume);RoomVolume=Gain(room,RoomVolume);UiVolume=Gain(ui,UiVolume);
            if(persistPreferences)
            {
                PlayerPrefs.SetFloat(Prefix+"master",MasterVolume);PlayerPrefs.SetFloat(Prefix+"room",RoomVolume);
                PlayerPrefs.SetFloat(Prefix+"ui",UiVolume); settingsDirty=true; saveAfter=Time.unscaledTime+.55f;
            }
            ApplyVolumes();
        }
        private static float Gain(float x,float fallback)=>float.IsNaN(x)||float.IsInfinity(x)?fallback:Mathf.Clamp01(x);
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        // Values from the actual synthetic-only brand test. Normal play never logs them.
        internal string SyntheticBrandMixerReport()
        {
            bool Get(string name,out float value){value=float.NaN;return mixer&&mixer.GetFloat(name,out value);}
            bool a=Get("MasterDb",out float master),b=Get("RoomDb",out float room),c=Get("UiDb",out float ui);
            return FormattableString.Invariant($"mixerCanSet={mixerCanSet} busesReady={busesReady} masterDb={a}:{master:R} roomDb={b}:{room:R} uiDb={c}:{ui:R}");
        }
#endif
        private static float Db(float gain)=>gain<=.0001f?-80f:Mathf.Clamp(20f*Mathf.Log10(gain),-80f,0f);
        private void ApplyVolumes()
        {
            // Fallback keeps mute and subgroup controls effective, including while importing projects in the Editor.
            busesReady=mixerCanSet && mixer && roomGroup && uiGroup
                && mixer.SetFloat("MasterDb",Db(MasterVolume)) && mixer.SetFloat("RoomDb",Db(RoomVolume))
                && mixer.SetFloat("UiDb",Db(UiVolume));
            float room=busesReady?1:MasterVolume*RoomVolume;float ui=busesReady?1:MasterVolume*UiVolume;
            if(fan)fan.volume=(.30f+.075f*encoderHeat)*room;if(windowBed)windowBed.volume=.36f*room;if(mic)mic.volume=micGain*ui;
            if(roomVoices!=null)foreach(var voice in roomVoices)voice.volume=room;
            if(uiVoices!=null)foreach(var voice in uiVoices)voice.volume=ui;
        }

        // A test fixture/second desk must never drive the sound of some other room.
        internal void SetEncoderActive(Transform owner,bool live,bool audibleMove,bool studio,Vector3 position)
        {
            if(!owner || owner!=sourcePc)return;
            encoderActive=live;
            if(audibleMove)OneShot(studio?"mic_arm":"mic_slide",2,position,true,studio ? 0.46f : 0.48f);
        }
        private void CoolCase(float dt)
        {
            if(!fan)return;float wanted=encoderActive?1:0;
            if(wanted==encoderHeat)return;
            // Deliberately slower cooling than spin-up; neither the motor nor mixer snaps when the stream stops.
            float step=1-Mathf.Exp(-Mathf.Max(0,dt)/(encoderActive?4.7f:9.5f));
            encoderHeat=Mathf.LerpUnclamped(encoderHeat,wanted,step);
            if(Mathf.Abs(encoderHeat-wanted)<.0008f)encoderHeat=wanted;
            fan.pitch=1+.095f*encoderHeat;
            fan.volume=(.30f+.075f*encoderHeat)*(busesReady?1:MasterVolume*RoomVolume);
        }

        public void PlayStep(Vector3 worldPosition,bool hall)
        {
            if(Time.unscaledTime<nextFootAt)return;nextFootAt=Time.unscaledTime+.12f;
            OneShot(hall?"step_hall":"step_room",4,worldPosition,true,.58f);
        }
        public void PlayCue(string id,Vector3 worldPosition)
        {
            switch(id)
            {
                case "chair":OneShot(id,2,worldPosition,true,.60f);break;
                case "switch":OneShot(id,2,worldPosition,true,.76f);break;
                case "mat-place":OneShot("mat_place",2,worldPosition,true,.79f);break;
                case "mat-unroll":OneShot("mat_unroll",2,worldPosition,true,.79f);break;
                case "pickup":case "install":OneShot(id,2,worldPosition,true,.63f);break;
                case "click":case "start":case "end":PlayInterface(id);break;
            }
        }
        public void PlayInterface(string id)
        {
            switch(id)
            {
                case "click":OneShot(id,3,default,false,.46f);break;
                case "sort":case "miss":case "answer":OneShot(id,2,default,false,.46f);break;
                case "pulse":OneShot(id,3,default,false,.38f);break;
                case "tag":OneShot(id,2,default,false,.50f);break;
                case "question":OneShot("answer",2,default,false,.18f);break;
                case "round-win":case "round-loss":case "upgrade":OneShot(id,1,default,false,.59f);break;
                case "start":case "end":OneShot(id,1,default,false,.72f);break;
            }
        }
        private void OneShot(string family,int count,Vector3 at,bool spatial,float level)
        {
            variants.TryGetValue(family,out var n);variants[family]=(n+1)%count;
            if(!clips.TryGetValue(family+"_"+n,out var clip))return;
            var voices=spatial?roomVoices:uiVoices;if(voices==null)return;
            int index=spatial?roomVoice:uiVoice;var target=voices[index];index=(index+1)%voices.Length;
            if(spatial){roomVoice=index; target.transform.position=at;}else uiVoice=index;
            target.Stop();target.pitch=1;target.PlayOneShot(clip,level);
        }
        public void PlayMicTest(bool upgraded,float gain)
        {
            if(!mic || !clips.TryGetValue(upgraded?"mic_studio":"mic_budget",out var c))return;
            float g=Gain(gain,.5f);micGain=.12f+.78f*g;
            mic.Stop();mic.clip=c;mic.volume=micGain*(busesReady?1:MasterVolume*UiVolume);mic.Play();
        }
        private void Update()
        {
            if(settingsDirty && Time.unscaledTime>=saveAfter)Flush();
            CoolCase(Time.unscaledDeltaTime);
            if(!IsMicTestPlaying){MicTestMeter=0;return;}
            float target=0;
            if(IsMicTestPlaying)
            {
                mic.GetOutputData(meterBuffer,0);float power=0,peak=0;
                foreach(float sample in meterBuffer){power+=sample*sample;peak=Mathf.Max(peak,Mathf.Abs(sample));}
                target=Mathf.Clamp01(2.4f*Mathf.Sqrt(power/meterBuffer.Length)+.85f*peak);
            }
            MicTestMeter=Mathf.MoveTowards(MicTestMeter,target,Time.unscaledDeltaTime*(target>MicTestMeter?15f:4f));
        }
        private void Flush(){if(persistPreferences && settingsDirty){PlayerPrefs.Save();settingsDirty=false;}}
        private void OnApplicationPause(bool paused){if(paused)Flush();}
        private void OnApplicationFocus(bool focused){if(!focused)Flush();}
        private void OnDestroy(){if(Instance==this)Instance=null;Flush();}
    }
}
