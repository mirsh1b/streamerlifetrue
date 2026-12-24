using System;

namespace StreamerLifeTrue
{
    // Commands update a candidate profile, then publish it in memory only after an atomic save.
    // Do not call Advance while paused or unfocused. No real-world clock is used.
    public sealed partial class CareerService
    {
        private readonly CareerStore _store;
        private bool _autoFinalizeAttempted;

        public CareerService(CareerStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            CareerLoadResult load = _store.Load();
            LoadStatus = load.Status;
            LastError = load.Message;
            Profile = load.Profile ?? CareerProfile.New();
        }

        public CareerProfile Profile { get; private set; }
        public StreamSession ActiveSession { get; private set; }
        public CareerLoadStatus LoadStatus { get; private set; }
        public bool HasSave => LoadStatus == CareerLoadStatus.Loaded || LoadStatus == CareerLoadStatus.Recovered;
        public string LastError { get; private set; }
        public bool HasPendingSettlement => ActiveSession != null && ActiveSession.IsComplete;
        public bool IsBroadcastLive => ActiveSession != null && !ActiveSession.IsComplete;

        public bool StartNewCareer(bool confirmed)
        {
            if (ActiveSession != null) return Fail("Сначала завершите текущий эфир.");
            if (LoadStatus != CareerLoadStatus.Missing && !confirmed)
                return Fail("Подтвердите создание новой карьеры вместо существующей.");

            CareerProfile candidate = CareerProfile.New();
            if (!_store.Commit(candidate, HasSave ? Profile : null, LoadStatus, true, out string error))
                return Fail(error);
            Profile = candidate;_pendingWorldMinutes=0;_nextWorldCheckpoint=36;RefreshHostCondition();
            LoadStatus = CareerLoadStatus.Loaded;
            LastError = null;
            return true;
        }

        // Monetary effects use the same local career profile and atomic commit. This does not
        // access a real gambling account or a real currency service.
        public bool CanPlayEntertainment(string productId,string selectionId,int stakeRubles,out string reason)
        {
            if(!HasSave){reason="Карьера не загружена.";return false;}
            if(HasPendingSettlement){reason="Сначала сохраните результаты текущего эфира.";return false;}
            return Profile.CanPlayEntertainment(EntertainmentCatalog.Get(productId),selectionId,stakeRubles,out reason);
        }

        public EntertainmentReceipt PlayEntertainment(long expectedId,string productId,string selectionId,int stakeRubles)
        {
            if(!HasSave){Fail("Карьера не загружена.");return null;}
            // The confirm control captures NextEntertainmentId once. A repeated request returns
            // the already saved receipt, not another wager, debit, audience event or RNG draw.
            if(expectedId<Profile.NextEntertainmentId)
            {
                var old=Profile.FindEntertainmentReceipt(expectedId);
                if(old!=null&&old.SameRequest(productId,selectionId,stakeRubles)){Success();return old;}
                Fail("Этот запрос уже устарел. Откройте свежий экран подтверждения.");return null;
            }
            if(expectedId!=Profile.NextEntertainmentId){Fail("Номер операции не подтверждён.");return null;}
            if(!CanPlayEntertainment(productId,selectionId,stakeRubles,out string reason)){Fail(reason);return null;}
            bool live=IsBroadcastLive;
            var candidate=Profile.Copy();
            var receipt=candidate.ApplyEntertainment(expectedId,EntertainmentCatalog.Get(productId),selectionId,stakeRubles,live);
            if(receipt==null){Fail("Не удалось провести виртуальную операцию.");return null;}
            if(!Save(candidate))return null;
            if(live)ActiveSession?.RecordEntertainmentOutcome(receipt);
            return receipt;
        }

        public bool SetBroadcastDraft(string title,string formatId,string goalId)
        {
            if(!CanChangeEquipment())return false;
            if(!BroadcastRules.IsFormatAvailable(Profile,formatId,out string formatReason))return Fail(formatReason);
            if(!BroadcastRules.TryDraft(title,formatId,goalId,out var draft))
                return Fail("Проверьте название, формат и необязательную цель эфира.");
            var old=Profile.BroadcastDraft;
            if(old.Title==draft.Title&&old.FormatId==draft.FormatId&&old.GoalId==draft.GoalId)return Success();
            var candidate=Profile.Copy();candidate.ChangeBroadcastDraft(draft);return Save(candidate);
        }

