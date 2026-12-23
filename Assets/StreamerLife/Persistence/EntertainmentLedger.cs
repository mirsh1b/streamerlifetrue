using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace StreamerLifeTrue
{
    [DataContract]
    public sealed class EntertainmentOwnedCosmetic
    {
        [DataMember(IsRequired=true)] public string CosmeticId { get; private set; }
        [DataMember(IsRequired=true)] public long Count { get; private set; }
        public string Name=>EntertainmentCatalog.GetCosmetic(CosmeticId)?.Name;
        public int Tier=>EntertainmentCatalog.GetCosmetic(CosmeticId)?.Tier??-1;
        public string TierName=>EntertainmentCatalog.TierName(Tier);
        public long DuplicateCount=>Count-1;
        internal EntertainmentOwnedCosmetic(string id,long count){CosmeticId=id;Count=count;}
    }

    public sealed partial class CareerProfile
    {
        [DataMember(Name="EntertainmentHistory")] private List<EntertainmentReceipt> _entertainmentHistory;
        [DataMember(Name="EntertainmentCollection")] private List<EntertainmentOwnedCosmetic> _entertainmentCollection;
        [DataMember] public long EntertainmentTransactions { get; private set; }
        [DataMember] public long EntertainmentSpentRubles { get; private set; }
        [DataMember] public long EntertainmentReturnedRubles { get; private set; }
        [DataMember] public long EntertainmentCasesOpened { get; private set; }
        [IgnoreDataMember] private IReadOnlyList<EntertainmentReceipt> _entertainmentHistoryView;
        [IgnoreDataMember] private IReadOnlyList<EntertainmentOwnedCosmetic> _entertainmentCollectionView;
        public long NextEntertainmentId=>EntertainmentTransactions+1;
        public IReadOnlyList<EntertainmentReceipt> EntertainmentHistory=>
            _entertainmentHistoryView??(_entertainmentHistoryView=_entertainmentHistory.AsReadOnly());
        public IReadOnlyList<EntertainmentOwnedCosmetic> EntertainmentCollection=>
            _entertainmentCollectionView??(_entertainmentCollectionView=_entertainmentCollection.AsReadOnly());

        private void NewEntertainment()
        {
            _entertainmentHistory=new List<EntertainmentReceipt>();
            _entertainmentCollection=new List<EntertainmentOwnedCosmetic>();
        }
        private void RestoreEntertainment()
        {
            // v1 is first migrated to diary schema 2; v2 has no virtual entertainment ledger.
            if(Version!=2)return;
            NewEntertainment();
            EntertainmentTransactions=EntertainmentSpentRubles=EntertainmentReturnedRubles=EntertainmentCasesOpened=0;
            Version=3; // chain into the current format schema
        }
        private void CopyEntertainmentState(CareerProfile candidate)
        {
            candidate._entertainmentHistory=new List<EntertainmentReceipt>(_entertainmentHistory);
            candidate._entertainmentCollection=new List<EntertainmentOwnedCosmetic>(_entertainmentCollection);
            candidate._entertainmentHistoryView=null;candidate._entertainmentCollectionView=null;
        }
        internal EntertainmentReceipt FindEntertainmentReceipt(long id)
        {foreach(var r in _entertainmentHistory)if(r.Id==id)return r;return null;}

        internal bool CanPlayEntertainment(EntertainmentProduct product,string selection,int stake,out string reason)
        {
            reason=null;
            if(product==null||!product.IsChoice(selection)||!product.IsStake(stake))
            {reason="Выберите доступный вариант и допустимую игровую сумму.";return false;}
            if(Balance<stake){reason="Недостаточно игровых рублей: "+StreamRules.Rubles(stake-Balance)+".";return false;}
            if(EntertainmentTransactions>=long.MaxValue-1||EntertainmentSpentRubles>long.MaxValue-stake)
            {reason="Технический объём журнала исчерпан.";return false;}
            int max=EntertainmentCatalog.MaximumReturn(product,selection,stake);
            // Reject before drawing if any legitimate outcome would exceed the technical numeric range.
            if((long)Balance-stake+max>StreamRules.WealthLimit||EntertainmentReturnedRubles>long.MaxValue-max)
            {reason="Баланс близок к техническому пределу; выберите меньшую сумму.";return false;}
            return true;
        }

        internal EntertainmentReceipt ApplyEntertainment(long expectedId,EntertainmentProduct product,string selection,int stake,bool live)
        {
            if(expectedId!=NextEntertainmentId||!CanPlayEntertainment(product,selection,stake,out _))return null;
            var receipt=EntertainmentReceipt.Resolve(CareerId,expectedId,product,selection,stake);
            int balance=Balance-stake+receipt.ReturnRubles;
            long count=0;
            if(receipt.CosmeticId!=null)
            {
                int index=_entertainmentCollection.FindIndex(x=>x.CosmeticId==receipt.CosmeticId);
                count=index>=0?_entertainmentCollection[index].Count+1:1;
                var entry=new EntertainmentOwnedCosmetic(receipt.CosmeticId,count);
                if(index>=0)_entertainmentCollection[index]=entry;
                else _entertainmentCollection.Add(entry);
                EntertainmentCasesOpened++;
            }
            receipt.FinalizeReceipt(balance,count,live);
            Balance=balance;
            EntertainmentTransactions=expectedId;
            EntertainmentSpentRubles+=stake;
            EntertainmentReturnedRubles+=receipt.ReturnRubles;
            _entertainmentHistory.Insert(0,receipt);
            if(_entertainmentHistory.Count>EntertainmentCatalog.HistoryLimit)
                _entertainmentHistory.RemoveAt(_entertainmentHistory.Count-1);
            return receipt;
        }

        private bool ValidateEntertainmentState()
        {
            if(_entertainmentHistory==null||_entertainmentCollection==null||
                EntertainmentTransactions<0||EntertainmentTransactions==long.MaxValue||
                EntertainmentSpentRubles<0||EntertainmentReturnedRubles<0||
                EntertainmentCasesOpened<0||EntertainmentCasesOpened>EntertainmentTransactions||
                _entertainmentHistory.Count!=Math.Min(EntertainmentTransactions,EntertainmentCatalog.HistoryLimit)||
                _entertainmentCollection.Count>EntertainmentCatalog.Cosmetics.Count)return false;
            var owned=new Dictionary<string,long>();
            long cases=0;
            foreach(var cosmetic in _entertainmentCollection)
            {
                if(cosmetic==null||EntertainmentCatalog.GetCosmetic(cosmetic.CosmeticId)==null||
                    cosmetic.Count<1||cosmetic.Count>EntertainmentCasesOpened||owned.ContainsKey(cosmetic.CosmeticId)||
                    cases>EntertainmentCasesOpened-cosmetic.Count)return false;
                owned.Add(cosmetic.CosmeticId,cosmetic.Count);cases+=cosmetic.Count;
            }
            if(cases!=EntertainmentCasesOpened)return false;
            long next=EntertainmentTransactions,spent=0,returned=0,recentCases=0;
            // Each receipt is immutable, deterministic, and the same sequence may not occur twice.
            // Collection counts on the retained suffix are checked against the actual inventory.
            foreach(var receipt in _entertainmentHistory)
            {
                if(receipt==null||receipt.Id!=next--||!receipt.IsValid(CareerId))return false;
                if(spent>EntertainmentSpentRubles-receipt.StakeRubles||
                    returned>EntertainmentReturnedRubles-receipt.ReturnRubles)return false;
                spent+=receipt.StakeRubles;returned+=receipt.ReturnRubles;
                if(receipt.CosmeticId==null)continue;
                recentCases++;
                if(!owned.TryGetValue(receipt.CosmeticId,out long count)||count!=receipt.CosmeticCountAfter)
                    return false;
                owned[receipt.CosmeticId]=count-1;
            }
            if(recentCases>EntertainmentCasesOpened)return false;
            if(EntertainmentTransactions<=EntertainmentCatalog.HistoryLimit)
                return spent==EntertainmentSpentRubles&&returned==EntertainmentReturnedRubles&&recentCases==EntertainmentCasesOpened;
            return true;
        }
    }
}
