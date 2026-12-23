# Ход работ / handoff — 2026-12-23 UTC
Цель: один вертикальный срез «После шести» в отдельном репозитории mirsh1b/streamerlifetrue. Владелец разрешил коммиты в feature-ветки и интеграцию проверенных работ в main. Не работать в других репозиториях.

## Зафиксированная первая интеграция исходников

| Зона / владелец | Точная ветка и checkpoint | Реализовано; проверка и ограничения |
|---|---|---|
| Инфраструктура — интегратор | main e0403718b95e640cd6c267bfc8bb4bd89a9c4f2f → feature/integration-candidate | Легитимный Personal preflight [51402007642](https://github.com/mirsh1b/streamerlifetrue/actions/runs/51402007642): SUCCESS, реальный Editor 6000.7.1f1 запустился, seat возвращён. Композиция, сцена, HDRP setup, тесты, Windows workflow. Полный native импорт/Player ещё не подтверждён. |
| Интерьер — арт окружения | feature/apartment-art-hdrp ee4973551258cb634ec07bb7ebe5a103956ad94e | 11 spatial packs, 178995 tris, 42 PBR материала / 43 карты; 495/495 rays blocked, на самом деле шторы закрыты, без наружного мира. 7× ускорение декодирования в .NET microbenchmark, не Unity load. Managed компиляция 0/0. |
| Техника/звук — арт техники | feature/workstation-audio cec29d0b39f1c08efed9df46bf96f56350ee79c6 | 16 мешей / 21 surface, правильные UV экрана, LOD, физические коллайдеры, 39 PCM, реальные модели/лицензии, Editor-native gate написан и скомпилирован (ещё не запущен). |
| Симуляция и сейв — simulation | feature/streamer-simulation 8517c691bb6d610810b0cad1e099f29aa87a908a | Реальные правила эфира/FPS, кошелёк/комиссии ₽, честный рост, сохранение/повтор транзакций, микрофон, отдельные очки арены. Repo-contained netstandard2.1 C#9 0/0; 1,152,848 проверок чистой логики long-run PASS у разработчика. |
| ПК/FPS — UI | feature/pc-ui-minigame 67a59e47c30d2ca9b8a0f9b3f262074566541b50 | 3D FPS в RenderTexture, шесть оригинальных локальных арен, интерфейс/чат/игровые апгрейды, Cyrillic/₽ OFL шрифты. 44903 проверки геометрии и чистых правил; managed 0/0; реальный UI/пиксели ещё требуют запуска. |
| Передвижение/ввод — player | feature/player-gameflow ab98f007e8d6248f2474a26a315b8996f493ebb9 | Настоящие raycast/collision/посадка, доступность, сейв/коробка/установка, экран согласован с физическим стеклом/FOV. 356 численных проверок и managed 0/0; Unity Game View не выполнен. |
| Лаунчер — player | main c65952a (feature/compact-launcher 9b625c56f2b95d48870376e826f4659621a79964) | 1.1.0, 39/39 воспроизведены с реальным Win64 PE32+; ZIP 76222 байта SHA256 63614646c68ceccde0acfd7563723f7e90d7717f6da7ca0185fdb1735de926c7. Windows UI не запущен; нет игрового релиза. |

**Проверки:** официальные package.json архива 6000.7.1f1/d6f3d73be958; HDRP 17.7.0 / Core17.7.0 / uGUI2.7.0 / Test Framework1.9.0. Локально официальные UnityEngine/Editor DLL + оригинальный HDRP Runtime собраны как managed-референсы; тесты компиляции не равны Unity import/graphics. Лицензия Personal теперь проверена авторизованным workflow, GPU Windows по-прежнему не доступен здесь.

**Не объявлять готовым:** полный Unity import, нативные EditMode/PlayMode тесты, Windows player, графические сравнения/FPS, сквозной ручной игровой вечер. CPU/DCC рендеры не являются кадрами Unity. Релиз игры отсутствует.

## Следующая работа / точный запуск
1. Интегратор проверяет exact feature/integration-candidate: `python3 Tools/verify_project.py --require-startup`, `dotnet build Assets/StreamerLife/Simulation/Tests~/Compatibility/DomainCompatibility.csproj -c Release`, `dotnet run --project Assets/StreamerLife/Simulation/Tests~/SimulationSmoke.csproj -c Release` и `dotnet run --project Launcher/Tests/LauncherChecks.csproj -c Release`; пакетные тесты `python3 Tools/test_package_game_release.py`. При реальном провале исправить совместно с владельцем модуля; only fast-forward main.
2. Запустить [Unity Windows x64 (manual, licensed)](https://github.com/mirsh1b/streamerlifetrue/actions/workflows/unity-windows.yml) на main, upload_artifact=true. Бесплатный обычный runner. Native asset validation, strict Windows build, ZIP и манифест как Actions artifact, ещё не GitHub Release. Не публиковать бинарник без реального Windows boot, управления и визуального теста.
3. Реальные Unity Editor EditMode/PlayMode и Game View, затем Windows 720p/1080p и сквозной путь эфир→итог→кошелёк→коробка→новый микрофон→reload; см. Docs/QA.md. Коммитить реально сгенерированный packages-lock.json и HDRP settings после проверки, а не угадывать.
4. Дополнительные указания владельца — 6 оттенков стен, выбор отделки стола, физическая поза микрофона — в активных feature ветках, после стабильного первого кандидата. Не добавлять сцену двора, переключатель штор, голод/сон или реальные платежи.

AGENTS.md содержит все устойчивые требования. Каждый модульный агент сохраняет WIP в своей feature-ветке примерно каждые 5 минут, передаёт точный checkpoint SHA и ограничения. Интегратор обновляет этот файл и DEVELOPMENT_MAP.md после реальной интеграции/проверки. Не записывать секреты.