        public bool SetEncoderSettings(int height,int fps,int kbps)
        {
            if(!HasSave||HasPendingSettlement||!CareerProfile.ValidEncoder(height,fps,kbps))return Fail("Такого режима кодирования нет.");
            if(Profile.EncoderHeight==height&&Profile.EncoderFps==fps&&Profile.EncoderKbps==kbps)return Success();
            var candidate=Profile.Copy();candidate.SetEncoder(height,fps,kbps);return Save(candidate);
        }

        public bool SetTestHome(string homeId)
        {
            if(!HasSave || ActiveSession!=null || (homeId!=CareerProfile.StarterHomeId&&homeId!=CareerProfile.ComfortHomeId))
                return Fail("Переход через дверь недоступен.");
            if(Profile.CurrentHomeId==homeId)return Success();
            var next=Profile.Copy();next.SetCurrentHome(homeId);return Save(next);
        }

        // Can block only a visible, real chat author; cannot target the owner or imaginary ID.
        // Save the change first, so failed disk writes never silently change moderation.
        public bool SetChatBan(int viewerId,bool banned)
        {
            if(!HasSave || viewerId<0 || viewerId>=StreamRules.MaxViewerIdentity || HasPendingSettlement)
                return Fail("Не удалось изменить список блокировок.");
            if(Profile.IsChatBanned(viewerId)==banned) return banned?Success():Fail("Этот зритель не заблокирован.");
            if(banned && (!IsBroadcastLive || !ActiveSession.CanModerateChatAuthor(viewerId) || Profile.BannedChatViewerIds.Count>=4096))
                return Fail("Выберите зрителя в чате эфира.");
            var candidate=Profile.Copy();candidate.ChangeChatBan(viewerId,banned);
            if(!Save(candidate))return false;
            ActiveSession?.ApplyChatBan(viewerId,banned);
            return Success();
        }

        public bool StartStream(int? seed = null) => BeginBroadcast(seed,false);
        public bool StartFreeStream(int? seed = null,string title = null) => BeginBroadcast(seed,true,title);
        public bool SetFreeStreamGame(bool enabled)
        {
            if(ActiveSession==null || !ActiveSession.SetFreeGame(enabled))
                return Fail("Источник можно изменить только в свободном прямом эфире.");
            return Success();
        }

        private bool BeginBroadcast(int? seed,bool free,string freeTitle=null)
        {
            if (!HasSave) return Fail("Сначала создайте или загрузите карьеру.");
            if (ActiveSession != null) return Fail("Эфир уже идёт.");
            if(free && freeTitle!=null && !BroadcastRules.ValidTitle(freeTitle)) return Fail("Проверьте название эфира.");
            if(!free && !BroadcastRules.IsFormatAvailable(Profile,Profile.BroadcastDraft.FormatId,out string formatReason))return Fail(formatReason);
            if (Profile.CompletedStreams >= int.MaxValue - 1) return Fail("Журнал эфиров заполнен.");
            int id = Profile.CompletedStreams + 1;
            ActiveSession = new StreamSession(id, seed ?? StableSeed(Profile.CareerId, id),
                Profile.Subscribers, Profile.Reputation, Profile.TotalStreamSeconds,
                Profile.UpgradedMicrophone, Profile.MicGain, Profile.KnownViewerIds, Profile.FollowerIds,
                Profile.ArenaSnapshot(), draft: free ? BroadcastRules.FreeDraft(freeTitle) : Profile.BroadcastDraft, history: Profile.History,
                microphoneId: Profile.EquippedEquipmentId(EquipmentCategory.Microphone), chatBans:Profile.BannedChatViewerIds, memberships:Profile.MembershipsSnapshot(), membershipStart:(long)(Profile.SavedMembershipClock+_pendingWorldMinutes*StreamRules.DurationSeconds*StreamRules.TickRate/StreamRules.SimulatedMinutesPerFullStream),anonymousFollowers:Profile.AnonymousFollowers,groupMemberships:Profile.GroupPassSnapshot(),regulars:Profile.RegularViewers);
            RefreshHostCondition();
            _autoFinalizeAttempted = false;
            LastError = null;
            return true;
        }

