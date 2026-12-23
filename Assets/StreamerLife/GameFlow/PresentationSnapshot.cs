using System;

namespace StreamerLifeTrue
{
    // CareerService publishes a new committed Profile reference after Save (Revision increments).
    // Live/frozen session is a separate edge, not itself a persisted appearance revision.
    internal readonly struct PresentationSnapshot
    {
        public readonly bool Evening,Installed,Live;
        public readonly int Wall,Desk,Floor,Ceiling,Curtain;
        public readonly string MatSku,ParcelSku,Goal;
        public readonly ParcelPlace Place;

        public PresentationSnapshot(CareerProfile p,bool live)
        {
            Evening=p.Evening;Installed=p.UpgradedMicrophone;Live=live;
            Wall=p.WallPaintIndex;Desk=p.DeskFinishIndex;Floor=p.FloorFinishIndex;
            Ceiling=p.CeilingPaintIndex;Curtain=p.CurtainFinishIndex;MatSku=p.EquippedDeskMatId;
            var kind=p.PendingDeliveryKind;
            var status=p.ActiveDeliveryStatus;
            ParcelSku=kind!=DeliveryKind.None?p.DeliveryProductId:null;
            Place=string.IsNullOrEmpty(ParcelSku)?ParcelPlace.Hidden:
                status==OrderStatus.AtDoor?ParcelPlace.Door:status==OrderStatus.Carried?ParcelPlace.Hands:ParcelPlace.Hidden;
            Goal=Place==ParcelPlace.Hands?(kind==DeliveryKind.DeskMat?"Коврик в руках  ·  Отнеси его к столу":"Микрофон в руках  ·  Отнеси его к столу"):
                !p.HasSatAtDesk?"Подойди к столу":Place==ParcelPlace.Door?
                    (kind==DeliveryKind.DeskMat?"Доставка коврика  ·  Посылка у входа":"Доставка микрофона  ·  Посылка у входа"):null;
        }
    }

    internal sealed class PresentationRevision
    {
        CareerProfile prior;
        long revision=-1;
        bool live;
        public int Version { get; private set; }
        public bool Needs(CareerProfile p,bool actualLive,bool missingParcel=false)
            => p!=null&&(missingParcel||!ReferenceEquals(prior,p)||revision!=p.Revision||live!=actualLive);
        // Commit only after scene apply succeeds; failed visual resources cannot silently become cached.
        public void Applied(CareerProfile p,bool actualLive)
        {prior=p;revision=p.Revision;live=actualLive;unchecked{Version++;}}
    }
}
