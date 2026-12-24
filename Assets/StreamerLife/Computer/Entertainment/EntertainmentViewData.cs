using System;

namespace StreamerLifeTrue
{
    // A real domain implementation is mandatory. Views do not own outcomes, wallet or odds.
    internal interface IEntertainmentData
    {
        EntertainmentViewData Read(CareerService career,int tab,string choice,int stake);
        bool Commit(CareerService career,long expectedId,int tab,string choice,int stake,out string error);
    }

    // Plain UI snapshot. All fields are populated by the authoritative simulation adapter, no RNG or wallet storage here.
    internal sealed class EntertainmentViewData
    {
        internal readonly struct Option
        {
            internal readonly string Key,Label;
            internal Option(string key,string label){Key=key;Label=label;}
        }
        internal readonly struct Entry
        {
            internal readonly string Title,Cost,Paid,Net;
            internal Entry(string title,string cost,string paid,string net){Title=title;Cost=cost;Paid=paid;Net=net;}
        }
        internal readonly struct Cosmetic
        {
            internal readonly string Id,Name,Detail;
            internal readonly int Tier;
            internal Cosmetic(string id,string name,string detail,int tier){Id=id;Name=name;Detail=detail;Tier=tier;}
        }
        internal long Revision,ExpectedId;
        internal long WalletRubles;
        internal string Choice,SelectedLabel,Title,Subtitle,Rules,FullRules,ChoiceLabel,StakeLabel,BalanceLine,SummaryLine,TotalsLine,
            AvailabilityLine,ConfirmationLine,CommitLabel,OutcomeTitle,OutcomeDetail,CollectionLine,CosmeticId;
        internal int Stake;
        internal bool CanCommit;
        internal int? Wheel,Edition;
        internal int[] Reels;
        internal Option[] Choices=Array.Empty<Option>();
        internal int[] Stakes=Array.Empty<int>();
        internal Entry[] Journal=Array.Empty<Entry>();
        internal Cosmetic[] Collection=Array.Empty<Cosmetic>();
    }
}
