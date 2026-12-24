using System;

namespace StreamerLifeTrue
{
    internal enum HomeGestureKind { None, Take, Eat, Sleep }
    internal sealed class HomeGesture
    {
        public HomeGestureKind Kind {get;private set;}
        public float Phase {get;private set;}
        public bool Committed {get;private set;}
        public void Start(HomeGestureKind k){Kind=k;Phase=0;Committed=false;}
        public void Stop(){Start(HomeGestureKind.None);}
        // One meaningful frame marker. Never award food, sleep or energy twice during one clip.
        public bool Step(float dt,bool reduced)
        {
            if(Kind==HomeGestureKind.None||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return false;
            float duration=Kind==HomeGestureKind.Sleep?2.1f:(Kind==HomeGestureKind.Take?1.05f:2.65f);
            Phase=Math.Min(1,Phase+Math.Min(.12f,dt)/(reduced?duration*.64f:duration));
            float mark=Kind==HomeGestureKind.Eat?.72f:(Kind==HomeGestureKind.Take?.56f:.50f);
            if(Committed||Phase<mark)return false;Committed=true;return true;
        }
    }
}
