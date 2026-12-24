using System;
using System.Collections.Generic;
namespace StreamerLifeTrue
{
    // A one-period local membership. No real billing, wall-clock renewal or automatic charge.
    // Existing memberships and donations are different things; leaving chat does not refund either.
    internal sealed class PaidMemberships
    {
        private readonly Dictionary<int,long> _until;
        private readonly HashSet<int> _joined=new HashSet<int>();
        private long _nearest=long.MaxValue;
        internal const int PriceRubles=149;
        internal const long TermTicks=30L*24*60*StreamRules.DurationSeconds*StreamRules.TickRate/StreamRules.SimulatedMinutesPerFullStream;
        internal PaidMemberships(Dictionary<int,long> existing)
        {
            _until=existing==null?new Dictionary<int,long>():new Dictionary<int,long>(existing);
            foreach(var pair in _until)_nearest=Math.Min(_nearest,pair.Value);
        }
        internal int Joined=>_joined.Count;
        internal int Count(long now){Expire(now);return _until.Count;}
        internal bool CanJoin(int id,long now)=>id>=0&&id<StreamRules.MaxViewerIdentity&&!_joined.Contains(id)&&
            (!_until.TryGetValue(id,out var end)||end<=now);
        internal bool Join(int id,long now)
        {
            if(!CanJoin(id,now)||now<0||now>StreamRules.MaxCareerTicks)return false;
            _joined.Add(id);long end=now+TermTicks;_until[id]=end;_nearest=Math.Min(_nearest,end);return true;
        }
        internal Dictionary<int,long> Snapshot(long now){Expire(now);return new Dictionary<int,long>(_until);}
        private void Expire(long now)
        {
            if(now<_nearest)return;
            var dead=new List<int>();_nearest=long.MaxValue;
            foreach(var pair in _until){if(pair.Value<=now)dead.Add(pair.Key);else _nearest=Math.Min(_nearest,pair.Value);}
            foreach(int id in dead)_until.Remove(id);
        }
    }
}
