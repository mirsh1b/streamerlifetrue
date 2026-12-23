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

