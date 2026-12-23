using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace StreamerLifeTrue
{
    [DataContract]
    internal sealed class DeskMatPurchase
    {
        [DataMember(IsRequired = true)] public string ProductId { get; internal set; }
        [DataMember(IsRequired = true)] public int PaidRubles { get; internal set; }
        [DataMember(IsRequired = true)] public bool Installed { get; internal set; }
        internal DeskMatPurchase Copy() => (DeskMatPurchase)MemberwiseClone();
    }

    public sealed partial class CareerProfile
    {
        [DataMember(Name = "DeskMatPurchases")] private List<DeskMatPurchase> _deskMatPurchases = new List<DeskMatPurchase>();
        [IgnoreDataMember] private IReadOnlyList<string> _ownedMatView;
        [DataMember] public string EquippedDeskMatId { get; internal set; } = DeskMatCatalog.StarterId;
        [DataMember] public string PendingDeskMatId { get; internal set; }
        [DataMember] public OrderStatus DeskMatOrderStatus { get; internal set; }

        public DeliveryKind PendingDeliveryKind =>
            OrderStatus == OrderStatus.AtDoor || OrderStatus == OrderStatus.Carried ? DeliveryKind.Microphone :
            DeskMatOrderStatus == OrderStatus.AtDoor || DeskMatOrderStatus == OrderStatus.Carried ? DeliveryKind.DeskMat :
            _equipmentOrderStatus == OrderStatus.AtDoor || _equipmentOrderStatus == OrderStatus.Carried ? DeliveryKind.Equipment :
            DeliveryKind.None;

        public OrderStatus ActiveDeliveryStatus =>
            PendingDeliveryKind == DeliveryKind.Microphone ? OrderStatus :
            PendingDeliveryKind == DeliveryKind.DeskMat ? DeskMatOrderStatus :
            PendingDeliveryKind == DeliveryKind.Equipment ? _equipmentOrderStatus : OrderStatus.Available;

        public string DeliveryProductId =>
            PendingDeliveryKind == DeliveryKind.Microphone ? StreamRules.MicrophoneProductId :
            PendingDeliveryKind == DeliveryKind.DeskMat ? PendingDeskMatId :
            PendingDeliveryKind == DeliveryKind.Equipment ? _pendingEquipmentId : null;

        public IReadOnlyList<string> OwnedDeskMatIds
        {
            get
            {
                if (_ownedMatView == null)
                {
                    var items = new List<string> { DeskMatCatalog.StarterId };
                    foreach (DeskMatPurchase p in _deskMatPurchases)
                        if (p.Installed) items.Add(p.ProductId);
                    _ownedMatView = items.AsReadOnly();
                }
                return _ownedMatView;
            }
        }

        public bool IsDeskMatOwned(string id) =>
            id == DeskMatCatalog.StarterId || FindDeskMat(id)?.Installed == true;

        public bool IsDeskMatPurchased(string id) =>
            id == DeskMatCatalog.StarterId || FindDeskMat(id) != null;

        public int? DeskMatPaidRubles(string id) =>
            id == DeskMatCatalog.StarterId ? 0 : FindDeskMat(id)?.PaidRubles;

        internal void RestoreDeskMatState()
        {
            if (_deskMatPurchases == null) _deskMatPurchases = new List<DeskMatPurchase>();
            if (string.IsNullOrEmpty(EquippedDeskMatId)) EquippedDeskMatId = DeskMatCatalog.StarterId;
            _ownedMatView = null;
        }

        internal void CopyDeskMatState(CareerProfile candidate)
        {
            candidate._deskMatPurchases = new List<DeskMatPurchase>(_deskMatPurchases.Count);
            foreach (DeskMatPurchase entry in _deskMatPurchases) candidate._deskMatPurchases.Add(entry.Copy());
            candidate._ownedMatView = null;
        }

        internal bool PurchaseDeskMat(string id)
        {
            DeskMatProduct product = DeskMatCatalog.Get(id);
            if (product == null || !product.IsPurchasable || Balance < product.PriceRubles ||
                PendingDeliveryKind != DeliveryKind.None || IsDeskMatPurchased(id)) return false;
            Balance -= product.PriceRubles;
            _deskMatPurchases.Add(new DeskMatPurchase { ProductId = id, PaidRubles = product.PriceRubles });
            PendingDeskMatId = id;
            DeskMatOrderStatus = OrderStatus.AtDoor;
            _ownedMatView = null;
            return true;
        }

        internal bool PickUpDelivery()
        {
            if (ActiveDeliveryStatus != OrderStatus.AtDoor) return false;
            if (PendingDeliveryKind == DeliveryKind.Microphone) OrderStatus = OrderStatus.Carried;
            else if (PendingDeliveryKind == DeliveryKind.DeskMat) DeskMatOrderStatus = OrderStatus.Carried;
            else if (PendingDeliveryKind == DeliveryKind.Equipment) return PickUpStudioEquipment();
            else return false;
            return true;
        }

        internal bool InstallDelivery()
        {
            if (ActiveDeliveryStatus != OrderStatus.Carried) return false;
            if (PendingDeliveryKind == DeliveryKind.Microphone)
            {
                OrderStatus = OrderStatus.Installed;
                return LegacyMicrophoneInstalled();
            }
            if (PendingDeliveryKind == DeliveryKind.Equipment) return InstallStudioEquipment();
            if (PendingDeliveryKind != DeliveryKind.DeskMat) return false;
            DeskMatPurchase p = FindDeskMat(PendingDeskMatId);
            if (p == null || p.Installed) return false;
            p.Installed = true;
            EquippedDeskMatId = p.ProductId;
            PendingDeskMatId = null;
            DeskMatOrderStatus = OrderStatus.Available;
            _ownedMatView = null;
            return true;
        }

        internal bool EquipDeskMat(string id)
        {
            if (!IsDeskMatOwned(id)) return false;
            EquippedDeskMatId = id;
            return true;
        }

        internal bool ValidateDeskMatState(out long paid)
        {
            paid = 0;
            if (_deskMatPurchases == null || _deskMatPurchases.Count > DeskMatCatalog.Items.Count ||
                !Enum.IsDefined(typeof(OrderStatus), DeskMatOrderStatus) || DeskMatOrderStatus == OrderStatus.Installed ||
                DeskMatCatalog.Get(EquippedDeskMatId) == null) return false;

            bool matPending = DeskMatOrderStatus == OrderStatus.AtDoor || DeskMatOrderStatus == OrderStatus.Carried;
            bool micPending = OrderStatus == OrderStatus.AtDoor || OrderStatus == OrderStatus.Carried;
            if (matPending && micPending) return false;

            int outstanding = 0;
            var distinct = new HashSet<string>(StringComparer.Ordinal);
            foreach (DeskMatPurchase entry in _deskMatPurchases)
            {
                DeskMatProduct product = entry == null ? null : DeskMatCatalog.Get(entry.ProductId);
                if (product == null || !product.IsPurchasable || !distinct.Add(entry.ProductId) ||
                    entry.PaidRubles <= 0 || entry.PaidRubles > StreamRules.WealthLimit) return false;
                paid += entry.PaidRubles;
                if (!entry.Installed)
                {
                    outstanding++;
                    if (!matPending || PendingDeskMatId != entry.ProductId) return false;
                }
            }
            if (matPending ? outstanding != 1 || string.IsNullOrEmpty(PendingDeskMatId) :
                outstanding != 0 || !string.IsNullOrEmpty(PendingDeskMatId)) return false;
            return IsDeskMatOwned(EquippedDeskMatId);
        }

        private DeskMatPurchase FindDeskMat(string id)
        {
            if (string.IsNullOrEmpty(id) || _deskMatPurchases == null) return null;
            foreach (DeskMatPurchase p in _deskMatPurchases)
                if (p != null && p.ProductId == id) return p;
            return null;
        }
    }
}