        public void Advance(double activeSeconds)
        {
            if (ActiveSession == null) return;
            RefreshHostCondition();ActiveSession.Advance(activeSeconds);
            if (ActiveSession.IsComplete && !_autoFinalizeAttempted)
            {
                _autoFinalizeAttempted = true;
                FinishStream();
            }
        }

        public bool InspectFormatOption(int taskId,int option)
        {
            if(HasPendingSettlement)return false;
            if(ActiveSession==null||!ActiveSession.InspectFormatOption(taskId,option))return Fail("Этот вариант уже недоступен.");
            return Success();
        }
        public bool ChooseFormatOption(int taskId,int option)
        {
            if(HasPendingSettlement)return false;
            if(ActiveSession==null||!ActiveSession.ChooseFormatOption(taskId,option))return Fail("Ответ недоступен или окно завершилось.");
            return Success();
        }

        public bool Sort(ParcelShape lane) => ActiveSession != null && ActiveSession.Sort(lane);
        public bool SendChannelMessage(string text)
        {
            if(!IsBroadcastLive||!ActiveSession.PostChannelText(text))return Fail("Отправьте обычный текст (1–160 символов) без команд. Между репликами нужна пауза.");
            return Success();
        }
        public bool AnswerQuestion()
        {
            if (HasPendingSettlement) return false; // keep the actual save error for the retry screen
            if (ActiveSession == null || !ActiveSession.AnswerQuestion())
                return Fail("Вопрос уже неактуален.");
            return Success();
        }

        public int ArenaCredits => ActiveSession?.ArenaCredits ?? Profile.ArenaCredits;
        public int ArenaWins => ActiveSession?.ArenaWins ?? Profile.ArenaWins;
        public int ArenaFinish => ActiveSession?.ArenaFinish ?? Profile.ArenaFinish;
        public int ArenaLevel(ArenaUpgrade upgrade) => ActiveSession?.ArenaLevel(upgrade) ?? Profile.ArenaLevel(upgrade);

        public bool RecordFpsShot(bool hit, bool killed, bool headshot = false) =>
            ActiveSession != null && ActiveSession.RecordFpsShot(hit, killed, headshot);
        public bool RecordFpsRound(bool won, int lobbyTier = 0) =>
            ActiveSession != null && ActiveSession.RecordFpsRound(won, lobbyTier);

        public bool EquipArenaFinish(int finish)
        {
            if (!HasSave) return Fail("Карьера не загружена.");
            if (finish < 0 || finish > ArenaRules.UnlockedFinish(ArenaWins))
                return Fail("Эта расцветка ещё не открыта.");
            if (ArenaFinish == finish) return Success();
            if (ActiveSession != null)
                return ActiveSession.EquipArenaFinish(finish) ? Success() : Fail("Расцветка сейчас недоступна.");
            var candidate = Profile.Copy();
            if (!candidate.EquipArenaFinish(finish)) return Fail("Расцветка сейчас недоступна.");
            return Save(candidate);
        }

        public bool PurchaseArenaUpgrade(ArenaUpgrade upgrade)
        {
            if (!HasSave) return Fail("Карьера не загружена.");
            if (!Enum.IsDefined(typeof(ArenaUpgrade), upgrade)) return Fail("Нет такого улучшения арены.");
            int cost = ArenaRules.UpgradeCost(upgrade, ArenaLevel(upgrade));
            if (cost == 0) return Fail("Улучшение арены уже на максимальном уровне.");
            if (ArenaCredits < cost) return Fail("Не хватает игровых кредитов арены.");
            if (ActiveSession != null)
                return ActiveSession.PurchaseArenaUpgrade(upgrade) ? Success() : Fail("Улучшение сейчас недоступно.");
            var candidate = Profile.Copy();
            if (!candidate.PurchaseArenaUpgrade(upgrade)) return Fail("Улучшение сейчас недоступно.");
            return Save(candidate);
        }

        public bool SetMicGain(double normalized)
        {
            if (!StreamRules.IsFinite(normalized) || normalized < 0 || normalized > 1)
                return Fail("Недопустимый уровень микрофона.");
            if (HasPendingSettlement) return false;
            if (ActiveSession != null)
                return ActiveSession.SetMicGain(normalized) ? Success() : Fail("Не удалось изменить уровень.");
            if (!HasSave) return Fail("Карьера не загружена.");
            // Quantize only the idle setting to avoid repeatedly saving invisible sub-percent slider changes.
            normalized = Math.Round(normalized * 100) / 100;
            if (Math.Abs(Profile.MicGain - normalized) < 0.00001) return Success();
            var candidate = Profile.Copy();
            candidate.MicGain = normalized;
            return Save(candidate);
        }

