namespace StreamerLifeTrue
{
    internal enum EquipmentOfferKind { Available, Owned, Equipped, Delivered, Carried, Busy, Insufficient, Unavailable }
    internal readonly struct DeskEquipmentOffer
    {
        internal readonly EquipmentOfferKind Kind;
        internal readonly string Description,Action;
        private DeskEquipmentOffer(EquipmentOfferKind kind,string description,string action)
        {Kind=kind;Description=description;Action=action;}
        internal bool CanAct=>Kind==EquipmentOfferKind.Available||Kind==EquipmentOfferKind.Owned;
        internal static DeskEquipmentOffer For(CareerProfile p,EquipmentProduct product)
        {
            if(p.EquippedEquipmentId(product.Category)==product.Id)return new DeskEquipmentOffer(EquipmentOfferKind.Equipped,"Это текущая конфигурация студии.","Выбрано");
            if(p.IsEquipmentOwned(product.Id))return new DeskEquipmentOffer(EquipmentOfferKind.Owned,"Уже принадлежит тебе. Смена устройства бесплатна.","Выбрать");
            if(p.PendingEquipmentId==product.Id){
                if(p.ActiveDeliveryStatus==OrderStatus.Carried)return new DeskEquipmentOffer(EquipmentOfferKind.Carried,"Коробка у тебя. Подойди к рабочему столу.","Нужно установить");
                return new DeskEquipmentOffer(EquipmentOfferKind.Delivered,"Оплачено. Забери доставку у входной двери.","Доставлено");
            }
            if(!product.IsPurchasable)return new DeskEquipmentOffer(EquipmentOfferKind.Unavailable,"Эта позиция не продаётся.","Не продаётся");
            if(p.PendingDeliveryKind!=DeliveryKind.None)return new DeskEquipmentOffer(EquipmentOfferKind.Busy,"Сначала принеси и установи предыдущую доставку.","Другая доставка");
            if(p.Balance<product.PriceRubles)return new DeskEquipmentOffer(EquipmentOfferKind.Insufficient,"До покупки не хватает "+StreamRules.Rubles(product.PriceRubles-p.Balance)+".","Недостаточно средств");
            return new DeskEquipmentOffer(EquipmentOfferKind.Available,"В наличии. Доставка в квартиру входит в цену.","Заказать");
        }
    }
}
