using System;
using System.Collections.Generic;
namespace StreamerLifeTrue
{
    // The location/ledger still belong to CareerService; this immutable card is presentation only.
    internal sealed class DeliveryCard
    {
        internal readonly string Name, Printed, PickupHint, InstallHint, AtDoor, InHands, Completed;
        internal readonly int WidthCm,HeightCm,DepthCm;
        internal bool DockLengthwise => DepthCm>39;
        DeliveryCard(string name,string printed,int w,int h,int d,bool mat=false)
        {
            Name=name;Printed=printed;WidthCm=w;HeightCm=h;DepthCm=d;
            PickupHint="E   Взять посылку: "+name;
            InstallHint=(mat?"E   Постелить: ":"E   Установить: ")+name;
            AtDoor="У входа: "+name;InHands="В руках: "+name+". Отнеси посылку к столу.";
            Completed=(mat?"На столе: ":"Установлено: ")+name+".";
        }
        static readonly DeliveryCard Unknown=new DeliveryCard("Товар из заказа",null,0,0,0);
        static readonly Dictionary<string,DeliveryCard> Cards=Build();
        static Dictionary<string,DeliveryCard> Build()
        {
            var t=new Dictionary<string,DeliveryCard>(StringComparer.Ordinal);
            foreach(var x in DeskMatCatalog.Items)if(x.IsPurchasable)t[x.Id]=new DeliveryCard(x.Name,null,0,0,0,true);
            foreach(var x in EquipmentCatalog.Items)if(x.IsPurchasable){
                DeliveryCard r;
                switch(x.Category){
                    case EquipmentCategory.PC:r=new DeliveryCard(x.Name,"PC",x.Tier==3?35:32,x.Tier==3?57:55,x.Tier==3?55:52);break;
                    case EquipmentCategory.Camera:r=x.Tier==3?new DeliveryCard(x.Name,"CAM",27,18,22):new DeliveryCard(x.Name,"CAM",17,8,12);break;
                    case EquipmentCategory.Controller:r=new DeliveryCard(x.Name,"CTRL",17,8,12);break;
                    case EquipmentCategory.Monitor:r=new DeliveryCard(x.Name,"MON",16,39,56);break;
                    case EquipmentCategory.Microphone:r=x.Id==EquipmentCatalog.LegacyMic?new DeliveryCard(x.Name,null,0,0,0):new DeliveryCard(x.Name,"MIC",24,16,34);break;
                    default:r=new DeliveryCard(x.Name,null,0,0,0);break;
                }
                t.Add(x.Id,r);
            }
            return t;
        }
        internal static DeliveryCard For(string sku)=>sku!=null&&Cards.TryGetValue(sku,out var c)?c:Unknown;
    }
}
