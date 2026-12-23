# Карта проекта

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