        public bool FinishStream()
        {
            if (ActiveSession == null) return Fail("Сейчас нет активного эфира.");
            StreamResult result = ActiveSession.Freeze();
            var candidate = Profile.Copy();
            if (!candidate.ApplyFinished(ActiveSession, result)||!candidate.SettleStudioOffer(ActiveSession,result))
                return Fail("Не удалось записать результаты эфира.");
            if (!Save(candidate)) return false;
            ActiveSession = null;
            _autoFinalizeAttempted = false;
            return true;
        }

        public bool PurchaseMicrophone()=>PurchaseEquipment(EquipmentCatalog.LegacyMic);

        public bool PurchaseEquipment(string id)
        {
            if(!CanChangeEquipment())return false;
            var product=EquipmentCatalog.Get(id);
            if(product==null||!product.IsPurchasable)return Fail("Такого оборудования в продаже нет.");
            if(Profile.IsEquipmentPurchased(id))return Fail("Это оборудование уже куплено.");
            if(Profile.PendingDeliveryKind!=DeliveryKind.None)return Fail("Сначала заберите и установите текущую доставку.");
            if(Profile.Balance<product.PriceRubles)
                return Fail("Не хватает "+StreamRules.Rubles(product.PriceRubles-Profile.Balance)+".");
            var candidate=Profile.Copy();
            if(!candidate.PurchaseStudioEquipment(id))return Fail("Покупка сейчас недоступна.");
            return Save(candidate);
        }
        public bool EquipEquipment(string id)
        {
            if(!CanChangeEquipment())return false;
            var product=EquipmentCatalog.Get(id);
            if(product==null||!Profile.IsEquipmentOwned(id))return Fail("Сначала купите и установите это оборудование.");
            if(Profile.EquippedEquipmentId(product.Category)==id)return Success();
            var candidate=Profile.Copy();
            return candidate.EquipStudioEquipment(id)?Save(candidate):Fail("Оборудование сейчас недоступно.");
        }

        // Real software composition and optional physical shortcuts use the same commands.
        // No real-world webcam is ever accessed; the installed item only controls the game room feed.
        public bool SetScene(BroadcastScene scene)
        {
            if(!HasSave)return Fail("Карьера не загружена.");
            if(HasPendingSettlement)return false;
            if(!Enum.IsDefined(typeof(BroadcastScene),scene))return Fail("Такой сцены нет.");
            if(scene!=BroadcastScene.Game&&!Profile.CameraFeed.Available)return Fail("Установите виртуальную камеру для этой сцены.");
            var previous=Profile.SceneSelection;bool previousCamera=Profile.CameraEnabled;
            if(scene==previous&&(scene==BroadcastScene.Game||previousCamera))return Success();
            var candidate=Profile.Copy();
            if(!candidate.SetStudioScene(scene)||!Save(candidate))return false;
            ActiveSession?.RecordStudioScene(previous,Profile.SceneSelection,previousCamera,Profile.CameraEnabled);
            return true;
        }
        public bool SetCameraEnabled(bool enabled)
        {
            if(!HasSave)return Fail("Карьера не загружена.");
            if(HasPendingSettlement)return false;
            if(enabled&&!Profile.CameraFeed.Available)return Fail("Виртуальная камера не установлена.");
            if(Profile.CameraEnabled==enabled)return Success();
            var previous=Profile.SceneSelection;bool previousCamera=Profile.CameraEnabled;
            var candidate=Profile.Copy();
            if(!candidate.SetStudioCamera(enabled)||!Save(candidate))return false;
            ActiveSession?.RecordStudioScene(previous,Profile.SceneSelection,previousCamera,Profile.CameraEnabled);
            return true;
        }
        public bool SetSceneFromController(BroadcastScene scene)
        {
            if(!HasSave||!Profile.HasSceneController)return Fail("Настольный пульт не установлен.");
            return SetScene(scene);
        }

