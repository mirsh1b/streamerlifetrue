using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace StreamerLifeTrue
{
    public sealed partial class ApartmentGameFlow
    {
        InputField studioEditor;UnityAction<string> studioEditListener;bool studioEdited;
        StreamSession studioObserved;int studioEventCount;
        double nextGazeSample;Vector3 cachedGaze;bool cachedFocus;Transform cachedSelection;
        void UnbindStudioEditor()
        {
            if(studioEditor&&studioEditListener!=null)studioEditor.onValueChanged.RemoveListener(studioEditListener);
            studioEditor=null;studioEdited=false;
        }
        void ObserveStudioEditor(bool hasFocus)
        {
            InputField chosen=null;
            var selected=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
            if(hasFocus&&selected!=null)selected.TryGetComponent(out chosen);
            if(chosen==studioEditor)return;
            UnbindStudioEditor();
            if(!chosen)return;
            studioEditor=chosen;
            // Nothing from the field is stored or transmitted. Its actual change is only a
            // transient animation pulse, not a record of typed characters or a system key hook.
            if(studioEditListener==null)studioEditListener=_=>studioEdited=true;
            studioEditor.onValueChanged.AddListener(studioEditListener);
        }
        StudioReaction ObserveStudioEvent(StreamSession session,bool show)
        {
            if(!ReferenceEquals(session,studioObserved)){studioObserved=session;studioEventCount=session?.DiaryEvents.Count??0;return StudioReaction.None;}
            if(session==null)return StudioReaction.None;
            var log=session.DiaryEvents;StudioReaction best=StudioReaction.None;
            // Advance even while a camera is absent: attaching hardware must not replay old events.
            for(int i=studioEventCount;i<log.Count;i++)
            {
                var kind=log[i].Kind;
                StudioReaction r=kind==BroadcastEventKind.RoundWon?StudioReaction.Win:
                    kind==BroadcastEventKind.ClippingStarted?StudioReaction.CheckAudio:
                    kind==BroadcastEventKind.FirstTag||kind==BroadcastEventKind.FormatTaskCorrect?StudioReaction.Good:
                    kind==BroadcastEventKind.ViewerAnswered?StudioReaction.Answer:StudioReaction.None;
                if((int)r>(int)best)best=r;
            }
            studioEventCount=log.Count;return show?best:StudioReaction.None;
        }
        Vector3 ReadPerformerTarget()
        {
            // Captured minigame is rendered by the primary desktop, never by the avatar's camera.
            if(desktop.WantsPointerLock){nextGazeSample=0;return rig.ScreenCenter.position;}
            var selected=desktop.SelectedMonitorAnchor;bool focus=TargetIsMonitor;
            double now=Time.unscaledTimeAsDouble;
            if(now<nextGazeSample&&selected==cachedSelection&&focus==cachedFocus)return cachedGaze;
            nextGazeSample=now+1.0/30;cachedFocus=focus;cachedSelection=selected;cachedGaze=rig.ScreenCenter.position;
            if(!TryReadSeatedGaze(out var origin,out var direction,out var display))return cachedGaze;
            if(display&&display.gameObject.activeInHierarchy)
            {
                cachedGaze=display.position;
                // Full focus always chooses the actual selected monitor. Physical glance
                // retains the exact eye-ray point on that glass rather than changing desktop input.
                if(!focus)
                {
                    var ray=new Ray(origin,direction);var plane=new Plane(display.forward,display.position);
                    if(plane.Raycast(ray,out float d)&&d>0)cachedGaze=ray.GetPoint(d);
                }
            }
            else cachedGaze=origin+direction*1.8f;
            return cachedGaze;
        }
        void PoseStudioPerformer()
        {
            bool available=Mode==ApartmentMode.Computer&&focused&&!IsPaused&&!desktop.StreamPaused&&rig.StudioLens;
            var cue=ObserveStudioEvent(Career.ActiveSession,available);
            if(!available){UnbindStudioEditor();nextGazeSample=0;return;}
            bool typing=desktop.HasTypingFocus&&!desktop.WantsPointerLock;
            ObserveStudioEditor(typing);
            var gaze=ReadPerformerTarget();
            var target=rig.transform.InverseTransformPoint(gaze);
            bool edited=studioEdited;studioEdited=false;
            var pose=new StudioMotionInput{Live=Career.IsBroadcastLive,Typing=typing,Edited=edited,Playing=desktop.WantsPointerLock,
                HasTarget=true,TargetX=target.x,TargetY=target.y,TargetZ=target.z,Reduced=prefs.ReducedMotion,Reaction=cue};
            rig.AdvanceStudioPerformer(Time.unscaledDeltaTime,pose);
        }
    }
}
