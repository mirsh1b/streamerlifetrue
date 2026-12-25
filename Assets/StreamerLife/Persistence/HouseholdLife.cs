using System;
using System.Runtime.Serialization;
namespace StreamerLifeTrue
{
    public sealed partial class CareerProfile
    {
        public const string FridgeFoodId="food_curd_180";
        public const int FridgePortionPriceRubles=85, FridgeCapacity=8;
        [DataMember(Name="HomeClock",EmitDefaultValue=false)] private double? _homeMinutes;
        [DataMember(Name="Rest",EmitDefaultValue=false)] private double? _rest;
        [DataMember(Name="Appetite",EmitDefaultValue=false)] private double? _appetite;
        [DataMember(Name="FridgePortions",EmitDefaultValue=false)] private int? _stock;
        [DataMember(EmitDefaultValue=false)] public bool HoldingFood {get;private set;}
        [DataMember(EmitDefaultValue=false)] public long FoodPurchases {get;private set;}
        [DataMember(EmitDefaultValue=false)] public long FoodEaten {get;private set;}
        [DataMember(EmitDefaultValue=false)] public long FoodSpentRubles {get;private set;}
        internal bool WorldPrepared;
        public long NextFoodPurchaseId=>FoodPurchases+1;
        public int FridgePortions=>_stock??3;
        internal double SavedWorldMinutes=>_homeMinutes??(540.0+SimulatedMinutes);
        internal double SavedEnergy=>_rest??.88;
        internal double SavedHunger=>_appetite??.18;
        internal static double Unit(double v)=>Math.Min(1,Math.Max(0,v));
        internal void PrepareWorld(CareerProfile baseline,double minutes)
        {
            if(WorldPrepared)return;
            _homeMinutes=baseline.SavedWorldMinutes+minutes;
            _rest=Unit(baseline.SavedEnergy-minutes/960.0);
            _appetite=Unit(baseline.SavedHunger+minutes/720.0);
            AgePasses(baseline.SavedMembershipClock+minutes*StreamRules.DurationSeconds*StreamRules.TickRate/StreamRules.SimulatedMinutesPerFullStream);
            WorldPrepared=true;
        }
        internal bool TakeFood(){if(HoldingFood||FridgePortions<=0)return false;_stock=FridgePortions-1;HoldingFood=true;return true;}
        internal bool EatFood()
        {
            if(!HoldingFood)return false;HoldingFood=false;FoodEaten++;
            double eatenForHunger=Math.Min(.36,SavedHunger);
            _appetite=Unit(SavedHunger-.36);_rest=Unit(SavedEnergy+.035*(eatenForHunger/.36));return true;
        }
        internal bool BuyFood()
        {
            if(FridgePortions>=FridgeCapacity||Balance<FridgePortionPriceRubles)return false;
            Balance-=FridgePortionPriceRubles;FoodPurchases++;FoodSpentRubles+=FridgePortionPriceRubles;_stock=FridgePortions+1;return true;
        }
        internal void Sleep(int hours)
        {
            _homeMinutes=SavedWorldMinutes+hours*60;_rest=Unit(SavedEnergy+hours*.12);
            _appetite=Unit(SavedHunger+hours*.035);
            AgePasses(SavedMembershipClock+hours*60.0*StreamRules.DurationSeconds*StreamRules.TickRate/StreamRules.SimulatedMinutesPerFullStream);
        }
        internal bool ValidHousehold() => StreamRules.IsFinite(SavedWorldMinutes)&&SavedWorldMinutes>=0&&SavedWorldMinutes<=1e12 &&
            StreamRules.IsFinite(SavedEnergy)&&SavedEnergy>=0&&SavedEnergy<=1&&StreamRules.IsFinite(SavedHunger)&&SavedHunger>=0&&SavedHunger<=1&&
            FridgePortions>=0&&FridgePortions<=FridgeCapacity&&FoodPurchases>=0&&FoodPurchases<=100000000&&FoodEaten>=0&&
            FoodEaten<=FoodPurchases+3&&FridgePortions+(HoldingFood?1L:0L)==3+FoodPurchases-FoodEaten&&
            FoodSpentRubles>=FoodPurchases&&FoodSpentRubles<=StreamRules.WealthLimit*100L;
    }

