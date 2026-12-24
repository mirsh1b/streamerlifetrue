using System;
using System.Collections.Generic;

namespace StreamerLifeTrue
{
    public static partial class OfflineWebCatalog
    {
        private static OfflineWebPage Home(Definition d, CareerProfile p, List<string> f)
        {
            if (p != null)
            {
                f.Add("Кошелёк: " + Money(p.Balance) + ".");
                f.Add("Канал: " + p.Subscribers + " подписчиков.");
                f.Add("Установленный микрофон: "+EquipmentCatalog.Get(p.EquippedEquipmentId(EquipmentCategory.Microphone)).Name+".");
                f.Add("Компьютер: "+EquipmentCatalog.Get(p.EquippedEquipmentId(EquipmentCategory.PC)).Name+".");
                f.Add("Коврик на столе: " + DeskMatCatalog.Get(p.EquippedDeskMatId).Name + ".");
                if (p.PendingDeliveryKind != DeliveryKind.None) f.Add("Есть текущая доставка.");
            }
            else f.Add("Создайте или загрузите карьеру, чтобы увидеть свои данные.");
            return Page(d, f, new[] {
                Link("Тихая волна — студия", "volna.local"), Link("Мой канал", "volna.local/channel"),
                Link("У стола — магазин техники", "lavka.local"), Link("Коврики", "lavka.local/mats"), Link("Справка для новичка", "spravka.local"),
                Link("Контур — арена", "kontur.local") });
        }

        private static OfflineWebPage Platform(Definition d, CareerService career, CareerProfile p, List<string> f)
        {
            if (p == null) f.Add("Карьера не загружена.");
            else
            {
                f.Add("Подписчиков: " + p.Subscribers + " • Оценка аудитории: " + Avg(p.Reputation) + " из 100.");
                f.Add("Проведено выпусков: " + p.CompletedStreams + "; активный эфир: " + Hours(p.TotalStreamSeconds) + ".");
                if (career.IsBroadcastLive)
                    f.Add("В эфире: " + career.ActiveSession.Viewers + " зрителей; прошло " + Timecode(career.ActiveSession.ElapsedSeconds) + ".");
                else if (career.HasPendingSettlement) f.Add("Эфир завершён, итог ожидает повторного сохранения.");
                else f.Add("Сейчас канал не в эфире.");
                f.Add("Счёт платформы: " + Money(p.PendingDonations) + " после комиссий с записанных донатов.");
            }
            return Page(d, f, new[] { Link("Статистика канала", "volna.local/channel"),
                Link("Последние события", "volna.local/updates"), Link("Донаты и комиссии", "spravka.local/money") },
                "studio", "Открыть студию");
        }

        private static OfflineWebPage Channel(Definition d, CareerProfile p, List<string> f)
        {
            if (p == null || p.History.Count == 0) f.Add("Пока нет записанных эфиров. Первый настоящий итог появится после завершения выпуска.");
            else
            {
                f.Add("Подписчиков всего: " + p.Subscribers + "; репутация: " + Avg(p.Reputation) + "/100.");
                f.Add("Последние " + p.History.Count + " записанных выпусков:");
                foreach (StreamResult r in p.History)
                {
                    f.Add("№" + r.Id + " • " + Timecode(r.ElapsedSeconds) + " • пик " + r.PeakViewers +
                        ", среднее " + Avg(r.AverageViewers) + " • подписчики " + Signed(r.SubscriberDelta) +
                        " • донаты после комиссии " + Money(r.PayoutRubles));
                }
            }
            return Page(d, f, new[] { Link("Сводка канала", "volna.local/updates"),
                Link("Правила дохода", "spravka.local/money"), Link("Студия", "volna.local") },
                "journal", "Открыть журнал эфиров");
        }

        private static OfflineWebPage Updates(Definition d, CareerProfile p, List<string> f)
        {
            if (p == null || p.History.Count == 0)
                f.Add("Новостей вашего канала ещё нет. Здесь появятся фактические итоги, если захотите провести эфир.");
            else
            {
                StreamResult r = p.History[0];
                f.Add("Последний эфир №" + r.Id + ": " + r.Summary);
                f.Add("Подписалось: " + r.NewSubscribers + "; отписалось: " + r.LostSubscribers +
                    "; чистый результат " + Money(r.PayoutRubles) + ".");
                f.Add("Оценка аудитории: " + Avg(p.Reputation) + "/100.");
            }
            if (p != null)
            {
                f.Add("Свободная игра: " + p.CompletedStreams + " эфиров; активное время " + Hours(p.TotalStreamSeconds) + ".");
                f.Add("Аудитория может увеличиваться и уменьшаться. Нет обязательного ранга, сезона или финальной цели.");
                if(p.History.Count>0 && p.History[0].Recap!=null)
                    f.Add("Наблюдение по последнему эфиру: "+p.History[0].Recap.Insight);
            }
            return Page(d, f, new[] { Link("История выпусков", "volna.local/channel"), Link("Настройка звука", "spravka.local/sound"),
                Link("Правила арены", "kontur.local") }, "journal", "Открыть журнал");
        }

