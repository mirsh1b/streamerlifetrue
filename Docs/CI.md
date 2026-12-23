# Проверка в бесплатных облачных runner'ах

## Автоматические source-checks

На открытом GitHub-репозитории используем стандартный `ubuntu-latest` GitHub-hosted runner; стандартные публичные runner'ы бесплатны, GPU/larger runners не запрашиваем. [GitHub: runner reference](https://docs.github.com/en/actions/reference/runners/github-hosted-runners), [billing](https://docs.github.com/en/actions/concepts/billing-and-usage).

`python3 Tools/verify_project.py` проверяет структуру Assets, метаданные GUID, версии, регистрацию сцены и отсутствие временных каталогов. `--require-startup` используется для готового старта. Это быстрый автоматический контроль исходников, **не запуск Unity**.

Чистые правила эфира и сохранения, а также launcher updater проверяются своими .NET 8 executable harness на стандартном runner без Unity/личных профилей. Для source-checks секреты не нужны. При необходимости extended pacing запускается вручную с long_domain=true. Unity игнорирует папку Tests~: https://docs.unity.com/en-us/engine/6000.7/manual/get-started/project-configuration/special-folders .

## Реальный Unity Player build

Unity Editor и Player требуют легитимной лицензии. Unity Personal активируется через Unity Hub с аккаунтом владельца. Поддерживаемый способ GitHub Actions — [GameCI activation](https://game.ci/docs/github/activation/) и [builder](https://game.ci/docs/github/builder/); для Personal нужно самостоятельно безопасно настроить требуемые секреты в GitHub. Не вставлять пароль или лицензию в чат, файл, Actions log или коммит. Не использовать обходы активации. Официальный Windows Mono GameCI image 6000.7.1f1 доступен: `unityci/editor:ubuntu-6000.7.1f1-windows-mono-4.0.0` (проверено по Docker Hub tag metadata). Workflow сборки не запущен: требуется легитимная активация/секреты. Это не обещание, что runner disk/Unity import уже прошли.

Реальная Windows x64 Mono сборка возможна на стандартном Linux CPU runner с соответствующим Windows support module. Проверка её графики/управления выполняется отдельно на Windows с подходящей видеокартой. CPU/offline арт-превью могут оценивать композицию, но не подтверждают HDRP, FPS и игровой вид.
