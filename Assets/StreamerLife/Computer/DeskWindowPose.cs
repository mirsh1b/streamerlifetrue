using UnityEngine;

namespace StreamerLifeTrue
{
    // Use uniform scale instead of stretching fonts. Maximize fills the usable work area while
    // preserving the app's authored aspect. Edge snapping never shrinks controls below baseline.
    internal sealed class DeskWindowPose : MonoBehaviour
    {
        RectTransform window;ComputerDesktop desktop;Vector2 previous;
        internal bool Maximized{get;private set;}
        internal void Configure(RectTransform rect,ComputerDesktop owner){window=rect;desktop=owner;}
        internal void Toggle()
        {
            if(window==null)return;
            if(Maximized){window.localScale=Vector3.one;window.anchoredPosition=Clamp(previous);Maximized=false;}
            else{
                previous=window.anchoredPosition;
                float fit=Mathf.Min(1140/window.rect.width,554/window.rect.height);
                window.localScale=Vector3.one*Mathf.Max(1,fit);
                float w=window.rect.width*window.localScale.x,h=window.rect.height*window.localScale.y;
                window.anchoredPosition=new Vector2((1152-w)*.5f,-31-(554-h)*.5f);Maximized=true;
            }
            desktop?.RaiseOwningWindow(window);desktop?.RefreshWindowGates();
        }
        internal void StartDrag(Vector2 parentPoint)
        {
            if(!Maximized)return;
            Toggle();window.anchoredPosition=Clamp(new Vector2(parentPoint.x-window.rect.width*.5f,parentPoint.y+15));desktop?.RefreshWindowGates();
        }
        internal Vector2 Clamp(Vector2 value)
        {
            value.x=Mathf.Clamp(value.x,0,Mathf.Max(0,1152-window.rect.width*window.localScale.x));
            value.y=-Mathf.Clamp(-value.y,31,Mathf.Max(31,585-window.rect.height*window.localScale.y));return value;
        }
        internal void Snap(Vector2 point,Rect usable)
        {
            if(point.y>=usable.yMax-17){if(!Maximized)Toggle();return;}
            float x=window.anchoredPosition.x;
            if(point.x<=usable.xMin+18)x=0;else if(point.x>=usable.xMax-18)x=1152-window.rect.width;else return;
            window.anchoredPosition=Clamp(new Vector2(x,window.anchoredPosition.y));desktop?.RefreshWindowGates();
        }
    }
}
