using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    public sealed partial class ComputerDesktop
    {
        void BuildGroceries()
        {
            var p=career.Profile;long ticket=p.NextFoodPurchaseId;
            int price=CareerProfile.FridgePortionPriceRubles;
            Section(body,"ЛАВКА   /   ДОСТАВКА ПРОДУКТОВ",4,0,1090);
            Title(body,"Наполнить холодильник",4,37,1094);
            var item=DeskWidgets.Box(body,"Карточка продукта",3,116,1102,323);
            ui.Fill(item,"Подложка",0,0,1102,323,DeskPalette.Base);
            ui.Label(item,"Товар",19,15,610,64,"Творог   /   180 г",30,true);
            ui.Label(item,"Цена",675,15,401,64,StreamRules.Rubles(price)+" за порцию",24,true,DeskPalette.Iris,TextAnchor.MiddleRight);
            ui.Label(item,"Содержимое холодильника",20,97,1061,48,"В холодильнике: "+p.FridgePortions+" из "+CareerProfile.FridgeCapacity+" порций.",20,true);
            ui.Label(item,"Условия",20,155,1058,67,"После заказа одна порция появится на полке. Чтобы поесть, встань из-за компьютера и открой холодильник.",17,false,DeskPalette.Soft);
            var buy=ui.Button(item,"Заказать одну порцию",18,237,548,59,"Купить за "+StreamRules.Rubles(price),()=>{
                if(!career.BuyFridgePortion(ticket)){Fail();return;}
                Show(Page.Groceries);Hint("Порция доставлена в холодильник.",4);},true);
            buy.interactable=p.FridgePortions<CareerProfile.FridgeCapacity&&p.Balance>=price;
            ui.Button(item,"Назад к технике",586,237,495,59,"Вернуться в магазин",()=>Show(Page.Shop));
            ui.Label(body,"Бюджет продуктов",4,446,1094,56,career.FoodBudgetNotice,16,false,DeskPalette.Soft,TextAnchor.UpperLeft);
            if(!buy.interactable)footerDefault=career.FoodBudgetNotice;
            preferredFocus=buy.interactable?(Selectable)buy:back;
        }
    }
}
