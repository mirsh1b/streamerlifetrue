using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace StreamerLifeTrue
{
    // One queue with integer simulation time. A misclick outside the work zone has no side effect.
    internal sealed class ParcelGame
    {
        private const int TravelTicks = 80;
        private static readonly int WorkTicks = (int)Math.Round(TravelTicks * (1 - StreamRules.WorkZoneStart));
        private readonly StreamRandom _random;
        private readonly List<Parcel> _items = new List<Parcel>();
        private readonly ReadOnlyCollection<Parcel> _view;
        private int _nextSpawn = 8;
        private int _nextId = 1;
        public int CorrectSorts { get; private set; }
        public int Score => CorrectSorts;
        public int Misses { get; private set; }
        public int Streak { get; private set; }
        public int BestStreak { get; private set; }
        public IReadOnlyList<Parcel> Parcels => _view;
        public double Momentum { get; private set; } = 0;

        public ParcelGame(int seed)
        {
            _random = new StreamRandom(seed);
            _view = _items.AsReadOnly();
        }

        public bool Tick(int tick)
        {
            bool realMiss = false;
            if (tick >= _nextSpawn && tick + TravelTicks < StreamRules.DurationSeconds * StreamRules.TickRate)
            {
                ParcelShape shape = _nextId <= 3 ? (ParcelShape)(_nextId - 1) : (ParcelShape)_random.Next(3);
                _items.Add(new Parcel(_nextId++, shape, tick));
                // Inter-item interval exceeds work window, so there's one legal front item at any time.
                _nextSpawn = tick + 53 + _random.Next(22);
            }
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                Parcel item = _items[i];
                int age = tick - item.ArrivalTick;
                if (age >= TravelTicks)
                {
                    if (!item.IsPractice)
                    {
                        Miss();
                        realMiss = true;
                    }
                    _items.RemoveAt(i);
                    continue;
                }

                item.Progress = (double)age / TravelTicks;
                item.InWorkZone = age >= TravelTicks - WorkTicks;
                item.SecondsLeft = (TravelTicks - age) / (double)StreamRules.TickRate;
            }
            // Recent actions gradually stop influencing audience, even with no input.
            Momentum *= 0.9988;
            return realMiss;
        }

        public bool Sort(ParcelShape lane, out bool correct, out bool practice)
        {
            correct = false;
            practice = false;
            if ((int)lane < 0 || (int)lane > 2 || _items.Count == 0 || !_items[0].InWorkZone)
                return false;

            Parcel item = _items[0];
            practice = item.IsPractice;
            if (lane != item.Shape && practice)
                return false; // first three can be corrected; no penalty before the mechanic is taught

            _items.RemoveAt(0);
            correct = lane == item.Shape;
            if (correct)
            {
                CorrectSorts++;
                Streak++;
                BestStreak = Math.Max(BestStreak, Streak);
                Momentum = StreamRules.Clamp(Momentum + (practice ? 0.055 : 0.18), -1, 1);
            }
            else Miss();
            return true;
        }

        private void Miss()
        {
            Misses++;
            Streak = 0;
            Momentum = StreamRules.Clamp(Momentum - 0.28, -1, 1);
        }
    }
}
