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
        internal RectTransform ProbeWindow(string id)
        {switch(id){case "Primary":return appWindow;case "Portal":return portal;case "Messenger":return messenger;default:return chatWindow;}}
        internal RectTransform ProbeTopWindow=>TopWindow();
    }
    public sealed partial class StreamerDesktopProbe
    {
        Button WindowButton(string id,string name)
        {
            var window=desktop.ProbeWindow(id);if(window==null)throw new InvalidOperationException("No window "+id);
            foreach(var b in window.GetComponentsInChildren<Button>())if(b.name==name)return b;
            throw new InvalidOperationException("No active button in "+id+": "+name);
        }
        IEnumerator DragWindow(string id,float x,float y,Vector2? edge=null,PointerEventData.InputButton button=PointerEventData.InputButton.Left)
        {
            yield return null;Canvas.ForceUpdateCanvases();
            var window=desktop.ProbeWindow(id);var header=(RectTransform)window.Find("Перемещение окна");var item=header.GetComponent<DeskWindowDrag>();
            Canvas.ForceUpdateCanvases();
            var src=RectTransformUtility.WorldToScreenPoint(EventCamera(),header.TransformPoint(header.rect.center));
            var ev=new PointerEventData(EventSystem.current){position=src,pressPosition=src,button=button};
            var hits=new System.Collections.Generic.List<RaycastResult>();desktop.ProbeCanvas.GetComponent<GraphicRaycaster>().Raycast(ev,hits);
            Check("real window header top hit",hits.Count>0&&hits[0].gameObject.GetComponentInParent<DeskWindowDrag>()==item);
            ev.pointerCurrentRaycast=ev.pointerPressRaycast=hits[0];
            var pressed=ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,ev,ExecuteEvents.pointerDownHandler);Check("actual window drag pointer press",pressed==item.gameObject);
            var parent=(RectTransform)window.parent;
            Vector2 dest=src+new Vector2(x,y);
            if(edge.HasValue){
                var uv=edge.Value;var rect=parent.rect;
                var point=new Vector2(Mathf.Lerp(rect.xMin+2,rect.xMax-2,uv.x),Mathf.Lerp(rect.yMin+2,rect.yMax-2,uv.y));
                dest=RectTransformUtility.WorldToScreenPoint(EventCamera(),parent.TransformPoint(point));
            }
            ev.position=dest;ev.delta=dest-src;ev.pointerPress=pressed;ev.pointerDrag=item.gameObject;
            ExecuteEvents.Execute(item.gameObject,ev,ExecuteEvents.beginDragHandler);ev.dragging=true;
            ExecuteEvents.Execute(item.gameObject,ev,ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(pressed,ev,ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(item.gameObject,ev,ExecuteEvents.endDragHandler);ev.dragging=false;
            Canvas.ForceUpdateCanvases();
        }
        IEnumerator FocusComposer(InputField field,string label)
        {
            // This is the real current projection's complete UGUI pointer sequence, not
            // ActivateInputField, setting isFocused, or assigning EventSystem selection.
            PreparePointerProjection();yield return null;Canvas.ForceUpdateCanvases();
            Check(label+" friend composer is interactable",field!=null&&field.isActiveAndEnabled&&field.IsInteractable());
            var rect=field.textComponent.rectTransform;
            var pointer=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(EventCamera(),rect.TransformPoint(rect.rect.center)),button=PointerEventData.InputButton.Left,clickCount=1};
            var hits=new System.Collections.Generic.List<RaycastResult>();
            desktop.ProbeCanvas.GetComponent<GraphicRaycaster>().Raycast(pointer,hits);
            var top=hits.Count>0?hits[0].gameObject.GetComponentInParent<InputField>():null;
            if(top!=field)report.AppendLine("Composer ray "+label+": target="+(top==null?"none":top.name)+
                ", graphic="+(hits.Count==0?"none":hits[0].gameObject.name)+", pixel="+pointer.position);
            Check(label+" composer top graphics hit",top==field&&field.targetGraphic.depth>=0);
            pointer.pointerCurrentRaycast=pointer.pointerPressRaycast=hits[0];pointer.pressPosition=pointer.position;pointer.eligibleForClick=true;
            var pressed=ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerDownHandler);
            Check(label+" composer actual pointer press",pressed==field.gameObject);
            pointer.pointerPress=pressed;ExecuteEvents.Execute(pressed,pointer,ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(pressed,pointer,ExecuteEvents.pointerClickHandler);
            // InputField defers activation until its ordinary LateUpdate after a click.
            for(int i=0;i<4&&!field.isFocused;i++)yield return null;
            Check(label+" composer owns real caret and input selection",field.isFocused&&desktop.ProbeTypingOwned&&
                EventSystem.current.currentSelectedGameObject==field.gameObject);
        }
        IEnumerator TypeComposer(InputField field,string text,string label)
        {
            Check(label+" keyboard starts in real focused empty composer",field.isFocused&&field.text.Length==0&&
                EventSystem.current.currentSelectedGameObject==field.gameObject);
            // Deliver character events through Unity's normal InputField keyboard handler.
            // This is not real OS key injection, and no probe assignment of InputField.text.
            foreach(char c in text)
            {
                var e=new Event{type=EventType.KeyDown,character=c};field.ProcessEvent(e);
            }
            yield return null;
            Check(label+" actual keyboard path writes Cyrillic and advances caret",field.text==text&&field.caretPosition==text.Length&&field.isFocused&&desktop.ProbeTypingOwned);
        }

        void ProbeVisibleButtonTypography(string label)
        {
            Canvas.ForceUpdateCanvases();int visible=0;
            foreach(var b in desktop.ProbeCanvas.GetComponentsInChildren<Button>()){
                if(!b.isActiveAndEnabled||!b.IsInteractable())continue;
                var rect=b.transform as RectTransform;
                if(rect==null)continue;
                var text=b.transform.Find("Подпись")?.GetComponent<Text>();
                if(text==null||string.IsNullOrEmpty(text.text))continue;
                Check(label+" has visible button "+b.name,FitsViewport(b));
                // Actual Unity font measurement at the in-use size. Best fitting controls keep
                // their authored baseline. A wrapped or clipped caption is not accepted.
                var settings=text.GetGenerationSettings(text.rectTransform.rect.size);
                if(text.resizeTextForBestFit){
                    int used=text.cachedTextGenerator.fontSizeUsedForBestFit;
                    settings.fontSize=used>0?used:text.resizeTextMinSize;
                    settings.resizeTextForBestFit=false;
                    Check(label+" baseline "+b.name,settings.fontSize>=text.resizeTextMinSize);
                }
                float h=new TextGenerator().GetPreferredHeight(text.text,settings)/text.pixelsPerUnit;
                Check(label+" text height "+b.name,h<=text.rectTransform.rect.height+2);
                visible++;
            }
            Check(label+" rendered actionable controls",visible>1);
        }
        void ProbeDockCaptionGeometry(string projection)
        {
            string[] ids={"Приложения","Студия","Режиссёрская","Окно игры","Платформа Волна","Связь с авторами",
                "Окно чата","Браузер","Лавка","Журнал","Интерьер"};
            Canvas.ForceUpdateCanvases();
            foreach(string id in ids)
            {
                var button=ButtonNamed(id);var caption=button.transform.Find("Имя")?.GetComponent<Text>();
                Check(projection+" actual named dock caption "+id,caption!=null&&caption.isActiveAndEnabled&&!string.IsNullOrEmpty(caption.text));
                // cachedTextGenerator supplies the actual mesh of this rendered label. Merely
                // having a Text component or a valid measured bounding box is not enough:
                // rc.1's captions were entirely absent from the real image.
                Check(projection+" dock caption emits visible glyph geometry "+id,caption.depth>=0&&caption.cachedTextGenerator.vertexCount>4);
                var rect=caption.rectTransform.rect;
                var settings=caption.GetGenerationSettings(rect.size);
                if(caption.resizeTextForBestFit)
                {
                    int chosen=caption.cachedTextGenerator.fontSizeUsedForBestFit;
                    settings.fontSize=chosen>0?chosen:caption.resizeTextMinSize;settings.resizeTextForBestFit=false;
                }
                Check(projection+" dock caption remains within label "+id,new TextGenerator().GetPreferredHeight(caption.text,settings)/caption.pixelsPerUnit<=rect.height+2);
            }
        }
        void SaveLayout(string filename)
        {
            if(!captureDashboard)return;
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            try{
                Check("direct readback has actual game-window dimensions: "+filename,shot!=null&&shot.width==Screen.width&&shot.height==Screen.height);
                File.WriteAllBytes(Path.Combine(directory,filename),shot.EncodeToPNG());
            }
            finally{if(shot!=null)Destroy(shot);}
        }
        IEnumerator SaveDirectLayout(string filename)
        {
            if(!captureDashboard){yield return null;yield break;}
            var canvas=desktop.ProbeCanvas;
            Check("direct layout capture uses real active overlay",canvas&&canvas.renderMode==RenderMode.ScreenSpaceOverlay);
            int savedOrder=canvas.sortingOrder;
            try
            {
                // The fixture lives beside an untouched real startup menu. Sort only
                // this isolated Canvas above it for the actual game-window readback.
                canvas.sortingOrder=32000;yield return new WaitForEndOfFrame();
                SaveLayout(filename);
            }
            finally {if(canvas)canvas.sortingOrder=savedOrder;}
        }
        IEnumerator CaptureAppOnPhysicalGlass(Camera view,int requestedHeight,int zoom,string name)
        {
            if(!captureDashboard)yield break;
            // Even when a cloud Windows session clamps its actual desktop, this is a real
            // world-space Canvas rendered by HDRP into the requested physical display pixels.
            // Report this distinctly from the actual Screen.width/Screen.height capture.
            ReleasePointerProjection();desktop.SetViewMode(ComputerViewMode.Physical);
            BeginGlassCapture(view,requestedHeight);yield return null;yield return null;yield return null;
            SaveGlassCapture(requestedHeight,"layout-"+name+"-"+zoom+"pct-glass");EndGlassCapture();
            desktop.SetViewMode(ComputerViewMode.Focus);yield return null;
        }
        IEnumerator VerifyWindowUsability(Transform anchor,Camera view)
        {
            CareerStore store=null;int generation=0;
            int oldWidth=Screen.width,oldHeight=Screen.height;var oldFullscreen=Screen.fullScreenMode;
            try
            {
                foreach(var requested in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080)})
                {
                    Screen.SetResolution(requested.x,requested.y,FullScreenMode.Windowed);
                    for(int n=0;n<45&&(Screen.width!=requested.x||Screen.height!=requested.y);n++)yield return null;
                    string pixels=Screen.width+"x"+Screen.height;
                    if(Screen.width!=requested.x||Screen.height!=requested.y)report.AppendLine("Requested "+requested.x+"x"+requested.y+" unavailable: actual "+pixels+". This is not proof of requested display size.");
                    else report.AppendLine("Actual window size "+pixels+" verified.");
                    foreach(float scale in new[]{1f,1.15f,1.3f})
                    {
                        bool fresh=store==null;
                        if(fresh)store=new CareerStore(Path.Combine(directory,"layout-check-"+(++generation)));
                        bool passed=false;
                        yield return RecordedPhase("layout "+requested.x+"x"+requested.y+" actual "+pixels+" "+Mathf.RoundToInt(scale*100)+"%",
                            VerifyLayoutCase(anchor,view,store,fresh,requested,scale,pixels),ok=>passed=ok);
                        if(!passed)
                        {
                            // Preserve the failure in the report. The next requested combination
                            // still executes from an entirely new isolated career and desktop.
                            store=null;yield return RenewProbeDesktop(view);
                        }
                    }
                }
            }
            finally {Screen.SetResolution(oldWidth,oldHeight,oldFullscreen);if(desktop!=null)desktop.SetTextScale(1);}
        }
        IEnumerator VerifyLayoutCase(Transform anchor,Camera view,CareerStore store,bool fresh,Vector2Int requested,float scale,string pixels)
        {
            if(fresh)
            {
                service=new CareerService(store);
                Check("new isolated layout profile",service.StartNewCareer(false));desktop.Initialize(service,anchor,view);
                desktop.SetSeated(true);desktop.SetViewMode(ComputerViewMode.Focus);
                Check("layout uses actual game canvas",desktop.ProbeCanvas.renderMode==RenderMode.ScreenSpaceOverlay);
            }
            string label=pixels+" at "+Mathf.RoundToInt(scale*100)+"%";
            desktop.SetTextScale(scale);desktop.ProbeRefresh();yield return Click("Платформа Волна");yield return Click("Платформа Каталог");yield return Click("Категория 0");yield return Click("Канал nika");Check("selected directory action available before coverage",WindowButton("Portal","Смотреть выбранный канал").IsInteractable());
            yield return null;ProbeVisibleButtonTypography(label+" platform");ProbeDockCaptionGeometry(label+" direct");
            var first=desktop.ProbeWindow("Portal");yield return Click("Связь с авторами");var second=desktop.ProbeWindow("Messenger");
            Check("newer window is foreground",desktop.ProbeTopWindow==second);
            var blocked=WindowButton("Portal","Смотреть выбранный канал");
            Check("covered target cannot be submitted",!blocked.IsInteractable());int oldId=service.Profile.Subscribers;
            ExecuteEvents.Execute<ISubmitHandler>(blocked.gameObject,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);
            Check("keyboard did not activate covered navigation",desktop.ProbeTopWindow==second&&service.Profile.Subscribers==oldId);
            yield return null;ProbeVisibleButtonTypography(label+" messenger");
            yield return Click("ЛС nika");var dm=second.GetComponentInChildren<InputField>();
            Check("actual messenger has one composed input field",dm!=null);
            bool firstContact=!service.Profile.IsCreatorFriend("nika");
            if(firstContact)
            {
                // RC2 correctly disabled a stranger's DM: the fixture had never
                // used its own Add Friend button. Assert the restriction first.
                Check("new stranger cannot type or send a private message",!dm.IsInteractable()&&
                    !WindowButton("Messenger","Отправить личное сообщение").IsInteractable());
                yield return Click("Добавить стримера");
                Check("friend added through actual UI and persisted exactly to same selected contact",
                    service.Profile.IsCreatorFriend("nika")&&new CareerService(store).Profile.IsCreatorFriend("nika"));
            }
            yield return FocusComposer(dm,label+" before maximize");
            const string sentMessage="Проверка ввода";
            const string draft="Проверка масштабирования";
            if(firstContact)yield return TypeComposer(dm,sentMessage,label+" first Cyrillic message");
            else Check("previous draft survives across resolution and scale",dm.text==draft);
            var expected=firstContact?sentMessage:draft;
            yield return Click("Развернуть связь");Check("maximize preserves app and enlarges it without distorted font",second.localScale.x>1&&Mathf.Approximately(second.localScale.x,second.localScale.y));
            yield return FocusComposer(dm,label+" maximized");
            Check("maximize keeps same real composer and unsent text",ReferenceEquals(dm,second.GetComponentInChildren<InputField>())&&dm.text==expected);
            yield return Click("Развернуть связь");Check("restore returns to authored size",Mathf.Approximately(second.localScale.x,1));
            yield return FocusComposer(dm,label+" after restore");
            Check("restored real text input remains focusable and retains text",dm.IsInteractable()&&dm.text==expected);
            if(firstContact)
            {
                yield return Click("Отправить личное сообщение");
                bool saved=false;foreach(var m in new CareerService(store).Profile.CreatorMessages("nika"))if(m.FromPlayer&&m.Text==sentMessage)saved=true;
                Check("actual clicked Send persists typed private message and clears composer",saved&&dm.text=="");
                yield return FocusComposer(dm,label+" compose unsent draft");
                yield return TypeComposer(dm,draft,label+" persistent Cyrillic draft");
            }
            var before=second.anchoredPosition;yield return DragWindow("Messenger",before.x<50?60:-60,before.y>-48?-10:10);
            Check("window drag changes position",Vector2.Distance(second.anchoredPosition,before)>1);
            yield return Click("Журнал");yield return Click("Связь с авторами");Check("same messenger survives page change",ReferenceEquals(second,desktop.ProbeWindow("Messenger"))&&dm.text=="Проверка масштабирования");
            yield return FocusComposer(dm,label+" after application reparent");
            before=second.anchoredPosition;yield return DragWindow("Messenger",45,-7);
            Check("drag after reparent still works",Vector2.Distance(second.anchoredPosition,before)>1);
            yield return DragWindow("Messenger",0,0,new Vector2(0,.5f));
            Check("dropping at the left edge snaps the live window without resizing",Mathf.Abs(second.anchoredPosition.x)<.1f&&Mathf.Approximately(second.localScale.x,1));
            if(requested.x==1280&&Mathf.Approximately(scale,1f)){
                var pinned=second.anchoredPosition;
                yield return DragWindow("Messenger",0,0,new Vector2(.5f,1),PointerEventData.InputButton.Right);
                Check("right-button release at the top cannot maximize the regular window",Mathf.Approximately(second.localScale.x,1)&&Vector2.Distance(pinned,second.anchoredPosition)<.1f);
                yield return DragWindow("Messenger",0,0,new Vector2(1,.5f));
                Check("dropping at the right edge uses the same app",Mathf.Abs(second.anchoredPosition.x+second.rect.width-1152)<.1f&&Mathf.Approximately(second.localScale.x,1));
                yield return DragWindow("Messenger",0,0,new Vector2(.5f,1));
                Check("dropping at the top edge maximizes the same window",second.localScale.x>1&&Mathf.Approximately(second.localScale.x,second.localScale.y));
                pinned=second.anchoredPosition;
                yield return DragWindow("Messenger",0,0,new Vector2(0,.5f),PointerEventData.InputButton.Right);
                Check("right drag cannot restore or move the maximized window",second.localScale.x>1&&Vector2.Distance(pinned,second.anchoredPosition)<.1f);
                yield return Click("Развернуть связь");
                Check("restore after snapping preserves the draft",Mathf.Approximately(second.localScale.x,1)&&dm.text=="Проверка масштабирования");
            }
            Check("window is clamped clear of taskbar and titlebar",second.anchoredPosition.x>=0&&-second.anchoredPosition.y>=31&&second.anchoredPosition.x+second.rect.width<=1152.1f&&-second.anchoredPosition.y+second.rect.height<=585.1f);
            yield return SaveDirectLayout("layout-request-"+requested.x+"x"+requested.y+"-actual-"+pixels+"-"+Mathf.RoundToInt(scale*100)+"-messenger.png");
            if(scale<1.01f||scale>1.25f)yield return CaptureAppOnPhysicalGlass(view,requested.y,Mathf.RoundToInt(scale*100),"messenger");
            // Capturing physical glass happens at 100/130%, not at 115%. Do not
            // rely on those projection transitions incidentally releasing the caret.
            yield return FocusComposer(dm,label+" before Escape");
            Check("first Escape releases real typing but keeps same app and unsent draft",
                desktop.HandleEscape()&&!desktop.ProbeTypingOwned&&second.gameObject.activeSelf&&dm.text==draft&&desktop.ProbeTopWindow==second);
            Check("second Escape dismisses top actual app without clearing draft",
                desktop.HandleEscape()&&!second.gameObject.activeSelf&&dm.text==draft);
            yield return Click("Платформа Волна");Check("same portal survives foreground changes",ReferenceEquals(first,desktop.ProbeWindow("Portal")));yield return Click("Свернуть платформу");
            yield return Click("Лавка");yield return Click("Витрина электроники");Page("Equipment");
            // PC catalog's category controls reflect actual server-model-free products.
            yield return null;ProbeVisibleButtonTypography(label+" shop");
            yield return SaveDirectLayout("layout-request-"+requested.x+"x"+requested.y+"-actual-"+pixels+"-"+Mathf.RoundToInt(scale*100)+"-store.png");
            if(scale<1.01f||scale>1.25f)yield return CaptureAppOnPhysicalGlass(view,requested.y,Mathf.RoundToInt(scale*100),"store");
            yield return Click("Студия");yield return Click("Приложения");
            InputField find=null;foreach(var input in desktop.ProbeCanvas.GetComponentsInChildren<InputField>())if(input.name=="Поиск приложений")find=input;
            Check("start menu search is actual editable field",find!=null);find.text="неизвестный запрос";
            Check("search has an honest empty result",TextContains("Ничего не найдено"));
            find.text="журнал";yield return Click("Открыть из меню Журнал");Page("Journal");yield return Click("Студия");
            yield return Click("Уведомления станции");Check("notification center uses actual empty profile",TextContains("Новых событий нет."));yield return Click("Закрыть уведомления");
        }
    }
}
#endif
