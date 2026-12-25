using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    private static void CheckService()
    {
        string directory = Path.Combine(Path.GetTempPath(), "streamer-pure-tests-" + Guid.NewGuid().ToString("N"));
        var store = new CareerStore(directory);
        var service = new CareerService(store);
        Check(service.LoadStatus == CareerLoadStatus.Missing && !service.HasSave, "missing profile");
        Check(service.StartNewCareer(false), "new profile without overwrite approval");
        Check(ReferenceEquals(service.Profile.History, service.Profile.History), "history view reused rather than allocated each frame");
        using (var held = new FileStream(Path.Combine(directory, "career.lock"), FileMode.Open,
            FileAccess.ReadWrite, FileShare.None))
        {
            long before = service.Profile.Revision;
            Check(!service.SetWallPaint(1) && service.Profile.Revision == before && service.Profile.WallPaintIndex == 0,
                "failed lock acquisition leaves in-memory profile unchanged");
        }
        Check(service.SetWallPaint(1), "retry after lock released succeeds");
        Check(service.SetWallPaint(0), "restore original finish");
        Check(service.HasSave && service.Profile.Balance == StreamRules.InitialBalance, "new career saved");
        Check(!service.StartNewCareer(false), "reject unconfirmed overwrite");
        Check(!service.PurchaseMicrophone(), "starter budget below price");
        Check(!service.WithdrawDonations(), "withdraw minimum enforced");
        Check(service.MarkSatAtDesk(), "tutorial persisted");
        Check(service.Profile.WallPaintIndex == 0 && service.Profile.DeskFinishIndex == 0 &&
            service.Profile.FloorFinishIndex == 0 && service.Profile.CeilingPaintIndex == 0 && service.Profile.CurtainFinishIndex == 0,
            "original five-material appearance defaults");
        long paintCash = service.Profile.Balance;
        Check(service.SetInteriorPaint(5, 5, 5, 5, 5), "five matte dark finishes can be applied atomically");
        long paintRevision = service.Profile.Revision;
        Check(service.Profile.Balance == paintCash && service.Profile.WallPaintIndex == 5 && service.Profile.DeskFinishIndex == 5 &&
            service.Profile.FloorFinishIndex == 5 && service.Profile.CeilingPaintIndex == 5 && service.Profile.CurtainFinishIndex == 5,
            "free visual customization changes no economy");
        Check(!service.SetInteriorPaint(2, 0, 6, 1) && !service.SetInteriorPaint(2, 0, 1, -1) &&
            !service.SetInteriorPaint(2, 0, 1, 3, 6) &&
            service.Profile.Revision == paintRevision && service.Profile.WallPaintIndex == 5 && service.Profile.DeskFinishIndex == 5 &&
            service.Profile.FloorFinishIndex == 5 && service.Profile.CeilingPaintIndex == 5 && service.Profile.CurtainFinishIndex == 5,
            "invalid floor/ceiling/curtain prevents any partial update");
        Check(service.SetInteriorPaint(5, 5, 5, 5) && service.Profile.CurtainFinishIndex == 5 &&
            service.Profile.Revision == paintRevision, "legacy four-selection preserves curtain and idempotence");
        var paintReload = new CareerService(store);
        Check(paintReload.Profile.WallPaintIndex == 5 && paintReload.Profile.DeskFinishIndex == 5 &&
            paintReload.Profile.FloorFinishIndex == 5 && paintReload.Profile.CeilingPaintIndex == 5 && paintReload.Profile.CurtainFinishIndex == 5,
            "dark five-material combination reloads");
        Check(service.SetWallPaint(1) && service.Profile.DeskFinishIndex == 5 &&
            service.SetDeskFinish(4) && service.Profile.WallPaintIndex == 1 &&
            service.Profile.FloorFinishIndex == 5 && service.Profile.CeilingPaintIndex == 5 && service.Profile.CurtainFinishIndex == 5,
            "legacy controls preserve newer surfaces");
        Check(service.SetFloorFinish(2) && service.SetCeilingPaint(3) && service.Profile.FloorFinishIndex == 2 &&
            service.Profile.CeilingPaintIndex == 3 && service.Profile.WallPaintIndex == 1 && service.Profile.DeskFinishIndex == 4,
            "new individual controls preserve all other surfaces");
        Check(service.SetCurtainFinish(3) && service.Profile.CurtainFinishIndex == 3 && service.Profile.FloorFinishIndex == 2 &&
            service.Profile.CeilingPaintIndex == 3 && service.Profile.WallPaintIndex == 1 && service.Profile.DeskFinishIndex == 4,
            "closed curtain color is its own independent choice");
        Check(service.StartStream(19) && service.IsBroadcastLive, "first stream begins, actual microphone live pose");
        Check(!service.SetInteriorPaint(0,0), "interior changes cannot interrupt a live stream");
        var session = service.ActiveSession;
        service.Advance(12.0);
        Check(!service.Sort((ParcelShape)42), "invalid lane rejected");
        service.Advance(0);
        Check(session.ElapsedSeconds == 12, "no advance during paused time");
        Check(service.FinishStream() && !service.IsBroadcastLive, "explicit early finish clears actual broadcast state");
        Check(service.Profile.History[0].PayoutRubles == 0 && service.Profile.History[0].NewSubscribers == 0, "early finish no phantom income");
        Check(!service.FinishStream() && service.Profile.CompletedStreams == 1, "duplicate finish blocked");
        Check(service.StartStream(), "new stream");
        Check(!service.RecordFpsShot(false, true), "kill without hit rejected");
        Check(!service.RecordFpsRound(true, 0), "instant round credit exploit rejected");
        Check(service.RecordFpsShot(true, true), "legitimate first shot");
        Check(!service.RecordFpsShot(true, true), "same-tick duplicate shot rejected");
        int seed = service.ActiveSession.Seed;
        service.Advance(70);
        Check(service.RecordFpsRound(true, 0), "valid round after time and kill");
        Check(service.ArenaCredits == 100 && service.Profile.ArenaCredits == 0, "live arena wallet is transactional");
        Check(!service.RecordFpsRound(true, 0), "duplicate round not credited");
        Check(service.PurchaseArenaUpgrade(ArenaUpgrade.Scanner) && service.ArenaCredits == 10, "live upgrade on earned credits");
        var crash = new CareerService(store);
        Check(crash.Profile.ArenaCredits == 0 && crash.Profile.ArenaLevel(ArenaUpgrade.Scanner) == 0,
            "unfinished stream and arena changes discarded together");
        Check(crash.Profile.CompletedStreams == 1 && crash.ActiveSession == null, "crash discards unfinished stream");
        Check(crash.StartStream() && crash.ActiveSession.Seed == seed, "restart same unfinished seed; cannot reroll");
        Check(crash.SetMicGain(0.55), "valid gain");
        Check(!crash.SetMicGain(double.NaN), "invalid gain");
        for (int step = 0; step < 1500 && crash.ActiveSession != null; step++)
        {
            crash.Advance(0.1);
            var active = crash.ActiveSession;
            if (active == null) break;
            if (step % 5 == 0) crash.RecordFpsShot(true, step % 15 == 0, step % 25 == 0);
            if ((step + 1) % 350 == 0) crash.RecordFpsRound(true, 0);
            if (active.ActiveQuestion != null) crash.AnswerQuestion();
        }
        Check(crash.ActiveSession == null && crash.Profile.CompletedStreams == 2, "auto finish actual stream");
        Check(!service.FinishStream(), "stale service cannot overwrite another valid settlement");
        var applied = new CareerService(store);
        Check(applied.Profile.CompletedStreams == 2 && applied.Profile.HasSatAtDesk && applied.Profile.Evening,
            "reload actual first evening without interactive desk lamp");
        Check(applied.Profile.WallPaintIndex == 1 && applied.Profile.DeskFinishIndex == 4 &&
            applied.Profile.FloorFinishIndex == 2 && applied.Profile.CeilingPaintIndex == 3 && applied.Profile.CurtainFinishIndex == 3,
            "custom interior survives actual completed streams and reload");
        Check(applied.Profile.ArenaCredits == 400 && applied.Profile.ArenaWins == 4, "four earned round credits preserved");
        Check(!applied.EquipArenaFinish(2), "locked cosmetic cannot equip");
        long cashBeforeFinish = applied.Profile.Balance;
        Check(applied.EquipArenaFinish(1) && applied.Profile.ArenaFinish == 1 &&
            applied.Profile.ArenaCredits == 400 && applied.Profile.Balance == cashBeforeFinish,
            "earned cosmetic is free and does not change either currency");
        long cashBeforeUpgrade = applied.Profile.Balance;
        Check(applied.PurchaseArenaUpgrade(ArenaUpgrade.Scanner) && applied.Profile.ArenaCredits == 310,
            "authoritative upgrade cost, no arena-credit inflation");
        Check(applied.Profile.ArenaLevel(ArenaUpgrade.Scanner) == 1 && applied.Profile.Balance == cashBeforeUpgrade,
            "arena purchase does not debit rubles");
        var arenaReload = new CareerService(store);
        Check(arenaReload.Profile.ArenaLevel(ArenaUpgrade.Scanner) == 1 && arenaReload.Profile.ArenaCredits == 310 && arenaReload.Profile.ArenaFinish == 1,
            "arena upgrade persists");
        Check(applied.Profile.History[0].PayoutRubles == applied.Profile.PendingDonations &&
            applied.Profile.History[0].Id == 2, "wallet one settlement not double paid");

        // A separate isolated checkout uses legitimate simulated streams to reach the purchase.
        int played = 0;
        while (played < 250 && applied.Profile.Balance + applied.Profile.PendingDonations -
            StreamRules.WithdrawalFee(applied.Profile.PendingDonations) < StreamRules.MicrophonePrice)
        {
            played++;
            Check(applied.StartStream(19000 + played), "start another career stream");
            applied.SetMicGain(0.55);
            for (int step = 0; step < 1500 && applied.ActiveSession != null; step++)
            {
                applied.Advance(0.1);
                var active = applied.ActiveSession;
                if (active == null) break;
                if (step % 5 == 0) applied.RecordFpsShot(true, step % 15 == 0, step % 25 == 0);
                if ((step + 1) % 350 == 0) applied.RecordFpsRound(true, 0);
                if (active.ActiveQuestion != null) applied.AnswerQuestion();
            }
            Check(applied.ActiveSession == null, "full stream commits");
        }
        Check(applied.WithdrawDonations(), "withdraw genuine accrued wallet");
        Check(applied.Profile.PendingDonations == 0, "wallet decremented");
        Check(!applied.WithdrawDonations(), "repeat transfer rejected");
        long cash = applied.Profile.Balance;
        Check(applied.PurchaseMicrophone(), "microphone bought with existing funds");
        Check(applied.Profile.Balance == cash - StreamRules.MicrophonePrice &&
            applied.Profile.MicrophonePaidRubles == StreamRules.MicrophonePrice, "actual historical purchase price debited and recorded once");
        Check(!applied.PurchaseMicrophone(), "duplicate purchase rejected");
        var delivery = new CareerService(store);
        Check(delivery.Profile.OrderStatus == OrderStatus.AtDoor, "one box survives save/reload");
        string historicalDir = Path.Combine(Path.GetTempPath(), "stream-historical-price-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(historicalDir);
        var historicalStore = new CareerStore(historicalDir);
        var paidEnvelope = JsonNode.Parse(File.ReadAllText(store.SavePath)).AsObject();
        var paidBody = JsonNode.Parse(paidEnvelope["Data"].GetValue<string>()).AsObject();
        // Isolated fixture: actual earlier sale at 1,899 rather than today\u0027s 1,999 price.
        paidBody["MicrophonePaidRubles"] = 1899;
        paidBody["Balance"] = delivery.Profile.Balance + (StreamRules.MicrophonePrice - 1899);
        string paidData = paidBody.ToJsonString();
        paidEnvelope["Data"] = paidData;
        paidEnvelope["Checksum"] = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(paidData)));
        File.WriteAllText(historicalStore.SavePath, paidEnvelope.ToJsonString());
        var historical = new CareerService(historicalStore);
        Check(historical.HasSave && historical.Profile.MicrophonePaidRubles == 1899 &&
            string.Join(" ", OfflineWebCatalog.Get("lavka.local/order", historical).Facts).Contains(StreamRules.Rubles(1899)),
            "recorded historical purchase price survives a market price change and is shown accurately");
        Check(string.Join(" ", OfflineWebCatalog.Get("lavka.local/order", delivery).Facts).Contains("коробка у входной двери"), "browser actual delivered state");
        Check(delivery.PickUpMicrophone(), "pickup works");
        var carried = new CareerService(store);
        Check(carried.Profile.OrderStatus == OrderStatus.Carried, "carried save persists");
        Check(string.Join(" ", OfflineWebCatalog.Get("lavka.local/order", carried).Facts).Contains("Коробка в руках"), "browser actual carried state");
        Check(carried.InstallMicrophone(), "installation works");
        var installed = new CareerService(store);
        Check(installed.Profile.OrderStatus == OrderStatus.Installed && installed.Profile.UpgradedMicrophone, "new microphone persists");
        Check(string.Join(" ", OfflineWebCatalog.Get("lavka.local/order", installed).Facts).Contains("Микрофон установлен"), "browser actual installation state");
        Check(!installed.InstallMicrophone(), "repeat installation rejected");
        Check(installed.StartStream(2237), "new microphone stream");
        installed.Advance(35);
        Check(installed.FinishStream() && !installed.Profile.GoalComplete, "early finish does not fake full upgraded stream objective");
        Check(installed.StartStream(2238), "complete upgraded microphone stream");
        installed.Advance(150);
        Check(installed.ActiveSession == null && installed.Profile.GoalComplete, "full new microphone stream objective");
        Check(installed.Profile.History.Count <= BroadcastRules.HistoryLimit, "journal bounded");
        Check(installed.ArenaCredits >= 310 && installed.Profile.ArenaLevel(ArenaUpgrade.Scanner) == 1,
            "career and arena state persist together");
        Check(StreamRules.EvaluateMic(0.39, false) != MicQuality.Normal && StreamRules.EvaluateMic(0.39, true)==MicQuality.Normal, "upgrade modifies sound range");
        File.WriteAllText(store.SavePath, "corruption");
        var recovered = new CareerService(store);
        Check(recovered.LoadStatus == CareerLoadStatus.Recovered && recovered.HasSave, "checksum/corruption backup recovery");
        int finish = (recovered.Profile.WallPaintIndex+1)%InteriorRules.FinishCount;
        Check(recovered.SetWallPaint(finish), "can save recovered data");
        var repaired = new CareerService(store);
        Check(repaired.LoadStatus == CareerLoadStatus.Loaded && repaired.Profile.WallPaintIndex == finish, "repaired primary valid");
        File.WriteAllText(store.SavePath, "broken");
        File.WriteAllText(store.BackupPath, "broken too");
        var invalid = new CareerService(store);
        Check(invalid.LoadStatus == CareerLoadStatus.Invalid && !invalid.HasSave, "two corrupt saves not missing");
        Check(!invalid.StartNewCareer(false), "do not erase corruption without confirmation");
        Check(invalid.StartNewCareer(true), "confirmed new save");
        Check(new CareerService(store).Profile.CompletedStreams == 0 && new CareerService(store).Profile.ArenaCredits == 0 && new CareerService(store).Profile.ArenaFinish == 0 && new CareerService(store).Profile.WallPaintIndex == 0 && new CareerService(store).Profile.DeskFinishIndex == 0 &&
            new CareerService(store).Profile.FloorFinishIndex == 0 && new CareerService(store).Profile.CeilingPaintIndex == 0 &&
            new CareerService(store).Profile.CurtainFinishIndex == 0,
            "new career resets prior arena and streaming progress");
        Console.WriteLine($"Actual legacy-free service workflow: {played} additional streams before purchase; all test files isolated in temporary folder.");
    }


    private static void FailedSettlementRetry()
    {
        string directory = Path.Combine(Path.GetTempPath(), "stream-retry-" + Guid.NewGuid().ToString("N"));
        var store = new CareerStore(directory);
        var career = new CareerService(store);
        Check(career.StartNewCareer(false) && career.StartStream(7), "new isolated retry profile");
        var active = career.ActiveSession;
        using (var held = new FileStream(Path.Combine(directory, "career.lock"), FileMode.Open,
            FileAccess.ReadWrite, FileShare.None))
        {
            career.Advance(150);
            Check(career.HasPendingSettlement && !career.IsBroadcastLive && career.ActiveSession == active && active.IsComplete,
                "failed automatic result is frozen for explicit retry");
            Check(career.Profile.CompletedStreams == 0 && career.Profile.PendingDonations == 0,
                "failed result has no premature money or history");
            string failure = career.LastError;
            Check(!career.AnswerQuestion() && !career.SetMicGain(0.55) && career.LastError == failure,
                "frozen session cannot mutate or override save failure");
            career.Advance(99999);
            Check(active.ElapsedSeconds == 150 && career.HasPendingSettlement,
                "no hidden ticking or repeat automatic write after completion");
        }
        Check(career.FinishStream() && !career.HasPendingSettlement && career.ActiveSession == null,
            "explicit retry commits the frozen result");
        Check(!career.FinishStream() && new CareerService(store).Profile.CompletedStreams == 1,
            "retry commits exactly once across reload");
    }


    private static void CompatibilityAndIntegrity()
    {
        string path = Path.Combine(Path.GetTempPath(), "streamer-compat-" + Guid.NewGuid().ToString("N"));
        var store = new CareerStore(path);
        var service = new CareerService(store);
        Check(service.StartNewCareer(false), "fixture generated by current serializer");
        var envelope = JsonNode.Parse(File.ReadAllText(store.SavePath)).AsObject();
        var body = JsonNode.Parse(envelope["Data"].GetValue<string>()).AsObject();
        body.Remove("ArenaWallet");
        body.Remove("InitialSavingsRubles");
        body.Remove("MicrophonePaidRubles");
        body.Remove("LifetimeFollows");
        body.Remove("LifetimeUnfollows");
        body.Remove("WallPaintIndex");
        body.Remove("DeskFinishIndex");
        body.Remove("FloorFinishIndex");
        body.Remove("CeilingPaintIndex");
        body.Remove("CurtainFinishIndex");
        body.Remove("DeskMatPurchases");
        body.Remove("EquippedDeskMatId");
        body.Remove("PendingDeskMatId");
        body.Remove("DeskMatOrderStatus");
        body["LampOn"] = true; // legacy desk lamp no longer exposed
        body["CurtainsClosed"] = true; // optional prototype field now intentionally ignored
        string previousBody = body.ToJsonString();
        envelope["Data"] = previousBody;
        envelope["Checksum"] = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(previousBody)));
        File.WriteAllText(store.SavePath, envelope.ToJsonString());
        var previous = new CareerService(store);
        Check(previous.LoadStatus == CareerLoadStatus.Loaded && previous.Profile.ArenaCredits == 0 &&
            previous.Profile.ArenaFinish == 0 && previous.Profile.WallPaintIndex == 0 && previous.Profile.DeskFinishIndex == 0 &&
            previous.Profile.FloorFinishIndex == 0 && previous.Profile.CeilingPaintIndex == 0 && previous.Profile.CurtainFinishIndex == 0 &&
            previous.Profile.InitialSavingsRubles == StreamRules.LegacyV1InitialBalance &&
            previous.Profile.EquippedDeskMatId == DeskMatCatalog.StarterId && previous.Profile.OwnedDeskMatIds.Count == 1, "legacy optional-field migration and removed field tolerance");
        Check(previous.MarkSatAtDesk(), "migration saved in current schema");
        envelope = JsonNode.Parse(File.ReadAllText(store.SavePath)).AsObject();
        body = JsonNode.Parse(envelope["Data"].GetValue<string>()).AsObject();
        body["Balance"] = 9999;
        envelope["Data"] = body.ToJsonString(); // valid JSON but checksum deliberately not updated
        File.WriteAllText(store.SavePath, envelope.ToJsonString());
        Check(new CareerService(store).LoadStatus == CareerLoadStatus.Recovered,
            "syntactically valid but altered payload fails checksum and recovers backup");
    }

}
