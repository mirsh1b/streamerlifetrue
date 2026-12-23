using System;
using System.Collections.Generic;
using System.Globalization;

namespace StreamerLifeTrue
{
    // One room, one save, an explicitly fictional offline browser.
    // These are view data only: reading/searching a page can never mutate the wallet or a career.
    public sealed class OfflineWebLink
    {
        internal OfflineWebLink(string label, string route) { Label = label; Route = route; }
        public string Label { get; }
        public string Route { get; }
    }

    public sealed class OfflineWebPage
    {
        internal OfflineWebPage(string route, string site, string title, string eyebrow, string lead,
            List<string> facts, OfflineWebLink[] links, string appAction = null, string actionLabel = null, string productId = null)
        {
            Route = route; Site = site; Title = title; Eyebrow = eyebrow; Lead = lead;
            Facts = facts.AsReadOnly(); Links = Array.AsReadOnly(links);
            AppAction = appAction; ActionLabel = actionLabel; ProductId = productId;
        }
        public string Route { get; }
        public string Site { get; }
        public string Title { get; }
        public string Eyebrow { get; }
        public string Lead { get; }
        public IReadOnlyList<string> Facts { get; }
        public IReadOnlyList<OfflineWebLink> Links { get; }
        public string AppAction { get; }
        public string ActionLabel { get; }
        public string ProductId { get; }
    }

    public static partial class OfflineWebCatalog
    {
        private sealed class Definition
        {
            public Definition(string route, string site, string title, string eyebrow, string lead, string keywords)
            { Route = route; Site = site; Title = title; Eyebrow = eyebrow; Lead = lead; Keywords = keywords; }
            public readonly string Route, Site, Title, Eyebrow, Lead, Keywords;
        }

        // Search indexes only known local addresses, titles and static content. No Internet request or copied brand.
        private static readonly Definition[] Pages =
        {
            new Definition("start.home", "Моя страница", "Закладки начинающего автора", "ЛОКАЛЬНЫЙ БРАУЗЕР",
                "Все сайты работают внутри игры. Внешнего подключения, реальных аккаунтов и платежей нет.",
                "дом главная закладки поиск компьютер интернет браузер"),
            new Definition("volna.local", "Тихая волна", "Студия прямых эфиров", "ПЛАТФОРМА",
                "Маленький канал растёт благодаря регулярным интересным выпускам. Зрители не обязаны подписываться и жертвовать деньги.",
                "стрим стример стриминг платформа эфир зрители подписчики старт репутация донаты"),
            new Definition("volna.local/channel", "Тихая волна", "Мой канал", "СТАТИСТИКА",
                "Только настоящие результаты уже записанных выпусков. Открытие страницы не выдаёт награды.",
                "история журнал эфиры статистика зрители подписчики отписки доход рекорд пик"),
            new Definition("volna.local/updates", "Тихая волна", "Что нового на канале", "СВОДКА КАНАЛА",
                "Личная сводка из игровых событий и последнего сохранённого эфира, а не новости из реального интернета.",
                "новости лента сводка обновления прогресс уровень ранг легенда репутация"),
            new Definition("lavka.local", "У стола", "Магазин техники", "ОБОРУДОВАНИЕ",
                "Вымышленная лавка настольной техники и ковриков. Оплаченные заказы доставляются в квартиру.",
                "магазин оборудование интернет магазин микрофон техника покупка купить цена рубли доставка деньги"),
            new Definition("lavka.local/mic", "У стола", "МК-02 — настольный микрофон", "КАТАЛОГ",
                "Бюджетный USB-модуль для речи, с более широким диапазоном настройки и меньшим шумом. Игровая модель вымышленная.",
                "микрофон купить покупка usb мк-02 новый бюджетный звук цена заказ апгрейд"),
            new Definition("lavka.local/mats", "У стола", "Коврики для мыши и стола", "КАТАЛОГ",
                "Восемь моделей двух размеров. Оплаченный коврик приходит одной доставкой, после установки его можно свободно менять на уже купленные.",
                "коврик коврики mousepad deskmat стол мышь аксессуары покрытие купить модель дизайн"),
            new Definition("lavka.local/order", "У стола", "Мой заказ", "ДОСТАВКА",
                "Статус берётся из фактически проведённой игровой покупки. Один оплаченный микрофон — одна коробка.",
                "заказ доставка посылка коробка оплачено установить забрать"),
            new Definition("spravka.local", "Справочная", "Первый эфир: по шагам", "СПРАВКА",
                "Начни с настройки звука, короткого выпуска и чтения чата. Не рассчитывай на гарантированный донат.",
                "помощь справка как начать стрим обучение управление новичок советы"),
            new Definition("spravka.local/sound", "Справочная", "Проверь уровень звука", "НАСТРОЙКА",
                "Тестовый сигнал полностью вымышленный. Игра не включает реальный микрофон пользователя.",
                "микрофон звук тихо шум клипует перегруз громкость уровень усиление"),
            new Definition("spravka.local/money", "Справочная", "Донаты и вывод средств", "ЭКОНОМИКА",
                "Добровольная поддержка бывает не в каждом эфире. Отдельно учитываются счёт платформы, комиссии и кошелёк.",
                "донат донаты рубли ₽ комиссия вывод перевод деньги кошелек платеж доход заработок"),
            new Definition("kontur.local", "Контур", "Арена: правила и модули", "ИГРОВОЙ СПРАВОЧНИК",
                "Локальная вымышленная арена с ботами. Её кредиты расходуются только на внутренние модули и не обмениваются на рубли.",
                "игра контур арена модификаторы боты fps кредиты скины лобби победы")
        };

