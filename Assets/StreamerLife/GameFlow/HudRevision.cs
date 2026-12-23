using System;

namespace StreamerLifeTrue
{
    [Flags] internal enum HudChange { None=0,Dot=1,Goal=2,Action=4,Notice=8,All=15 }

    // One comparison in managed memory rather than native Text/Behaviour properties every frame.
    internal sealed class HudRevision
    {
        bool initialized,walking;
        string goal,action,notice;
        int size;
        public HudChange Project(bool walk,string nextGoal,string nextAction,string nextNotice,int fontSize)
        {
            if(!walk){nextGoal=null;nextAction=null;}
            HudChange changes=HudChange.None;
            if(!initialized||walking!=walk)changes|=HudChange.Dot;
            bool resize=size!=fontSize;
            if(!initialized||goal!=nextGoal||(resize&&nextGoal!=null))changes|=HudChange.Goal;
            if(!initialized||action!=nextAction||(resize&&nextAction!=null))changes|=HudChange.Action;
            if(!initialized||notice!=nextNotice||(resize&&nextNotice!=null))changes|=HudChange.Notice;
            initialized=true;walking=walk;goal=nextGoal;action=nextAction;notice=nextNotice;size=fontSize;
            return changes;
        }
    }
}
