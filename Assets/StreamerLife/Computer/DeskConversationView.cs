using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    internal sealed class DeskConversationView
    {
        readonly DeskWidgets ui;readonly RectTransform content,viewport;readonly ScrollRect scroll;
        readonly float width,height;int lastStamp=int.MinValue;
        internal DeskConversationView(DeskWidgets widgets,Transform parent,float x,float y,float w,float h)
        {
            ui=widgets;width=w;height=h;
            var clip=DeskShellSkin.RoundedPanel(ui.Fill(parent,"Сообщения",x,y,w,h,DeskPalette.Hex(0x171b23)));clip.raycastTarget=true;
            viewport=clip.rectTransform;clip.gameObject.AddComponent<RectMask2D>();
            content=DeskWidgets.Box(viewport,"Читаемая переписка",0,0,w,h);
            scroll=clip.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.vertical=true;scroll.inertia=false;
            scroll.viewport=viewport;scroll.content=content;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=28;
        }
        internal void Sync(string id,string author,IReadOnlyList<CreatorMessage> messages)
        {
            int stamp=unchecked(id.GetHashCode()*31+(int)(ui.TextScale*100));
            foreach(var message in messages)stamp=unchecked(stamp*31+message.Text.GetHashCode()+message.AtMinute.GetHashCode()+(message.FromPlayer?1:0));
            if(stamp==lastStamp)return;lastStamp=stamp;
            bool follow=content.rect.height<=height+1||scroll.verticalNormalizedPosition<.12f;
            float oldY=content.anchoredPosition.y;
            foreach(Transform child in content){child.gameObject.SetActive(false);UnityEngine.Object.Destroy(child.gameObject);}
            if(messages.Count==0){
                ui.Label(content,"Нет сообщений",16,8,width-32,height-16,"В этой переписке ещё нет сообщений.",18,false,DeskPalette.Soft,TextAnchor.MiddleCenter);
                content.sizeDelta=new Vector2(width,height);content.anchoredPosition=Vector2.zero;return;
            }
            float y=9,bubbleWidth=width*.73f;
            foreach(var message in messages){
                float x=message.FromPlayer?width-bubbleWidth-12:12;
                int minute=(int)(message.AtMinute%1440);
                Color shell=message.FromPlayer?DeskPalette.Hex(0x303c54):DeskPalette.Hex(0x282c36);
                var bubble=DeskShellSkin.RoundedPanel(ui.Fill(content,message.FromPlayer?"Моя реплика":"Реплика автора",x,y,bubbleWidth,56,shell));
                ui.Label(bubble.transform,"Подпись автора",11,0,bubbleWidth-23,25,(message.FromPlayer?"Ты":author)+"   ·   "+(minute/60).ToString("00")+":"+(minute%60).ToString("00"),13,true,DeskPalette.Hex(0xa6b9ee));
                var text=ui.Label(bubble.transform,"Реплика",11,26,bubbleWidth-23,30,message.Text,16,false,DeskPalette.White,TextAnchor.UpperLeft);
                text.resizeTextForBestFit=false;text.verticalOverflow=VerticalWrapMode.Overflow;
                float textHeight=Mathf.Max(23,text.preferredHeight+7),row=26+textHeight+7;
                text.rectTransform.sizeDelta=new Vector2(bubbleWidth-23,textHeight);
                bubble.rectTransform.sizeDelta=new Vector2(bubbleWidth,row);y+=row+8;
            }
            float total=Mathf.Max(y,height);content.sizeDelta=new Vector2(width,total);
            content.anchoredPosition=new Vector2(0,follow?total-height:Mathf.Clamp(oldY,0,total-height));
        }
    }
}
