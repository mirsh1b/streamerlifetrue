using System;
using System.Collections.Generic;
using System.Globalization;

namespace StreamerLifeTrue
{
    // Pure projection of the persistent career. Game rules, the PRNG, wallet, outcomes, and idempotent
    // transaction ids are owned exclusively by CareerService and EntertainmentCatalog.
    internal sealed class CareerEntertainmentAdapter : IEntertainmentData
    {
        private static readonly string[] Games={"roulette","slot_machine","cases"};
        private static readonly CultureInfo MoneyCulture=CultureInfo.GetCultureInfo("ru-RU");
        private static string Money(long value)=>value.ToString("N0",MoneyCulture)+" ₽";
        private static string Signed(long value)=>(value>0?"+":"")+Money(value);
        private static EntertainmentProduct Product(int tab)=>tab>=0&&tab<Games.Length?EntertainmentCatalog.Get(Games[tab]):null;
        private static string RouletteOdds(string choice,int stake)
        {
            int wins=0,multiplier=0;
            for(int n=0;n<=36;n++)
            {
                int value=EntertainmentCatalog.RouletteMultiplier(choice,n);
                if(value>0){wins++;multiplier=value;}
            }
            return wins+"/37  •  возврат ×"+multiplier+(stake>0?" ("+Money((long)stake*multiplier)+")":"");
        }
        private static string OddsDigest(EntertainmentProduct product,string choice,int stake)
        {
            if(product.Kind==EntertainmentKind.Roulette)
                return choice!=null?"Выбранное условие: "+RouletteOdds(choice,stake)+".\nДругие исходы: 0 ₽.":
                    "Равные: "+RouletteOdds("red",0)+".\nЧисло: "+RouletteOdds("number_0",0)+".";
            if(product.Kind==EntertainmentKind.SlotMachine)
            {
                int symbols=0;while(!string.IsNullOrEmpty(EntertainmentCatalog.SymbolName(symbols)))symbols++;
                var counts=new SortedDictionary<int,int>();int total=symbols*symbols*symbols;
                for(int a=0;a<symbols;a++)for(int b=0;b<symbols;b++)for(int c=0;c<symbols;c++)
                {int pay=EntertainmentCatalog.SlotMultiplier(a,b,c);counts.TryGetValue(pay,out int n);counts[pay]=n+1;}
                var text=new List<string>();
                foreach(var pair in counts)text.Add(pair.Value+"/"+total+" → "+(pair.Key==0?"0 ₽":"×"+pair.Key));
                return string.Join("  ·  ",text)+".\nВозврат включает ставку.";
            }
            int[] weight=new int[4];int sum=0;
            foreach(var cosmetic in EntertainmentCatalog.Cosmetics){weight[cosmetic.Tier]+=cosmetic.Weight;sum+=cosmetic.Weight;}
            var tiers=new List<string>();for(int i=0;i<weight.Length;i++)tiers.Add(EntertainmentCatalog.TierName(i)+" "+(weight[i]*100.0/sum).ToString("0.#",MoneyCulture)+"%");
            return string.Join("  ·  ",tiers)+".\nВозврат 0 ₽.";
        }
        private CareerService lastCareer;
        private CareerProfile lastProfile;
        private StreamSession lastSession;
        private EntertainmentViewData lastView;
        private int lastTab,lastStake,lastSecond=-1,lastViewers=-1;
        private string lastChoice;
        private bool lastPending,lastHasSave;

