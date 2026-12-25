#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace StreamerLifeTrue
{
    public sealed partial class StreamerDesktopProbe
    {
        IEnumerator VerifyExplicitLiveLeave(Transform anchor,Camera view)
        {
            service=new CareerService(new CareerStore(Path.Combine(directory,"active-stream-leave")));
            Check("new isolated departure probe",service.StartNewCareer(false));
            desktop.Initialize(service,anchor,view);desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
            yield return Click("Режиссёрская");yield return Click("Пуск или остановка трансляции");
            var live=service.ActiveSession;Check("free live before leaving desk",live!=null&&live.HostAtDesk);
            var director=desktop.ProbeWindow("Primary");int requests=0;
            Action request=()=>{requests++;desktop.SetSeated(false);service.SetHostAtDesk(false);};
            desktop.StandRequested+=request;
            try{
                // Test the actual PC control and its boundary with the one game-flow event.
                // Full character movement/clock ownership is proved independently by ApartmentPlayer.
                Check("explicit live exit is allowed only when input not captured",desktop.MayStandFromKeyboard);
                yield return Click("Встать из-за ПК");
                Check("live stand emitted one real gameflow event and disabled PC input",requests==1&&!desktop.ProbeCanvas.GetComponent<CanvasGroup>().blocksRaycasts&&!live.HostAtDesk&&ReferenceEquals(live,service.ActiveSession));
                double before=live.ElapsedSeconds;long gross=live.GrossDonationsRubles,paid=live.GrossPaidSubscriptionsRubles;int followers=live.NewSubscribers;
                for(int i=0;i<80;i++)service.Advance(.5);
                Check("absence keeps same show running without passive receipts",ReferenceEquals(live,service.ActiveSession)&&live.ElapsedSeconds>before&&live.GrossDonationsRubles==gross&&live.GrossPaidSubscriptionsRubles==paid&&live.NewSubscribers==followers);
                desktop.SetSeated(true);service.SetHostAtDesk(true);desktop.SetViewMode(ComputerViewMode.Focus);
                Check("return restores same exact desktop window and show identity",ReferenceEquals(director,desktop.ProbeWindow("Primary"))&&ReferenceEquals(live,service.ActiveSession)&&live.HostAtDesk);
                yield return Click("Платформа Волна");yield return Click("Платформа Чат");
                var input=desktop.ProbeWindow("Portal").GetComponentInChildren<InputField>();
                Check("live owner has a real public text field",input!=null);
                PreparePointerProjection();yield return null;Canvas.ForceUpdateCanvases();
                var rect=(RectTransform)input.transform;
                var hit=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(EventCamera(),rect.TransformPoint(rect.rect.center)),button=PointerEventData.InputButton.Left};
                var hits=new List<RaycastResult>();desktop.ProbeCanvas.GetComponent<GraphicRaycaster>().Raycast(hit,hits);
                Check("live public text field has top rendered hit",hits.Count>0&&hits[0].gameObject.GetComponentInParent<InputField>()==input);
                hit.pointerCurrentRaycast=hit.pointerPressRaycast=hits[0];hit.pressPosition=hit.position;hit.eligibleForClick=true;
                var pressed=ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,hit,ExecuteEvents.pointerDownHandler);
                Check("real typing control owns the pointer press",pressed==input.gameObject);
                hit.pointerPress=pressed;ExecuteEvents.Execute(pressed,hit,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(pressed,hit,ExecuteEvents.pointerClickHandler);
                yield return null;
                Check("typing cannot trigger departure",desktop.ProbeTypingOwned&&!desktop.MayStandFromKeyboard);
                desktop.SetViewMode(ComputerViewMode.Physical);desktop.SetViewMode(ComputerViewMode.Focus);
                yield return Click("Закрыть платформу");yield return Click("Окно игры");yield return Click("Войти в арену");
                Check("captured FPS keeps its input and cannot stand",desktop.WantsPointerLock&&!desktop.MayStandFromKeyboard);
                desktop.SetViewMode(ComputerViewMode.Physical);desktop.SetViewMode(ComputerViewMode.Focus);
                Check("released capture returns explicit leave availability",!desktop.WantsPointerLock&&desktop.MayStandFromKeyboard);
                Check("explicit probe can settle its same original stream exactly once",service.FinishStream());yield return null;
            }finally{desktop.StandRequested-=request;}
        }
    }
}
#endif
