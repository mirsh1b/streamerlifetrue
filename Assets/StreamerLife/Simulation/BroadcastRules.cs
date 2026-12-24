using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace StreamerLifeTrue
{
    public sealed class BroadcastOption
    {
        internal BroadcastOption(string id, string name, string description)
        { Id=id; Name=name; Description=description; }
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
    }

    [DataContract]
    public sealed class BroadcastDraft
    {
        [DataMember(IsRequired=true)] public string Title { get; private set; }
        [DataMember(IsRequired=true)] public string FormatId { get; private set; }
        [DataMember(IsRequired=true)] public string GoalId { get; private set; }

        internal BroadcastDraft(string title, string formatId, string goalId)
        { Title=title; FormatId=formatId; GoalId=goalId; }
        internal bool IsValid() => BroadcastRules.ValidTitle(Title) &&
            BroadcastRules.IsFormatKnown(FormatId) && BroadcastRules.IsGoalAvailable(FormatId,GoalId);
    }

    // Labels and observed criteria are shared by studio, recap, browser and analytics.
    // The goals are planning aids, never extra income or a promise of followers.
    public static class BroadcastRules
    {
        public const int MaxTitleLength=72;
        public const int HistoryLimit=20;
        public const int WeeksLimit=16;
        public const int EventsLimit=16;
        public const int MinutesPerWeek=7*24*60;

        public static IReadOnlyList<BroadcastOption> Formats { get; }=Array.AsReadOnly(new[]
        {
            new BroadcastOption("contour", "Контур", "Игровой эфир на арене. Результаты поступают из настоящих раундов."),
            new BroadcastOption("virtual_entertainment", "Виртуальные развлечения", "Свободный эфир с локальными вымышленными играми и коллекцией. Только игровые рубли."),
            new BroadcastOption("sound_workshop","Мастерская звука","Сравните реальные локальные A/B аудиопримеры и выберите подходящее звучание."),
            new BroadcastOption("result_review","Разбор результатов","Обсудите фактические сохранённые события арены. Это не видеоповтор."),
            new BroadcastOption("free_studio","Прямой эфир","Общайтесь с чатом. Игру можно запустить и закрыть во время эфира."),
            new BroadcastOption("channel_questions","Вопросы каналу","Ответьте активным зрителям по тому, что действительно происходило на канале.")
        });
        public static IReadOnlyList<BroadcastOption> Goals { get; }=Array.AsReadOnly(new[]
        {
            new BroadcastOption("none", "Без цели", "Свободный эфир без обязательных условий."),
            new BroadcastOption("finish", "Полный эфир", "Дойти до конца запланированного эфира."),
            new BroadcastOption("win_round", "Победа на арене", "Выиграть хотя бы один настоящий раунд."),
            new BroadcastOption("clean_audio", "Чистый звук", "Не менее 80% времени эфира держать уровень микрофона в норме."),
            new BroadcastOption("answer_questions", "Ответить зрителям", "Ответить хотя бы на два реальных вопроса зрителей.")
        });

        internal static BroadcastDraft FreeDraft(string title=null) => new BroadcastDraft(title??"Прямой эфир","free_studio","none");
        internal static BroadcastDraft DefaultDraft() => new BroadcastDraft("Контур — тренировка","contour","none");
        public static bool IsFormatKnown(string id) => Find(Formats,id)!=null;
        public static bool IsGoalKnown(string id) => Find(Goals,id)!=null;
        public static bool IsGoalAvailable(string formatId,string goalId)=>
            IsFormatKnown(formatId)&&IsGoalKnown(goalId)&&(goalId!="win_round"||formatId=="contour");
        public static IReadOnlyList<BroadcastOption> GoalsForFormat(string formatId)
        {
            var result=new List<BroadcastOption>();
            foreach(var goal in Goals)if(IsGoalAvailable(formatId,goal.Id))result.Add(goal);
            return result.AsReadOnly();
        }
        public static bool IsPracticeFormat(string id)=>id=="sound_workshop"||id=="result_review"||id=="channel_questions";
        public static bool IsFormatAvailable(CareerProfile profile,string id,out string reason)
        {
            reason=null;
            if(!IsFormatKnown(id)){reason="Формат неизвестен.";return false;}
            if(id=="result_review"&&(profile==null||!ResultReviewRun.IsAvailable(profile.History)))
            {
                reason="Пока нет сохранённого события арены для настоящего разбора. Можно выбрать любой другой формат.";
                return false;
            }
            return true;
        }
        public static BroadcastOption Format(string id) => Find(Formats,id);
        public static BroadcastOption Goal(string id) => Find(Goals,id);
        private static BroadcastOption Find(IReadOnlyList<BroadcastOption> options,string id)
        { foreach(var option in options) if(option.Id==id)return option; return null; }

        internal static bool ValidTitle(string title)
        {
            if(string.IsNullOrWhiteSpace(title)||title.Length>MaxTitleLength||title!=title.Trim())return false;
            for(int i=0;i<title.Length;i++)
            {
                if(char.IsControl(title[i]))return false;
                if(char.IsHighSurrogate(title[i]))
                {if(i+1>=title.Length||!char.IsLowSurrogate(title[i+1]))return false;i++;}
                else if(char.IsLowSurrogate(title[i]))return false;
            }
            return true;
        }

        internal static bool TryDraft(string title,string format,string goal,out BroadcastDraft draft)
        {
            draft=null;
            if(title==null)return false;
            foreach(char c in title) if(char.IsControl(c))return false;
            title=title.Trim();
            if(!ValidTitle(title)||!IsFormatKnown(format)||!IsGoalAvailable(format,goal))return false;
            draft=new BroadcastDraft(title,format,goal);return true;
        }

        public static bool GoalAchieved(string goal,StreamResult result)
        {
            if(result==null)return false;
            switch(goal)
            {
                case "finish": return result.ElapsedSeconds>=StreamRules.DurationSeconds;
                case "win_round": return result.FpsWins>0;
                case "clean_audio": return result.ElapsedSeconds>=StreamRules.MinimumFollowerSeconds&&result.NormalSoundFraction>=.80;
                case "answer_questions":return result.Answers+result.FormatQuestionAnswers>=2;
                default:return false;
            }
        }

        // Clock advances only by actual active stream ticks. It has no real-time idle simulation.
        public static long SimulatedMinute(long careerTick)
        {
            if(careerTick<0)throw new ArgumentOutOfRangeException(nameof(careerTick));
            return careerTick*StreamRules.SimulatedMinutesPerFullStream/
                (StreamRules.DurationSeconds*StreamRules.TickRate);
        }
        public static int WeekAtTick(long tick)=>(int)(SimulatedMinute(tick)/MinutesPerWeek)+1;
    }
}
