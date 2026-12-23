using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Audio;

namespace StreamerLifeTrue
{
    // Metrics from the exact authored PCM. This is not a real microphone or a fake live spectrometer.
    [Serializable]
    internal sealed class WorkshopClipMetrics
    {
        public string id="";
        public float seconds=0,peakDb=0,rmsDb=0,leadDb=0,tailDb=0,sourceClippedPercent=0;
        public int overlapMs=0,delayMs=0;
        public float speechBandPercent=0,highBandPercent=0;
        public float[] wave=Array.Empty<float>();
        public string sha256="";
        private static string Number(float x)=>x.ToString("0.#",CultureInfo.GetCultureInfo("ru-RU"));
        private static string Db(float x)=>x < -90f ? "< −90 дБFS" : Number(x)+" дБFS";
        internal string Readout()
        {
            if(id.StartsWith("noise0",StringComparison.Ordinal))return "Фон: "+Db(leadDb)+"\nКонечная нота: "+Db(tailDb);
            if(id.StartsWith("noise1",StringComparison.Ordinal))return "Хвост: "+Db(tailDb)+"\nФон: "+Db(leadDb);
            if(id.StartsWith("gain0",StringComparison.Ordinal))return "Срезы до прослушки: "+Number(sourceClippedPercent)+"%\nRMS: "+Db(rmsDb);
            if(id.StartsWith("gain1",StringComparison.Ordinal))return "RMS: "+Db(rmsDb)+"\nПик: "+Db(peakDb);
            if(id.StartsWith("timing0",StringComparison.Ordinal))return "Наложение: "+overlapMs+" мс\nОсновной фрагмент: до 2,30 с";
            if(id.StartsWith("timing1",StringComparison.Ordinal))return "Задержка: "+delayMs+" мс\nСигнал: 0,35 с";
            if(id.StartsWith("clarity0",StringComparison.Ordinal))return "650–3200 Гц: "+Number(speechBandPercent)+"% энергии\nRMS: "+Db(rmsDb);
            return "4000–8000 Гц: "+Number(highBandPercent)+"% энергии\n650–3200 Гц: "+Number(speechBandPercent)+"%";
        }
    }

    internal sealed class WorkshopAudioBank
    {
        [Serializable] private sealed class Catalog { public WorkshopClipMetrics[] clips=Array.Empty<WorkshopClipMetrics>(); }
        private const string Root="StreamerFormatAudio/";
        private readonly Dictionary<string,WorkshopClipMetrics> metrics=new Dictionary<string,WorkshopClipMetrics>(StringComparer.Ordinal);
        private readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>(StringComparer.Ordinal);
        internal WorkshopAudioBank()
        {
            var asset=Resources.Load<TextAsset>(Root+"WorkshopAudioMetrics");
            if(asset==null)throw new InvalidOperationException("Не найдены измерения учебных аудиофрагментов.");
            var catalog=JsonUtility.FromJson<Catalog>(asset.text);
            if(catalog?.clips==null||catalog.clips.Length!=16)throw new InvalidOperationException("Некорректный набор из 16 учебных звуков.");
            foreach(var m in catalog.clips)
            {
                if(m==null||string.IsNullOrEmpty(m.id)||m.wave?.Length!=48||m.seconds!=3||metrics.ContainsKey(m.id))
                    throw new InvalidOperationException("Некорректный измеренный аудиофрагмент.");
                metrics.Add(m.id,m);
            }
        }
        internal WorkshopClipMetrics Find(string clipId)=>clipId!=null&&metrics.TryGetValue(clipId,out var m)?m:null;
        internal AudioClip Clip(string clipId)
        {
            if(Find(clipId)==null)return null;
            if(!clips.TryGetValue(clipId,out var clip)){clip=Resources.Load<AudioClip>(Root+clipId);if(clip)clips.Add(clipId,clip);}
            return clip;
        }
        internal bool AllClipsValid()
        {
            foreach(var m in metrics.Values)
            {
                var clip=Clip(m.id);
                if(!clip||clip.channels!=1||clip.frequency!=24000||clip.samples!=72000)return false;
            }
            return true;
        }
    }

    // Exactly one non-spatial comparison speaker; muted/paused settings never gate inspection.
    // No persistent preference changes, no microphone, no external audio or HTTP.
    internal sealed class WorkshopPreviewSpeaker : MonoBehaviour
    {
        private AudioSource speaker;
        private AudioMixerGroup group;
        private AudioMixer mixer;
        internal bool IsPlaying => speaker&&speaker.isPlaying;
        internal static WorkshopPreviewSpeaker Create(Transform parent)
        {
            var host=new GameObject("Локальная прослушка мастерской");host.transform.SetParent(parent,false);
            var component=host.AddComponent<WorkshopPreviewSpeaker>();component.Setup();return component;
        }
        private void Setup()
        {
            speaker=gameObject.AddComponent<AudioSource>();speaker.playOnAwake=false;speaker.loop=false;
            speaker.spatialBlend=0;speaker.dopplerLevel=0;speaker.ignoreListenerPause=false;speaker.priority=48;
            mixer=Resources.Load<AudioMixer>("StreamerAudio/ApartmentMix");
            var groups=mixer?mixer.FindMatchingGroups("Master/UI"):Array.Empty<AudioMixerGroup>();
            if(groups.Length>0)group=groups[0];speaker.outputAudioMixerGroup=group;
            ApplyVolume();
        }
        private void ApplyVolume()
        {
            if(!speaker)return;
            var audio=ApartmentAudio.Instance;
            float level=audio?audio.MasterVolume*audio.UiVolume:.5f;
            // Mixer already applies master/UI gains. In an isolated test with no mixer, use the
            // same effective gain explicitly. A true zero is always a hard mute regardless of bus state.
            bool correctBus=group&&audio&&audio.isActiveAndEnabled&&mixer&&
                mixer.GetFloat("MasterDb",out float masterDb)&&mixer.GetFloat("UiDb",out float uiDb)&&
                Mathf.Abs(masterDb-Db(audio.MasterVolume))<.5f&&Mathf.Abs(uiDb-Db(audio.UiVolume))<.5f;
            var targetGroup=correctBus?group:null;
            if(speaker.outputAudioMixerGroup!=targetGroup)speaker.outputAudioMixerGroup=targetGroup;
            speaker.volume=level<=.0001f?0f:correctBus ? .68f : .68f*level;
        }
        private static float Db(float x)=>x<=.0001f?-80f:Mathf.Clamp(20f*Mathf.Log10(x),-80f,0f);
        internal bool Play(AudioClip clip)
        {
            Stop();if(!speaker||!clip||!Application.isFocused||!isActiveAndEnabled)return false;
            ApplyVolume();if(speaker.volume<=.0001f)return false;
            speaker.clip=clip;speaker.Play();return true;
        }
        internal void Stop(){if(speaker){speaker.Stop();speaker.clip=null;}}
        private void Update(){if(IsPlaying)ApplyVolume();}
        private void OnApplicationFocus(bool focused){if(!focused)Stop();}
        private void OnApplicationPause(bool paused){if(paused)Stop();}
        private void OnDisable()=>Stop();
        private void OnDestroy()=>Stop();
    }
}
