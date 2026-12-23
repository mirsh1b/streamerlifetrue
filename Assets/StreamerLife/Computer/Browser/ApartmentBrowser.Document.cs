using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    internal sealed partial class ApartmentBrowser
    {
        RectTransform document;
        GameObject lastFocus;
        void MakeDocument()
        {
            var pane=Ui.Fill(root,"Сайт",0,101,1112,404,Sheet);pane.raycastTarget=true;
            pane.gameObject.AddComponent<RectMask2D>();
            document=DeskWidgets.Box(pane.transform,"Лист сайта",0,0,1112,404);
            scroll=pane.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;
            scroll.inertia=!host.ReducedMotion;scroll.scrollSensitivity=33;scroll.viewport=pane.rectTransform;scroll.content=document;
            lastFocus=null;float height;
            if(drawer!=Drawer.None)height=BuildCollection(drawer==Drawer.Bookmarks);
            else if(session.Now.Kind==VisitKind.Search)height=BuildSearch();
            else
            {
                var page=session.Now.Kind==VisitKind.Local?OfflineWebCatalog.Get(session.Now.Value,host.Career):null;
                height=page==null?BuildUnavailable():page.Route=="lavka.local/mats"?BuildMatCatalog(page):BuildSite(page);
            }
            document.sizeDelta=new Vector2(1112,Mathf.Max(404,height+22));scroll.verticalNormalizedPosition=1;
        }
        // Real text metrics rather than fixed wrapped height, including the 130% accessibility setting.
        float Copy(float x,float y,float width,string text,int pt,bool bold,Color color)
        {
            var t=Ui.Label(document,"Текст сайта",x,y,width,128,text??"",pt,bold,color,TextAnchor.UpperLeft);
            t.resizeTextForBestFit=false;t.verticalOverflow=VerticalWrapMode.Overflow;
            float h=Mathf.Max(pt+4,Mathf.Ceil(t.preferredHeight)+4);t.rectTransform.sizeDelta=new Vector2(width,h);return h;
        }
        float Masthead(string site,string kind,Color key)
        {
            Ui.Fill(document,"Колонка издания",17,15,4,36,key);
            Ui.Label(document,"Издание",31,6,476,49,site,18,true,TextColor);
            Ui.Label(document,"Раздел сайта",511,6,324,49,kind,14,true,Dim,TextAnchor.MiddleRight);
            if(drawer==Drawer.None&&session.Now.Kind!=VisitKind.Unavailable)
                Btn(document,"Сохранить текущую страницу",853,9,242,40,session.IsStarred?"В закладках":"В закладки",()=>{
                    if(!session.ToggleBookmark())host.Hint?.Invoke("Сохранено максимум 24 страницы. Сними метку с ненужной.");
                    Build();},session.IsStarred);
            Ui.Fill(document,"Разделитель",17,57,1078,1,Rule);return 73;
        }
        float BuildSite(OfflineWebPage page)
        {
            Color key=page.Route.StartsWith("lavka",StringComparison.Ordinal)?DeskPalette.Hex(0xd0b798):
                page.Route.StartsWith("volna",StringComparison.Ordinal)?DeskPalette.Hex(0xafc2d5):
                page.Route.StartsWith("kontur",StringComparison.Ordinal)?DeskPalette.Hex(0xb9bba1):Silver;
            float y=Masthead(page.Site,page.Eyebrow,key);
            float left=y+Copy(25,y,609,page.Title,28,true,TextColor)+7;
            if(page.ProductId!=null&&DeskMatCatalog.Get(page.ProductId)!=null)
                left=MatDetailPreview(page.ProductId,left);
            left+=Copy(25,left,609,page.Lead,17,false,Dim)+17;
            int n=0;
            foreach(string fact in page.Facts)
            {
                Ui.Fill(document,"Линия факта",25,left,610,1,Rule);
                Ui.Label(document,"Номер строки",25,left+5,43,32,(++n).ToString("00"),14,true,key);
                left+=Mathf.Max(45,Copy(76,left+11,553,fact,16,false,TextColor)+21);
            }
            Ui.Fill(document,"Межколонник",661,y,1,Mathf.Max(236,left-y),Rule);
            float right=y+Copy(691,y,386,"НА ЭТОМ САЙТЕ",14,true,Dim)+10;
            if(!string.IsNullOrEmpty(page.AppAction))
            {
                Action app=page.AppAction=="shop"?host.OpenShop:page.AppAction=="studio"?host.OpenStudio:
                    page.AppAction=="journal"?host.OpenJournal:
                    page.AppAction=="deskmat"&&DeskMatCatalog.Get(page.ProductId)!=null
                        ?(host.OpenDeskMat!=null?(Action)(()=>host.OpenDeskMat(page.ProductId)):host.OpenShop):null;
                if(app!=null){Btn(document,"Системная ссылка: "+page.ActionLabel,689,right,397,45,page.ActionLabel,app,true);right+=53;}
            }
            foreach(var link in page.Links)
            {
                string route=link.Route;
                Btn(document,"Ссылка: "+link.Label,689,right,397,42,link.Label,()=>Open(route));right+=48;
            }
            return Mathf.Max(left,right);
        }
        float BuildUnavailable()
        {
            bool external=session.Now.Kind==VisitKind.Unavailable;
            float y=Masthead("Тракт","СОЕДИНЕНИЕ",Silver);
            y+=Copy(26,y,930,external?"Адрес не входит в игровую сеть":"Такой страницы нет",28,true,TextColor)+8;
            y+=Copy(26,y,920,external?"Здесь работают только сайты мира игры. Для поиска набери тему по-русски, например «микрофон».":"Введи адрес заново или открой каталог на стартовой странице.",18,false,Dim)+18;
            Btn(document,"Вернуться на старт",26,y,285,45,"На стартовую",()=>Go(BrowserVisit.Home),true);return y+45;
        }
        float BuildSearch()
        {
            float y=Masthead("Тракт","ПОИСК ПО ИГРОВЫМ САЙТАМ",Silver);
            y+=Copy(26,y,1040,"Поиск: "+session.Now.Value,25,true,TextColor)+8;
            var routes=OfflineWebCatalog.Search(session.Now.Value);
            if(routes.Count==0)
            {
                y+=Copy(26,y,1024,"Совпадений нет. Попробуй «микрофон», «эфир» или «донаты».",18,false,Dim)+13;
                Btn(document,"Каталог сайтов",26,y,291,43,"Каталог сайтов",()=>Go(BrowserVisit.Home));return y+43;
            }
            foreach(string raw in routes)
            {
                string route=raw;var p=OfflineWebCatalog.Get(route,host.Career);if(p==null)continue;
                Btn(document,"Результат: "+p.Title,25,y,608,43,p.Title,()=>Open(route));
                Ui.Label(document,"Адрес",653,y,426,43,p.Route,16,false,Dim);y+=49;
            }
            return y;
        }
        float BuildCollection(bool saved)
        {
            float y=Masthead("Тракт",saved?"СОХРАНЁННЫЕ СТРАНИЦЫ":"ПОСЛЕДНИЕ ПЕРЕХОДЫ",Silver);
            y+=Copy(25,y,761,saved?"Закладки":"История",26,true,TextColor)+19;
            var list=saved?session.Bookmarks:session.Recent;
            if(!saved&&list.Count>0)Btn(document,"Очистить локальную историю",854,70,234,41,"Очистить историю",()=>{session.ClearHistory();Build();});
            if(list.Count==0)return y+Copy(25,y,980,saved?"Пока нет закладок. Открой сайт и нажми «В закладки».":"История пуста. Здесь появятся страницы, которые ты откроешь в игре.",18,false,Dim);
            foreach(var item in list)
            {
                var v=item;string label=v.Kind==VisitKind.Local?OfflineWebCatalog.Get(v.Value,host.Career)?.Title:null;
                Btn(document,"Перейти: "+v.Value,25,y,611,43,label??v.Value,()=>Go(v));
                Ui.Label(document,"Тип и путь",653,y,425,43,v.Kind==VisitKind.Search?"Поисковый запрос":v.Value,16,false,Dim);y+=49;
            }
            return y;
        }
        void RevealKeyboardFocus()
        {
            if(!scroll||!document||EventSystem.current==null)return;
            var current=EventSystem.current.currentSelectedGameObject;if(current==null||current==lastFocus)return;lastFocus=current;
            var r=current.transform as RectTransform;
            if(!r||!r.IsChildOf(document))return;
            float top=-document.InverseTransformPoint(r.TransformPoint(new Vector3(0,r.rect.yMax,0))).y;
            float bottom=-document.InverseTransformPoint(r.TransformPoint(new Vector3(0,r.rect.yMin,0))).y;
            float visible=document.anchoredPosition.y,limit=Mathf.Max(0,document.sizeDelta.y-404);
            float next=top<visible?top-4:bottom>visible+404?bottom-400:visible;
            if(Mathf.Abs(next-visible)>.1f){scroll.StopMovement();document.anchoredPosition=new Vector2(0,Mathf.Clamp(next,0,limit));}
        }
    }
}
