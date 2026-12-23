# Быстрые Windows-сборки без снижения качества

**Цель:** ускорить повторные сборки Unity 6000.7.1f1 / HDRP 17.7 / Windows x64 Mono / DX11. Графический pipeline, набор сцен, shader variants, build flags и проверка полного ZIP не облегчены. Никаких платных runner, Accelerator-сервера или увеличения оплачиваемого cache limit. Нативный билд вызывается вручную на проверенной main (Run workflow) либо намеренным обновлением самого файла Unity workflow на main для запуска очередной сборки; один лицензированный job за раз. Обычные изменения README, Launcher, Docs и исходников не запускают новый Unity Editor автоматически.

## Измеренный baseline без кеша
[Job 158842365521 / run 51407415083](https://github.com/mirsh1b/streamerlifetrue/actions/runs/51407415083/job/158842365521) на df419efe действительно собрал 145 425 116 байт, но исходная упаковка не принимала сжатый data.unity3d. Ошибка упаковки не включена в оценку Unity времени.

| Интервал в логе | Факт |
| --- | --- |
| 18:31:52.474–18:45:02.799 UTC | GameCI builder целиком: 790.3 s (13 мин 10 сек) |
| InitialRefreshV2 | 152.966 s |
| 18:36:39.458–18:44:21.853 UTC | Интервал первой и последней записи Compiling shader: 462.4 s (~7 мин 42 сек); не чистое измерение CPU |
| Лог shader passes | 645 строк Local cache hits, все 0; 255 записей Compiling shader |

Самая дорогая часть — повторные импорты и компиляция вариантов HDRP. Однократно заполненный cache должен уменьшить работу; численное ускорение **не измерено**, пока не будут сопоставлены две реальные сборки. Даже cache hit не означает, что весь билд можно пропустить: остаются валидация, script compile, упаковка, Docker image/activation, загрузка, новые варианты.

## Как используется кеш

- `workflow_dispatch` → `build_cache=reuse` по умолчанию. `cold` — без восстановления и сохранения любого из обоих кешей, для диагностики и отдельной чистой проверки перед стабильным выпуском. Первый reuse на пустом CI cache — холодный билд плюс сохранение, может быть немного дольше.
- GitHub Actions cache v4.3.0 pinned SHA `0057852bfaa89a56745cba8c7296529d2fc39830`; два независимых allowlist. Shader cache: `Library/ShaderCache`. Import cache: группа `Library/Artifacts`, `Library/ArtifactDB`, `Library/SourceAssetDB` и опциональный `Library/assetDatabase.info`. Неполная группа отбрасывается и Unity регенерирует её.
- Ключи включают pinned Unity editor/revision, Linux runner+x64/Windows target/Mono/DX11/HDRP, development или shipping профиль, хеш фактического содержимого tracked Packages/ProjectSettings, generated HDRP assets if tracked, проектный ProjectSetup и build workflow/cache policy, затем отдельный хеш импортируемых tracked Assets. Точное совпадение предпочитается; fallback только внутри ИДЕНТИЧНОЙ конфигурации и профиля при изменении контента. Unity проверяет свои content hashes; старые script assemblies/PlayerDataCache/Bee не подсовываются.
- Из cache исключены весь home, package registry data, license store, logs, Unity PackageCache, Build, player ZIP, сейвы, GI/Editor settings и credentials; не кешируется вся Library. Restore/save работают только в уже ограниченном trusted-main workflow. PR, fork и workflow_run не могут запускать этот privileged build. GitHub public cache читается форками: нельзя добавлять приватные данные в разрешённые directories; не путайте его с персональным хранилищем.
- До сохранения проверяется наличие целой группы, обычные файлы (без symlink/special), имена секретоподобных файлов, лимиты 700 MiB shader и 1500 MiB import необжатых данных, максимум 300 000 файлов. Актуальный общий cache storage репозитория читается только штатным GitHub token (actions: read). Общий объём + консервативный запас новой записи должен быть <8.5 GB; если API недоступно или лимит превышен, сохранение пропускается. Не меняем settings/limits и не удаляем старые записи. Cache eviction — штатная GitHub политика.
- Cache utilities и сервисные сбои не ослабляют Unity/archive/launcher проверки. При обычном cache miss Unity импортирует с нуля. Cache saves только после нативного успеха и проверенного архива; ошибка save не блокирует рабочую сборку. Raw player сохраняется до упаковки вместе с отдельным Build/RawPlayerProvenance.json (исходный SHA, Run ID, версия и тип build), не внутри shipping ZIP; при сбое упаковки возможно повторно упаковать тот же проверенный player без новой лицензированной сборки. Candidate ZIP уже сжат, upload использует compression-level 0 (без повторной бесполезной упаковки).
- Если оборванное восстановление оставило неполный import DB, удалить только разрешённую временную группу в fresh CI checkout. При упорной несовместимости запускать cold; изменить cache epoch после подтверждения бага, не отключать проверки или HDRP. Новый engine/image/target меняет compatibility hash и должен изменить явно обозначенный prefix.

## Проверка ускорения и качества

1. После объединения проверенного main выполнить обычный native run с reuse, запомнить job summary, cache sizes и факт save. Сохранить настоящий Windows candidate (первые build cache misses нормальны).
2. На следующем **нужном** проекту main build той же конфигурации проверить exact/fallback и local shader cache hits; сравнить editor duration, initial refresh, shader timestamps, job total включая restore/save. Не запускать отдельные дорогостоящие повторы ради процента и не использовать лишнюю Unity seat одновременно.
3. Проверка полного Windows archive обязательна как прежде, runtime smoke запускает настоящий Windows Player; release-качество требует визуального Windows GPU/PlayMode на реальных кадрах, независимо от cache hit. Не заявлять, что из-за cache игра стала быстрее на компьютере пользователя.
4. Если duration не сокращается (например, большой import cache медленно скачивается), сравнить размеры/время и отключить только import cache до следующего планового native build. Build с `cold` всегда доступен.

Локальные тесты (не нативная сборка): `python3 Tools/test_unity_build_cache.py`; ключи и config/profile isolation, неизменность от Launcher/Docs/игнорируемых test assets, неполные группы, ссылки, лимиты, отказ при неизвестном storage, immutable exact hit.

Официальные источники: [GameCI Builder caching](https://game.ci/docs/github/builder/#caching), [Unity — cache locations](https://docs.unity3d.com/Manual/build-cache-location-reference.html), [GitHub — cache scope, безопасность и included storage](https://docs.github.com/en/actions/reference/workflows-and-actions/dependency-caching), [actions/cache v4.3.0](https://github.com/actions/cache/tree/0057852bfaa89a56745cba8c7296529d2fc39830).
