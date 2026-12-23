# Проверка в бесплатных облачных runner'ах

## Автоматические source-checks

На открытом GitHub-репозитории используем стандартный `ubuntu-latest` GitHub-hosted runner; стандартные публичные runner'ы бесплатны, GPU/larger runners не запрашиваем. [GitHub: runner reference](https://docs.github.com/en/actions/reference/runners/github-hosted-runners), [billing](https://docs.github.com/en/actions/concepts/billing-and-usage).

`python3 Tools/verify_project.py` проверяет структуру Assets, метаданные GUID, версии, регистрацию сцены и отсутствие временных каталогов. `--require-startup` используется для готового старта. Это быстрый автоматический контроль исходников, **не запуск Unity**.

Чистые правила эфира и сохранения, а также launcher updater проверяются своими .NET 8 executable harness на стандартном runner без Unity/личных профилей. Для source-checks секреты не нужны. При необходимости extended pacing запускается вручную с long_domain=true. Unity игнорирует папку Tests~: https://docs.unity.com/en-us/engine/6000.7/manual/get-started/project-configuration/special-folders .

## Реальный Unity Player build

Unity Editor и Player требуют легитимной лицензии. Unity Personal активируется через Unity Hub с аккаунтом владельца. Текущий GameCI CLI **v0.1.85** (официальный release 22.12.2026) поддерживает новый Personal account-only mode: [activation code](https://github.com/game-ci/cli/blob/v0.1.85/dist/platforms/ubuntu/steps/activate.sh) / [credential resolution](https://github.com/game-ci/cli/blob/v0.1.85/dist/platforms/ubuntu/steps/licensing_method.sh). Он получает реальное Personal место через Unity licensing service с учётными данными владельца и возвращает его; machine-bound .ulf для этого пути не требуется, старые руководства могут отставать. [Unity license management](https://docs.unity.com/en-us/hub/manage-license), [GameCI builder](https://game.ci/docs/github/builder/). Не использовать entitlement XML, серийники, обходы или выдуманные лицензии.

Реальная Windows x64 Mono сборка возможна на стандартном Linux CPU runner с соответствующим Windows support module. Проверка её графики/управления выполняется отдельно на Windows с подходящей видеокартой. CPU/offline арт-превью могут оценивать композицию, но не подтверждают HDRP, FPS и игровой вид.

### Один раз для владельца (без платного runner)
1. Активировать бесплатный Personal в Unity Hub на своём аккаунте, если вы соответствуете его условиям. Выйти из Hub перед CI, чтобы не удерживать единственное активное место.
2. В [GitHub Actions secrets](https://github.com/mirsh1b/streamerlifetrue/settings/secrets/actions) самим добавить только `UNITY_EMAIL` / `UNITY_PASSWORD` для того же Unity ID. Не передавать эти данные ассистентам, в чат, Git, лог или документ. Workflow проверяет только наличие значений.
3. После полной интеграции исходников открыть [Actions](https://github.com/mirsh1b/streamerlifetrue/actions), выбрать `Unity Windows x64 (licensed)`, ветку main и Run workflow. Для файла, который нужно проверить на Windows, поставить upload_artifact=true (1 день хранения; никакая публичная GitHub Release не создаётся). Сборка использует pinned builder v6, CLI v0.1.85 и фактически проверенный доступный `unityci/editor:ubuntu-6000.7.1f1-windows-mono-4.0.0`.
4. Если Unity требует MFA/device approval или отклоняет entitlement, не обходить проверку. Легальный запасной вариант: установить Unity Editor 6000.7.1f1 + Windows Build Support (Mono) через собственный активированный Hub, открыть репозиторий и Tools → Streamer Life True → Build Windows x64; см. Docs/QA.md. Стандартный CI не доказывает Windows/GPU playtest.

### Реальный preflight лицензии
[Run 51402007642](https://github.com/mirsh1b/streamerlifetrue/actions/runs/51402007642) завершён SUCCESS: секреты присутствуют, GameCI получил Personal seat, минимальный Unity Editor 6000.7.1f1 вывел `UNITY_PERSONAL_PREFLIGHT_EDITOR_READY 6000.7.1f1`, место возвращено. Это не импорт самой игры. Не создавать дополнительные секреты/активации без необходимости.

Первая интеграция файла Windows workflow в trusted main автоматически запускает нативную сборку; обычные изменения игрового кода не запускают новые лицензионные джобы. Повторить вручную через Run workflow.

## Раздельная публикация game/launcher
- `Launcher Windows x64 (verified release)`: первая trusted-main интеграция публикует только точную оригинальную пару лаунчера 1.1.2 из immutable artifact commit fbea164367cae503f8334b03a6fb2a1cc29a8286 ветки artifacts/launcher-1.1.2. Исходный commit 73b2621d93f00bd1ca0f872461d7d8dadf81c957 является предком main; ZIP 84915 байт, SHA256 0351aab2bc1daf6ce8bd2363c4f571069a5857df870aebb87e8da6ed5e5ee528, ровно тот же архив, который был независимо проверен (55/55 с реальным PE). Не перепаковывать эту версию. CI читает уже проверенный EXE и повторяет updater tests, не исполняя Windows UI. Будущая новая версия: ручной выбор build-current-main, фактический MSBuild, тесты, упаковка по реальной AssemblyVersion. Отдельный тег `launcher-$version`, два только launcher assets, без game ZIP. Native Windows GUI не сертифицирован этим runner.
- `Game Windows x64 (publish verified candidate)`: после SUCCESS нативного Windows build и появления фактического artifact запустить вручную с его run ID. По умолчанию do-not-publish; выбрать только фактически подтверждённый уровень Windows smoke или явный technical candidate для Windows testing. Валидация API происхождения (trusted main, настоящий успешный unity-windows workflow), исходного SHA, digest, PE/ZIP и файла notices; distinct тег `game-$version`. До нативного Windows GPU/PlayMode/сквозного теста нельзя заявлять стабильный финальный релиз. Повторный тег/архив не заменяются. Обычный GitHub release нужен существующему безопасному updater, title/notes явно маркируют preview.
- Оба workflow: standard free runner; build/verify read-only и publish job отдельно с contents:write; секреты Unity не используются при публикации. Ни реальные игровые деньги, ни приватные сейвы не входят в пакет.

Launcher 1.1.2 publish run 51406878195 SUCCESS, live release digest matched original. Native build uploads a narrowly scoped generated Unity config artifact (lockfile, actual HDRP assets and project settings) for review; do not commit generated caches, secrets, or blindly overwrite authored settings.

## Реальный Windows WARP smoke (не FPS)
После успешного trusted-main Unity build автоматически срабатывает `Windows runtime WARP smoke` (обычный бесплатный windows-latest runner, без Unity credentials). Он принимает только фактический успешный unity-windows artifact этого репозитория, повторно проверяет SHA/PE, запускает именно собранный Windows Player с официальными Unity 6000.7 флагами `-force-d3d11 -force-driver-type-warp` ([Unity docs](https://docs.unity.com/en-us/engine/6000.7/manual/unity-editor/command-line-arguments/player)), не `-nographics`. Logs/старт, 45 секунд жизни после D3D11, попытка захвата исключительно окна Player. Если настоящих пикселей нет, не публикуется пустая/поддельная картинка; не утверждать готовую графику. Это software renderer, не GPU производительность и не сквозной игровой PlayMode. Ручной dispatch также принимает ID уже успешного артефакта. 
