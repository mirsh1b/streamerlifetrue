using System;
using UnityEngine;

namespace StreamerLifeTrue
{
    internal enum ShellPage { Hidden, Title, Pause, ReplaceCareer, Quit, Settings, Display, Audio, Access }

    internal sealed class ApartmentMenus
    {
        readonly ApartmentOverlay view;
        readonly ApartmentGameFlow flow;
        readonly ApartmentPreferences prefs;
        ShellPage settingsFrom, quitFrom;
        public ShellPage Page { get; private set; }

        public ApartmentMenus(ApartmentGameFlow game, ApartmentOverlay ui, ApartmentPreferences options)
        { flow = game; view = ui; prefs = options; }
        public void Close() { Page = ShellPage.Hidden; view.Close(); }
        public void Title() { Page = ShellPage.Title; Render(); }
        public void Pause() { Page = ShellPage.Pause; Render(); }
        public void Quit() { if (Page != ShellPage.Quit) quitFrom = Page; Page = ShellPage.Quit; Render(); }
        public void Refresh() { if (Page != ShellPage.Hidden) Render(); }

        public void Back()
        {
            switch (Page)
            {
                case ShellPage.Title: Quit(); break;
                case ShellPage.Pause: flow.ResumePlay(); break;
                case ShellPage.ReplaceCareer: Title(); break;
                case ShellPage.Quit:
                    if (quitFrom == ShellPage.Hidden || quitFrom == ShellPage.Pause) { flow.ResumePlay(); break; }
                    Page = quitFrom; Render(); break;
                case ShellPage.Settings: prefs.Save(); Page = settingsFrom; Render(); break;
                case ShellPage.Display: case ShellPage.Audio: case ShellPage.Access:
                    prefs.Save(); Page = ShellPage.Settings; Render(); break;
            }
        }

        void Settings() { settingsFrom = Page; Page = ShellPage.Settings; Render(); }
        void Go(ShellPage next) { Page = next; Render(); }
        void Render()
        {
            var service = flow.Career;
            switch (Page)
            {
                case ShellPage.Title:
                    string notice = service.LoadStatus == CareerLoadStatus.Invalid ?
                        "Не удалось прочитать сохранение. Можно начать заново; существующие данные не будут заменены без подтверждения." :
                        service.LoadStatus == CareerLoadStatus.Recovered ? "Сохранение восстановлено из резервной копии." :
                        "За окном медленно темнеет. Самое время выйти в эфир.";
                    view.Open("Streamer Life", notice);
                    view.Button("Продолжить", flow.ContinuePlay, service.HasSave);
                    view.Button("Новая карьера", () =>
                    {
                        if (service.LoadStatus == CareerLoadStatus.Missing) flow.StartCareer(false);
                        else Go(ShellPage.ReplaceCareer);
                    });
                    view.Button("Настройки", Settings);
                    view.Button("Выйти из игры", Quit); break;
                case ShellPage.ReplaceCareer:
                    view.Open("Начать сначала?", "Текущий вечер, история эфиров и покупки будут заменены. Настройки останутся.");
                    view.Button("Назад", Title);
                    view.Button("Да, начать новую карьеру", () => flow.StartCareer(true)); break;
                case ShellPage.Pause:
                    bool live = service.ActiveSession != null;
                    view.Open("Пауза", live ? "Эфир приостановлен. Зрители и игра на экране подождут." : "Игра приостановлена.");
                    view.Button("Вернуться", flow.ResumePlay);
                    if (live) view.Button("Завершить эфир", flow.FinishAndResume);
                    view.Button("Настройки", Settings);
                    if (!live) view.Button("В главное меню", flow.ReturnToTitle);
                    view.Button("Выйти из игры", Quit); break;
                case ShellPage.Quit:
                    bool active = service.ActiveSession != null;
                    view.Open("Выйти из игры?", active ?
                        "Эфир ещё идёт. Без итога награда за него не сохранится. Завершённые эфиры и покупки уже сохранены." :
                        "Завершённые эфиры и покупки уже сохранены.");
                    view.Button("Назад", Back);
                    if (active) view.Button("Завершить эфир и выйти", () => flow.ConfirmQuit(true));
                    view.Button(active ? "Выйти без итога" : "Выйти", () => flow.ConfirmQuit(false)); break;
                case ShellPage.Settings:
                    view.Open("Настройки");
                    view.Button("Изображение", () => Go(ShellPage.Display));
                    view.Button("Звук", () => Go(ShellPage.Audio));
                    view.Button("Управление и доступность", () => Go(ShellPage.Access));
                    view.Button("Назад", Back); break;
                case ShellPage.Display:
                    view.Open("Изображение");
                    view.Button("Режим: " + (prefs.ScreenMode == 0 ? "без рамок" : "оконный"), () =>
                    { prefs.ScreenMode = 1 - prefs.ScreenMode; flow.ApplyDisplaySettings(); Render(); });
                    string resolution = new[] { "экран", "1280 × 720", "1920 × 1080" }[prefs.Resolution];
                    view.Button("Разрешение: " + resolution, () =>
                    { prefs.Resolution = (prefs.Resolution + 1) % 3; flow.ApplyDisplaySettings(); Render(); });
                    string rate = new[] { "30", "60", "по монитору" }[prefs.FrameLimit];
                    view.Button("Кадры в секунду: " + rate, () =>
                    { prefs.FrameLimit = (prefs.FrameLimit + 1) % 3; prefs.ApplyFrameBudget(); prefs.Save(); Render(); });
                    view.Button("Назад", Back); break;
                case ShellPage.Audio:
                    view.Open("Звук");
                    view.Slider("Общая громкость", prefs.Master, 0, 1, true,
                        v => { prefs.Master = v; flow.ApplyVolumes(); });
                    view.Slider("Комната и шаги", prefs.Room, 0, 1, true,
                        v => { prefs.Room = v; flow.ApplyVolumes(); });
                    view.Slider("Рабочий стол и сигналы", prefs.Interface, 0, 1, true,
                        v => { prefs.Interface = v; flow.ApplyVolumes(); });
                    view.Button("Назад", Back); break;
                case ShellPage.Access:
                    view.Open("Управление", "WASD — шаг   ·   Мышь — взгляд   ·   E — действие   ·   F2 — вид ПК   ·   Esc — назад");
                    view.Slider("Чувствительность мыши", prefs.Sensitivity, .3f, 4f, false, v => { prefs.Sensitivity=v; flow.ApplyLookSensitivity(); });
                    view.Button("Размер текста: " + Mathf.RoundToInt(prefs.TextScale * 100) + "%", () =>
                    { prefs.TextScale = prefs.TextScale < 1.1f ? 1.15f : prefs.TextScale < 1.25f ? 1.3f : 1f; Present(); });
                    view.Button("Высокая контрастность: " + Toggle(prefs.HighContrast), () =>
                    { prefs.HighContrast = !prefs.HighContrast; Present(); });
                    view.Button("Меньше движения: " + Toggle(prefs.ReducedMotion), () =>
                    { prefs.ReducedMotion = !prefs.ReducedMotion; Present(); });
                    view.Button("Назад", Back); break;
            }
            view.FinishLayout();
        }
        void Present() { prefs.Save(); flow.ApplyPresentationSettings(); Render(); }
        static string Toggle(bool value) => value ? "вкл." : "выкл.";
    }
}