        public bool PurchaseDeskMat(string id)
        {
            if (!CanChangeEquipment()) return false;
            DeskMatProduct product = DeskMatCatalog.Get(id);
            if (product == null || !product.IsPurchasable) return Fail("Такого коврика в продаже нет.");
            if (Profile.IsDeskMatPurchased(id)) return Fail("Этот коврик уже куплен.");
            if (Profile.PendingDeliveryKind != DeliveryKind.None)
                return Fail("Сначала заберите и установите текущую доставку.");
            if (Profile.Balance < product.PriceRubles)
                return Fail("Не хватает " + StreamRules.Rubles(product.PriceRubles - Profile.Balance) + ".");
            var candidate = Profile.Copy();
            if (!candidate.PurchaseDeskMat(id)) return Fail("Покупка сейчас недоступна.");
            return Save(candidate);
        }

        public bool EquipDeskMat(string id)
        {
            if (!CanChangeEquipment()) return false;
            if (!Profile.IsDeskMatOwned(id)) return Fail("Сначала купите и установите этот коврик.");
            if (Profile.EquippedDeskMatId == id) return Success();
            var candidate = Profile.Copy();
            return candidate.EquipDeskMat(id) ? Save(candidate) : Fail("Коврик сейчас недоступен.");
        }

        public bool PickUpDelivery()
        {
            if (!CanChangeEquipment()) return false;
            if (Profile.ActiveDeliveryStatus != OrderStatus.AtDoor) return Fail("У двери нет вашей коробки.");
            var candidate = Profile.Copy();
            if (!candidate.PickUpDelivery()) return Fail("Не удалось забрать доставку.");
            return Save(candidate);
        }

        public bool InstallDelivery()
        {
            if (!CanChangeEquipment()) return false;
            if (Profile.ActiveDeliveryStatus != OrderStatus.Carried) return Fail("Сначала заберите коробку у двери.");
            var candidate = Profile.Copy();
            if (!candidate.InstallDelivery()) return Fail("Не удалось установить доставку.");
            return Save(candidate);
        }

        // Compatibility wrappers remain microphone-specific; generic room actions use the real delivery kind.
        public bool PickUpMicrophone()
        {
            if (Profile.PendingDeliveryKind != DeliveryKind.Microphone) return Fail("Микрофон сейчас не ожидает доставки.");
            return PickUpDelivery();
        }

        public bool InstallMicrophone()
        {
            if (Profile.PendingDeliveryKind != DeliveryKind.Microphone) return Fail("Нет доставки микрофона для установки.");
            return InstallDelivery();
        }

        public bool WithdrawDonations()
        {
            if(!CanChangeEquipment())return false;
            return WithdrawSelected(Profile.MaximumWithdrawalRubles);
        }
        // Partial requests must identify the precise revision displayed at confirmation.
        // A double-click or a replay after reload cannot debit the same request twice.
        public bool WithdrawDonations(long amount,long expectedRevision)
        {
            if(!CanChangeEquipment())return false;
            if(Profile.Revision!=expectedRevision)return Fail("Счёт изменился. Проверьте актуальную сумму вывода.");
            return WithdrawSelected(amount);
        }
        private bool WithdrawSelected(long amount)
        {
            if(Profile.PendingDonations<StreamRules.MinimumWithdrawalRubles)
                return Fail("Для вывода нужно не менее "+StreamRules.Rubles(StreamRules.MinimumWithdrawalRubles)+".");
            if(amount<StreamRules.MinimumWithdrawalRubles||amount>Profile.MaximumWithdrawalRubles)
                return Fail("Выберите сумму от "+StreamRules.Rubles(StreamRules.MinimumWithdrawalRubles)+" до "+StreamRules.Rubles(Profile.MaximumWithdrawalRubles)+".");
            var candidate=Profile.Copy();if(!candidate.Withdraw(amount))return Fail("Не удалось провести перевод: числовой предел учёта.");
            return Save(candidate);
        }

        public bool MarkSatAtDesk()
        {
            if (!HasSave) return Fail("Карьера не загружена.");
            if (Profile.HasSatAtDesk) return Success();
            var candidate = Profile.Copy();
            candidate.HasSatAtDesk = true;
            return Save(candidate);
        }

        public bool SetEvening(bool evening)
        {
            if (!HasSave) return Fail("Карьера не загружена.");
            if (ActiveSession != null) return Fail("Световое состояние меняется между эфирами.");
            if (Profile.Evening == evening) return Success();
            var candidate = Profile.Copy();
            candidate.Evening = evening;
            return Save(candidate);
        }