        private static OfflineWebPage Storefront(Definition d, CareerProfile p, List<string> f)
        {
            f.Add("МК-02, настольный микрофон: " + Money(StreamRules.MicrophonePrice) + ".");
            f.Add("Коврики: четыре дизайна малого размера и четыре на стол. Внутренние кредиты арены не принимаются.");
            foreach(var item in EquipmentCatalog.Items)if(item.IsPurchasable&&item.Id!=EquipmentCatalog.LegacyMic)
                f.Add(item.Name+" — "+Money(item.PriceRubles)+".");
            if (p != null)
            {
                f.Add("Кошелёк: " + Money(p.Balance) + ".");
                f.Add(OrderLabel(p.OrderStatus));
                f.Add("Установленный коврик: " + DeskMatCatalog.Get(p.EquippedDeskMatId).Name + ".");
                if (p.PendingDeliveryKind != DeliveryKind.None) f.Add("Сначала завершите текущую доставку.");
                if (p.OrderStatus == OrderStatus.Available && p.EquippedEquipmentId(EquipmentCategory.Microphone)==EquipmentCatalog.StarterMic && p.Balance < StreamRules.MicrophonePrice)
                    f.Add("До покупки не хватает " + Money(StreamRules.MicrophonePrice - p.Balance) + ".");
            }
            else f.Add("Нужно загрузить карьеру для заказа.");
            return Page(d, f, new[] { Link("Карточка МК-02", "lavka.local/mic"), Link("Коврики для мыши и стола", "lavka.local/mats"), Link("Мой заказ", "lavka.local/order"),
                Link("Как накопить и вывести донаты", "spravka.local/money") }, "shop", "Открыть магазин");
        }

        private static OfflineWebPage Microphone(Definition d, CareerProfile p, List<string> f)
        {
            f.Add("Цена: " + Money(StreamRules.MicrophonePrice) + "; доставка в квартиру включена.");
            f.Add("Рабочий диапазон усиления МК-02: " + GainPercent(StreamRules.MicLow(true)) + "–" +
                GainPercent(StreamRules.MicHigh(true)) + " %; у старой модели " +
                GainPercent(StreamRules.MicLow(false)) + "–" + GainPercent(StreamRules.MicHigh(false)) + " %.");
            f.Add("Меньше фонового шума в локальной симуляции. Даже хороший микрофон требует настройки; он не создаёт гарантированный доход.");
            if (p != null)
            {
                f.Add(OrderLabel(p.OrderStatus));
                if (p.OrderStatus == OrderStatus.Available)
                {
                    f.Add("Сейчас в кошельке: " + Money(p.Balance) + ".");
                    long target = StreamRules.MinimumPendingForPrice(p.Balance, StreamRules.MicrophonePrice);
                    if (target > 0) f.Add("Для одной операции вывода с учётом комиссии нужен счёт платформы " + Money(target) +
                        "; накоплено " + Money(p.PendingDonations) + ".");
                }
            }
            return Page(d, f, new[] { Link("Статус заказа", "lavka.local/order"), Link("Настройка микрофона", "spravka.local/sound"),
                Link("Комиссии и вывод", "spravka.local/money") }, "shop", "Открыть товар в магазине");
        }

