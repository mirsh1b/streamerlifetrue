using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace StreamerLifeTrue
{
    [DataContract]
    internal sealed class EquipmentPurchase
    {
        [DataMember(IsRequired=true)] public string ProductId { get; internal set; }
        [DataMember(IsRequired=true)] public int PaidRubles { get; internal set; }
        [DataMember(IsRequired=true)] public bool Installed { get; internal set; }
        internal EquipmentPurchase Copy()=>(EquipmentPurchase)MemberwiseClone();
    }

    public sealed partial class CareerProfile
    {
        [DataMember(Name="StudioEquipmentPurchases")] private List<EquipmentPurchase> _equipmentPurchases;
        [DataMember(Name="EquippedPcId")] private string _equippedPcId;
        [DataMember(Name="EquippedCameraId")] private string _equippedCameraId;
        [DataMember(Name="EquippedMicId")] private string _equippedMicId;
        [DataMember(Name="EquippedSecondMonitorId",EmitDefaultValue=false)] private string _secondMonitor;
        [DataMember(Name="EquippedControllerId")] private string _equippedControllerId;
        [DataMember(Name="PendingStudioEquipmentId")] private string _pendingEquipmentId;
        [DataMember(Name="StudioEquipmentOrderStatus")] private OrderStatus _equipmentOrderStatus;
        [DataMember] public BroadcastScene SceneSelection { get; private set; }
        [DataMember] public bool CameraEnabled { get; private set; }
        [IgnoreDataMember] private IReadOnlyList<string> _equipmentView;

        public string PendingEquipmentId=>_pendingEquipmentId??
            (OrderStatus==OrderStatus.AtDoor||OrderStatus==OrderStatus.Carried?EquipmentCatalog.LegacyMic:null);
        public bool HasSceneController=>_equippedControllerId!=EquipmentCatalog.NoController&&IsEquipmentOwned(_equippedControllerId);
        public StudioVideoSettings CameraFeed=>EquipmentCatalog.CameraFeed(_equippedPcId,_equippedCameraId);
        public IReadOnlyList<string> OwnedEquipmentIds
        {
            get
            {
                if(_equipmentView==null)
                {
                    var items=new List<string>{EquipmentCatalog.StarterPc,EquipmentCatalog.StarterMic,EquipmentCatalog.NoCamera,EquipmentCatalog.NoController,EquipmentCatalog.NoMonitor};
                    if(OrderStatus==OrderStatus.Installed)items.Add(EquipmentCatalog.LegacyMic);
                    foreach(var purchase in _equipmentPurchases)if(purchase.Installed)items.Add(purchase.ProductId);
                    _equipmentView=items.AsReadOnly();
                }
                return _equipmentView;
            }
        }
        public string EquippedEquipmentId(EquipmentCategory category)
        {
            switch(category)
            {
                case EquipmentCategory.PC:return _equippedPcId;
                case EquipmentCategory.Camera:return _equippedCameraId;
                case EquipmentCategory.Microphone:return _equippedMicId;
                case EquipmentCategory.Controller:return _equippedControllerId;
                case EquipmentCategory.Monitor:return _secondMonitor??EquipmentCatalog.NoMonitor;
                default:return null;
            }
        }
        public bool IsEquipmentOwned(string id)=>EquipmentCatalog.IsDefault(id)||
            (id==EquipmentCatalog.LegacyMic?OrderStatus==OrderStatus.Installed:FindEquipment(id)?.Installed==true);
        public bool IsEquipmentPurchased(string id)=>EquipmentCatalog.IsDefault(id)||
            (id==EquipmentCatalog.LegacyMic?OrderStatus!=OrderStatus.Available:FindEquipment(id)!=null);
        public int? EquipmentPaidRubles(string id)
        {
            if(EquipmentCatalog.IsDefault(id))return 0;
            if(id==EquipmentCatalog.LegacyMic)return OrderStatus==OrderStatus.Available?(int?)null:MicrophonePaidRubles;
            return FindEquipment(id)?.PaidRubles;
        }
        private EquipmentPurchase FindEquipment(string id)
        {
            if(string.IsNullOrEmpty(id)||_equipmentPurchases==null)return null;
            foreach(var purchase in _equipmentPurchases)if(purchase?.ProductId==id)return purchase;
            return null;
        }
        private void NewEquipment()
        {
            _equipmentPurchases=new List<EquipmentPurchase>();
            _equippedPcId=EquipmentCatalog.StarterPc;_equippedCameraId=EquipmentCatalog.NoCamera;
            _equippedMicId=OrderStatus==OrderStatus.Installed?EquipmentCatalog.LegacyMic:EquipmentCatalog.StarterMic;
            _equippedControllerId=EquipmentCatalog.NoController;_pendingEquipmentId=null;_equipmentOrderStatus=OrderStatus.Available;
            CameraEnabled=false;SceneSelection=BroadcastScene.Game;
        }
        private void RestoreEquipment()
        {
            if(Version!=4)return;
            // Do not change the old purchased mic, its historical price or a carton in transit.
            NewEquipment();Version=5;
        }
        private void CopyEquipmentState(CareerProfile candidate)
        {
            candidate._equipmentPurchases=new List<EquipmentPurchase>(_equipmentPurchases.Count);
            foreach(var item in _equipmentPurchases)candidate._equipmentPurchases.Add(item.Copy());
            candidate._equipmentView=null;
        }
        internal bool PurchaseStudioEquipment(string id)
        {
            if(id==EquipmentCatalog.LegacyMic)return Purchase();
            var product=EquipmentCatalog.Get(id);
            if(product==null||!product.IsPurchasable||Balance<product.PriceRubles||
                PendingDeliveryKind!=DeliveryKind.None||IsEquipmentPurchased(id))return false;
            Balance-=product.PriceRubles;
            _equipmentPurchases.Add(new EquipmentPurchase{ProductId=id,PaidRubles=product.PriceRubles});
            _pendingEquipmentId=id;_equipmentOrderStatus=OrderStatus.AtDoor;return true;
        }

        internal bool EquipStudioEquipment(string id)
        {
            var item=EquipmentCatalog.Get(id);
            if(item==null||!IsEquipmentOwned(id))return false;
            switch(item.Category)
            {
                case EquipmentCategory.PC:
                    _equippedPcId=id;
                    // Downgrade of genuinely installed hardware resets an incompatible preset.
                    if(!CanSelectGameQualityHeight(GameQualityHeight))GameQualityHeight=0;
                    break;
                case EquipmentCategory.Camera:_equippedCameraId=id;break;
                case EquipmentCategory.Microphone:_equippedMicId=id;break;
                case EquipmentCategory.Controller:_equippedControllerId=id;break;
                case EquipmentCategory.Monitor:_secondMonitor=id;break;
                default:return false;
            }
            if(!CameraFeed.Available){CameraEnabled=false;SceneSelection=BroadcastScene.Game;}
            return true;
        }
        private bool LegacyMicrophoneInstalled()
        {
            _equipmentView=null;
            return EquipStudioEquipment(EquipmentCatalog.LegacyMic);
        }
        private bool PickUpStudioEquipment()
        {
            if(_equipmentOrderStatus!=OrderStatus.AtDoor||_pendingEquipmentId==null)return false;
            _equipmentOrderStatus=OrderStatus.Carried;return true;
        }
        private bool InstallStudioEquipment()
        {
            if(_equipmentOrderStatus!=OrderStatus.Carried)return false;
            var purchase=FindEquipment(_pendingEquipmentId);
            if(purchase==null||purchase.Installed)return false;
            purchase.Installed=true;_equipmentView=null;
            if(!EquipStudioEquipment(purchase.ProductId))return false;
            _pendingEquipmentId=null;_equipmentOrderStatus=OrderStatus.Available;return true;
        }
        internal bool SetStudioScene(BroadcastScene scene)
        {
            if(!Enum.IsDefined(typeof(BroadcastScene),scene)||scene!=BroadcastScene.Game&&!CameraFeed.Available)return false;
            SceneSelection=scene;
            if(scene!=BroadcastScene.Game)CameraEnabled=true;
            return true;
        }
        internal bool SetStudioCamera(bool enabled)
        {
            if(enabled&&!CameraFeed.Available)return false;
            CameraEnabled=enabled;if(!enabled)SceneSelection=BroadcastScene.Game;
            return true;
        }
        private bool ValidateEquipmentState(out long paid)
        {
            paid=0;
            if(_equipmentPurchases==null||_equipmentPurchases.Count>EquipmentCatalog.Items.Count||
                !Enum.IsDefined(typeof(OrderStatus),_equipmentOrderStatus)||_equipmentOrderStatus==OrderStatus.Installed||
                !Enum.IsDefined(typeof(BroadcastScene),SceneSelection))return false;
            bool pending=_equipmentOrderStatus==OrderStatus.AtDoor||_equipmentOrderStatus==OrderStatus.Carried;
            bool mat=DeskMatOrderStatus==OrderStatus.AtDoor||DeskMatOrderStatus==OrderStatus.Carried;
            bool mic=OrderStatus==OrderStatus.AtDoor||OrderStatus==OrderStatus.Carried;
            if(pending&&(mat||mic))return false;
            int outstanding=0;var distinct=new HashSet<string>();
            foreach(var purchase in _equipmentPurchases)
            {
                var item=purchase==null?null:EquipmentCatalog.Get(purchase.ProductId);
                if(item==null||!item.IsPurchasable||item.Id==EquipmentCatalog.LegacyMic||
                    purchase.PaidRubles<=0||purchase.PaidRubles>StreamRules.WealthLimit||
                    !distinct.Add(item.Id))return false;
                paid+=purchase.PaidRubles;
                if(!purchase.Installed)
                {outstanding++;if(!pending||_pendingEquipmentId!=item.Id)return false;}
            }
            if(pending?outstanding!=1||string.IsNullOrEmpty(_pendingEquipmentId):outstanding!=0||!string.IsNullOrEmpty(_pendingEquipmentId))
                return false;
            foreach(EquipmentCategory kind in new[]{EquipmentCategory.PC,EquipmentCategory.Camera,EquipmentCategory.Microphone,EquipmentCategory.Controller,EquipmentCategory.Monitor})
            {
                string equipped=EquippedEquipmentId(kind);
                var item=EquipmentCatalog.Get(equipped);
                if(item==null||item.Category!=kind||!IsEquipmentOwned(equipped))return false;
            }
            if(CameraEnabled&&!CameraFeed.Available||SceneSelection!=BroadcastScene.Game&&!CameraEnabled)return false;
            return true;
        }
    }
}
