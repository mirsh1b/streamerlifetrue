using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // A long generated report is never silently truncated when large type is enabled.
    internal sealed class DeskScrollableNote
    {
        private readonly RectTransform content;
        private readonly float height;
        internal DeskScrollableNote(DeskWidgets ui,Transform p,float x,float y,float w,float h,string copy)
        {
            height=h;var host=DeskWidgets.Box(p,"Разбор эфира",x,y,w,h);
            var view=ui.Fill(host,"Область текста",0,0,w,h,DeskPalette.Panel);
            view.raycastTarget=true;view.gameObject.AddComponent<RectMask2D>();
            content=DeskWidgets.Box(view.transform,"Прокрутка",0,0,w,h);
            var text=ui.Label(content,"Отчёт",0,0,w-9,h,copy,18,false,DeskPalette.Soft,TextAnchor.UpperLeft);
            text.resizeTextForBestFit=false;text.verticalOverflow=VerticalWrapMode.Overflow;
            float needed=Mathf.Max(h,Mathf.Ceil(text.preferredHeight)+6);
            text.rectTransform.sizeDelta=new Vector2(w-9,needed);content.sizeDelta=new Vector2(w,needed);
            var scroll=host.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;
            scroll.inertia=false;scroll.scrollSensitivity=30;scroll.viewport=view.rectTransform;scroll.content=content;
            if(needed>h+1)ui.Fill(host,"Метка прокрутки",w-3,0,2,h,DeskPalette.Rim);
        }
        internal void Page(int direction)
        { content.anchoredPosition=new Vector2(0,Mathf.Clamp(content.anchoredPosition.y+direction*height*.8f,0,Mathf.Max(0,content.sizeDelta.y-height))); }
    }
}
