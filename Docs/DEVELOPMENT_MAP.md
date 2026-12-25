# Карта проекта

**Точка входа в текущую работу:** [PROGRESS.md](PROGRESS.md) и [проверенные результаты 0.1.3-rc.4](RC4_NATIVE_RESULTS_013.json). Все три игровые Windows-проверки пройдены; rc.5 синхронизирует строгую проверку событий сохранения. В лаунчере стабильная игра 0.1.2; локальная личная модель не входит в публичные исходники, архивы или снимки.

Текущая архитектура; модули в процессе реализации. Сведения о готовности и SHA — в PROGRESS.md.

| Путь | Ответственность / вход |
|---|---|
| `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json` | Зафиксированный редактор и пакеты HDRP |
| `Assets/StreamerLife/Integration/` | Настройка HDRP, сборка стартовой сцены, связывание независимых модулей |
| `Assets/StreamerLife/Environment/` | Планировка, интерьер, свет, окно и точки игрока / техники; ApartmentFactory.Build(parent) → ApartmentLayout |
| `Assets/StreamerLife/Workstation/` | Стол, компьютер, монитор, микрофоны, коробка, проводка; WorkstationRig.Create(deskAnchor) |
| `Assets/StreamerLife/Simulation/` | Чистые правила эфира, зрители, чат, scoring incremental FPS, доход и заказ |
| `Assets/StreamerLife/Persistence/` | Версионированное локальное сохранение и настройки |
| `Assets/StreamerLife/Computer/` | Интерфейс, физический монитор, экран эфира и итоги; ComputerDesktop.Initialize(service, screenCenter, camera) |
| `Assets/StreamerLife/Player/` | Режимы персонажа, коллизии, взаимодействие и ввод; GameFlow/ApartmentGameFlow.Build(...) |
| `Assets/StreamerLife/Audio/` | Звуки квартиры, интерфейса и ощущение действий |
| `Assets/StreamerLife/Tests/` | Реальные автоматизированные тесты и диагностические проверки |
| `Launcher/` | Отдельный компактный Windows launcher; Source, Tests, Artwork, README; принимает только реальный проверенный release ZIP/manifest данного репозитория |

Принципы зависимости: симуляция не зависит от Unity MonoBehaviour; UI и мир читают модель и отправляют действия; сборка связей находится в Integration. Не дублировать баланс, статус заказа, время или правила выплат в презентационных компонентах.


## Вход и сборка
- `Assets/StreamerLife/Scenes/Apartment.unity` → `ApartmentBootstrap.Awake` → ApartmentFactory / WorkstationRig / ApartmentAudio / ComputerDesktop / ApartmentGameFlow. Единственная главная камера; мини-игра FPS рисуется отдельной камерой в RenderTexture (слой 30).
- `Integration/Editor/ProjectSetup.cs` создаёт HDRP asset и настраивает Windows Mono/D3D11/Legacy Input; `PlayerBuild.BuildWindows()` вызывает нативную проверку импортированных ассетов и strict build. `ThirdPartyNoticeWriter` включает обязательную атрибуцию.
- `Tests/EditMode` / `Tests/PlayMode` используют отдельную карьеру. Их компиляция не означает запуск. `Simulation/Tests~` и `Launcher/Tests` — автономные .NET harness; `Tools/verify_project.py` / `Tools/package_game_release.py` — источник и упаковка.

## Отделки и физический микрофон
- Модель `CareerService.SetInteriorPaint(wall,desk,floor,ceiling)` атомарно сохраняет четыре независимых индекса 0–5, не трогает ₽. UI не рассчитывает их сам: настоящий выбор и Apply в `ComputerDesktop.Interior.cs`. ApartmentBootstrap передаёт wall/floor/ceiling callbacks; GameFlow только при фактической смене применяет их к `ApartmentLayout.SetWallPaint/SetFloorFinish/SetCeilingPaint` и `WorkstationRig.SetDeskFinish`. Исходные текстуры/материалы сохраняются, микрофон переводится в рабочую позу при `IsBroadcastLive`. Старые сейвы получают нулевой вариант, blackout закрыт.
- `Simulation/OfflineWebCatalog.cs` и `OfflineWebSites.*` — проверенный локальный каталог офлайн-браузера. `Computer/DeskBrowserBridge.cs` включает кнопку только при зарегистрированном browser provider; без реализации нет нерабочих кнопок. Реальная Browser UI отдельный модуль следующего checkpoint.

