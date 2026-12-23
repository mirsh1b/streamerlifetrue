using System;
using System.Collections.Generic;

namespace StreamerLifeTrue
{
    // All products are fictional offline entertainment in the career sandbox. No real money,
    // cash-out, exchange, external accounts, betting services or audience reward for a wager.
    public enum EntertainmentKind { Roulette=0, SlotMachine=1, Cases=2 }

    public sealed class EntertainmentSelection
    {
        internal EntertainmentSelection(string id,string display){Id=id;Display=display;}
        public string Id { get; }
        public string Display { get; }
    }

    public sealed class EntertainmentProduct
    {
        internal EntertainmentProduct(string id,string name,string description,EntertainmentKind kind,
            string odds,int[] stakes,EntertainmentSelection[] choices,int fixedPrice)
        {
            Id=id;Name=name;Description=description;Kind=kind;OddsText=odds;
            AllowedStakes=Array.AsReadOnly(stakes);Selections=Array.AsReadOnly(choices);FixedPriceRubles=fixedPrice;
        }
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public EntertainmentKind Kind { get; }
        public string OddsText { get; }
        public IReadOnlyList<int> AllowedStakes { get; }
        public IReadOnlyList<EntertainmentSelection> Selections { get; }
        public int FixedPriceRubles { get; }
        internal bool IsStake(int amount){foreach(int n in AllowedStakes)if(n==amount)return true;return false;}
        internal bool IsChoice(string id){foreach(var c in Selections)if(c.Id==id)return true;return false;}
    }

    public sealed class EntertainmentCosmetic
    {
        internal EntertainmentCosmetic(string id,string name,int tier,int weight)
        { Id=id; Name=name; Tier=tier; Weight=weight; }
        public string Id { get; }
        public string Name { get; }
        public int Tier { get; }
        public string TierName=>EntertainmentCatalog.TierName(Tier);
        public int Weight { get; }
    }

    public static class EntertainmentCatalog
    {
        // Preserve these version-one odds/price tables for existing receipt validation if later content
        // changes. New products should use new versioned IDs, never rewrite historical outcomes.
        public const int RulesVersion=1;
        public const int HistoryLimit=40;
        public const int CasePriceRubles=299;
        private static readonly int[] Reds={1,3,5,7,9,12,14,16,18,19,21,23,25,27,30,32,34,36};
        private static readonly string[] Symbols={"Круг","Кристалл","Луна","Искра","Клевер"};
        public static IReadOnlyList<EntertainmentCosmetic> Cosmetics { get; }=Array.AsReadOnly(new[]
        {
            new EntertainmentCosmetic("badge_ink","Чернильный круг",0,350),
            new EntertainmentCosmetic("badge_wave","Линия волны",0,300),
            new EntertainmentCosmetic("badge_grid","Неоновая сетка",1,140),
            new EntertainmentCosmetic("badge_aurora","Северное сияние",1,130),
            new EntertainmentCosmetic("badge_titan","Титановый контур",2,40),
            new EntertainmentCosmetic("badge_prism","Спектральная призма",2,30),
            new EntertainmentCosmetic("badge_solar","Солнечное кольцо",3,5),
            new EntertainmentCosmetic("badge_obsidian","Обсидиановый знак",3,5)
        });

