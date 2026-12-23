using System;
using System.IO;
using System.Linq;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    private static void DeskMatDeliveryChecks()
    {
        string directory = Path.Combine(Path.GetTempPath(), "stream-mat-order-" + Guid.NewGuid().ToString("N"));
        var store = new CareerStore(directory);
        var c = new CareerService(store);
        Check(c.StartNewCareer(false), "new isolated mat career");
        Check(DeskMatCatalog.Items.Count == 8 && DeskMatCatalog.Items.Select(x=>x.Id).Distinct().Count() == 8 &&
            DeskMatCatalog.Items.Count(x=>x.Size==DeskMatSize.Small)==4 &&
            DeskMatCatalog.Items.Count(x=>x.Size==DeskMatSize.Large)==4,
            "eight actual stable products, four designs per size");
        Check(c.Profile.OwnedDeskMatIds.Count == 1 && c.Profile.IsDeskMatOwned(DeskMatCatalog.StarterId) &&
            c.Profile.EquippedDeskMatId == DeskMatCatalog.StarterId && c.Profile.PendingDeliveryKind == DeliveryKind.None,
            "real starter mat pre-owned and no fabricated box");
        Check(!c.PurchaseDeskMat(DeskMatCatalog.StarterId) && !c.PurchaseDeskMat("fake_mat") &&
            c.Profile.Balance == StreamRules.InitialBalance, "no purchase of starter/unknown products");
        var small = DeskMatCatalog.Get("mat_small_ink");
        var large = DeskMatCatalog.Get("mat_desk_ink");
        var detail = OfflineWebCatalog.Get("lavka.local/mats/" + small.Id, c);
        Check(detail.AppAction == "deskmat" && detail.ProductId == small.Id && string.Join(" ",detail.Facts).Contains(StreamRules.Rubles(small.PriceRubles)),
            "actual product browser price and exact SKU app action before purchase");
        Check(c.PurchaseDeskMat(small.Id), "purchased real small mat");
        int cash = StreamRules.InitialBalance - small.PriceRubles;
        Check(c.Profile.Balance == cash && c.Profile.PendingDeliveryKind == DeliveryKind.DeskMat &&
            c.Profile.ActiveDeliveryStatus == OrderStatus.AtDoor && c.Profile.DeliveryProductId == small.Id &&
            c.Profile.PendingDeskMatId == small.Id && c.Profile.OrderStatus == OrderStatus.Available,
            "one paid typed mat box, independent microphone status");
        Check(c.Profile.DeskMatPaidRubles(small.Id) == small.PriceRubles && !c.Profile.IsDeskMatOwned(small.Id) &&
            !c.EquipDeskMat(small.Id), "pending paid mat cannot be equipped before install");
        Check(!c.PurchaseDeskMat(large.Id) && !c.PurchaseMicrophone() && !c.PurchaseDeskMat(small.Id) &&
            c.Profile.Balance == cash, "one parcel pipeline and no duplicate debit");
        var delivery = new CareerService(store);
        Check(delivery.Profile.PendingDeliveryKind == DeliveryKind.DeskMat &&
            string.Join(" ", OfflineWebCatalog.Get("lavka.local/order",delivery).Facts).Contains(small.Name) &&
            string.Join(" ", OfflineWebCatalog.Get("lavka.local/order",delivery).Facts).Contains(StreamRules.Rubles(small.PriceRubles)),
            "reload paid box and actual browser purchase name/price");
        Check(!delivery.PickUpMicrophone() && delivery.PickUpDelivery(), "generic pickup, mic wrapper cannot grab mat");
        var carried = new CareerService(store);
        Check(carried.Profile.ActiveDeliveryStatus == OrderStatus.Carried &&
            !carried.InstallMicrophone() && carried.InstallDelivery(), "generic install mat after actual carried reload");
        var installed = new CareerService(store);
        Check(installed.Profile.OwnedDeskMatIds.Count == 2 && installed.Profile.IsDeskMatOwned(small.Id) &&
            installed.Profile.EquippedDeskMatId == small.Id && installed.Profile.PendingDeliveryKind == DeliveryKind.None &&
            installed.Profile.ActiveDeliveryStatus == OrderStatus.Available && installed.Profile.PendingDeskMatId == null &&
            installed.Profile.Balance == cash, "mat installed/equipped once, pending box disappears, no extra charge");
        Check(!installed.InstallDelivery() && !installed.PurchaseDeskMat(small.Id), "duplicate install and order refused");
        Check(string.Join(" ", OfflineWebCatalog.Get("lavka.local/mats/" + small.Id, installed).Facts).Contains("Сейчас на столе"),
            "SKU browser page reflects installed owned product");
        Check(installed.EquipDeskMat(DeskMatCatalog.StarterId) && installed.Profile.Balance == cash &&
            installed.Profile.EquippedDeskMatId == DeskMatCatalog.StarterId, "owned starter selectable free");
        Check(installed.PurchaseDeskMat(large.Id) && installed.PickUpDelivery() && installed.InstallDelivery(),
            "actual second large item follows same pipeline");
        cash -= large.PriceRubles;
        Check(installed.Profile.Balance == cash && installed.Profile.OwnedDeskMatIds.Count == 3 &&
            installed.Profile.EquippedDeskMatId == large.Id, "two distinct purchases retained");
        Check(!installed.PurchaseDeskMat("mat_desk_amber") && installed.Profile.Balance == cash,
            "unaffordable design has no debit");
        Check(installed.EquipDeskMat(small.Id), "switch back to purchased small item with no spend");
        var last = new CareerService(store);
        Check(last.Profile.EquippedDeskMatId == small.Id && last.Profile.OwnedDeskMatIds.Contains(large.Id) &&
            last.Profile.DeskMatPaidRubles(large.Id) == large.PriceRubles && last.Profile.Balance == cash,
            "owned inventory, selected item and historical ledger persist");
        Check(string.Join(" ", OfflineWebCatalog.Get("lavka.local/mats",last).Facts).Contains(small.Name) &&
            string.Join(" ", OfflineWebCatalog.Get("lavka.local/mats",last).Facts).Contains("на столе"),
            "actual browser catalog equipment state");
        Check(last.StartNewCareer(true) && last.Profile.OwnedDeskMatIds.Count == 1 &&
            last.Profile.EquippedDeskMatId == DeskMatCatalog.StarterId && last.Profile.Balance == StreamRules.InitialBalance,
            "confirmed new career resets mat inventory to starter");
    }

    private static void VerifiedPurchaseFixture()
    {
        // QA-only seed pair found using actual simulated tips; never expose or use this as a normal game seed.
        string directory = Path.Combine(Path.GetTempPath(), "stream-known-qa-purchase-" + Guid.NewGuid().ToString("N"));
        var store = new CareerStore(directory);
        var c = new CareerService(store);
        Check(c.StartNewCareer(false) && c.MarkSatAtDesk(), "fresh seed fixture");
        foreach (int seed in new[] {403, 5001}) PlayQaSeed(c, seed);
        Check(c.Profile.PendingDonations == 176 && c.Profile.TotalGrossDonations == 200 &&
            c.Profile.Balance == 1850 && c.WithdrawDonations() && c.Profile.Balance == 2003,
            "known legitimate fixture earns enough for real mic purchase");
        Check(c.PurchaseMicrophone() && c.Profile.Balance == 4 && c.Profile.PendingDeliveryKind == DeliveryKind.Microphone,
            "real mic order with QA seed pair");
        Check(!c.PurchaseDeskMat("mat_small_ink") && c.LastError.Contains("текущую доставку"),
            "mic pending prevents another delivery before checking price");
        Check(c.PickUpDelivery() && c.InstallDelivery() && c.Profile.OrderStatus == OrderStatus.Installed &&
            c.Profile.PendingDeliveryKind == DeliveryKind.None && c.Profile.EquippedDeskMatId == DeskMatCatalog.StarterId,
            "generic mic pipeline does not affect starter mat");
    }
    private static void VerifiedDualPurchaseFixture()
    {
        string directory = Path.Combine(Path.GetTempPath(), "stream-dual-purchase-" + Guid.NewGuid().ToString("N"));
        var store = new CareerStore(directory);
        var c = new CareerService(store);
        Check(c.StartNewCareer(false) && c.MarkSatAtDesk(), "fresh dual-order QA only fixture");
        foreach (int seed in new[] {403, 7674, 10498, 15007}) PlayQaSeed(c, seed);
        Check(c.Profile.TotalGrossDonations == 680 && c.Profile.TotalPlatformFees == 82 &&
            c.Profile.PendingDonations == 598 && c.WithdrawDonations() && c.Profile.Balance == 2417,
            "actual enough funds for both products with paid fees");
        Check(c.PurchaseMicrophone() && c.Profile.Balance == 418 && c.Profile.PendingDeliveryKind == DeliveryKind.Microphone,
            "paid mic leaves enough for real mat");
        Check(!c.PurchaseDeskMat("mat_small_ink") && c.LastError.Contains("текущую доставку") && c.Profile.Balance == 418,
            "second order explicitly blocked even with sufficient cash");
        Check(c.PickUpDelivery() && c.InstallDelivery() && c.PurchaseDeskMat("mat_small_ink") &&
            c.Profile.Balance == 19 && c.Profile.PendingDeliveryKind == DeliveryKind.DeskMat,
            "existing delivery complete allows next real paid order");
        Check(c.PickUpDelivery() && c.InstallDelivery(), "physically complete following mat");
        var saved = new CareerService(store);
        Check(saved.Profile.OrderStatus == OrderStatus.Installed && saved.Profile.EquippedDeskMatId == "mat_small_ink" &&
            saved.Profile.PendingDeliveryKind == DeliveryKind.None && saved.Profile.Balance == 19,
            "both actual goods and exact debits survive reload");
    }

    private static void PlayQaSeed(CareerService c, int seed)
    {
        Check(c.StartStream(seed) && c.SetMicGain(.55), "QA stream real methods");
        for (int step=0; step<1500 && c.ActiveSession != null; step++)
        {
            c.Advance(.1); var s = c.ActiveSession;
            if (s == null) break;
            if (step%5 == 0) c.RecordFpsShot(true,step%15==0,step%25==0);
            if ((step+1)%350==0) c.RecordFpsRound(true,0);
            if (s.ActiveQuestion != null) c.AnswerQuestion();
        }
        Check(c.ActiveSession == null, "QA full stream actually settled");
    }

}
