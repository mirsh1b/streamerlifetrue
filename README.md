# Streamer Life

Небольшой офлайн-симулятор начинающего российского стримера. Одна квартира-студия, вид от первого лица, первый эфир, локальный чат, локальная FPS-арена, игровой доход в рублях, компьютер с Physical/Focus, офлайн-браузер и физическая установка техники. Настольной лампы нет, окно всегда закрыто шторами. Пять категорий отделок и реальные коврики — в исходной реализации; [статус native build](Docs/PROGRESS.md).

## Техническая база

- Unity **6000.7.1f1 LTS**, C#, HDRP 17.7.0.
- Целевой выпуск: Windows x64, мышь/клавиатура.
- Никаких реальных трансляций, регистраций, платежей, камеры, микрофона пользователя или внешних AI API.

Технический идентификатор репозитория и файлов — Streamer Life True; видимое название игры — Streamer Life. Репозиторий в активной разработке. Пакеты и исходники можно импортировать в указанную версию Unity. Начальная сцена: `Assets/StreamerLife/Scenes/Apartment.unity`. Откройте корень проекта в Unity 6000.7.1f1, дождитесь импорта и выполните Tools → Streamer Life True → Open startup scene. Конфигурация создаёт настоящий HDRP Asset средствами Editor API. Лицензия Personal проверена отдельным реальным Editor probe; полный импорт/Windows-сборка и Game View пока **не проверены**. Подробности и следующий шаг: [Docs/PROGRESS.md](Docs/PROGRESS.md), [Docs/CI.md](Docs/CI.md).

Версии: [Unity 6000.7.1f1](https://unity.com/releases/editor/whats-new/6000.7.1f1), [HDRP 17.7.0](https://docs.unity3d.com/Packages/com.unity.render-pipelines.high-definition@17.7/manual/index.html), [uGUI 2.7.0](https://docs.unity3d.com/Packages/com.unity.ugui@2.7/index.html).

## Отдельный лаунчер для Windows

Исходники и тесты компактного лаунчера находятся в [Launcher/](Launcher/README.md). Лаунчер проверяет только официальный GitHub Releases данного репозитория, SHA-256 и полный состав Windows x64 Unity-сборки. Его наличие **не означает, что игровой билд уже выпущен**. Без реального подходящего релиза скачивание недоступно.

**Лаунчер 1.1.2:** [официальный выпуск и скачивание](https://github.com/mirsh1b/streamerlifetrue/releases/tag/launcher-1.1.2), точная пара ZIP/manifest, 55/55 updater tests с реальным PE. Native Windows GUI не сертифицирован CI; реальный игровой релиз пока отсутствует.
