using System;
using System.Globalization;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Text;

namespace StreamerLifeTrue
{
    // A replay of the same career ID + transaction sequence + product yields the same draw.
    // Hash expansion with rejection avoids modulo bias; no UI timing or global random input.
    internal sealed class EntertainmentDraw
    {
        private readonly string _seed;
        private byte[] _block;
        private int _offset=32,_counter;
        internal EntertainmentDraw(string careerId,long id,string productId)
        { _seed=careerId+":"+id.ToString(CultureInfo.InvariantCulture)+":"+productId; }
        private uint UInt()
        {
            if(_offset>=32)
            {
                using(var sha=SHA256.Create())
                    _block=sha.ComputeHash(Encoding.UTF8.GetBytes(_seed+":"+(_counter++).ToString(CultureInfo.InvariantCulture)));
                _offset=0;
            }
            int i=_offset;_offset+=4;
            return (uint)_block[i]|((uint)_block[i+1]<<8)|((uint)_block[i+2]<<16)|((uint)_block[i+3]<<24);
        }
        internal int Below(int bound)
        {
            if(bound<=0)throw new ArgumentOutOfRangeException(nameof(bound));
            uint b=(uint)bound,threshold=unchecked(0u-b)%b,x;
            do{x=UInt();}while(x<threshold);
            return (int)(x%b);
        }
    }

    [DataContract]
    public sealed class EntertainmentReceipt
    {
        [DataMember(IsRequired=true)] public long Id { get; private set; }
        [DataMember(IsRequired=true)] public int RulesVersion { get; private set; }
        [DataMember(IsRequired=true)] public string ProductId { get; private set; }
        [DataMember(IsRequired=true)] public string SelectionId { get; private set; }
        [DataMember(IsRequired=true)] public int StakeRubles { get; private set; }
        [DataMember(IsRequired=true)] public int ReturnRubles { get; private set; }
        [DataMember(IsRequired=true)] public int BalanceAfterRubles { get; private set; }
        [DataMember(IsRequired=true)] public int RouletteNumber { get; private set; }
        [DataMember(IsRequired=true)] public int SlotA { get; private set; }
        [DataMember(IsRequired=true)] public int SlotB { get; private set; }
        [DataMember(IsRequired=true)] public int SlotC { get; private set; }
        [DataMember] public string CosmeticId { get; private set; }
        [DataMember] public long CosmeticCountAfter { get; private set; }
        [DataMember(IsRequired=true)] public bool DuringBroadcast { get; private set; }
        public int NetRubles=>ReturnRubles-StakeRubles;
        public EntertainmentKind Kind=>EntertainmentCatalog.Get(ProductId).Kind;
        public string CosmeticName=>EntertainmentCatalog.GetCosmetic(CosmeticId)?.Name;
        public int CosmeticTier=>EntertainmentCatalog.GetCosmetic(CosmeticId)?.Tier??-1;
        public string OutcomeLabel
        {
            get
            {
                switch(Kind)
                {
                    case EntertainmentKind.Roulette:
                        return "Число "+RouletteNumber+" ("+(RouletteNumber==0?"зелёное":EntertainmentCatalog.IsRed(RouletteNumber)?"красное":"чёрное")+")";
                    case EntertainmentKind.SlotMachine:
                        return EntertainmentCatalog.SymbolName(SlotA)+" · "+EntertainmentCatalog.SymbolName(SlotB)+" · "+EntertainmentCatalog.SymbolName(SlotC);
                    default:return CosmeticName+(CosmeticCountAfter>1?" (повтор)": "");
                }
            }
        }

        internal static EntertainmentReceipt Resolve(string careerId,long id,EntertainmentProduct product,
            string selection,int stake)
        {
            var receipt=new EntertainmentReceipt{Id=id,RulesVersion=EntertainmentCatalog.RulesVersion,
                ProductId=product.Id,SelectionId=selection,StakeRubles=stake,RouletteNumber=-1,SlotA=-1,SlotB=-1,SlotC=-1};
            var draw=new EntertainmentDraw(careerId,id,product.Id);
            switch(product.Kind)
            {
                case EntertainmentKind.Roulette:
                    receipt.RouletteNumber=draw.Below(37);
                    receipt.ReturnRubles=stake*EntertainmentCatalog.RouletteMultiplier(selection,receipt.RouletteNumber);break;
                case EntertainmentKind.SlotMachine:
                    receipt.SlotA=draw.Below(5);receipt.SlotB=draw.Below(5);receipt.SlotC=draw.Below(5);
                    receipt.ReturnRubles=stake*EntertainmentCatalog.SlotMultiplier(receipt.SlotA,receipt.SlotB,receipt.SlotC);break;
                case EntertainmentKind.Cases:
                    receipt.CosmeticId=EntertainmentCatalog.CosmeticAt(draw.Below(1000)).Id;break;
            }
            return receipt;
        }
        internal void FinalizeReceipt(int balance,long count,bool live)
        {BalanceAfterRubles=balance;CosmeticCountAfter=count;DuringBroadcast=live;}
        internal bool SameRequest(string productId,string selectionId,int stake)=>
            ProductId==productId&&SelectionId==selectionId&&StakeRubles==stake;
        internal bool IsValid(string careerId)
        {
            var product=EntertainmentCatalog.Get(ProductId);
            if(Id<=0||RulesVersion!=EntertainmentCatalog.RulesVersion||product==null||
                !product.IsChoice(SelectionId)||!product.IsStake(StakeRubles)||
                ReturnRubles<0||BalanceAfterRubles<0||BalanceAfterRubles>StreamRules.WealthLimit||
                (product.Kind==EntertainmentKind.Cases?CosmeticCountAfter<=0:CosmeticCountAfter!=0))
                return false;
            var expected=Resolve(careerId,Id,product,SelectionId,StakeRubles);
            return expected.ReturnRubles==ReturnRubles&&expected.RouletteNumber==RouletteNumber&&
                expected.SlotA==SlotA&&expected.SlotB==SlotB&&expected.SlotC==SlotC&&expected.CosmeticId==CosmeticId;
        }
    }
}
