using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StreamerLifeTrue
{
    // One fictional local app; every displayed wallet, probability and outcome is projected from the domain.
    // The renderer never draws another outcome, updates money, opens a web page or runs when the desk is closed.
    internal sealed partial class EntertainmentApp
    {
        private EntertainmentHost host;
        private readonly IEntertainmentData data;
        private RectTransform root;
        private int tab,collectionPage,journalPage,selectionPage;
        private long confirmedId;
        private string choice;
        private int stake;
        private bool confirmation,executing,rebuilding,readingRules,selecting,suspended;
        private bool Interactive=>host!=null&&!suspended&&host.Interactive();
        private EntertainmentViewData current;
        private Text wallet,status,quote;
        private Button submit,preview;
        private string localHint,focusAfterBuild;
        private static readonly Color Ink=DeskPalette.Ink, Paper=DeskPalette.White, Soft=DeskPalette.Soft, Edge=DeskPalette.Rim;
        private static readonly string[] Tabs={"Рулетка","Автомат","Кейсы","Коллекция","Журнал"};
        private static readonly int[] TabWidths={126,126,110,146,126};

        internal EntertainmentApp(IEntertainmentData data)=>this.data=data??throw new ArgumentNullException(nameof(data));
        private DeskWidgets UI=>host.UI;
        public void Mount(EntertainmentHost context)
        {
            Unmount();host=context??throw new ArgumentNullException(nameof(context));
            suspended=false;tab=collectionPage=journalPage=selectionPage=0;choice=null;stake=0;confirmation=readingRules=selecting=false;localHint=null;focusAfterBuild=null;Build();
        }
        public void Unmount()
        {
            if(host==null)return;
            ClearPage();host=null;current=null;executing=false;rebuilding=false;
        }
        public bool Back()
        {
            if(!Interactive)return false;
            if(selecting){selecting=false;confirmation=false;Build();return true;}
            if(readingRules){readingRules=false;confirmation=false;Build();return true;}
            if(confirmation){confirmation=false;Build();return true;}
            if(tab!=0){SelectTab(0);return true;}
            return false;
        }
        private void ClearPage()
        {
            var owned=root;
            if(host!=null)
                UI.FocusOrder.RemoveAll(item=>!item||(owned&&item.transform.IsChildOf(owned)));
            if(owned)
            {
                if(EventSystem.current!=null&&EventSystem.current.currentSelectedGameObject!=null&&
                   EventSystem.current.currentSelectedGameObject.transform.IsChildOf(owned))
                    EventSystem.current.SetSelectedGameObject(null);
                owned.gameObject.SetActive(false);UnityEngine.Object.Destroy(owned.gameObject);
            }
            root=null;
        }
        public void Refresh()
        {
            if(host==null||root==null||rebuilding||executing)return;
            var fresh=data.Read(host.Career,tab,choice,stake);
            if(fresh.Revision!=current.Revision){confirmation=false;localHint=null;Build();return;}
            current=fresh;UpdateBudget();
        }
        private void SelectTab(int index)
        {
            if(executing||!Interactive||index==tab)return;
            tab=index;collectionPage=journalPage=0;choice=null;stake=0;confirmation=readingRules=selecting=false;localHint=null;Cue("click");Build();
        }
        private void SelectChoice(string key)
        {
            if(executing||!Interactive||choice==key)return;
            choice=key;confirmation=false;selecting=false;localHint=null;focusAfterBuild="Проверить цену";Cue("click");Build();
        }
        private void SelectStake(int rubles)
        {
            if(executing||!Interactive||stake==rubles)return;
            stake=rubles;confirmation=false;localHint=null;focusAfterBuild="Проверить цену";Cue("click");Build();
        }
        private void Build()
        {
            if(host==null||rebuilding)return;rebuilding=true;
            try
            {
                var selected=EventSystem.current!=null?EventSystem.current.currentSelectedGameObject:null;
                string restore=focusAfterBuild??(selected!=null&&root!=null&&selected.transform.IsChildOf(root)?selected.name:null);
                focusAfterBuild=null;
                ClearPage(); current=data.Read(host.Career,tab,choice,stake);
                choice=current.Choice;stake=current.Stake;
                wallet=status=quote=null;submit=preview=null;
                if(host.Compact)BuildCompact();else BuildWide();
                var input=root.gameObject.AddComponent<CanvasGroup>();input.interactable=Interactive;input.blocksRaycasts=Interactive;
                UpdateBudget();
                if(!string.IsNullOrEmpty(restore)&&EventSystem.current!=null)
                {
                    foreach(var item in UI.FocusOrder)
                    {
                        if(item&&item.transform.IsChildOf(root)&&item.name==restore&&item.IsInteractable())
                        {EventSystem.current.SetSelectedGameObject(item.gameObject);break;}
                    }
                }
            }
            finally{rebuilding=false;}
        }
        private void BuildWide()
        {
            root=DeskWidgets.Box(host.Host,"Локальная игра · Тихая волна",0,0,1112,505);
            UI.Fill(root,"Монохромный фон",0,0,1112,505,Ink);
            UI.Fill(root,"Линия окна",0,46,1112,1,Edge);
            UI.Label(root,"Название приложения",10,0,207,35,"ИГРОТЕКА",21,true,Paper);
            int tabX=224;
            for(int i=0;i<Tabs.Length;i++)
            {
                int destination=i;var button=Btn(root,"Раздел "+Tabs[i],tabX,3,TabWidths[i],37,Tabs[i],()=>SelectTab(destination),tab==i);
                tabX+=TabWidths[i]+6;
                if(tab==i)button.interactable=false;
            }
            UI.Label(root,"Локальный режим",895,1,207,40,"ТОЛЬКО ИГРОВЫЕ ₽",15,true,Soft,TextAnchor.MiddleRight);
            wallet=UI.Label(root,"Настоящий игровой баланс",10,51,375,36,"",22,true,Paper);
            status=UI.Label(root,"Сводка сессии",400,51,702,41,"",15,false,Soft,TextAnchor.MiddleRight);
            if(readingRules)BuildRules();else if(selecting)BuildSelections();else if(tab==4)BuildLedger();else if(tab==3)BuildCollection();else BuildGame();
        }
        public void SetSuspended(bool value)
        {
            if(suspended==value)return;
            suspended=value;
            if(value&&confirmation){confirmation=false;Build();}
            if(root)
            {
                var group=root.GetComponent<CanvasGroup>();if(group){group.interactable=Interactive;group.blocksRaycasts=Interactive;}
            }
        }
        private void UpdateBudget()
        {
            DeskWidgets.Set(wallet,current.BalanceLine);
            DeskWidgets.Set(status,host.Compact?current.TotalsLine:current.SummaryLine);
            DeskWidgets.Set(quote,localHint??(confirmation?current.ConfirmationLine:current.AvailabilityLine));
            if(preview)preview.interactable=Interactive&&current.CanCommit&&!confirmation&&!executing;
            if(submit)submit.interactable=Interactive&&confirmation&&current.CanCommit&&!executing;
        }
        private void AskCommit()
        {
            if(!Interactive||executing||!root||!root.gameObject.activeInHierarchy||!preview||!preview.IsInteractable())return;
            var fresh=data.Read(host.Career,tab,choice,stake);
            if(!fresh.CanCommit){localHint=fresh.AvailabilityLine;current=fresh;UpdateBudget();return;}
            current=fresh;confirmedId=fresh.ExpectedId;confirmation=true;localHint=null;focusAfterBuild="Отменить действие";Build();
        }
        private void Commit()
        {
            if(!confirmation||executing||!Interactive||!root||!root.gameObject.activeInHierarchy||!submit||!submit.IsInteractable())return;
            var fresh=data.Read(host.Career,tab,choice,stake);
            if(!fresh.CanCommit||fresh.ExpectedId!=confirmedId||fresh.Revision!=current.Revision||fresh.WalletRubles!=current.WalletRubles||fresh.Choice!=choice||fresh.Stake!=stake)
            {
                confirmation=false;localHint=fresh.CanCommit?"Условия изменились. Проверь сумму снова.":fresh.AvailabilityLine;
                focusAfterBuild="Проверить цену";Build();return;
            }
            executing=true;string error=null;bool success=false;
            try
            {
                // Commit through the authoritative career service; an unchanged profile is not a win.
                success=data.Commit(host.Career,confirmedId,tab,choice,stake,out error);
                localHint=success?null:error;
                if(success)Cue("click");
                focusAfterBuild="Проверить цену";
            }
            catch(Exception failure)
            {
                // Unexpected service failure is not a result or a reason to run the action again.
                // Re-read the authoritative ledger; no synthetic reward is presented.
                Debug.LogException(failure);
                error="Операция не подтверждена. Проверь сохранённый игровой журнал.";
                localHint=error;success=false;
                focusAfterBuild=null;
            }
            finally{confirmation=false;executing=false;}
            if(!success&&!string.IsNullOrEmpty(error))host.Hint?.Invoke(error);
            Build();
        }
        private static void Cue(string id){if(ApartmentAudio.Instance)ApartmentAudio.Instance.PlayInterface(id);}
        private Button Btn(Transform p,string name,float x,float y,float w,float h,string label,Action action,bool selected=false)
        {
            var b=UI.Button(p,name,x,y,w,h,label,action,selected);
            var c=b.colors;c.fadeDuration=host.ReducedMotion?0:.05f;
            c.normalColor=selected?Paper:DeskPalette.Panel;
            c.disabledColor=selected?DeskPalette.Hex(0xBDBDB8):DeskPalette.Hex(0x393939);
            b.colors=c;return b;
        }
        private void BuildGame()
        {
            UI.Label(root,"Игра и правила",10,93,605,27,current.Title,21,true);
            var art=DeskWidgets.Box(root,"Оригинальная векторная иллюстрация",0,126,618,286).gameObject.AddComponent<EntertainmentArtwork>();
            art.Display((EntertainmentArtwork.Picture)tab,current.Wheel,current.Reels,current.Edition,current.CosmeticId);
            UI.Label(root,"Фактический результат",14,418,594,33,current.OutcomeTitle,21,true);
            UI.Label(root,"Разбор исхода",14,453,586,46,current.OutcomeDetail,15,false,Soft);
            UI.Fill(root,"Граница решений",624,96,1,406,Edge);
            UI.Label(root,"Доступные условия",644,93,265,34,current.Subtitle,21,true);
            Btn(root,"Полные правила",916,93,180,34,"Все правила",()=>{confirmation=false;readingRules=true;focusAfterBuild="Вернуться к игре";Build();});
            UI.Label(root,"Вероятности и выплаты",644,130,454,66,current.Rules,15,false,Soft);
            UI.Label(root,"Выбор",644,198,454,22,current.ChoiceLabel,14,true,Soft);
            int options=current.Choices.Length;
            if(options>4)
                Btn(root,"Выбрать условие",644,225,452,36,current.SelectedLabel??"Выбрать исход",()=>{
                    confirmation=false;selecting=true;selectionPage=0;Build();
                });
            else for(int i=0;i<options;i++)
            {
                var item=current.Choices[i];float w=(452-(options-1)*6)/Mathf.Max(1,options);
                var b=Btn(root,"Вариант "+item.Key,644+i*(w+6),225,w,36,item.Label,()=>SelectChoice(item.Key),item.Key==choice);
                if(item.Key==choice)b.interactable=false;
            }
            UI.Label(root,"Ставка или цена",644,269,452,23,current.StakeLabel,14,true,Soft);
            int count=current.Stakes.Length;
            for(int i=0;i<count;i++)
            {
                int amount=current.Stakes[i];float width=(452-(count-1)*6)/Mathf.Max(1,count);
                var b=Btn(root,"Игровая сумма "+amount,644+i*(width+6),294,width,37,StreamRules.Rubles(amount),()=>SelectStake(amount),amount==stake);
                if(amount==stake)b.interactable=false;
            }
            quote=UI.Label(root,"Проверка игровых средств",644,341,450,69,"",17,true,Paper);
            if(!confirmation)preview=Btn(root,"Проверить цену",644,420,452,40,"Проверить условия",AskCommit,true);
            else
            {
                Btn(root,"Отменить действие",644,420,154,40,"Отмена",()=>{confirmation=false;Build();});
                submit=Btn(root,"Окончательное подтверждение",804,420,292,40,current.CommitLabel,Commit,true);
            }
            UI.Label(root,"Без реальных выплат",644,465,454,35,"Только внутри игры. Можно остановиться в любой момент.",13,false,Soft);
        }
        private void BuildSelections()
        {
            UI.Label(root,"Список исходов",10,95,1092,39,"ВЫБРАТЬ УСЛОВИЕ  /  "+current.Title,24,true);
            int total=Mathf.Max(1,Mathf.CeilToInt(current.Choices.Length/49f));
            selectionPage=Mathf.Clamp(selectionPage,0,total-1);
            int first=selectionPage*49;
            for(int i=first;i<current.Choices.Length&&i<first+49;i++)
            {
                int k=i-first;var item=current.Choices[i];
                var b=Btn(root,"Вариант "+item.Key,10+(k%7)*156,140+(k/7)*43,150,37,item.Label,()=>SelectChoice(item.Key),item.Key==choice);
                if(item.Key==choice)b.interactable=false;
            }
            Btn(root,"Закрыть выбор",10,455,242,35,"Вернуться к игре",()=>{selecting=false;Build();});
            PageControls(total,selectionPage,value=>{selectionPage=value;Build();});
        }

        private void BuildRules()
        {
            UI.Label(root,"Полные правила",10,95,1092,39,"ПРАВИЛА И ВЕРОЯТНОСТИ  /  "+current.Title,24,true);
            string copy=string.IsNullOrEmpty(current.FullRules)?current.Rules:current.FullRules;
            var note=new DeskScrollableNote(UI,root,14,144,1082,288,copy);
            Btn(root,"Правила выше",14,447,159,40,"Выше",()=>note.Page(-1));
            Btn(root,"Правила ниже",179,447,159,40,"Ниже",()=>note.Page(1));
            Btn(root,"Вернуться к игре",772,447,324,40,"Вернуться к игре",()=>{readingRules=false;Build();},true);
        }

        private void BuildCollection()
        {
            UI.Label(root,"Вымышленные награды",10,96,1092,31,"КОЛЛЕКЦИЯ  /  ПОЛУЧЕННЫЕ ИГРОВЫЕ ПРЕДМЕТЫ",20,true);
            var items=current.Collection;
            if(items.Length==0)
            {
                UI.Label(root,"Коллекция пуста",18,157,1078,63,"У тебя пока нет предметов из кейсов. Полученные предметы сохраняются в этой игровой карьере.",18,false,Soft);
                Btn(root,"К каталогу кейсов",18,240,240,40,"К кейсам",()=>SelectTab(2));
            }
            int totalPages=Mathf.Max(1,Mathf.CeilToInt(items.Length/8f));
            collectionPage=Mathf.Clamp(collectionPage,0,totalPages-1);
            int position=0;
            for(int index=collectionPage*8;index<items.Length&&position<8;index++)
            {
                var item=items[index];
                int x=9+(position%4)*274,y=134+(position/4)*153;
                UI.Fill(root,"Карточка "+position,x,y,262,143,DeskPalette.Base);
                var art=DeskWidgets.Box(root,"Предмет "+position,x+7,y+6,248,81).gameObject.AddComponent<EntertainmentArtwork>();
                art.Display(EntertainmentArtwork.Picture.Collection,tier:item.Tier,itemId:item.Id);
                UI.Label(root,"Имя предмета "+position,x+9,y+91,244,27,item.Name,15,true,Paper);
                UI.Label(root,"Серия предмета "+position,x+9,y+117,244,21,item.Detail,12,false,Soft);
                position++;
            }
            UI.Label(root,"Статус коллекции",12,449,680,48,current.CollectionLine,16,false,Soft);
            PageControls(totalPages,collectionPage,value=>{collectionPage=value;Build();});
        }
        private void PageControls(int total,int selected,Action<int> change)
        {
            if(total<=1)return;
            var previous=Btn(root,"Предыдущая страница",710,455,101,35,"Назад",()=>change(selected-1));
            previous.interactable=selected>0;
            UI.Label(root,"Номер страницы",817,453,163,40,(selected+1)+" / "+total,16,true,Soft,TextAnchor.MiddleCenter);
            var next=Btn(root,"Следующая страница",982,455,111,35,"Далее",()=>change(selected+1));next.interactable=selected+1<total;
        }
        private void BuildLedger()
        {
            UI.Label(root,"История денежных игровых действий",10,93,1092,31,"ЖУРНАЛ  /  ПОСЛЕДНИЕ РЕЗУЛЬТАТЫ",21,true);
            var rows=current.Journal;
            if(rows.Length==0)UI.Label(root,"Нет операций",15,151,1080,54,"Операций пока нет. Все результаты появляются только после успешного игрового сохранения.",19,false,Soft);
            int pages=Mathf.Max(1,Mathf.CeilToInt(rows.Length/6f));
            journalPage=Mathf.Clamp(journalPage,0,pages-1);
            int first=journalPage*6, count=Mathf.Min(rows.Length-first,6);
            for(int i=0;i<count;i++)
            {
                var row=rows[first+i];int y=134+i*51;UI.Fill(root,"Строка "+i,8,y,1094,48,i%2==0?DeskPalette.Base:DeskPalette.Panel);
                UI.Label(root,"Событие",20,y,542,48,row.Title,16,true);
                UI.Label(root,"Списано",568,y,180,48,row.Cost,15,false,Soft,TextAnchor.MiddleRight);
                UI.Label(root,"Получено",754,y,205,48,row.Paid,15,false,Soft,TextAnchor.MiddleRight);
                UI.Label(root,"Итог",966,y,124,48,row.Net,16,true,Paper,TextAnchor.MiddleRight);
            }
            UI.Label(root,"Коллекция",16,449,680,49,current.CollectionLine,16,false,Soft);
            PageControls(pages,journalPage,value=>{journalPage=value;Build();});
        }
    }

    internal sealed class EntertainmentHost
    {
        internal readonly RectTransform Host;
        internal readonly DeskWidgets UI;
        internal readonly CareerService Career;
        internal readonly Action<string> Hint;
        internal readonly bool ReducedMotion,Compact;
        internal readonly Func<bool> Interactive;
        internal EntertainmentHost(RectTransform root,DeskWidgets ui,CareerService career,Action<string> hint,bool reducedMotion,bool compact=false,Func<bool> interactive=null)
        {
            Host=root;UI=ui;Career=career;Hint=hint;ReducedMotion=reducedMotion;Compact=compact;Interactive=interactive??(()=>true);
            if(!Host||UI==null||Career==null)throw new ArgumentException("Incomplete local app context.");
        }
    }

}
