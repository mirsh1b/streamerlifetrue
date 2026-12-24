using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        // Four actual movable windows. Covered controls may remain in their app state, but
        // cannot receive keyboard/controller submit through a window the player cannot see.
        bool primaryBeforePage;
        readonly RectTransform[] stackBeforePage=new RectTransform[3];
        void RememberFloatingStack()
        {
            primaryBeforePage=TopWindow()==appWindow&&IsDisplayed(appWindow);
            stackBeforePage[0]=chatWindow;stackBeforePage[1]=portal;stackBeforePage[2]=messenger;
            for(int i=0;i<stackBeforePage.Length;i++)for(int j=i+1;j<stackBeforePage.Length;j++)
                if(stackBeforePage[i]==null||(stackBeforePage[j]!=null&&stackBeforePage[j].GetSiblingIndex()<stackBeforePage[i].GetSiblingIndex()))
                    (stackBeforePage[i],stackBeforePage[j])=(stackBeforePage[j],stackBeforePage[i]);
        }
        void RestoreFloatingStack()
        {
            foreach(var win in stackBeforePage)if(IsDisplayed(win))win.SetAsLastSibling();
            if(primaryBeforePage&&IsDisplayed(appWindow))appWindow.SetAsLastSibling();
            for(int i=0;i<stackBeforePage.Length;i++)stackBeforePage[i]=null;
        }
        bool IsDisplayed(RectTransform win)=>win!=null&&win.gameObject.activeInHierarchy&&win.parent==pageRoot;
        RectTransform TopWindow()
        {
            RectTransform top=null;
            Earlier(appWindow);Earlier(chatWindow);Earlier(portal);Earlier(messenger);return top;
            void Earlier(RectTransform candidate){if(IsDisplayed(candidate)&&(top==null||candidate.GetSiblingIndex()>top.GetSiblingIndex()))top=candidate;}
        }
        internal void RaiseOwningWindow(Transform node)
        {
            RectTransform win=null;
            if(IsDisplayed(appWindow)&&node.IsChildOf(appWindow))win=appWindow;
            else if(IsDisplayed(chatWindow)&&node.IsChildOf(chatWindow))win=chatWindow;
            else if(IsDisplayed(portal)&&node.IsChildOf(portal))win=portal;
            else if(IsDisplayed(messenger)&&node.IsChildOf(messenger))win=messenger;
            if(win!=null&&TopWindow()!=win){win.SetAsLastSibling();RefreshWindowGates();}
        }
        void RaisePrimary(){if(IsDisplayed(appWindow)){appWindow.SetAsLastSibling();RefreshWindowGates();}}
        bool Covered(Selectable control)=>control!=null&&CoveredRect((RectTransform)control.transform);
        bool CoveredRect(RectTransform rect)
        {
            if(rect==null||pageRoot==null||!rect.IsChildOf(pageRoot))return false;
            var node=(Transform)rect;
            while(node.parent!=pageRoot&&node.parent!=null)node=node.parent;
            int z=node.GetSiblingIndex();
            var point=rect.TransformPoint(rect.rect.center);
            return Behind(appWindow)||Behind(chatWindow)||Behind(portal)||Behind(messenger);
            bool Behind(RectTransform w)=>IsDisplayed(w)&&w!=node&&w.GetSiblingIndex()>z&&w.rect.Contains((Vector2)w.InverseTransformPoint(point));
        }
        internal void RefreshWindowGates()
        {
            if(ui==null)return;
            foreach(var item in ui.FocusOrder){
                if(!item)continue;var guard=item.GetComponent<DeskWindowControl>();if(guard!=null)guard.SetCovered(Covered(item));
            }
            var selected=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
            if(selected!=null&&selected.TryGetComponent<Selectable>(out var current)&&Covered(current))Deselect();
        }
        void RefreshFloatingStyle()
        {
            ui.ApplyExisting(chatWindow);ui.ApplyExisting(portal);ui.ApplyExisting(messenger);
        }
        bool DismissFloatingWindow()
        {
            var top=TopWindow();
            if(top==null)return false;
            if(top==chatWindow){chatWanted=false;SyncChatWindow();}
            else if(top==portal){portalWanted=false;SyncPortal();}
            else if(top==messenger){messengerWanted=false;SyncMessenger();}
            else return false;
            Deselect();RefreshWindowGates();return true;
        }
    }

    internal sealed class DeskWindowControl : MonoBehaviour,IPointerDownHandler
    {
        ComputerDesktop owner;CanvasGroup gate;
        internal void Configure(ComputerDesktop desktop)
        {
            owner=desktop;if(gate==null)gate=gameObject.AddComponent<CanvasGroup>();
        }
        internal void SetCovered(bool covered){if(gate!=null&&gate.interactable==covered)gate.interactable=!covered;}
        public void OnPointerDown(PointerEventData e){if(e.button==PointerEventData.InputButton.Left)owner?.RaiseOwningWindow(transform);}
    }
}