## Новый совместимый срез
- `ApartmentLayout.SetCurtainFinish(int)`, `SetWallPaint/SetFloorFinish/SetCeilingPaint` + rig desktop finish, 5-way `CareerService.SetInteriorPaint`. Blackout остаётся закрытым физически. Lamp/LightSwitch legacy args могут быть null и ignored; lamp gameplay удалён. 
- `Computer/Browser/` — реальный local UI provider, `DeskBrowserBridge.Create` + контекст app commands incl `OpenDeskMat(string sku)`. Данные `Simulation/OfflineWebCatalog.cs` и `OfflineWebSites.*` независимы от Unity и сети. `ComputerDesktop.View` / `ApartmentGameFlow.RequestComputerView`: Physical/Focus один UI, один игровой clock.
- Generic order: модель `ActiveDeliveryStatus / DeliveryProductId / PendingDeliveryKind`; `WorkstationRig.CreateDeliveryBox(anchor, sku)`, `SetMousepad(profile.EquippedDeskMatId)` и физический переноc; реальные SKU/ownership/история цен только Simulation/Persistence. Микрофон и коврик не используют параллельные посылки.
- `Integration/ApartmentPlayerEvidence.cs` debug-only BeforeWorld, реальный изолированный GameCamera capture. `Computer/StreamerDesktopProbe.cs` реальный UGUI/RenderTexture/raycast/save probe; `Tools/Invoke-WindowsSmoke.ps1` запускает actual Unity Windows Player с software WARP, trusted read-only CI. Development manifest never release. 

## Текущая проверенная интеграция 0.1.1
- `Integration/ApartmentBootstrap.cs`: единственный composition root; light/floor/wall/curtain, workstation, GameFlow, isolated dev QA, refreshReflections. `Integration/Editor/ProjectBrandIcon.cs`: оригинальный Player icon (учёт product/company/save path без переименования). 
- `Player/ApartmentPlayerProbe*.cs` (dev only): native physical interaction, monitor/F2, delivery, isolated save reload. `Computer/StreamerDesktopProbe*.cs` (dev only): camera/UGUI/actual economy event, diary and virtual entertainment. `Environment/ApartmentPlayerEvidence` hook принадлежит Integration, запускается отдельной командой. 
- `Simulation/`, `Persistence/`: авторитетный local service and versioned saves; Update01 UI/Diary/Entertainment closure (a912ed + b1c798 + cb668a), никакой второй игровой экономики/часов или реальных платежей. 
- `Environment/ApartmentLighting.cs`, `ApartmentReflection.cs`: фактические interior sources, blackout, independent paint, bounded returns, refresh when saved physical surfaces or transition change.
- `Launcher/`: отдельный net48 x64 updater (переносимая версия 1.2.1), actual Windows NTFS zone preserved. `Launcher/release-signal.json` only points at independently confirmed complete releases; future clients verify official API/digests, no secret. 
- `Tools/unity_build_cache.py`: official compatible narrow import/shader cache (budget guard), `Tools/Invoke-WindowsSmoke.ps1`: actual WARP + development probes, `Tools/Invoke-LauncherInstallSmoke.ps1`: isolated native launcher regression on disposable Windows CI. Source compile ≠ real Unity execution. See Docs/PROGRESS.md.

## Update02 verified source
- `Computer/Formats/` — реальная логика/UGUI двухслойного A/B, local match review и Q&A; `Audio/Formats/` — отдельно лицензированные/авторские WAV+workshop bank, metrics/validation; `Simulation/StreamSession.Formats.cs` + `FormatRecap.cs` и `Persistence/CareerDiary.cs` — единственная simulation/persistence запись, schema v4. Интегральный source checkpoint 1588d3d, actual native play ещё предстоит. Не дублировать clock, ledger, viewer identity в будущих desktop/OBS/scenes.

## Нативный рабочий стол, камера и переносимая установка

- `Computer/StudioRoomFeed.cs` захватывает действительный вид из закреплённой линзы. `Workstation/StudioPerformerMotion.cs` отвечает за позу, `MonitorDiffuseEmission.cs` освещает сцену от реально установленных экранов. `Player/ApartmentPlayerProbe.Presenter.cs` сохраняет три реальных кадра одной камеры. Описание: [ракурсы](NATIVE_WEBCAM_POSE.md), [свет](PHYSICAL_MONITOR_LIGHT.md).
- `Computer/ComputerDesktop.WindowShell.cs` и `DeskShellSkin.cs` — оболочка; `StreamerDesktopProbe*.cs` проверяет реальные Graphics и указатель. Наличия именованной кнопки в иерархии недостаточно.
- `Persistence/PortableCareerPaths.cs` и `StandaloneCareerPaths.cs`: соседняя или обычная карьера. `Workstation/StudioAvatarPath.cs` разрешает необязательную локальную модель только в обычной игре. [Две независимые нативные проверки](PORTABLE_PLAYER_ACCEPTANCE.md) не читают пользовательские файлы, не наделяют старые сборки новым маркером.
- Поведение выпущенного portable-лаунчера, его публичные SHA и граница ручного подтверждения Windows: [квитанция](LAUNCHER_121_PUBLIC_RECEIPT.json). Способ публикации последующих игр: [ORDINARY_GAME_RELEASE.md](ORDINARY_GAME_RELEASE.md). Реальный номер доступной игры определяет `Launcher/release-signal.json`, не новое содержимое main.
