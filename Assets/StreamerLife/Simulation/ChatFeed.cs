using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace StreamerLifeTrue
{
    internal sealed class ChatFeed
    {
        private static readonly string[] Hello = { "привет", "о, тут стрим", "вечер добрый", "как дела?",
            "зашёл на минутку", "всем тихого вечера", "привет из чата", "что сегодня сортируем?" };
        private static readonly string[] Returning = { "снова заглянул", "о, знакомая лента!", "прошлый раз тоже заглядывал",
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
        private static readonly string[] FpsHello = { "привет", "о, арена сегодня", "вечер добрый", "как дела?",
            "зашёл на минутку", "всем тихого вечера", "привет из чата", "какое лобби?" };
        private static readonly string[] FpsReturning = { "снова заглянул", "о, знакомая арена!", "прошлый раз было неплохо",
            "и сегодня Контур?", "в прошлый раз не досмотрел", "узнал заставку" };
        private static readonly string[] FpsSkill = { "хорошее попадание!", "вот это серия", "неплохая реакция",
            "чисто поймал", "сейчас уже увереннее", "вот это темп" };
        private static readonly string[] FpsMiss = { "эх, чуть не попал", "поторопился", "следующий заберёшь",
            "не спеши с прицелом", "мимо пошло", "почти поймал" };
        private static readonly string[] RoundWon = { "раунд твой!", "победа, красиво", "сильный финиш", "отлично отыграл" };
        private static readonly string[] RoundLost = { "эх, не хватило", "ещё один раунд", "ничего, отыграешься", "плотная концовка" };
        private static readonly string[] FpsTalk = { "смотрю и чай мешаю", "боты шустрые", "уже засмотрелся",
            "интересно на следующем лобби", "сейчас напряжённо", "тут реакция нужна" };
        private static readonly string[,] FpsQuestions = {
            { "Кредиты арены за что начисляют?", "За выигранные раунды внутри игры." },
            { "А это настоящие игроки?", "Нет, здесь локальные боты." },
            { "Как следующее лобби открыть?", "Нужны победы на текущей арене." },
            { "Ты давно играешь в эту штуку?", "Пока привыкаю к движению." },
            { "Что дальше, ещё раунд?", "Попробую удержать темп." },
            { "Что за модификаторы?", "Это улучшения внутри этой игры, не техника стримера." },
            { "Кредиты можно вывести?", "Нет, они только для этой игры." },
            { "В чате тихо сегодня?", "Канал пока небольшой, осваиваюсь." }
        };
        private static readonly string[] EntertainmentHello={"привет","вечер добрый","всем тихого вечера","зашёл на минутку"};
        private static readonly string[] EntertainmentReturning={"снова заглянул","узнал заставку","привет знакомому каналу"};
        private static readonly string[] EntertainmentTalk={"смотрю и чай мешаю","что там в коллекции?","сегодня свободный эфир","условия на экране видны"};
        private static readonly string[,] EntertainmentQuestions={
            {"Это настоящие деньги?","Нет, только вымышленные рубли карьеры."},
            {"Можно вывести приз?","Нет, коллекция не продаётся."},
            {"Где посмотреть условия?","Таблица открыта до подтверждения."},
            {"Что с повторным значком?","Он увеличивает счётчик коллекции."},
            {"Обязательно продолжать?","Нет, эфир можно завершить."},
            {"Это онлайн-сервис?","Нет, всё работает локально."}
        };
        private static readonly string[] PracticeTalk={"как идёт разбор?","интересная тема","смотрю и чай мешаю","тут нужен внимательный ответ"};
        private static readonly string[,] PracticeQuestions={{"Какой сейчас формат?","Разбираю локальные задания."},
            {"Есть ли настоящая запись трансляции?","Нет, работаю с фактическим локальным контекстом."},
            {"Можно выбрать другой формат позже?","Да, эфиры свободные."},
            {"А результат гарантирован?","Нет, всё зависит от фактических действий."}};
        private readonly HashSet<int> _banned;
        internal bool IsBanned(int id)=>_banned.Contains(id);
        internal bool HasVisibleAuthor(int id)=>id>=0 && _messages.Exists(m=>m.ViewerId==id);
        internal void ChangeBan(int viewerId,bool banned)
        {
            if(!banned){_banned.Remove(viewerId);return;}
            _banned.Add(viewerId);
            _messages.RemoveAll(m=>m.ViewerId==viewerId);
            // Moderation is not an ignored chat question and must not penalize engagement.
            if(Question!=null && Question.Viewer==viewerId)Question=null;
        }
        private readonly StreamRandom _rng;
        private readonly StreamRandom _phrases;
        // Bounded independent recent cache: a long-running channel doesn't retain a transcript.
        private readonly Queue<string> _recentWords = new Queue<string>();
        private readonly HashSet<string> _recentWordSet = new HashSet<string>();
        private bool _fps;
        private readonly bool _free;
        private static readonly string[] StudioHello={"привет!","здорова, как вечер?","загляну ненадолго","всем добрый","всем чаю"};
        private static readonly string[] StudioReturning={"снова здесь","о, вовремя зашёл","привет ещё раз","давно не заглядывал"};
        private static readonly string[] StudioTalk={"посижу в чате","я тут, слушаю","что у кого нового?","ща чай налью","нормально и без игры посидеть"};
        private static readonly string[,] StudioQuestions={{"Какой план на вечер?","Пока просто общаемся."},{"Чат видишь?","Да, читаю вас."},{"Можно без игры посидеть?","Конечно, не спешим."},{"Контур сегодня будет?","Могу включить его позже."},{"Почему без заставки?","Начнём с разговора."},
            {"Что тебе интереснее: читать чат или комментировать игру?","Когда общаемся, стараюсь не пропускать чат."},
            {"Ты готовишь темы или импровизируешь?","Намечаю пару тем, а дальше смотрю на разговор."},
            {"Где удобнее держать чат?","Мне нравится, когда текст рядом с предпросмотром."},
            {"Нравятся короткие эфиры?","Если есть о чём поговорить, короткий эфир тоже хороший."},
            {"Что первым делом проверяешь перед стартом?","Микрофон и то, что выводится в эфир."},
            {"Если пропущу эфир, где искать итоги?","Итоги моих выпусков остаются в дневнике."},
            {"Куда бы поставил второй экран?","Вбок, чтобы основной остался под игру."},
            {"Можно сегодня без соревнования?","Можно, запуск игры не обязателен."},
            {"Что тебя отвлекает во время стрима?","Когда приходится искать нужное окно."},
            {"Чат лучше читать сразу или после раунда?","Можно между раундами, чтобы не пропустить ни то ни другое."},
            {"В тёмной теме удобнее читать?","Мне проще, когда фон спокойный и текст контрастный."},
            {"Почему начал эфир с разговора?","Хотел поздороваться, а не сразу нырять в матч."},
            {"Как выбираешь название выпуска?","Пишу, чем собираюсь заняться, без обещаний лишнего."},
            {"Что делать, если в чате всего один человек?","Говорить с этим человеком. Пустой шум не нужен."},
            {"Как понять, что звук перегружен?","Посматриваю на индикатор и замечания в чате."},
            {"Ты следишь за онлайном каждую минуту?","Поглядываю, но стараюсь не вести эфир для одного счётчика."},
            {"Что меняешь в настройках чаще всего?","Проверяю уровень микрофона перед эфиром."},
            {"Можно просто смотреть молча?","Конечно. Писать не обязательно."},
            {"Как бы описал сегодняшний настрой?","Посиделки без гонки. Что обсудим?"}};
        internal void SwitchFreeSource(bool fps,int tick)
        {
            _fps=fps;
            // A prompt about an old source is not an unanswered question about the new source.
            Question=null; _nextQuestionTick=tick+170;
        }
        private readonly bool _entertainment;
        private readonly bool _practice,_suppressQuestions;
        private readonly List<ChatMessage> _messages = new List<ChatMessage>();
        private readonly ReadOnlyCollection<ChatMessage> _view;
        private readonly HashSet<string> _used = new HashSet<string>();
        private int _nextId = 1;
        private int _lastLineTick = -100;
        private int _nextQuestionTick = 220;
        private int _lastFreeQuestion=-1;
        private bool _hasOpenComplaint;
        public IReadOnlyList<ChatMessage> Messages => _view;
        public StreamQuestion Question { get; private set; }
        public int Answers { get; private set; }
        public int MissedQuestions { get; private set; }
        public int AudioComplaints { get; private set; }
        public int AudioRecoveries { get; private set; }

        public ChatFeed(int seed, bool fps, bool entertainment=false,string practiceFormat=null,bool free=false,IEnumerable<int> bans=null)
        {
            _phrases=new StreamRandom(unchecked(seed^0x73310ADD));
            _banned=bans==null?new HashSet<int>():new HashSet<int>(bans);
            _free=free;_fps = fps;_entertainment=entertainment;_practice=practiceFormat!=null;_suppressQuestions=practiceFormat=="channel_questions";
            _rng = new StreamRandom(unchecked(seed ^ 0x3379ABCC));
            _view = _messages.AsReadOnly();
        }

        public void Tick(int tick, AudienceModel audience, MicQuality quality)
        {
            if(_suppressQuestions)
            {
                if(audience.Count>0&&tick%150==0&&tick-_lastLineTick>=130&&_rng.Unit()<.52)
                    Comment(tick,audience,PracticeTalk);
                return;
            }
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
            if (tick >= _nextQuestionTick && (_free || tick < StreamRules.DurationSeconds * StreamRules.TickRate - 220))
            {
                int viewer = audience.SelectActive(_rng);
                if(IsBanned(viewer)){_nextQuestionTick=tick+50;return;}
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
                    string[,] pool = _entertainment?EntertainmentQuestions:_practice?PracticeQuestions:_fps ? FpsQuestions : _free ? StudioQuestions : Questions;
                    int offset = _rng.Next(pool.GetLength(0));
                    for (int i = 0; i < pool.GetLength(0); i++)
                    {
                        int index = (i + offset) % pool.GetLength(0);
                        if (_used.Contains(pool[index, 0])) continue;
                        text = pool[index, 0];
                        reply = pool[index, 1];
                        break;
                    }
                    if(text==null&&_free)
                    {
                        // A long conversational show should not exhaust all questions and then need
                        // a shooter to keep interacting. Repeat only after this whole deck was seen.
                        int count=pool.GetLength(0);int j=_rng.Next(count);
                        if(j==_lastFreeQuestion)j=(j+1)%count;
                        _lastFreeQuestion=j;text=pool[j,0];reply=pool[j,1];
                    }
                }
                if (text != null)
                {
                    if (audio) { AudioComplaints++; _hasOpenComplaint = true; }
                    Question = new StreamQuestion(_nextId, viewer, AudienceModel.Nick(viewer),
                        text, reply, audio, tick + 140 + _rng.Next(41));
                    Question.SecondsLeft = (Question.Deadline - tick) / (double)StreamRules.TickRate;
                    Add(tick, viewer, text);
                    _nextQuestionTick = Question.Deadline + 140;
                }
                else _nextQuestionTick = tick + 200;
            }
            else if (tick % 150 == 0 && tick - _lastLineTick >= 130 && _rng.Unit() < 0.52)
                Comment(tick, audience, _entertainment?EntertainmentTalk:_practice?PracticeTalk:_fps ? FpsTalk : _free ? StudioTalk : Talk);
        }

        private int _lastPlayerPost=-1000000;private string _previousPlayerText;
        public bool PostPlayerText(int tick,string value)
        {
            string text=value?.Trim();
            if(!CareerProfile.IsCreatorText(text)||text.StartsWith("/",StringComparison.Ordinal)||
                tick-_lastPlayerPost<4*StreamRules.TickRate||(text==_previousPlayerText&&tick-_lastPlayerPost<45*StreamRules.TickRate))return false;
            _previousPlayerText=text;_lastPlayerPost=tick;int crowdPacing=_lastLineTick;
            Add(tick,-1,text,false);_lastLineTick=crowdPacing;return true;
        }
        public bool Answer(int tick, AudienceModel audience)
        {
            if (Question == null || tick >= Question.Deadline || !audience.IsActive(Question.Viewer)) return false;
            Add(tick, -1, Question.Reply, false);
            Question = null;
            Answers++;
            audience.AddEngagement(0.22);
            _nextQuestionTick = tick + 170 + _rng.Next(120);
            return true;
        }

        private readonly HashSet<int> _recalled=new HashSet<int>();
        public void Joined(int tick, AudienceModel audience, int viewer,string memory=null)
        {
            if (tick - _lastLineTick < 85 || _rng.Unit() > 0.27 || !audience.IsActive(viewer)||IsBanned(viewer)) return;
            if(memory!=null&&_recalled.Add(viewer)){Add(tick,viewer,memory,false);return;}
            string line = ChooseUnused(audience.IsReturning(viewer) ?
                (_entertainment||_practice?EntertainmentReturning:_fps ? FpsReturning : _free ? StudioReturning : Returning) : (_entertainment||_practice?EntertainmentHello:_fps ? FpsHello : _free ? StudioHello : Hello));
            if (line != null) Add(tick, viewer, line);
        }

        public void Sorted(int tick, AudienceModel audience, bool success, int streak)
        {
            if (audience.Count == 0 || tick - _lastLineTick < 110) return;
            if (success && streak > 0 && streak % 5 == 0) Comment(tick, audience, Skill);
            else if (!success && _rng.Unit() < 0.22) Comment(tick, audience, Miss);
        }

        public void FpsShot(int tick, AudienceModel audience, bool hit, bool killed, bool headshot, int streak)
        {
            if (audience.Count == 0 || tick - _lastLineTick < 120) return;
            if (killed && (headshot || streak % 3 == 0)) Comment(tick, audience, FpsSkill);
            else if (!hit && _rng.Unit() < 0.045) Comment(tick, audience, FpsMiss);
        }

        public void FpsRound(int tick, AudienceModel audience, bool won)
        {
            if (audience.Count > 0) Comment(tick, audience, won ? RoundWon : RoundLost, true);
        }

        public void FpsUpgrade(int tick, AudienceModel audience, ArenaUpgrade upgrade)
        {
            if (audience.Count > 0 && tick - _lastLineTick >= 60)
            {
                string message = "Посмотрим, как работает «" + ArenaRules.UpgradeName(upgrade) + "».";
                if (!_used.Contains(message)) Add(tick, audience.SelectActive(_rng), message);
            }
        }

        public void FormatQuestion(int tick,int viewerId,string text)
        {
            if(viewerId>=0&&!string.IsNullOrEmpty(text))Add(tick,viewerId,text,false);
        }
        public void FormatReply(int tick,string text)
        {
            if(!string.IsNullOrEmpty(text))Add(tick,-1,text,false);
        }

        public void Entertainment(int tick,AudienceModel audience,EntertainmentReceipt receipt)
        {
            if(audience.Count==0||tick-_lastLineTick<90)return;
            string line=receipt.Kind==EntertainmentKind.Cases?
                (receipt.CosmeticCountAfter>1?"Этот значок уже был в коллекции.":"Новый значок в коллекции."):
                receipt.ReturnRubles==0?"По таблице возврата нет.":
                receipt.ReturnRubles==receipt.StakeRubles?"В этот раз просто вернулась игровая сумма.":
                    "Результат по таблице учтён в игровом кошельке.";
            if(!_used.Contains(line))Add(tick,audience.SelectActive(_rng),line);
        }

        public void OnAudioChanged(int tick, AudienceModel audience, MicQuality old, MicQuality current)
        {
            if (old == current || current != MicQuality.Normal || !_hasOpenComplaint) return;
            _hasOpenComplaint = false;
            AudioRecoveries++;
            audience.AddEngagement(0.17);
            if (audience.Count > 0) Comment(tick, audience, FixedAudio, true);
        }

        public void Membership(int tick,int viewer)=>Add(tick,viewer,"Оформил платную подписку на канал.",false);
        public void Donation(int tick, int viewer, int amount)
        {
            // Donation occurs only from an active simulated watcher and the amount comes from economy.
            Add(tick, viewer, "Поддержал эфир на " + StreamRules.Rubles(amount), false);
        }

        public void Followed(int tick, int viewer)
        {
            // Follow messages are also real, but throttle ordinary lines to avoid burying a question.
            if (tick - _lastLineTick >= 60)
                Add(tick, viewer, "Подписался", false);
        }

        private void Comment(int tick, AudienceModel audience, string[] pool, bool urgent = false)
        {
            if (audience.Count == 0 || (!urgent && tick - _lastLineTick < 90)) return;
            string line = ChooseUnused(pool);
            if (line != null) Add(tick, audience.SelectActive(_rng), line);
        }

        private string ChooseUnused(string[] pool)
        {
            int start = _rng.Next(pool.Length);
            for (int i = 0; i < pool.Length; i++)
            {
                string text = pool[(start + i) % pool.Length];
                if (!_used.Contains(text)) return text;
            }
            // Template families below are reachable only from their actual source event.
            int kind=pool==Hello||pool==FpsHello||pool==StudioHello||pool==EntertainmentHello?0:
                pool==Returning||pool==FpsReturning||pool==StudioReturning||pool==EntertainmentReturning?1:
                pool==StudioTalk?2:pool==FpsTalk?3:pool==FpsSkill?4:pool==FpsMiss?5:
                pool==RoundWon?6:pool==RoundLost?7:pool==FixedAudio?8:pool==Skill?9:pool==Miss?10:
                pool==PracticeTalk?11:-1;
            if(kind<0)return null;
            for(int i=0;i<6;i++)
            {
                string line=ChannelPhrases.Pick(kind,_phrases);
                if(_recentWordSet.Add(line))
                {
                    _recentWords.Enqueue(line);
                    if(_recentWords.Count>48)_recentWordSet.Remove(_recentWords.Dequeue());
                    return line;
                }
            }
            return null;
        }

        internal void HostAway(int tick,AudienceModel audience)=>Comment(tick,audience,
            new[]{"Стример отошёл?","Подождём, у ведущего перерыв.","Подождём, пока ведущий вернётся."},true);
        internal void HostReturned(int tick,AudienceModel audience)=>Comment(tick,audience,
            new[]{"О, ведущий вернулся.","Снова на месте!","Продолжаем?"},true);
        internal void AnnounceStudioPartner(int tick,string partner)=>Add(tick,-1,"Реклама. Партнёр этого сегмента: "+partner+".",false);
        private void Add(int tick, int viewerId, string text, bool markUsed = true)
        {
            if(IsBanned(viewerId))return;
            if (markUsed && !_recentWordSet.Contains(text)) _used.Add(text);
            _messages.Add(new ChatMessage(_nextId++, viewerId,viewerId<0?"Вы":AudienceModel.Nick(viewerId), text, tick / (double)StreamRules.TickRate));
            if (_messages.Count > 22) _messages.RemoveAt(0);
            _lastLineTick = tick;
        }
    }
}
