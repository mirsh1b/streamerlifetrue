using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    internal sealed partial class ApartmentBrowser
    {
        // The catalogue uses the SAME physical product texture loaded by the shipped workstation.
        // No real-world checkout, alternate price table, premium benefits or dummy preview.
        float BuildMatCatalog(OfflineWebPage page)
        {
            float y=Masthead(page.Site,page.Eyebrow,DeskPalette.Hex(0xd0b798));
            y+=Copy(25,y,1062,page.Title,26,true,TextColor)+5;
            y+=Copy(25,y,1050,page.Lead,16,false,Dim)+15;
            foreach(var size in new[]{DeskMatSize.Small,DeskMatSize.Large})
            {
                Ui.Fill(document,"Раздел каталога",25,y,1060,1,Rule);
                Ui.Label(document,"Размер коврика",25,y+3,1050,38,
                    size==DeskMatSize.Small?"КОМПАКТНЫЕ   /   34 × 27 СМ":"НА ВЕСЬ СТОЛ   /   110 × 46 СМ",15,true,Silver);
                y+=45;int column=0;
                foreach(var product in DeskMatCatalog.Items)
                {
                    if(product.Size!=size)continue;
                    float x=25+column++*266;string route="lavka.local/mats/"+product.Id;
                    var card=Btn(document,"Коврик: "+product.Id,x,y,254,178,"",()=>Open(route));
                    DrawMat(card.transform,product,9,10,236,64);
                    var profile=host.Career.Profile;
                    string tag=profile.EquippedDeskMatId==product.Id?"НА СТОЛЕ":
                        profile.PendingDeskMatId==product.Id?"В ДОСТАВКЕ":profile.IsDeskMatOwned(product.Id)?"В КОЛЛЕКЦИИ":product.Style.ToUpperInvariant();
                    Ui.Label(card.transform,"Название",10,77,234,41,product.Name,16,true,TextColor);
                    Ui.Fill(card.transform,"Линия",10,120,234,1,Rule);
                    Ui.Label(card.transform,"Цена",10,126,109,40,StreamRules.Rubles(product.PriceRubles),19,true,TextColor);
                    Ui.Label(card.transform,"Статус",116,126,123,40,tag,13,true,Dim,TextAnchor.MiddleRight);
                }
                y+=194;
            }
            Btn(document,"Вернуться на магазин",25,y,306,42,"К оборудованию",()=>Open("lavka.local"));
            return y+42;
        }
        float MatDetailPreview(string sku,float y)
        {
            var product=DeskMatCatalog.Get(sku);
            if(product==null||!product.IsPurchasable)return y;
            Ui.Fill(document,"Плашка материала",25,y,610,124,CanvasColor);
            DrawMat(document,product,41,y+8,236,108);
            Ui.Label(document,"Модель и размер",302,y+15,318,44,product.Style+"  /  "+product.WidthCm+" × "+product.DepthCm+" см",20,true,TextColor);
            Ui.Label(document,"Цена материала",302,y+63,318,45,StreamRules.Rubles(product.PriceRubles),23,true,TextColor);
            return y+137;
        }
        void DrawMat(Transform p,DeskMatProduct product,float x,float y,float width,float height)
        {
            Ui.Fill(p,"Подложка материала",x,y,width,height,CanvasColor);
            var texture=Resources.Load<Texture2D>("Workstation/Mats/"+product.Id.Substring(4)+"_albedo");
            if(texture==null)return; // Do not create a speculative texture in lieu of missing assets.
            float aspect=product.WidthCm/(float)product.DepthCm;
            float w=Mathf.Min(width-12,(height-8)*aspect),h=w/aspect;
            var raw=DeskWidgets.Box(p,"Реальный рисунок коврика",x+(width-w)*.5f,y+(height-h)*.5f,w,h).gameObject.AddComponent<RawImage>();
            raw.texture=texture;raw.raycastTarget=false;
        }
    }
}