        private static OfflineWebPage MatCatalog(Definition d, CareerProfile p, List<string> f)
        {
            f.Add("Малые — 34×27 см, большие — 110×46 см. Разные принты меняют рабочее место, а не силу в арене.");
            if (p != null)
                f.Add("Кошелёк: " + Money(p.Balance) + ". На столе: " + DeskMatCatalog.Get(p.EquippedDeskMatId).Name + ".");
            foreach (DeskMatProduct mat in DeskMatCatalog.Items)
            {
                string status = "";
                if (p != null)
                {
                    if (p.EquippedDeskMatId == mat.Id) status = " • на столе";
                    else if (p.IsDeskMatOwned(mat.Id)) status = " • в коллекции";
                    else if (p.PendingDeskMatId == mat.Id) status = " • оплаченная доставка";
                    else status = " • в продаже";
                }
                f.Add(mat.Name + " " + mat.WidthCm + "×" + mat.DepthCm + " см — " + Money(mat.PriceRubles) + status);
            }
            if (p != null && p.PendingDeliveryKind != DeliveryKind.None)
                f.Add("Пока текущая коробка не установлена, второй заказ не принимается.");
            var links = new List<OfflineWebLink>();
            foreach (DeskMatProduct mat in DeskMatCatalog.Items)
                links.Add(Link(mat.Name + " — " + Money(mat.PriceRubles), MatRoutePrefix + mat.Id));
            links.Add(Link("Мой заказ", "lavka.local/order"));
            links.Add(Link("Микрофон", "lavka.local/mic"));
            links.Add(Link("Весь магазин", "lavka.local"));
            return Page(d, f, links.ToArray(), "shop", "Открыть магазин");
        }

        private static OfflineWebPage MatProductPage(Definition d, DeskMatProduct product, CareerProfile p, List<string> f)
        {
            f.Add("Размер: " + product.WidthCm + " × " + product.DepthCm + " см.");
            f.Add("Цена: " + Money(product.PriceRubles) + ". Доставка в квартиру включена.");
            f.Add("Рисунок: " + product.Style + ". Это декоративный коврик, не усиление игрового навыка.");
            if (p != null)
            {
                if (p.IsDeskMatOwned(product.Id))
                {
                    f.Add((p.EquippedDeskMatId == product.Id ? "Сейчас на столе." : "Уже в вашей коллекции.") +
                        " Сменить купленный коврик можно бесплатно.");
                    int? paid = p.DeskMatPaidRubles(product.Id);
                    if (paid.HasValue) f.Add("При покупке было списано: " + Money(paid.Value) + ".");
                }
                else if (p.PendingDeskMatId == product.Id)
                    f.Add("Этот товар уже оплачен. " + (p.ActiveDeliveryStatus == OrderStatus.AtDoor ?
                        "Коробка у двери." : "Коробка в руках.") + " Повторная оплата не нужна.");
                else
                {
                    f.Add("Кошелёк: " + Money(p.Balance) + ".");
                    if (p.PendingDeliveryKind != DeliveryKind.None)
                        f.Add("Сначала завершите текущую доставку.");
                    else if (p.Balance < product.PriceRubles)
                        f.Add("Не хватает " + Money(product.PriceRubles-p.Balance) + ".");
                    else
                        f.Add("Доступен к покупке. После списания останется " + Money(p.Balance-product.PriceRubles) + ".");
                }
            }
            return Page(d, f, new[] { Link("Все коврики", "lavka.local/mats"), Link("Мой заказ", "lavka.local/order"),
                Link("Весь магазин", "lavka.local") }, "deskmat", "Открыть карточку в магазине", product.Id);
        }