        public EntertainmentViewData Read(CareerService career,int tab,string choice,int stake)
        {
            if(career==null||career.Profile==null)throw new ArgumentNullException(nameof(career));
            var p=career.Profile;var session=career.ActiveSession;
            bool pending=career.HasPendingSettlement,saved=career.HasSave;
            // A committed career snapshot is immutable to this view. No catalogue/ledger/odds allocation
            // on the frequent UI tick when the career, quote, and settlement authority have not changed.
            if(lastView!=null&&ReferenceEquals(lastCareer,career)&&ReferenceEquals(lastProfile,p)&&
                ReferenceEquals(lastSession,session)&&lastView.Revision==p.Revision&&
                lastView.ExpectedId==p.NextEntertainmentId&&lastView.WalletRubles==p.Balance&&
                lastTab==tab&&lastChoice==choice&&lastStake==stake&&lastPending==pending&&lastHasSave==saved)
            {
                UpdateLiveLine(lastView,session,p);return lastView;
            }
            var created=BuildData(career,tab,choice,stake);
            lastCareer=career;lastProfile=p;lastSession=session;lastView=created;
            lastTab=tab;lastChoice=created.Choice;lastStake=created.Stake;
            lastPending=pending;lastHasSave=saved;lastSecond=lastViewers=-1;
            UpdateLiveLine(created,session,p);return created;
        }
        private void UpdateLiveLine(EntertainmentViewData state,StreamSession session,CareerProfile p)
        {
            if(session==null){state.SummaryLine=state.TotalsLine;return;}
            int sec=Math.Max(0,(int)session.ElapsedSeconds),viewers=session.Viewers;
            if(sec==lastSecond&&viewers==lastViewers)return;
            lastSecond=sec;lastViewers=viewers;
            state.SummaryLine="Эфир: "+viewers+" зр.  /  "+(sec/60).ToString("00")+":"+(sec%60).ToString("00")+
                "  /  Операций: "+p.EntertainmentTransactions+"\n"+state.TotalsLine;
        }
        private static EntertainmentViewData BuildData(CareerService career,int tab,string choice,int stake)
        {
            var p=career.Profile;
            long spent=p.EntertainmentSpentRubles, returned=p.EntertainmentReturnedRubles, net=returned-spent;
            string totals="Списано "+Money(spent)+"  /  Возврат "+Money(returned)+"  /  Итог "+Signed(net);
            var state=new EntertainmentViewData {
                Revision=p.Revision,ExpectedId=p.NextEntertainmentId,WalletRubles=p.Balance,
                BalanceLine="Баланс: "+Money(p.Balance),
                SummaryLine=totals,TotalsLine=totals
            };
            var owned=p.EntertainmentCollection;long itemCount=0,duplicates=0;
            var cards=new List<EntertainmentViewData.Cosmetic>(owned.Count);
            foreach(var item in owned)
            {
                itemCount+=item.Count;duplicates+=item.DuplicateCount;
                cards.Add(new EntertainmentViewData.Cosmetic(item.CosmeticId,item.Name,item.TierName+"  ×"+item.Count,item.Tier));
            }
            state.Collection=cards.ToArray();
            state.CollectionLine="Виды: "+owned.Count+"  ·  Предметов: "+itemCount+"  ·  Повторов: "+duplicates+". Вне игры предметы ничего не стоят.";
            var rows=new List<EntertainmentViewData.Entry>();
            foreach(var receipt in p.EntertainmentHistory)
            {
                var rule=EntertainmentCatalog.Get(receipt.ProductId);
                rows.Add(new EntertainmentViewData.Entry(
                    (rule?.Name??"Локальная игра")+" · "+receipt.OutcomeLabel,
                    Money(receipt.StakeRubles),Money(receipt.ReturnRubles),Signed(receipt.NetRubles)));
            }
            state.Journal=rows.ToArray();
            var product=Product(tab);
            if(product==null)return state;

            var options=new List<EntertainmentViewData.Option>(product.Selections.Count);
            string selectedId=null,selectedDisplay=null;
            foreach(var item in product.Selections)
            {
                options.Add(new EntertainmentViewData.Option(item.Id,item.Display));
                if(item.Id==choice){selectedId=item.Id;selectedDisplay=item.Display;}
            }
            if(selectedId==null&&product.Selections.Count==1){selectedId=product.Selections[0].Id;selectedDisplay=product.Selections[0].Display;}
            choice=selectedId;
            var stakes=new List<int>();
            if(product.FixedPriceRubles>0)
            {
                stake=product.FixedPriceRubles;stakes.Add(stake);
            }
            else
            {
                bool exact=false;
                foreach(int value in product.AllowedStakes){stakes.Add(value);if(value==stake)exact=true;}
                if(!exact)stake=0;
            }
            state.Choice=choice;state.SelectedLabel=selectedDisplay;state.Stake=stake;
            state.Choices=options.ToArray();state.Stakes=stakes.ToArray();
            state.Title=product.Name;state.Subtitle="Условия игры";
            state.Rules=OddsDigest(product,choice,stake);
            state.FullRules=product.Description+"\n\n"+product.OddsText+"\n\n"+
                "Указанный возврат включает первоначальную игровую сумму, если это следует из правил. "+
                "Результат и списание сохраняются вместе. В игре нет пополнения реальными деньгами, вывода, обмена или продажи предметов за настоящие деньги.";
            state.ChoiceLabel=product.Kind==EntertainmentKind.Roulette?"Условие: цвет, чётность, диапазон или число":"Действие";
            state.StakeLabel=product.FixedPriceRubles>0?"Фиксированная игровая цена":"Игровая сумма, ₽";
            string reason=null;
            state.CanCommit=choice!=null&&stake>0&&career.CanPlayEntertainment(product.Id,choice,stake,out reason);
            state.AvailabilityLine=choice==null?"Сначала выбери условие.":stake==0?"Выбери игровую сумму.":
                !state.CanCommit?(string.IsNullOrEmpty(reason)?"Сейчас действие недоступно.":reason):
                "С твоего игрового баланса будет списано "+Money(stake)+". Результат нельзя гарантировать заранее.";
            state.ConfirmationLine=state.CanCommit
                ?"Подтверди списание "+Money(stake)+" · "+selectedDisplay+".\n"+(product.Kind==EntertainmentKind.Roulette?RouletteOdds(choice,stake):product.Kind==EntertainmentKind.Cases?"Один значок, без денежного возврата.":"Возврат по открытой таблице, без гарантий.")
                :state.AvailabilityLine;
            state.CommitLabel="Списать "+Money(stake);
            state.OutcomeTitle="Фактического результата пока нет";
            state.OutcomeDetail="Здесь появится только исход успешно сохранённой игровой операции.";
            foreach(var receipt in p.EntertainmentHistory)
            {
                if(receipt.ProductId!=product.Id)continue;
                state.OutcomeTitle=receipt.OutcomeLabel;
                state.OutcomeDetail=string.IsNullOrEmpty(receipt.CosmeticId)
                    ?"Списано "+Money(receipt.StakeRubles)+"  ·  Возврат "+Money(receipt.ReturnRubles)+"  ·  Итог "+Signed(receipt.NetRubles):
                    receipt.CosmeticName+"  ·  в коллекции: "+receipt.CosmeticCountAfter+"  ·  Списано "+Money(receipt.StakeRubles);
                if(receipt.RouletteNumber>=0&&receipt.RouletteNumber<=36)state.Wheel=receipt.RouletteNumber;
                if(receipt.SlotA>=0&&receipt.SlotB>=0&&receipt.SlotC>=0)state.Reels=new[]{receipt.SlotA,receipt.SlotB,receipt.SlotC};
                if(receipt.CosmeticTier>=0){state.Edition=receipt.CosmeticTier;state.CosmeticId=receipt.CosmeticId;}
                break; // authoritative collection is ordered newest first
            }
            return state;
        }

        public bool Commit(CareerService career,long expectedId,int tab,string choice,int stake,out string error)
        {
            error=null;var product=Product(tab);
            if(product==null){error="Нет такого игрового действия.";return false;}
            // The very same expectedId captured before the user's explicit confirmation is passed
            // unchanged. The service validates product, selection, stake, balance and save status again.
            var receipt=career.PlayEntertainment(expectedId,product.Id,choice,stake);
            if(receipt==null){error=string.IsNullOrEmpty(career.LastError)?"Операция не сохранена.":career.LastError;return false;}
            if(receipt.Id!=expectedId||receipt.ProductId!=product.Id||receipt.SelectionId!=choice||receipt.StakeRubles!=stake)
                throw new InvalidOperationException("The saved game transaction does not match the confirmed terms.");
            return true;
        }
    }

}