        public bool SetInteriorPaint(int wallPaintIndex, int deskFinishIndex, int floorFinishIndex,
            int ceilingPaintIndex, int curtainFinishIndex)
        {
            if (!CanChangeEquipment()) return false;
            if (!InteriorRules.IsValidFinish(wallPaintIndex) || !InteriorRules.IsValidFinish(deskFinishIndex) ||
                !InteriorRules.IsValidFinish(floorFinishIndex) || !InteriorRules.IsValidFinish(ceilingPaintIndex) ||
                !InteriorRules.IsValidFinish(curtainFinishIndex))
                return Fail("Выбранная отделка недоступна.");
            if (Profile.WallPaintIndex == wallPaintIndex && Profile.DeskFinishIndex == deskFinishIndex &&
                Profile.FloorFinishIndex == floorFinishIndex && Profile.CeilingPaintIndex == ceilingPaintIndex &&
                Profile.CurtainFinishIndex == curtainFinishIndex)
                return Success();
            var candidate = Profile.Copy();
            candidate.WallPaintIndex = wallPaintIndex;
            candidate.DeskFinishIndex = deskFinishIndex;
            candidate.FloorFinishIndex = floorFinishIndex;
            candidate.CeilingPaintIndex = ceilingPaintIndex;
            candidate.CurtainFinishIndex = curtainFinishIndex;
            return Save(candidate);
        }

        // Compatibility with earlier controls: silently resetting a newer surface would be surprising.
        public bool SetInteriorPaint(int wallPaintIndex, int deskFinishIndex, int floorFinishIndex, int ceilingPaintIndex) =>
            SetInteriorPaint(wallPaintIndex, deskFinishIndex, floorFinishIndex, ceilingPaintIndex, Profile.CurtainFinishIndex);
        public bool SetInteriorPaint(int wallPaintIndex, int deskFinishIndex) =>
            SetInteriorPaint(wallPaintIndex, deskFinishIndex, Profile.FloorFinishIndex, Profile.CeilingPaintIndex);
        public bool SetWallPaint(int index) => SetInteriorPaint(index, Profile.DeskFinishIndex);
        public bool SetDeskFinish(int index) => SetInteriorPaint(Profile.WallPaintIndex, index);
        public bool SetFloorFinish(int index) =>
            SetInteriorPaint(Profile.WallPaintIndex, Profile.DeskFinishIndex, index, Profile.CeilingPaintIndex);
        public bool SetCeilingPaint(int index) =>
            SetInteriorPaint(Profile.WallPaintIndex, Profile.DeskFinishIndex, Profile.FloorFinishIndex, index);
        public bool SetCurtainFinish(int index) =>
            SetInteriorPaint(Profile.WallPaintIndex, Profile.DeskFinishIndex, Profile.FloorFinishIndex, Profile.CeilingPaintIndex, index);

        private bool CanChangeEquipment()
        {
            if (!HasSave) return Fail("Карьера не загружена.");
            if (ActiveSession != null) return Fail("Завершите эфир, чтобы выполнить это действие.");
            return true;
        }

        private bool Save(CareerProfile candidate)
        {
            candidate.PrepareWorld(Profile,_pendingWorldMinutes);
            if(candidate.SavedWorldMinutes>Profile.SavedWorldMinutes)
                AdvanceCreatorInitiatives(candidate);
            candidate.Revision = Profile.Revision + 1;
            if (!_store.Commit(candidate, Profile, LoadStatus, false, out string error)) return Fail(error);
            candidate.WorldPrepared=false;Profile = candidate;_pendingWorldMinutes=0;_nextWorldCheckpoint=36;RefreshHostCondition();
            LoadStatus = CareerLoadStatus.Loaded;
            return Success();
        }

        private bool Success() { LastError = null; return true; }
        private bool Fail(string error) { LastError = error; return false; }

        private static int StableSeed(string key, int streamId)
        {
            // Stable between app restarts, not CLR-specific string.GetHashCode.
            uint hash = 2166136261;
            foreach (char character in key) hash = unchecked((hash ^ character) * 16777619);
            return unchecked((int)((hash ^ (uint)streamId) * 16777619));
        }
    }
}