        private static OfflineWebPage Order(Definition d, CareerProfile p, List<string> f)
        {
            if (p == null) f.Add("Карьера не загружена.");
            else
            {
                if (p.PendingDeliveryKind == DeliveryKind.DeskMat)
                {
                    DeskMatProduct product = DeskMatCatalog.Get(p.PendingDeskMatId);
                    f.Add(product.Name + " • оплачено " + Money(p.DeskMatPaidRubles(product.Id) ?? 0) + ".");
                    f.Add(p.ActiveDeliveryStatus == OrderStatus.AtDoor ? "Коробка у входной двери." : "Коробка в руках.");
                    f.Add(p.ActiveDeliveryStatus == OrderStatus.AtDoor ?
                        "Встаньте из-за компьютера и заберите коробку." : "Подойдите к рабочему столу и уложите коврик.");
                }
                else if(p.PendingDeliveryKind==DeliveryKind.Equipment)
                {
                    var item=EquipmentCatalog.Get(p.PendingEquipmentId);
                    f.Add(item.Name+" • оплачено "+Money(p.EquipmentPaidRubles(item.Id)??0)+".");
                    f.Add(p.ActiveDeliveryStatus==OrderStatus.AtDoor?"Коробка у входной двери.":"Коробка в руках.");
                    f.Add(p.ActiveDeliveryStatus==OrderStatus.AtDoor?
                        "Заберите коробку у входа.":"Подойдите к рабочему столу и установите оборудование.");
                    f.Add("Повторная оплата не нужна.");
                }
                else
                {
                    f.Add(OrderLabel(p.OrderStatus));
                    if (p.OrderStatus != OrderStatus.Available)
                    {
                        f.Add("Списано за МК-02: " + Money(p.MicrophonePaidRubles) + ". Повторная оплата не нужна.");
                        if (p.OrderStatus == OrderStatus.AtDoor) f.Add("Встаньте из-за компьютера и заберите коробку у входа.");
                        if (p.OrderStatus == OrderStatus.Carried) f.Add("Подойдите к рабочему столу и установите микрофон.");
                        if (p.OrderStatus == OrderStatus.Installed && p.EquippedEquipmentId(EquipmentCategory.Microphone)==EquipmentCatalog.LegacyMic) f.Add("Новый диапазон усиления уже применяется к следующим эфирам.");
                    }
                    else f.Add("Микрофон доступен в каталоге, но деньги за него ещё не списывались.");
                    if (p.PendingDeliveryKind == DeliveryKind.None) f.Add("Активной коробки у входа нет.");
                }
                f.Add("Текущее оборудование: "+EquipmentCatalog.Get(p.EquippedEquipmentId(EquipmentCategory.PC)).Name+", "+EquipmentCatalog.Get(p.EquippedEquipmentId(EquipmentCategory.Microphone)).Name+".");
                f.Add("Текущий коврик: " + DeskMatCatalog.Get(p.EquippedDeskMatId).Name +
                    "; в коллекции " + p.OwnedDeskMatIds.Count + " (включая исходный).");
            }
            return Page(d, f, new[] { Link("Карточка микрофона", "lavka.local/mic"), Link("Коврики", "lavka.local/mats"),
                Link("Весь магазин", "lavka.local") }, "shop", "Открыть магазин");
        }

        private static OfflineWebPage Guide(Definition d, CareerProfile p, List<string> f)
        {
            f.Add("Подойдите к рабочему столу, Е — взаимодействовать; в студии проверьте усиление по тестовому сигналу.");
            f.Add("Один полный эфир идёт " + Timecode(StreamRules.DurationSeconds) + " активного игрового времени (" +
                StreamRules.SimulatedMinutesPerFullStream + " условных минут трансляции). Пауза не ускоряет время.");
            f.Add("Играйте настоящие раунды «Контура», отвечайте на вопросы чата и исправляйте плохой звук.");
            f.Add("Зрители могут уходить, доход может быть нулевым; после завершения смотрите конкретные результаты.");
            if (p != null && !p.HasSatAtDesk) f.Add("Если хотите начать эфир, взаимодействуйте со столом.");
            if (p != null && p.PendingDeliveryKind != DeliveryKind.None) f.Add("У вас есть оплаченное оборудование в доставке; заберите и установите, когда удобно.");
            if (p != null && p.EquippedEquipmentId(EquipmentCategory.Microphone)==EquipmentCatalog.StarterMic) f.Add("Можно улучшить микрофон позже, если это нужно вам. Покупка не обязательна.");
            f.Add("Занимайтесь тем, что нравится. Нет обязательного плана, титула или конечной точки.");
            return Page(d, f, new[] { Link("Настройка звука", "spravka.local/sound"), Link("Экономика", "spravka.local/money"),
                Link("Контур", "kontur.local") }, "studio", "Открыть студию");
        }

        private static OfflineWebPage SoundGuide(Definition d, CareerService career, CareerProfile p, List<string> f)
        {
            string micId=career?.IsBroadcastLive==true?career.ActiveSession.MicrophoneProductId:
                p?.EquippedEquipmentId(EquipmentCategory.Microphone)??EquipmentCatalog.StarterMic;
            string micLabel=micId==EquipmentCatalog.StarterMic?"стартового микрофона":EquipmentCatalog.Get(micId).Name;
            f.Add("Для " + micLabel + " рабочий диапазон: " +
                GainPercent(StreamRules.MicLow(micId)) + "–" + GainPercent(StreamRules.MicHigh(micId)) + " %.");
            if (p != null)
            {
                double gain = career.IsBroadcastLive ? career.ActiveSession.MicGain : p.MicGain;
                MicQuality quality = StreamRules.EvaluateMic(gain, micId);
                string advice = quality == MicQuality.Quiet ? "Звук тихий: повысьте усиление в пределах зелёной зоны." :
                    quality == MicQuality.Clipping ? "Перегруз: снизьте усиление." :
                    "Усиление в рабочем диапазоне. Проверьте тестовый сигнал перед эфиром.";
                f.Add("Текущая настройка: " + GainPercent(gain) + " %. " + advice);
            }
            f.Add("Некачественный звук может снизить удержание. Если зритель жалуется на звук, исправьте реальный уровень.");
            return Page(d, f, new[] { Link("Карточка МК-02", "lavka.local/mic"), Link("Первый выпуск", "spravka.local") },
                "studio", "Открыть проверку звука");
        }

