namespace StreamerLifeTrue
{
    // Local opponent banter, explicitly labelled. Independent from stream chat/donations/viewer count.
    internal sealed class ContourLobbyFeed
    {
        private int lastLine, reactedToTags;
        private double nextLine;private string displayName;
        internal string Latest {get;private set;}
        internal void Reset(){lastLine=-1;reactedToTags=0;nextLine=0;Latest="";}
        internal void Begin(ContourRound r,int lobby,string partner=null)
        {
            Reset();displayName=string.IsNullOrEmpty(partner)?"Бот «Скоба»":partner;
            Say(lobby%2==0?0:1,lobby%2==0?"Я на связи. До сигнала?":"Слышу. Лобби готово.",r.Elapsed);
        }
        internal void Pulse(ContourRound r,ContourPulse p)
        {
            if(r.Elapsed<nextLine)return;
            if(p.Tagged&&r.Tags>reactedToTags){
                reactedToTags=r.Tags;
                if(r.Level(ArenaUpgrade.AutoPulse)>0){Say(2,"У тебя теперь серия импульсов?",r.Elapsed);return;}
                if(r.Level(ArenaUpgrade.Rebound)>0){Say(3,"Эхо достаёт даже за щитом.",r.Elapsed);return;}
                if(r.Level(ArenaUpgrade.AimAssist)>0&&p.Precision){Say(4,"Вот это стабилизация!",r.Elapsed);return;}
                int line=r.Tags%3;
                Say(5+line,line==0?"Ладно, точка твоя.":line==1?"Неплохо. Ещё раунд?":"Вижу метку. Реванш будет.",r.Elapsed);
            }else if(!p.Hit&&r.Shots>=6&&r.Hits*3<r.Shots){Say(8,"Я у дальней линии. Видишь?",r.Elapsed);}
        }
        internal void End(ContourRound r){Say(r.Won?9:10,r.Won?"Хороший матч. До следующей карты.":"Смена закончена. Попробуем ещё?",r.Elapsed);}
        private void Say(int key,string text,double now)
        {
            if(key==lastLine)return;lastLine=key;nextLine=now+4;
            Latest=displayName+": "+text;
        }
    }
}
