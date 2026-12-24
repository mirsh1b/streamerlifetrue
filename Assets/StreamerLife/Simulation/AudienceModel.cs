using System;
using System.Collections.Generic;

namespace StreamerLifeTrue
{
    internal sealed class AudienceMember
    {
        internal readonly int Id;
        internal readonly int JoinedTick;
        internal bool Donated;
        internal AudienceMember(int id, int tick) { Id = id; JoinedTick = tick; }
    }

    // Independent RNG streams for audiences, donations and sorting prevent adjacent gameplay
    // calls from re-rolling a donation. Only passage of simulation ticks can produce one.
    internal sealed class AudienceModel
    {
        private static readonly string[] Names = {
            "чай_без_сахара", "КотНаКрыше", "северный", "скотч_на_столе",
            "РыжийФонарь", "МишаСУрала", "дворовый", "полвторого",
            "тихий_дождь", "синие_часы", "Кнопка", "Клевер",
            "поздний_трамвай", "плюшевый", "Кирилл", "на_перерыве",
            "пыльный_диск", "забылпароль", "пачка_чая", "РомаПК",
            "без_аватарки", "холодный_кофе", "ЛёдВДекабре", "Лена",
            "НочнойРежим", "маяк", "сосна", "Денис", "чётный", "ПятыйЭтаж",
            "не_сплю", "доска", "Олег_23", "облако", "добрый_шорох",
            "шнур", "лампа", "снова_в_эфире", "гость_на_минуту", "белый_чай"
        };
        private readonly StreamRandom _rng;
        private readonly StreamRandom _donationRng;
        private readonly StreamRandom _followRng;
        private readonly List<AudienceMember> _active = new List<AudienceMember>();
        private readonly HashSet<int> _activeIds = new HashSet<int>();
        private readonly HashSet<int> _known;
        private readonly HashSet<int> _followers;
        private readonly StreamRandom _memberRng;
        internal PaidMemberships Memberships {get;}
        private readonly long _membershipStart;
        private readonly int[] _returningFollowers;
        private readonly int[] _returningKnown;
        private readonly HashSet<int> _newFollowers = new HashSet<int>();
        private readonly HashSet<int> _lostFollowers = new HashSet<int>();
        private readonly HashSet<int> _seen = new HashSet<int>();
        private readonly List<int> _seenOrder = new List<int>();
        private readonly HashSet<int> _donors = new HashSet<int>();
        private readonly int _cap;
        private readonly int _poolSize;
        private readonly double _organicTarget;
        private double _discovery;
        private double _engagement;
        private double _wave;
        public int Count => _active.Count;
        public int Peak { get; private set; }
        public int GrossDonations { get; private set; }
        public int DonorCount => _donors.Count;
        public int NewSubscribers => _newFollowers.Count;
        public int LostSubscribers => _lostFollowers.Count;
        public IEnumerable<int> LostFollowerIds => _lostFollowers;
        public IEnumerable<int> NewFollowerIds => _newFollowers;
        public IEnumerable<int> SeenIds => _seenOrder;
        internal AudienceModel(int seed, int subscribers, double reputation, long careerTime,
            IEnumerable<int> known, IEnumerable<int> followers, bool startEmpty=false,Dictionary<int,long> memberships=null,long membershipStart=0)
        {
            _rng = new StreamRandom(unchecked(seed ^ 0x3928412));
            _memberRng=new StreamRandom(unchecked(seed^0x3258CB9A));Memberships=new PaidMemberships(memberships);_membershipStart=membershipStart;
            _donationRng = new StreamRandom(unchecked(seed ^ 0x7AC47B11));
            _followRng = new StreamRandom(unchecked(seed ^ 0x1745322));
            _known = new HashSet<int>(known ?? new int[0]);
            _followers = new HashSet<int>(followers ?? new int[0]);
            _returningFollowers = new List<int>(_followers).ToArray();
            _returningKnown = new List<int>(_known).ToArray();
            Array.Sort(_returningFollowers);
            Array.Sort(_returningKnown);
            _cap = AudienceProgression.ViewerCapForCareer(careerTime, subscribers);
            _poolSize = Math.Max(40, _cap * 16);
            _organicTarget = AudienceProgression.OrganicTarget(subscribers, reputation, _cap);
            _wave = 0.75 + 0.5 * _rng.Unit();
            int starters = startEmpty ? 0 : Math.Max(1, Math.Min(_cap, (int)Math.Round(_organicTarget * 0.40)));
            for (int i = 0; i < starters; i++) Join(0);
        }

        public static string Nick(int id)
        {
            if (id >= 0 && id < Names.Length) return Names[id];
            int positive = Math.Max(0, id);
            return Names[positive % Names.Length] + "_" + (positive / Names.Length + 1);
        }

        public bool IsReturning(int id) => _known.Contains(id) || _followers.Contains(id);
        public bool IsActive(int id) => _activeIds.Contains(id);
        public int SelectActive(StreamRandom chooser)
        {
            return Count == 0 ? -1 : _active[chooser.Next(Count)].Id;
        }

        public void AddEngagement(double value)
        {
            _engagement = StreamRules.Clamp(_engagement + value, -1.0, 1.0);
        }