        private static OfflineWebPage MoneyGuide(Definition d, CareerProfile p, List<string> f)
        {
            f.Add("Рекламной зарплаты за просмотры, выстрелы, ответы и победы нет. Доход дают редкие добровольные донаты.");
            // Display values come from the same formulas as the actual integer ledger.
            f.Add("Комиссия платформы: " + StreamRules.PlatformFeePercent + " %; со 100 ₽ доната — " + Money(StreamRules.PlatformFee(100)) + ".");
            f.Add("Минимум счёта платформы для перевода: " + Money(StreamRules.MinimumWithdrawalRubles) + ".");
            f.Add("Комиссия перевода: " + Avg(StreamRules.WithdrawalFeePermille / 10.0) + " % + " + Money(StreamRules.WithdrawalFixedRubles) + ".");
            f.Add("Пример: при счёте " + Money(150) + " комиссия перевода " +
                Money(StreamRules.WithdrawalFee(150)) + ", в кошелёк поступает " + Money(150 - StreamRules.WithdrawalFee(150)) + ".");
            if (p != null)
            {
                f.Add("Ваш счёт платформы: " + Money(p.PendingDonations) + "; кошелёк: " + Money(p.Balance) + ".");
                if(p.MaximumWithdrawalRubles>=StreamRules.MinimumWithdrawalRubles)
                    f.Add("При максимальном доступном переводе в кошелёк поступит "+
                        Money(p.MaximumWithdrawalRubles-StreamRules.WithdrawalFee(p.MaximumWithdrawalRubles))+".");
                else if(p.PendingDonations>=StreamRules.MinimumWithdrawalRubles)
                    f.Add("Сумма начислена; для доступного вывода нужно освободить место в кошельке.");
                if (p.OrderStatus == OrderStatus.Available && p.EquippedEquipmentId(EquipmentCategory.Microphone)==EquipmentCatalog.StarterMic && p.Balance < StreamRules.MicrophonePrice)
                {
                    long target = StreamRules.MinimumPendingForPrice(p.Balance, StreamRules.MicrophonePrice);
                    if (target > 0) f.Add("Чтобы одного вывода хватило на МК-02, целевой остаток счёта " +
                        Money(target) + "; до него " + Money(Math.Max(0, target - p.PendingDonations)) + ".");
                }
            }
            return Page(d, f, new[] { Link("Журнал и канал", "volna.local/channel"), Link("Микрофон", "lavka.local/mic"),
                Link("Справка", "spravka.local") }, "journal", "Открыть журнал и вывод");
        }

        private static OfflineWebPage ArenaGuide(Definition d, CareerService career, CareerProfile p, List<string> f)
        {
            f.Add("Раунд: " + ArenaRules.RoundSeconds + " с. Победа по числу цифровых выбиваний; поражение и ничья не оплачиваются кредитами.");
            f.Add("Первое лобби приносит " + ArenaRules.RoundReward(0) + " кредитов за действительную победу.");
            if (p != null)
            {
                f.Add("Ваши кредиты арены: " + career.ArenaCredits + "; победы: " + career.ArenaWins +
                    "; открыто лобби: " + (ArenaRules.MaxLobby(career.ArenaWins) + 1) + " из " + (ArenaRules.HighestLobby + 1) + ".");
                for (int i = 0; i < ArenaRules.UpgradeCount; i++)
                {
                    var upgrade = (ArenaUpgrade)i; int level = career.ArenaLevel(upgrade);
                    int cost = ArenaRules.UpgradeCost(upgrade, level);
                    f.Add(ArenaRules.UpgradeName(upgrade) + ": " + level + "/" + ArenaRules.MaxUpgradeLevel +
                        (cost > 0 ? ", следующий уровень " + cost + " кр." : ", максимум"));
                }
            }
            return Page(d, f, new[] { Link("Студия", "volna.local"), Link("Результаты эфиров", "volna.local/channel"),
                Link("Что важно в первом эфире", "spravka.local") }, "studio", "Открыть студию");
        }
    }
}
