namespace StreamerLifeTrue
{
    internal enum DeskMatOfferKind { Available, Owned, Equipped, Delivered, Carried, OtherDelivery, Insufficient }

    // Shared presentational projection of authoritative ownership, wallet and the single physical
    // parcel. Both the preview call-to-action and confirmation gate read the exact same state.
    internal readonly struct DeskMatOffer
    {
        internal readonly DeskMatOfferKind Kind;
        internal readonly string Description,Action;
        internal bool CanAct=>Kind==DeskMatOfferKind.Available||Kind==DeskMatOfferKind.Owned;
        private DeskMatOffer(DeskMatOfferKind kind,string description,string action)
        {Kind=kind;Description=description;Action=action;}
        internal static DeskMatOffer For(CareerProfile p,DeskMatProduct item)
        {
            if(p.EquippedDeskMatId==item.Id)return new DeskMatOffer(DeskMatOfferKind.Equipped,"Коврик уже лежит на твоём столе.","Установлен");
            if(p.IsDeskMatOwned(item.Id))return new DeskMatOffer(DeskMatOfferKind.Owned,"Уже куплен. Можно расстелить снова бесплатно.","Постелить");
            if(p.PendingDeskMatId==item.Id){
                if(p.ActiveDeliveryStatus==OrderStatus.Carried)return new DeskMatOffer(DeskMatOfferKind.Carried,"Коробка у тебя. Подойди к рабочему столу.","Нужно установить");
                return new DeskMatOffer(DeskMatOfferKind.Delivered,"Заказ оплачен. Забери коробку у входной двери.","Доставлен");
            }
            if(p.PendingDeliveryKind!=DeliveryKind.None)return new DeskMatOffer(DeskMatOfferKind.OtherDelivery,"Сначала заверши предыдущую доставку: у квартиры одна входящая коробка.","Идёт другая доставка");
            if(p.Balance<item.PriceRubles)return new DeskMatOffer(DeskMatOfferKind.Insufficient,"В кошельке не хватает "+StreamRules.Rubles(item.PriceRubles-p.Balance)+".","Не хватает средств");
            return new DeskMatOffer(DeskMatOfferKind.Available,"Фактура и размер совпадают с предметом в квартире. Доставка включена.","Заказать");
        }
    }
}