        public void Tick(int tick, MicQuality audio, double microphoneClarity, double skill, int protectedViewer,
            Action<int> joined, Action<int, int> donated, Action<int> followed,bool allowSupport=true, bool allowMembership=false,Action<int> membership=null)
        {
            if (tick % 50 != 0) return; // arrivals/departures every 2.5 real seconds
            _engagement *= 0.94;
            if (tick % 300 == 0)
                _wave = StreamRules.Clamp(_wave + (_rng.Unit() - 0.5) * 0.23, 0.55, 1.45);

            double audioFactor = (audio == MicQuality.Normal ? 1.0 : audio == MicQuality.Quiet ? 0.48 : 0.35) * microphoneClarity;
            double quality = StreamRules.Clamp(0.52 + skill * 0.38 + _engagement * 0.25, 0.05, 1.0);
            _discovery = StreamRules.Clamp(_discovery * 0.95 + (quality - 0.50) * 0.12, -0.5, 0.5);
            double target = StreamRules.Clamp(_organicTarget * _wave * (0.50 + quality * 1.15) *
                (0.58 + 0.42 * audioFactor) + _discovery * 2.8, 0.4, _cap);
            int budget = Math.Max(1, (int)Math.Ceiling(Math.Max(Count, target) * 0.035));
            double difference = target - Count;
            // Broad population changes are rate-limited; small channels still get real drops and zero-viewer phases.
            for (int i = 0; i < budget; i++)
            {
                double arrival = StreamRules.Clamp(0.20 + difference / Math.Max(3, target) * 0.65, 0.055, 0.74);
                double departure = StreamRules.Clamp(0.14 - difference / Math.Max(3, target) * 0.43 +
                    (1.0 - audioFactor) * 0.20, 0.02, 0.73);
                if (Count < _cap && _rng.Unit() < arrival)
                {
                    int id = Join(tick);
                    if (id >= 0) joined?.Invoke(id);
                }
                if (Count > 0 && _rng.Unit() < departure) Leave(protectedViewer);
            }
            Peak = Math.Max(Peak, Count);

            // Voluntary support after meaningful watch time. No salary, paid clicks, or sympathy script.
            // Probabilities are explicit gameplay assumptions; the real-world payment rates are separate.
            if (tick % 200 == 0)
            {
                for (int i = 0; i < _active.Count; i++)
                {
                    AudienceMember person = _active[i];
                    int age = tick - person.JoinedTick;
                    if (allowSupport && tick >= 600 && age >= 400 && !_followers.Contains(person.Id) &&
                        !_newFollowers.Contains(person.Id))
                    {
                        double followProbability = (0.0015 + quality * quality * 0.0065) * audioFactor;
                        if (_followRng.Unit() < followProbability)
                        {
                            _newFollowers.Add(person.Id);
                            followed?.Invoke(person.Id);
                        }
                    }
                    if (tick >= 600 && age >= 400 && _followers.Contains(person.Id) &&
                        !_lostFollowers.Contains(person.Id))
                    {
                        // Unsatisfied actual returning followers can leave; not an arbitrary time decay.
                        double departureRisk = (1 - quality) * (1 - quality) *
                            (audioFactor < 0.60 ? 0.009 : 0.0018);
                        if (_followRng.Unit() < departureRisk) _lostFollowers.Add(person.Id);
                    }
                    // Only actual present, established followers who watched a recent personal
                    // interaction can voluntarily buy a pass. This separate RNG cannot alter donors.
                    if(allowMembership && age>=900 && _followers.Contains(person.Id) && !_lostFollowers.Contains(person.Id) &&
                        Memberships.CanJoin(person.Id,_membershipStart+tick) &&
                        _memberRng.Unit()<.0018*quality*audioFactor && Memberships.Join(person.Id,_membershipStart+tick))
                        membership?.Invoke(person.Id);
                    if (!allowSupport || tick < 500 || age < 400 || _donors.Contains(person.Id)) continue;
                    // Some watchers almost never donate. Even great streams can pay exactly zero.
                    double generosity = person.Id % 9 == 0 ? 2.1 : person.Id % 3 == 0 ? 0.95 : 0.38;
                    double donationProbability = (0.00025 + quality * quality * 0.0025) *
                        audioFactor * generosity * (IsReturning(person.Id) ? 1.18 : 1);
                    if (_donationRng.Unit() >= donationProbability) continue;

                    int choice = _donationRng.Next(100);
                    int amount = choice < 35 ? 30 : choice < 70 ? 50 : choice < 93 ? 100 : 150;
                    _donors.Add(person.Id);
                    person.Donated = true;
                    GrossDonations += amount;
                    donated?.Invoke(person.Id, amount);
                }
            }
        }

        private int Join(int tick)
        {
            if (Count >= _cap) return -1;
            for (int attempt = 0; attempt < 18; attempt++)
            {
                double choice = _rng.Unit();
                int id;
                if (_returningFollowers.Length > 0 && choice < 0.30)
                    id = _returningFollowers[_rng.Next(_returningFollowers.Length)];
                else if (_returningKnown.Length > 0 && choice < 0.46)
                    id = _returningKnown[_rng.Next(_returningKnown.Length)];
                else if (_cap == 24 && choice > 0.80) id = _rng.Next(Names.Length);
                else id = _rng.Next(_poolSize);
                if (!_activeIds.Add(id)) continue;
                if (_seen.Add(id)) _seenOrder.Add(id);
                _active.Add(new AudienceMember(id, tick));
                Peak = Math.Max(Peak, Count);
                return id;
            }
            return -1;
        }

        private void Leave(int protectedViewer)
        {
            int index = _rng.Next(Count);
            if (_active[index].Id == protectedViewer)
            {
                if (Count == 1) return;
                index = (index + 1) % Count;
            }
            _activeIds.Remove(_active[index].Id);
            _active.RemoveAt(index);
        }
    }
}
