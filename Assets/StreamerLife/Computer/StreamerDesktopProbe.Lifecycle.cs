#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        internal bool ProbePrimaryClosed=>primaryClosed;
        internal bool ProbeTypingOwned=>IsTyping;
    }
    public sealed partial class StreamerDesktopProbe
    {
        IEnumerator VerifyWindowLifecycle(Transform anchor,Camera view)
        {
            var store=new CareerStore(Path.Combine(directory,"real-window-lifecycle"));service=new CareerService(store);
            Check("new window lifecycle career",service.StartNewCareer(false));desktop.Initialize(service,anchor,view);
            desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);desktop.SetTextScale(1.3f);
            yield return Click("Платформа Волна");yield return Click("Платформа Каталог");yield return Click("Канал nika");
            var one=desktop.ProbeWindow("Portal");
            yield return Click("Свернуть платформу");Check("portal minimized, same presentation retained",one!=null&&!one.gameObject.activeSelf);
            yield return Click("Платформа Волна");Check("restore directory is the same open app",ReferenceEquals(one,desktop.ProbeWindow("Portal"))&&TextContains("Ника в кадре"));
            yield return Click("Закрыть платформу");Check("closed platform presentation absent",desktop.ProbeWindow("Portal")==null);
            yield return Click("Платформа Волна");Check("reopen creates actual new platform presentation",!ReferenceEquals(one,desktop.ProbeWindow("Portal"))&&TextContains("СЕЙЧАС НЕ В ЭФИРЕ"));
            yield return Click("Закрыть платформу");
            yield return Click("Связь с авторами");yield return Click("ЛС nika");yield return Click("Добавить стримера");
            var messenger=desktop.ProbeWindow("Messenger");var dm=messenger.GetComponentInChildren<InputField>();dm.text="Неотправленный черновик";
            desktop.SetViewMode(ComputerViewMode.Physical);PreparePointerProjection();yield return null;Canvas.ForceUpdateCanvases();
            var rect=(RectTransform)dm.transform;var hit=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(EventCamera(),rect.TransformPoint(rect.rect.center)),button=PointerEventData.InputButton.Left};
            var hits=new System.Collections.Generic.List<RaycastResult>();desktop.ProbeCanvas.GetComponent<GraphicRaycaster>().Raycast(hit,hits);
            Check("physical input field has the top actual hit",hits.Count>0&&hits[0].gameObject.GetComponentInParent<InputField>()==dm);
            hit.pointerCurrentRaycast=hit.pointerPressRaycast=hits[0];hit.pressPosition=hit.position;hit.eligibleForClick=true;
            var pressed=ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,hit,ExecuteEvents.pointerDownHandler);Check("physical text field got actual pointer press",pressed==dm.gameObject);
            hit.pointerPress=pressed;ExecuteEvents.Execute(pressed,hit,ExecuteEvents.pointerUpHandler);ExecuteEvents.Execute(pressed,hit,ExecuteEvents.pointerClickHandler);yield return null;
            Check("desktop owns actual typed input in physical projection",desktop.ProbeTypingOwned);
            desktop.SetSeatedLookInput(true);
            Check("physical head-look correctly releases input ownership, no field submission",!desktop.ProbeTypingOwned&&!desktop.ProbeCanvas.GetComponent<CanvasGroup>().blocksRaycasts&&dm.text=="Неотправленный черновик");
            desktop.SetSeatedLookInput(false);Check("look release returns cursor input on same monitor",desktop.ProbeCanvas.GetComponent<CanvasGroup>().blocksRaycasts);
            desktop.SetViewMode(ComputerViewMode.Focus);yield return Click("Свернуть связь");
            yield return Click("Связь с авторами");Check("minimized messenger preserves same draft",ReferenceEquals(messenger,desktop.ProbeWindow("Messenger"))&&dm.text=="Неотправленный черновик");
            yield return Click("Закрыть связь");yield return Click("Связь с авторами");
            var fresh=desktop.ProbeWindow("Messenger").GetComponentInChildren<InputField>();
            Check("explicit close releases unsent draft but actual friendship persists",!ReferenceEquals(messenger,desktop.ProbeWindow("Messenger"))&&fresh.text==""&&new CareerService(store).Profile.IsCreatorFriend("nika"));
            yield return Click("Закрыть связь");
            yield return Click("Приложения");Check("system search opened",desktop.HasSystemPopup);
            desktop.SetViewMode(ComputerViewMode.Physical);Check("changing projection closes modal, doesn't leave hidden input shield",!desktop.HasSystemPopup);
            desktop.SetViewMode(ComputerViewMode.Focus);
            yield return Click("Уведомления станции");desktop.SetViewMode(ComputerViewMode.Physical);Check("notifications close on projection switch",!desktop.HasSystemPopup);desktop.SetViewMode(ComputerViewMode.Focus);
            yield return Click("Лавка");yield return Click("Витрина электроники");Page("Equipment");var shop=desktop.ProbeWindow("Primary");
            yield return Click("Свернуть окно");yield return Click("Лавка");Page("Equipment");
            Check("shop taskbar restores real product page, not a redundant instance",ReferenceEquals(shop,desktop.ProbeWindow("Primary")));
            yield return Click("Закрыть окно");Check("closed shop no longer owns hidden UI",desktop.ProbePrimaryClosed&&desktop.ProbeWindow("Primary")==null&&desktop.MayStandFromKeyboard);
            yield return Click("Лавка");Check("closed shop reconstructs a real presentation",!desktop.ProbePrimaryClosed&&!ReferenceEquals(shop,desktop.ProbeWindow("Primary")));
            yield return Click("Режиссёрская");yield return Click("Пуск или остановка трансляции");
            var live=service.ActiveSession;Check("live room can close individual apps",live!=null);
            yield return Click("Закрыть окно");Check("primary close never settles broadcast",desktop.ProbePrimaryClosed&&ReferenceEquals(live,service.ActiveSession));
            var chat=desktop.ProbeWindow("Chat");Check("actual live chat remains independently visible",chat!=null&&chat.gameObject.activeInHierarchy);
            yield return Click("Свернуть чат");yield return Click("Окно чата");Check("chat minimize keeps current live view",ReferenceEquals(chat,desktop.ProbeWindow("Chat")));
            yield return Click("Закрыть чат");desktop.ProbeRefresh();yield return null;
            Check("closed chat doesn't unexpectedly remount on refresh",desktop.ProbeWindow("Chat")==null&&ReferenceEquals(live,service.ActiveSession));
            yield return Click("Окно чата");Check("taskbar creates a fresh current-broadcast chat",!ReferenceEquals(chat,desktop.ProbeWindow("Chat"))&&ReferenceEquals(live,service.ActiveSession));
            yield return Click("Платформа Волна");yield return Click("Закрыть платформу");Check("closing public page preserves broadcast",ReferenceEquals(live,service.ActiveSession));
            yield return Click("Режиссёрская");Check("reopening studio restores same session, not a new broadcast",ReferenceEquals(live,service.ActiveSession)&&!desktop.ProbePrimaryClosed);
            service.Advance(2);Check("finish test session explicitly",service.FinishStream());desktop.SetTextScale(1);
            yield return null;Page("Result");var previousResult=desktop.ProbeWindow("Primary");
            yield return Click("Связь с авторами");
            desktop.ProbeWindow("Messenger").GetComponentInChildren<InputField>().text="Старый личный черновик";
            yield return Click("Приложения");Check("old career still has real modal and unsent draft",desktop.HasSystemPopup);
            Check("explicit replacement succeeds",service.StartNewCareer(true));desktop.ResetForNewCareer();
            Check("new profile clears former modal/apps/input balance context",service.Profile.History.Count==0&&!service.Profile.IsCreatorFriend("nika")&&!desktop.HasSystemPopup&&desktop.ProbeWindow("Messenger")==null&&desktop.ProbeWindow("Portal")==null);
            desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);yield return null;Page("Studio");
            Check("fresh resit reconstructs studio without old result",!ReferenceEquals(previousResult,desktop.ProbeWindow("Primary"))&&!desktop.ProbePrimaryClosed&&desktop.MayStandFromKeyboard);
            yield return Click("Начать эфир");Check("actual fresh studio can start a new session",service.ActiveSession!=null);
            Check("complete isolated fresh probe",service.FinishStream());yield return null;
        }
    }
}
#endif
