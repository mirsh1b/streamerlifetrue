using System;
using UnityEngine;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    internal sealed partial class EntertainmentApp
    {
        private static readonly int[] CompactTabs={117,125,100,147,149};
        private void BuildCompact()
        {
            root=DeskWidgets.Box(host.Host,"Игротека · источник эфира",0,0,688,448);
            UI.Fill(root,"Монохромный источник",0,0,688,448,Ink);
            int x=9;
            for(int i=0;i<Tabs.Length;i++)
            {
                int destination=i;
                var b=Btn(root,"Раздел "+Tabs[i],x,2,CompactTabs[i],35,Tabs[i],()=>SelectTab(destination),i==tab);
                if(i==tab)b.interactable=false;x+=CompactTabs[i]+5;
            }
            UI.Fill(root,"Линия окна",9,40,670,1,Edge);
            wallet=UI.Label(root,"Настоящий игровой баланс",10,43,243,37,"",17,true);
            status=UI.Label(root,"История игрового кошелька",260,42,418,38,"",12,false,Soft,TextAnchor.MiddleRight);
            if(readingRules){CompactRules();return;}
            if(selecting){CompactChoices();return;}
            if(tab==3){CompactCollection();return;}
            if(tab==4){CompactJournal();return;}
            CompactGame();
        }
        private void CompactGame()
        {
            UI.Label(root,"Название игры",12,82,334,33,current.Title,21,true);
            UI.Fill(root,"Разделитель",352,83,1,333,Edge);
            var art=DeskWidgets.Box(root,"Оригинальная иллюстрация источника",6,115,340,126).gameObject.AddComponent<EntertainmentArtwork>();
            art.Display((EntertainmentArtwork.Picture)tab,current.Wheel,current.Reels,current.Edition,current.CosmeticId);
            UI.Label(root,"Сохранённый исход",11,245,330,34,current.OutcomeTitle,17,true);
            UI.Label(root,"Фактические суммы",11,280,330,53,current.OutcomeDetail,14,false,Soft);
            UI.Label(root,"Шансы и возврат",11,335,330,52,current.Rules,12,false,Soft);
            Btn(root,"Полные правила",11,391,330,35,"Все правила и шансы",()=>{
                readingRules=true;confirmation=false;focusAfterBuild="Вернуться к игре";Build();
            });
            UI.Label(root,"Условие",366,83,311,23,tab==0?"Цвет, число или условие":"Действие",14,true,Soft);
            int options=current.Choices.Length;
            if(options>3)
                Btn(root,"Выбрать условие",365,109,312,35,current.SelectedLabel??"Выбрать исход",()=>{
                    confirmation=false;selecting=true;selectionPage=0;Build();
                });
            else for(int i=0;i<options;i++)
            {
                var item=current.Choices[i];float w=(312-(options-1)*5)/Mathf.Max(1,options);
                var b=Btn(root,"Вариант "+item.Key,365+i*(w+5),109,w,35,item.Label,()=>SelectChoice(item.Key),item.Key==choice);
                if(item.Key==choice)b.interactable=false;
            }
            UI.Label(root,"Размер игровой суммы",366,151,311,23,current.StakeLabel,14,true,Soft);
            for(int i=0;i<current.Stakes.Length;i++)
            {
                int amount=current.Stakes[i];var b=Btn(root,"Игровая сумма "+amount,
                    365+(i%3)*106,177+(i/3)*40,101,35,StreamRules.Rubles(amount),()=>SelectStake(amount),amount==stake);
                if(amount==stake)b.interactable=false;
            }
            quote=UI.Label(root,"Проверка игровых средств",366,260,312,84,"",16,true);
            if(!confirmation)preview=Btn(root,"Проверить цену",365,350,312,39,"Проверить условия",AskCommit,true);
            else
            {
                Btn(root,"Отменить действие",365,350,108,39,"Отмена",()=>{confirmation=false;Build();});
                submit=Btn(root,"Окончательное подтверждение",479,350,198,39,current.CommitLabel,Commit,true);
            }
            UI.Label(root,"Только игра",366,395,311,37,"Без платежей и вывода вне игры.",12,false,Soft);
        }
        private void CompactRules()
        {
            UI.Label(root,"Полные правила",10,82,670,28,"ПРАВИЛА И ВЕРОЯТНОСТИ",19,true);
            var note=new DeskScrollableNote(UI,root,10,117,668,271,string.IsNullOrEmpty(current.FullRules)?current.Rules:current.FullRules);
            Btn(root,"Правила выше",10,403,116,35,"Выше",()=>note.Page(-1));
            Btn(root,"Правила ниже",132,403,116,35,"Ниже",()=>note.Page(1));
            Btn(root,"Вернуться к игре",399,403,279,35,"Вернуться к игре",()=>{readingRules=false;Build();},true);
        }
        private void CompactChoices()
        {
            // The six broader roulette conditions get full-width buttons; numbers form a
            // separate, compact matrix. This keeps the actual Cyrillic labels readable at 130%.
            if(tab==0&&current.Choices.Length==43)
            {
                int broad=0,number=0;
                foreach(var item in current.Choices)
                {
                    bool specific=item.Key.StartsWith("number_",StringComparison.Ordinal);
                    int k=specific?number++:broad++;
                    float x=specific?10+(k%7)*96:10+(k%3)*224;
                    float y=specific?166+(k/7)*37:83+(k/3)*40;
                    var b=Btn(root,"Вариант "+item.Key,x,y,specific?90:218,specific?32:35,item.Label,()=>SelectChoice(item.Key),item.Key==choice);
                    if(item.Key==choice)b.interactable=false;
                }
                UI.Fill(root,"Граница отдельных чисел",10,161,668,1,Edge);
                Btn(root,"Закрыть выбор",10,403,245,35,"Вернуться к игре",()=>{selecting=false;Build();});
                return;
            }
            int pages=Mathf.Max(1,Mathf.CeilToInt(current.Choices.Length/48f));selectionPage=Mathf.Clamp(selectionPage,0,pages-1);
            int first=selectionPage*48;
            for(int i=first;i<current.Choices.Length&&i<first+48;i++)
            {
                int k=i-first;var item=current.Choices[i];
                var b=Btn(root,"Вариант "+item.Key,10+(k%6)*112,83+(k/6)*39,106,34,item.Label,()=>SelectChoice(item.Key),item.Key==choice);
                if(item.Key==choice)b.interactable=false;
            }
            Btn(root,"Закрыть выбор",10,403,245,35,"Вернуться к игре",()=>{selecting=false;Build();});
            CompactPages(pages,selectionPage,p=>{selectionPage=p;Build();});
        }
        private void CompactCollection()
        {
            var items=current.Collection;
            if(items.Length==0)
            {
                UI.Label(root,"Нет предметов",12,110,652,70,"Коллекция пока пуста. Здесь остаются только полученные и сохранённые внутриигровые вещи.",17,false,Soft);
                Btn(root,"К каталогу кейсов",12,203,260,37,"К кейсам",()=>SelectTab(2));
            }
            int pages=Mathf.Max(1,Mathf.CeilToInt(items.Length/6f));collectionPage=Mathf.Clamp(collectionPage,0,pages-1);
            int first=6*collectionPage;
            for(int i=first;i<items.Length&&i<first+6;i++)
            {
                var item=items[i];int k=i-first,x=10+(k%3)*224,y=88+(k/3)*151;
                UI.Fill(root,"Карточка "+i,x,y,216,143,DeskPalette.Base);
                var art=DeskWidgets.Box(root,"Предмет "+i,x+5,y+5,206,81).gameObject.AddComponent<EntertainmentArtwork>();
                art.Display(EntertainmentArtwork.Picture.Collection,tier:item.Tier,itemId:item.Id);
                UI.Label(root,"Имя предмета "+i,x+7,y+87,202,32,item.Name,14,true);
                UI.Label(root,"Серия предмета "+i,x+7,y+118,202,20,item.Detail,12,false,Soft);
            }
            UI.Label(root,"Статус коллекции",11,393,330,50,current.CollectionLine,12,false,Soft);
            CompactPages(pages,collectionPage,p=>{collectionPage=p;Build();});
        }
        private void CompactJournal()
        {
            var entries=current.Journal;
            if(entries.Length==0)UI.Label(root,"Нет операций",11,104,660,53,"Пока не было сохранённых игровых действий.",17,false,Soft);
            int pages=Mathf.Max(1,Mathf.CeilToInt(entries.Length/5f));journalPage=Mathf.Clamp(journalPage,0,pages-1);
            int first=journalPage*5;
            for(int i=first;i<entries.Length&&i<first+5;i++)
            {
                var row=entries[i];int y=87+(i-first)*60;
                UI.Fill(root,"Строка "+i,10,y,668,56,i%2==0?DeskPalette.Base:DeskPalette.Panel);
                UI.Label(root,"Событие",18,y,300,56,row.Title,14,true);
                UI.Label(root,"Списано",322,y,106,56,row.Cost,13,false,Soft,TextAnchor.MiddleRight);
                UI.Label(root,"Получено",433,y,108,56,row.Paid,13,false,Soft,TextAnchor.MiddleRight);
                UI.Label(root,"Итог",546,y,124,56,row.Net,14,true,Paper,TextAnchor.MiddleRight);
            }
            UI.Label(root,"Условия",11,400,330,39,"Списано   /   Возврат   /   Итог (игровые ₽)",12,false,Soft);
            CompactPages(pages,journalPage,p=>{journalPage=p;Build();});
        }
        private void CompactPages(int pages,int at,Action<int> change)
        {
            if(pages<=1)return;
            var prev=Btn(root,"Предыдущая страница",363,403,101,35,"Назад",()=>change(at-1));
            prev.interactable=at>0;
            UI.Label(root,"Номер страницы",470,401,102,39,(at+1)+" / "+pages,14,true,Soft,TextAnchor.MiddleCenter);
            var next=Btn(root,"Следующая страница",578,403,100,35,"Далее",()=>change(at+1));
            next.interactable=at+1<pages;
        }
    }
}
