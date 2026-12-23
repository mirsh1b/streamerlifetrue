using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace StreamerLifeTrue
{
    internal sealed class ChatFeed
    {
        private static readonly string[] Hello = { "привет", "о, тут стрим", "вечер добрый", "как дела?",
            "зашёл на минутку", "всем тихого вечера", "привет из чата", "что сегодня сортируем?" };
        private static readonly string[] Returning = { "снова заглянул", "о, знакомая лента!", "прошлый раз было неплохо",
            "и сегодня лента?", "в прошлый раз не досмотрел", "узнал заставку" };
        private static readonly string[] Skill = { "вот это серия!", "неплохо пошло", "все по своим коробкам",
            "аккуратно получилось", "у тебя уже ритм появился", "на этой скорости непросто" };
        private static readonly string[] Miss = { "эх, чуть не успел", "это куда поехало?", "не страшно, следующая",
            "лента сегодня беспощадная", "главное не спешить", "почти поймал" };
        private static readonly string[] FixedAudio = { "теперь слышно нормально", "звук стал лучше", "вот сейчас хорошо",
            "о, перестало хрипеть" };
        private static readonly string[] Talk = { "кто ещё смотрит с работы?", "приятная игра на вечер",
            "вот бы мне реакцию побыстрее", "пока разглядел три формы", "смотрю и чай мешаю",
            "уже засмотрелся", "лента гипнотизирует", "последняя коробка была бы мне не по зубам" };
        private static readonly string[,] Questions = {
            { "Куда треугольник кидать?", "В жёлоб со значком треугольника." },
            { "По цвету или по форме сортируешь?", "По форме, цвет помогает ориентироваться." },
            { "А ошибка эфир заканчивает?", "Нет, лента едет дальше." },
            { "Зачем эта коробка подсвечена?", "Её можно отсортировать в рабочей зоне." },
            { "Ты давно играешь в эту штуку?", "Пока привыкаю к скорости." },
            { "Можно без мыши?", "Да, тут клавиши 1, 2 и 3." },
            { "Что дальше, ещё серию?", "Попробую не сбиться." },
            { "В чате тихо сегодня?", "Канал пока небольшой, осваиваюсь." }
        };
        private readonly StreamRandom _rng;
        private readonly List<ChatMessage> _messages = new List<ChatMessage>();
        private readonly ReadOnlyCollection<ChatMessage> _view;
        private readonly HashSet<string> _used = new HashSet<string>();
        private int _nextId = 1;
        private int _lastLineTick = -100;
        private int _nextQuestionTick = 220;
        private bool _hasOpenComplaint;
        public IReadOnlyList<ChatMessage> Messages => _view;
        public StreamQuestion Question { get; private set; }
        public int Answers { get; private set; }
        public int MissedQuestions { get; private set; }
        public int AudioComplaints { get; private set; }
        public int AudioRecoveries { get; private set; }

        public ChatFeed(int seed)
        {
            _rng = new StreamRandom(unchecked(seed ^ 0x3379ABCC));
            _view = _messages.AsReadOnly();
        }

        public void Tick(int tick, AudienceModel audience, MicQuality quality)
        {
            if (Question != null)
            {
                Question.SecondsLeft = Math.Max(0, (Question.Deadline - tick) / (double)StreamRules.TickRate);
                if (tick >= Question.Deadline || !audience.IsActive(Question.Viewer))
                {
                    Question = null;
                    MissedQuestions++;
                    audience.AddEngagement(-0.13);
                    _nextQuestionTick = tick + 180 + _rng.Next(120);
                }
            }
            if (audience.Count == 0 || Question != null) return;
            if (tick >= _nextQuestionTick && tick < StreamRules.DurationSeconds * StreamRules.TickRate - 220)
            {
                int viewer = audience.SelectActive(_rng);
                string text = null;
                string reply = null;
                bool audio = false;
                if (quality == MicQuality.Quiet)
                {
                    text = ChooseUnused(new[] { "можно голос чуть громче?", "звук еле слышно", "микрофон тиховат" });
                    reply = "Сейчас поправлю уровень.";
                    audio = text != null;
                }
                else if (quality == MicQuality.Clipping)
                {
                    text = ChooseUnused(new[] { "звук перегружен, убавь немного", "голос хрипит", "микрофон клипует" });
                    reply = "Сейчас проверю уровень.";
                    audio = text != null;
                }
                if (text == null)
                {
                    int offset = _rng.Next(Questions.GetLength(0));
                    for (int i = 0; i < Questions.GetLength(0); i++)
                    {
                        int index = (i + offset) % Questions.GetLength(0);
                        if (_used.Contains(Questions[index, 0])) continue;
                        text = Questions[index, 0];
                        reply = Questions[index, 1];
                        break;
                    }
                }
                if (text != null)
                {
                    if (audio) { AudioComplaints++; _hasOpenComplaint = true; }
                    Question = new StreamQuestion(_nextId, viewer, AudienceModel.Nick(viewer),
                        text, reply, audio, tick + 140 + _rng.Next(41));
                    Question.SecondsLeft = (Question.Deadline - tick) / (double)StreamRules.TickRate;
                    Add(tick, Question.Nick, text);
                    _nextQuestionTick = Question.Deadline + 140;
                }
                else _nextQuestionTick = tick + 200;
            }
            else if (tick % 150 == 0 && tick - _lastLineTick >= 130 && _rng.Unit() < 0.52)
                Comment(tick, audience, Talk);
        }

        public bool Answer(int tick, AudienceModel audience)
        {
            if (Question == null || tick >= Question.Deadline || !audience.IsActive(Question.Viewer)) return false;
            Add(tick, "Вы", Question.Reply, false);
            Question = null;
            Answers++;
            audience.AddEngagement(0.22);
            _nextQuestionTick = tick + 170 + _rng.Next(120);
            return true;
        }

        public void Joined(int tick, AudienceModel audience, int viewer)
        {
            if (tick - _lastLineTick < 85 || _rng.Unit() > 0.27 || !audience.IsActive(viewer)) return;
            string line = ChooseUnused(audience.IsReturning(viewer) ? Returning : Hello);
            if (line != null) Add(tick, AudienceModel.Nick(viewer), line);
        }

        public void Sorted(int tick, AudienceModel audience, bool success, int streak)
        {
            if (audience.Count == 0 || tick - _lastLineTick < 110) return;
            if (success && streak > 0 && streak % 5 == 0) Comment(tick, audience, Skill);
            else if (!success && _rng.Unit() < 0.22) Comment(tick, audience, Miss);
        }

        public void OnAudioChanged(int tick, AudienceModel audience, MicQuality old, MicQuality current)
        {
            if (old == current || current != MicQuality.Normal || !_hasOpenComplaint) return;
            _hasOpenComplaint = false;
            AudioRecoveries++;
            audience.AddEngagement(0.17);
            if (audience.Count > 0) Comment(tick, audience, FixedAudio, true);
        }

        public void Donation(int tick, int viewer, int amount)
        {
            // Donation occurs only from an active simulated watcher and the amount comes from economy.
            Add(tick, AudienceModel.Nick(viewer), "Поддержал эфир на " + StreamRules.Rubles(amount), false);
        }

        public void Followed(int tick, int viewer)
        {
            // Follow messages are also real, but throttle ordinary lines to avoid burying a question.
            if (tick - _lastLineTick >= 60)
                Add(tick, AudienceModel.Nick(viewer), "Подписался", false);
        }

        private void Comment(int tick, AudienceModel audience, string[] pool, bool urgent = false)
        {
            if (audience.Count == 0 || (!urgent && tick - _lastLineTick < 90)) return;
            string line = ChooseUnused(pool);
            if (line != null) Add(tick, AudienceModel.Nick(audience.SelectActive(_rng)), line);
        }

        private string ChooseUnused(string[] pool)
        {
            int start = _rng.Next(pool.Length);
            for (int i = 0; i < pool.Length; i++)
            {
                string text = pool[(start + i) % pool.Length];
                if (!_used.Contains(text)) return text;
            }
            return null;
        }

        private void Add(int tick, string nick, string text, bool markUsed = true)
        {
            if (markUsed) _used.Add(text);
            _messages.Add(new ChatMessage(_nextId++, nick, text, tick / (double)StreamRules.TickRate));
            if (_messages.Count > 22) _messages.RemoveAt(0);
            _lastLineTick = tick;
        }
    }
}
