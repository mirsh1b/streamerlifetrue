using System;
using System.IO;
using System.Linq;
using StreamerLifeTrue;

internal static partial class SimulationSmoke
{
    private static void BrowserChecks()
    {
        string directory = Path.Combine(Path.GetTempPath(), "stream-web-" + Guid.NewGuid().ToString("N"));
        var career = new CareerService(new CareerStore(directory));
        var empty = OfflineWebCatalog.Get("start.home", career);
        Check(empty != null && !string.Join(" ", empty.Facts).Contains(StreamRules.Rubles(StreamRules.InitialBalance)),
            "no fake account on browser before new career");
        Check(OfflineWebCatalog.Get("https://example.com", career) == null &&
            OfflineWebCatalog.Get("missing.local", career) == null &&
            OfflineWebCatalog.Search("https://example.com").Count == 0,
            "browser never resolves an external or invented site");
        Check(career.StartNewCareer(false), "new isolated browser profile");
        long revision = career.Profile.Revision;
        string[] routes = { "start.home", "volna.local", "volna.local/channel", "volna.local/updates",
            "lavka.local", "lavka.local/mic", "lavka.local/mats", "lavka.local/order", "spravka.local",
            "spravka.local/sound", "spravka.local/money", "kontur.local" };
        routes = routes.Concat(DeskMatCatalog.Items.Select(mat => "lavka.local/mats/" + mat.Id)).ToArray();
        foreach (string route in routes)
        {
            OfflineWebPage page = OfflineWebCatalog.Get(route, career);
            Check(page != null && page.Route == route && !string.IsNullOrEmpty(page.Title) && page.Facts.Count > 0,
                "real local page " + route);
            Check(page.AppAction == null || new[] { "shop", "studio", "journal", "deskmat" }.Contains(page.AppAction),
                "only existing application actions");
            Check(page.AppAction == "deskmat" ? DeskMatCatalog.Get(page.ProductId)?.IsPurchasable == true &&
                page.Route.EndsWith(page.ProductId) : page.ProductId == null, "product callbacks use exact real SKU only");
            foreach (OfflineWebLink link in page.Links)
                Check(OfflineWebCatalog.Get(link.Route, career) != null && !string.IsNullOrWhiteSpace(link.Label),
                    "all browser links are functional local routes");
        }
        Check(OfflineWebCatalog.Search("МИКРОФОН").Contains("lavka.local/mic") &&
            OfflineWebCatalog.Search("Микрофон").Contains("spravka.local/sound") &&
            OfflineWebCatalog.Search("донаты").Contains("spravka.local/money") &&
            OfflineWebCatalog.Search("где купить микрофоны").Contains("lavka.local/mic") &&
            OfflineWebCatalog.Search("как вывести донаты").Contains("spravka.local/money") &&
            OfflineWebCatalog.Search("как заработать деньги").Contains("spravka.local/money") &&
            OfflineWebCatalog.Search("коврики").Contains("lavka.local/mats") &&
            OfflineWebCatalog.Search("большой коврик Волна").Contains("lavka.local/mats/mat_desk_wave") &&
            OfflineWebCatalog.Search("VOLNA.LOCAL/channel").Single() == "volna.local/channel",
            "Russian and canonical-address search");
        Check(OfflineWebCatalog.Get("lavka.local/mats/mat_starter", career) == null &&
            OfflineWebCatalog.Get("lavka.local/mats/fake_sku", career) == null, "starter and unknown mat have no sale page");
        var history = OfflineWebCatalog.Get("volna.local/channel", career);
        Check(string.Join(" ", history.Facts).Contains("Пока нет записанных эфиров"), "empty history not fabricated");
        var mic = OfflineWebCatalog.Get("lavka.local/mic", career);
        Check(string.Join(" ", mic.Facts).Contains(StreamRules.Rubles(StreamRules.MicrophonePrice)) &&
            string.Join(" ", mic.Facts).Contains(StreamRules.Rubles(StreamRules.InitialBalance)) &&
            string.Join(" ", mic.Facts).Contains(StreamRules.Rubles(172)), "real mic price, available money and fee-aware target");
        var money = OfflineWebCatalog.Get("spravka.local/money", career);
        Check(string.Join(" ", money.Facts).Contains(StreamRules.Rubles(StreamRules.PlatformFee(100))) &&
            string.Join(" ", money.Facts).Contains(StreamRules.Rubles(StreamRules.MinimumWithdrawalRubles)),
            "real payment rules sourced from domain");
        Check(career.Profile.Revision == revision && career.Profile.PendingDonations == 0, "browser reads never save or mutate money");

        Check(career.StartStream(4574), "actual broadcast for live platform page");
        career.Advance(25);
        var live = OfflineWebCatalog.Get("volna.local", career);
        Check(string.Join(" ", live.Facts).Contains("В эфире: " + career.ActiveSession.Viewers) &&
            string.Join(" ", live.Facts).Contains("00:25"), "platform reflects actual live state and time");
        using (var held = new FileStream(Path.Combine(directory, "career.lock"), FileMode.Open,
            FileAccess.ReadWrite, FileShare.None))
        {
            Check(!career.FinishStream() && career.HasPendingSettlement, "freeze results for browser pending status");
            var pending = OfflineWebCatalog.Get("volna.local", career);
            Check(string.Join(" ", pending.Facts).Contains("ожидает повторного сохранения"),
                "browser does not lie about failed save");
            Check(string.Join(" ", OfflineWebCatalog.Get("volna.local/channel", career).Facts)
                .Contains("Пока нет записанных эфиров"), "unsaved result not shown as history");
        }
        Check(career.FinishStream(), "save actual result after lock release");
        var saved = OfflineWebCatalog.Get("volna.local/channel", career);
        var update = OfflineWebCatalog.Get("volna.local/updates", career);
        Check(string.Join(" ", saved.Facts).Contains("№1") && string.Join(" ", saved.Facts).Contains("00:25") &&
            string.Join(" ", saved.Facts).Contains(StreamRules.Rubles(career.Profile.History[0].PayoutRubles)),
            "actual persisted episode, real duration and exact net payment");
        Check(string.Join(" ", update.Facts).Contains(career.Profile.History[0].Summary) &&
            string.Join(" ", update.Facts).Contains("Свободная игра") &&
            !string.Join(" ", update.Facts).Contains("Следующий ранг") &&
            !string.Join(" ", OfflineWebCatalog.Get("spravka.local",career).Facts).Contains("Следующая цель"),
            "news uses actual last result without mandatory career milestones; guide is optional");
        Check(career.Profile.CompletedStreams == 1, "browsing history never settles it again");
    }
}