        public static IReadOnlyList<EntertainmentProduct> Items { get; }=Array.AsReadOnly(new[]
        {
            new EntertainmentProduct("roulette","Виртуальная рулетка",
                "Только вымышленные игровые рубли. Каждый запуск независим. Никаких реальных денег или вывода.",
                EntertainmentKind.Roulette,
                "37 равновероятных чисел (0–36). Цвет, чётность или половина: 18/37, валовой возврат ×2; конкретное число: 1/37, ×36. Остальное — 0. Расчётная отдача 36/37 (~97,3%), не гарантия.",
                new[]{10,25,50,100,250,500}, RouletteChoices(),0),
            new EntertainmentProduct("slot_machine","Виртуальный автомат",
                "Три независимых символа. Выплаты по открытой таблице, не по скрытому состоянию или серии проигрышей.",
                EntertainmentKind.SlotMachine,
                "5 равновероятных символов в каждом из 3 окон (125 комбинаций). Три одинаковых: 5/125, валовой возврат ×10. Ровно пара: 60/125, ×1 (возврат ставки). Остальные 60/125: 0. Расчётная отдача 88%, не гарантия.",
                new[]{10,25,50,100,250},new[]{new EntertainmentSelection("spin","Один запуск")},0),
            new EntertainmentProduct("cases","Виртуальная коллекция",
                "Восемь вымышленных значков для коллекции. Повторный предмет увеличивает счётчик. Продажи, обмена и денежных выплат нет.",
                EntertainmentKind.Cases,
                "Один значок за открытие. Обычный 65% (35/30), редкий 27% (14/13), эпический 7% (4/3), легендарный 1% (0,5/0,5). Каждый результат независим. Повторы не обмениваются; денежный возврат 0.",
                new[]{CasePriceRubles},new[]{new EntertainmentSelection("open","Открыть один кейс")},CasePriceRubles)
        });
        private static EntertainmentSelection[] RouletteChoices()
        {
            var list=new List<EntertainmentSelection>
            {
                new EntertainmentSelection("red","Красное"),new EntertainmentSelection("black","Чёрное"),
                new EntertainmentSelection("even","Чётное"),new EntertainmentSelection("odd","Нечётное"),
                new EntertainmentSelection("low","1–18"),new EntertainmentSelection("high","19–36")
            };
            for(int i=0;i<37;i++)list.Add(new EntertainmentSelection("number_"+i,i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            return list.ToArray();
        }
        public static EntertainmentProduct Get(string id)
        {foreach(var p in Items)if(p.Id==id)return p;return null;}
        public static EntertainmentCosmetic GetCosmetic(string id)
        {foreach(var p in Cosmetics)if(p.Id==id)return p;return null;}
        public static string TierName(int tier)
        {switch(tier){case 0:return "Обычный";case 1:return "Редкий";case 2:return "Эпический";case 3:return "Легендарный";default:return "";}}
        public static string SymbolName(int id)=>id>=0&&id<Symbols.Length?Symbols[id]:"";
        public static bool IsRed(int number){foreach(int n in Reds)if(n==number)return true;return false;}

        public static int RouletteMultiplier(string selection,int number)
        {
            if(number<0||number>36)return 0;
            if(selection=="number_"+number.ToString(System.Globalization.CultureInfo.InvariantCulture))return 36;
            if(number==0)return 0;
            switch(selection)
            {
                case "red":return IsRed(number)?2:0;
                case "black":return !IsRed(number)?2:0;
                case "even":return number%2==0?2:0;
                case "odd":return number%2==1?2:0;
                case "low":return number<=18?2:0;
                case "high":return number>=19?2:0;
                default:return 0;
            }
        }
        public static int SlotMultiplier(int a,int b,int c)
        {
            if(a<0||a>=5||b<0||b>=5||c<0||c>=5)return 0;
            if(a==b&&b==c)return 10;
            return a==b||b==c||a==c?1:0;
        }
        internal static int MaximumReturn(EntertainmentProduct p,string selection,int stake)
        {
            switch(p.Kind)
            {
                case EntertainmentKind.Roulette:return stake*(selection.StartsWith("number_",StringComparison.Ordinal)?36:2);
                case EntertainmentKind.SlotMachine:return stake*10;
                default:return 0;
            }
        }
        internal static EntertainmentCosmetic CosmeticAt(int roll)
        {
            if(roll<0||roll>=1000)throw new ArgumentOutOfRangeException(nameof(roll));
            foreach(var cosmetic in Cosmetics)
            {if(roll<cosmetic.Weight)return cosmetic;roll-=cosmetic.Weight;}
            throw new InvalidOperationException("Incomplete fictional case odds.");
        }
    }
}
