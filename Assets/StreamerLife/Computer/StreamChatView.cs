using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // One scrollable transcript. A reader who scrolls back is not yanked to the bottom by new chat.
    internal sealed class StreamChatView
    {
        private readonly Text transcript;
        private readonly ScrollRect scroll;
        private readonly RectTransform content;
        private readonly float height, width;
        private readonly StringBuilder buffer=new StringBuilder(800);
        private int lastId=-1,lastCount=-1;
        internal StreamChatView(DeskWidgets ui,Transform parent,float x,float y,float width,float height)
        {
            this.height=height;this.width=width;
            var root=DeskWidgets.Box(parent,"Лента сообщений",x,y,width,height);
            var viewport=ui.Fill(root,"Область чтения",0,0,width,height,DeskPalette.Base);
            viewport.raycastTarget=true;viewport.gameObject.AddComponent<RectMask2D>();
            content=DeskWidgets.Box(viewport.transform,"Текст",0,0,width,height);
            transcript=ui.Label(content,"История",0,0,width-8,height,"Пока тихо. Первые сообщения появятся здесь.",17,
                false,DeskPalette.Soft,TextAnchor.UpperLeft);
            transcript.verticalOverflow=VerticalWrapMode.Overflow;
            scroll=root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;
            scroll.inertia=false;scroll.scrollSensitivity=30;
            scroll.viewport=viewport.rectTransform;scroll.content=content;
        }

        internal void Page(int direction)
        { content.anchoredPosition=new Vector2(0,Mathf.Clamp(content.anchoredPosition.y+direction*height*.8f,0,Mathf.Max(0,content.sizeDelta.y-height))); }

        internal void Sync(IReadOnlyList<ChatMessage> chat)
        {
            int id=chat.Count==0?-1:chat[chat.Count-1].Id;
            if(lastId==id&&lastCount==chat.Count)return;lastCount=chat.Count;
            lastId=id;bool follow=content.sizeDelta.y<=height+1||scroll.verticalNormalizedPosition<.08f;
            float offset=content.anchoredPosition.y;
            buffer.Clear();
            for(int i=System.Math.Max(0,chat.Count-32);i<chat.Count;i++){
                if(buffer.Length>0)buffer.Append("\n\n");
                var c=chat[i];buffer.Append(c.Nick).Append("   ").Append(c.Text);
            }
            transcript.text=buffer.Length>0?buffer.ToString():"Пока тихо. Первые сообщения появятся здесь.";
            float h=Mathf.Max(height,Mathf.Ceil(transcript.preferredHeight)+8);
            transcript.rectTransform.sizeDelta=new Vector2(width-8,h);
            content.sizeDelta=new Vector2(width,h);
            content.anchoredPosition=new Vector2(0,follow?h-height:Mathf.Clamp(offset,0,h-height));
        }
    }
}