        private const string MatRoutePrefix = "lavka.local/mats/";
        private static readonly Definition[] Index = BuildIndex();

        private static Definition[] BuildIndex()
        {
            var definitions = new List<Definition>(Pages);
            foreach (DeskMatProduct mat in DeskMatCatalog.Items)
                definitions.Add(new Definition(MatRoutePrefix + mat.Id, "У стола", mat.Name,
                    "КАРТОЧКА ТОВАРА", "Тканевый декоративный коврик для рабочего места. Подберите размер и рисунок.",
                    "коврик коврики мышь стол купить покупка цена рубли доставка аксессуары " +
                    mat.Style + (mat.Size == DeskMatSize.Large ? " большой широкий XXL" : " малый маленький компактный")));
            return definitions.ToArray();
        }

        public static OfflineWebPage Get(string route, CareerService career)
        {
            if (string.IsNullOrWhiteSpace(route) || route.Length > 120) return null;
            string address = route.Trim().TrimEnd('/');
            Definition page = null;
            foreach (Definition known in Index)
                if (string.Equals(known.Route, address, StringComparison.OrdinalIgnoreCase)) { page = known; break; }
            if (page == null) return null;

            // Missing/invalid save is not a real profile: don't make starter balances appear already owned.
            CareerProfile profile = career != null && career.HasSave ? career.Profile : null;
            var facts = new List<string>();
            switch (page.Route)
            {
                case "start.home": return Home(page, profile, facts);
                case "volna.local": return Platform(page, career, profile, facts);
                case "volna.local/channel": return Channel(page, profile, facts);
                case "volna.local/updates": return Updates(page, profile, facts);
                case "lavka.local": return Storefront(page, profile, facts);
                case "lavka.local/mic": return Microphone(page, profile, facts);
                case "lavka.local/order": return Order(page, profile, facts);
                case "lavka.local/mats": return MatCatalog(page, profile, facts);
                case "spravka.local": return Guide(page, profile, facts);
                case "spravka.local/sound": return SoundGuide(page, career, profile, facts);
                case "spravka.local/money": return MoneyGuide(page, profile, facts);
                case "kontur.local": return ArenaGuide(page, career, profile, facts);
                default:
                    if (page.Route.StartsWith(MatRoutePrefix, StringComparison.Ordinal))
                    {
                        DeskMatProduct mat = DeskMatCatalog.Get(page.Route.Substring(MatRoutePrefix.Length));
                        if (mat != null && mat.IsPurchasable) return MatProductPage(page, mat, profile, facts);
                    }
                    return null;
            }
        }

