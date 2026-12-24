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
        void PoseStudioPerformer()
        {
            bool available=Mode==ApartmentMode.Computer&&focused&&!IsPaused&&!desktop.StreamPaused&&rig.StudioLens;
            var cue=ObserveStudioEvent(Career.ActiveSession,available);
            if(!available){UnbindStudioEditor();return;}
            bool typing=desktop.HasTypingFocus&&!desktop.WantsPointerLock;
            ObserveStudioEditor(typing);
            // The actual virtual head view supplies the glance. Full glass focus and play
            // return to a normal desk gaze instead of rotating with a captured minigame.
            float yaw=0,pitch=0;
            if(ComputerView==ComputerViewMode.Physical&&!desktop.WantsPointerLock)
            {
                var look=rig.transform.InverseTransformDirection(Player.Eyes.transform.forward);
                yaw=Mathf.Atan2(look.x,look.z)*Mathf.Rad2Deg;
                pitch=-Mathf.Asin(Mathf.Clamp(look.y,-1,1))*Mathf.Rad2Deg;
            }
            bool edited=studioEdited;studioEdited=false;
            var pose=new StudioMotionInput{Live=Career.IsBroadcastLive,Typing=typing,Edited=edited,Playing=desktop.WantsPointerLock,
                LookYaw=yaw,LookPitch=pitch,Reduced=prefs.ReducedMotion,Reaction=cue};
            rig.AdvanceStudioPerformer(Time.unscaledDeltaTime,pose);
        }
    }
}
