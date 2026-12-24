using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
namespace StreamerLifeTrue
{
    public enum ViewerMemoryKind{AnsweredMe,SawRoundWin,HeardMixRepair}
    [DataContract] public sealed class ViewerMemory
    {
        [DataMember] public int BroadcastId{get;private set;}
        [DataMember] public ViewerMemoryKind Kind{get;private set;}
        internal ViewerMemory(int id,ViewerMemoryKind kind){BroadcastId=id;Kind=kind;}
    }
    [DataContract] public sealed class ChannelRegular
    {
        [DataMember] public int ViewerId{get;private set;}
        [DataMember] public int Voice{get;private set;}
        [DataMember] private List<ViewerMemory> _notes=new List<ViewerMemory>();
        public string Nick=>StreamRules.ViewerNickname(ViewerId);
        public string Interest=>Voice==0?"Звук":Voice==1?"Разбор игры":Voice==2?"Вопросы чата":"Атмосфера";
        public IReadOnlyList<ViewerMemory> Notes=>_notes.AsReadOnly();
        internal ChannelRegular(int viewer,int voice){ViewerId=viewer;Voice=voice;}
        internal ChannelRegular Copy(){var c=(ChannelRegular)MemberwiseClone();c._notes=new List<ViewerMemory>(_notes);return c;}
        internal void Note(int show,ViewerMemoryKind what)
        {
            if(_notes.Exists(n=>n.BroadcastId==show&&n.Kind==what))return;
            _notes.Add(new ViewerMemory(show,what));if(_notes.Count>3)_notes.RemoveAt(0);
        }
        private static readonly string[,] Words={
            {"В эфире №{0} ты ответил на мой вопрос. Снова на связи.","Помню выигранный раунд в эфире №{0}.","В эфире №{0} перегруз ушёл прямо на слух, спасибо за звук."},
            {"Я спрашивал в выпуске №{0}, ответ пригодился.","В эфире №{0} видел победу. Сегодня разбирать раунды будем?","Помню, как в эфире №{0} выправили звук. Стало проще следить за игрой."},
            {"Это я задавал вопрос в эфире №{0}. Приятно, что тогда ответили.","Я из чата эфира №{0}. Тот выигранный раунд помню.","Помню эфир №{0}: после перегруза хотя бы стало слышно слова."},
            {"Вы меня заметили в эфире №{0}. Заглянул опять :)","Та самая победа в эфире №{0}! Я тоже там был.","В эфире №{0} исправили перегруз микрофона. Такое помню."}};
        internal string Recall(int now)
        {
            ViewerMemoryKind interest=Voice==0?ViewerMemoryKind.HeardMixRepair:Voice==1?ViewerMemoryKind.SawRoundWin:ViewerMemoryKind.AnsweredMe;
            for(int pass=0;pass<2;pass++)for(int i=_notes.Count-1;i>=0;i--){var n=_notes[i];if(n.BroadcastId<now&&(pass==1||n.Kind==interest))return string.Format(Words[Voice,(int)n.Kind],n.BroadcastId);}
            return null;
        }
        internal bool Valid(int maxShow)
        {
            if(ViewerId<0||ViewerId>=StreamRules.MaxViewerIdentity||Voice<0||Voice>3||_notes==null||_notes.Count==0||_notes.Count>3)return false;
            var seen=new HashSet<long>();int prev=0;foreach(var n in _notes)
            {if(n==null||n.BroadcastId<=0||n.BroadcastId>maxShow||n.BroadcastId<prev||!Enum.IsDefined(typeof(ViewerMemoryKind),n.Kind)||!seen.Add((long)n.BroadcastId*4+(int)n.Kind))return false;prev=n.BroadcastId;}
            return true;
        }
    }
    internal sealed class RegularJournal
    {
        private readonly int _show;private readonly List<ChannelRegular> _people=new List<ChannelRegular>();
        internal RegularJournal(int show,IReadOnlyList<ChannelRegular> source){_show=show;if(source!=null)foreach(var r in source)_people.Add(r.Copy());}
        private ChannelRegular Find(int id)=>_people.Find(p=>p.ViewerId==id);
        internal void ActualReply(int id,AudienceModel audience)
        {
            if(id<0||!audience.IsActive(id)||!audience.IsReturning(id))return;
            var person=Find(id);if(person==null&&_people.Count<4){person=new ChannelRegular(id,_people.Count);_people.Add(person);}
            person?.Note(_show,ViewerMemoryKind.AnsweredMe);
        }
        internal void Witness(AudienceModel audience,ViewerMemoryKind kind)
        {foreach(var person in _people)if(audience.IsActive(person.ViewerId))person.Note(_show,kind);}
        internal string Recall(int id)=>Find(id)?.Recall(_show);
        internal List<ChannelRegular> Snapshot(){var all=new List<ChannelRegular>(_people.Count);foreach(var r in _people)all.Add(r.Copy());return all;}
    }
    public sealed partial class CareerProfile
    {
        [DataMember(EmitDefaultValue=false)] private List<ChannelRegular> _channelRegulars;
        public IReadOnlyList<ChannelRegular> RegularViewers=>_channelRegulars==null?(IReadOnlyList<ChannelRegular>)Array.Empty<ChannelRegular>():_channelRegulars.AsReadOnly();
        private void CopyRegularsFrom(CareerProfile old)
        {if(old._channelRegulars!=null)_channelRegulars=new RegularJournal(CompletedStreams,old._channelRegulars).Snapshot();}
        private bool ValidRegulars()
        {
            if(_channelRegulars==null)return true;if(_channelRegulars.Count>4)return false;
            var ids=new HashSet<int>();var voices=new HashSet<int>();foreach(var r in _channelRegulars)
                if(r==null||!r.Valid(CompletedStreams)||!ids.Add(r.ViewerId)||!voices.Add(r.Voice))return false;
            return true;
        }
    }
}