        public static IReadOnlyList<string> Search(string query)
        {
            if (query == null) return Array.AsReadOnly(new string[0]);
            string q = Normalize(query.Trim());
            if (q.Length == 0) return Array.AsReadOnly(new[] { "start.home", "volna.local", "lavka.local", "spravka.local" });
            if (q.Length > 120) return Array.AsReadOnly(new string[0]);
            foreach (Definition known in Index)
                if (Normalize(known.Route) == q.TrimEnd('/')) return Array.AsReadOnly(new[] { known.Route });
            string[] rawTokens = q.Split(new[] { ' ', '\t', '\r', '\n', '.', '/', ',', ':', ';', '-', '—', '?', '!' },
                StringSplitOptions.RemoveEmptyEntries);
            var tokens = new List<string>();
            foreach (string token in rawTokens)
            {
                string key = SearchTerm(token);
                if (key != null && !tokens.Contains(key)) tokens.Add(key);
            }
            if (tokens.Count == 0) return Array.AsReadOnly(new[] { "start.home", "spravka.local" });
            var matches = new List<KeyValuePair<int, int>>();
            for (int i = 0; i < Index.Length; i++)
            {
                Definition page = Index[i];
                string title = Normalize(page.Title + " " + page.Site);
                string hay = title + " " + Normalize(page.Route + " " + page.Eyebrow + " " + page.Lead + " " + page.Keywords);
                int score = 0;
                foreach (string token in tokens)
                {
                    if (!hay.Contains(token)) { score = 0; break; }
                    score += title.Contains(token) ? 5 : 1;
                }
                if (score > 0) matches.Add(new KeyValuePair<int, int>(i, score));
            }
            // Stable ordering, no randomized or fabricated "internet results".
            matches.Sort((a, b) => a.Value != b.Value ? b.Value.CompareTo(a.Value) : a.Key.CompareTo(b.Key));
            var routes = new List<string>(matches.Count);
            foreach (var match in matches) routes.Add(Index[match.Key].Route);
            return routes.AsReadOnly();
        }

        // Small deliberate Russian search synonyms; no probabilistic or external search service.
        private static string SearchTerm(string token)
        {
            switch (token)
            {
                case "как": case "где": case "что": case "какие": case "какой": case "почему":
                case "можно": case "ли": case "мне": case "и": case "в": case "на": case "с": case "для":
                case "мой": case "моя": case "мои": return null;
                case "микрофоны": case "микрофона": case "микрофоном": return "микрофон";
                case "коврики": case "коврика": case "ковриком": return "коврик";
                case "донаты": case "донатов": case "донатить": case "донатами": return "донат";
                case "заработать": case "зарабатывать": case "доходы": return "доход";
                case "вывести": case "выводить": case "вывода": return "вывод";
                case "купил": case "покупки": case "покупать": return "покуп";
                case "стримить": case "стримы": case "стрима": return "стрим";
                case "подписчики": case "подписчиков": case "подписаться": return "подпис";
                case "кредиты": case "кредитов": return "кредит";
                default: return token;
            }
        }

        private static string Normalize(string value) => value.ToLowerInvariant().Replace('ё', 'е');
        private static OfflineWebLink Link(string label, string route) => new OfflineWebLink(label, route);
        private static OfflineWebPage Page(Definition d, List<string> facts, OfflineWebLink[] links,
            string action = null, string actionLabel = null, string productId = null)
            => new OfflineWebPage(d.Route, d.Site, d.Title, d.Eyebrow, d.Lead, facts, links, action, actionLabel, productId);

        private static string Timecode(double seconds)
        {
            long time = (long)Math.Max(0, seconds);
            return (time / 60).ToString("00") + ":" + (time % 60).ToString("00");
        }

        private static string Hours(long seconds)
        {
            long minutes = seconds / 60;
            return (minutes / 60) + " ч " + (minutes % 60) + " мин";
        }

        private static string Tier(CareerTier tier)
        {
            switch (tier)
            {
                case CareerTier.Legend: return "Легенда";
                case CareerTier.Established: return "Известный";
                case CareerTier.Recognized: return "Узнаваемый";
                case CareerTier.Regular: return "Постоянный автор";
                default: return "Новичок";
            }
        }

        private static string OrderLabel(OrderStatus status)
        {
            switch (status)
            {
                case OrderStatus.AtDoor: return "Оплачено, коробка у входной двери.";
                case OrderStatus.Carried: return "Коробка в руках, нужна установка у стола.";
                case OrderStatus.Installed: return "Микрофон установлен и доступен в эфире.";
                default: return "Оплаченного заказа пока нет.";
            }
        }

        private static string Signed(int value) => (value >= 0 ? "+" : "") + value.ToString(CultureInfo.InvariantCulture);
        private static string Avg(double value) => value.ToString("0.#", CultureInfo.GetCultureInfo("ru-RU"));
        private static string Money(int value) => StreamRules.Rubles(value);
        private static int GainPercent(double value) => (int)Math.Round(value * 100, MidpointRounding.AwayFromZero);
    }
}