    public sealed partial class CareerService
    {
        private double _pendingWorldMinutes,_nextWorldCheckpoint=36;
        public double WorldMinutes=>Profile.SavedWorldMinutes+_pendingWorldMinutes;
        public double Energy01=>CareerProfile.Unit(Profile.SavedEnergy-_pendingWorldMinutes/960.0);
        public double Hunger01=>CareerProfile.Unit(Profile.SavedHunger+_pendingWorldMinutes/720.0);
        /// <summary>Once per focused unpaused gameplay frame. No wall clock, no offline needs decay; no per-frame save.</summary>
        public void AdvanceWorldTime(double activeSeconds)
        {
            if(!HasSave||HasPendingSettlement||!StreamRules.IsFinite(activeSeconds)||activeSeconds<=0||activeSeconds>60)return;
            _pendingWorldMinutes+=activeSeconds*StreamRules.SimulatedMinutesPerFullStream/StreamRules.DurationSeconds;
            RefreshHostCondition();
            if(_pendingWorldMinutes>=_nextWorldCheckpoint)
            {
                _nextWorldCheckpoint=_pendingWorldMinutes+36;
                FlushWorldTime();
            }
        }
        public bool FlushWorldTime()=>!HasSave||_pendingWorldMinutes<=0||(!HasPendingSettlement&&Save(Profile.Copy()));
        private CareerProfile HouseholdCandidate()
        {var c=Profile.Copy();c.PrepareWorld(Profile,_pendingWorldMinutes);return c;}
        public bool SetHostAtDesk(bool present)=>IsBroadcastLive&&ActiveSession.SetHostAtDesk(present);
        public bool TakeFridgePortion()
        {
            if(!HasSave||HasPendingSettlement)return Fail("Карьера недоступна.");
            var c=HouseholdCandidate();if(!c.TakeFood())return Fail("Руки заняты или холодильник пуст.");return Save(c);
        }
        public bool EatHeldPortion()
        {
            if(!HasSave||HasPendingSettlement)return Fail("Карьера недоступна.");
            var c=HouseholdCandidate();if(!c.EatFood())return Fail("Сначала возьмите еду.");return Save(c);
        }
        /// <summary>Read-only, fee-aware food budget. Never grants money or spends automatically.</summary>
        public string FoodBudgetNotice
        {
            get
            {
                if(!HasSave)return string.Empty;
                int stock=Profile.FridgePortions,price=CareerProfile.FridgePortionPriceRubles;
                if(stock>=CareerProfile.FridgeCapacity)return "Холодильник заполнен.";
                if(Profile.Balance>=price)return "Порция стоит "+StreamRules.Rubles(price)+".";
                long pending=Profile.PendingDonations;
                long need=StreamRules.MinimumPendingForPrice(Profile.Balance,price);
                string budget="До порции не хватает "+StreamRules.Rubles(price-Profile.Balance)+".";
                if(need<=0)return budget;
                if(pending>=need&&Profile.MaximumWithdrawalRubles<need)return budget+" Сумма начислена, но доступный вывод ограничен пределом учёта.";
                if(pending>=need)
                    return budget+(ActiveSession==null?" Её можно оплатить после вывода средств.":" Можно вывести средства после завершения эфира.");
                return budget+" На платформе "+StreamRules.Rubles(pending)+"; до подходящего вывода нужно ещё "+StreamRules.Rubles(need-pending)+".";
            }
        }
        public bool BuyFridgePortion(long expectedPurchaseId)
        {
            if(!HasSave||HasPendingSettlement||expectedPurchaseId<=0)return Fail("Заказ недоступен.");
            if(expectedPurchaseId==Profile.FoodPurchases)return Success();
            if(expectedPurchaseId!=Profile.NextFoodPurchaseId)return Fail("Откройте актуальный заказ.");
            var c=HouseholdCandidate();if(!c.BuyFood())return Fail(FoodBudgetNotice);return Save(c);
        }
        public bool SleepHours(int hours)
        {
            if(!HasSave||ActiveSession!=null||Profile.HoldingFood||(hours!=4&&hours!=6&&hours!=8)||Energy01>=.97)
                return Fail("Сон сейчас недоступен.");
            var c=HouseholdCandidate();c.Sleep(hours);return Save(c);
        }
    }
}
