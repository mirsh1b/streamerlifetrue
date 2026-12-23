# Проверка в бесплатных облачных runner'ах

## Автоматические source-checks

На открытом GitHub-репозитории используем стандартный `ubuntu-latest` GitHub-hosted runner; стандартные публичные runner'ы бесплатны, GPU/larger runners не запрашиваем. [GitHub: runner reference](https://docs.github.com/en/actions/reference/runners/github-hosted-runners), [billing](https://docs.github.com/en/actions/concepts/billing-and-usage).

`python3 Tools/verify_project.py` проверяет структуру Assets, метаданные GUID, версии, регистрацию сцены и отсутствие временных каталогов. `--require-startup` используется для готового старта. Это быстрый автоматический контроль исходников, **не запуск Unity**.

Чистые правила эфира будут отдельно прогоняться на стандартном .NET SDK без лицензии Unity. Никаких секретов для source-checks не требуется.

## Реальный Unity Player build

Unity Editor и Player требуют легитимной лицензии. Unity Personal активируется через Unity Hub с аккаунтом владельца. Поддерживаемый способ GitHub Actions — [GameCI activation](https://game.ci/docs/github/activation/) и [builder](https://game.ci/docs/github/builder/); для Personal нужно самостоятельно безопасно настроить требуемые секреты в GitHub. Не вставлять пароль или лицензию в чат, файл, Actions log или коммит. Не использовать обходы активации. Workflow сборки пока не запущен, наличие совместимого GameCI image для 6000.7.1f1 проверяется до запуска.

Реальная Windows x64 Mono сборка возможна на стандартном Linux CPU runner с соответствующим Windows support module. Проверка её графики/управления выполняется отдельно на Windows с подходящей видеокартой. CPU/offline арт-превью могут оценивать композицию, но не подтверждают HDRP, FPS и игровой вид.
