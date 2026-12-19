using UnityEngine;

namespace ShiftJam
{
    /// <summary>The rules of the pop-up monsters (D-0439), no scene objects: nine boxes, who looks out of which, for how long,
    /// and what a swing hits.</summary>
    public sealed class PopUpRun
    {
        public const int Across = 3, Boxes = Across * Across, Kinds = 3;
        public enum Who { Nobody = -1, Monster, Gold, Friend }
        private struct Box { public Who In; public float Age, Stay, Rest; public bool Hit; }

        private readonly PopUpSettings _s;
        private readonly System.Random _dice;
        private readonly Box[] _boxes = new Box[Boxes];
        private float _next = 0.6f, _swing;
        public float Left { get; private set; }
        public int Points { get; private set; }
        public int Hits { get; private set; }
        public bool Over => Left <= 0f;

        public PopUpRun(PopUpSettings s, int seed)
        {
            _s = s; _dice = new System.Random(seed); Left = s.seconds;
            for (int i = 0; i < Boxes; i++) _boxes[i].In = Who.Nobody;
        }

        public Who In(int box) => _boxes[box].In;
        public float Age(int box) => _boxes[box].Age;
        public bool WasHit(int box) => _boxes[box].Hit;
        /// <summary>How far out it is, 0 to 1.</summary>
        public float Out(int box)
        {
            Box b = _boxes[box];
            return b.In == Who.Nobody ? 0f : Mathf.Clamp01(Mathf.Min(b.Age, b.Stay - b.Age) / _s.rise);
        }

        /// <returns>The box somebody came out of in this tick, or -1.</returns>
        public int Tick(float dt)
        {
            if (Over) return -1;
            Left -= dt; _swing -= dt; _next -= dt;
            int up = 0, free = 0;
            for (int i = 0; i < Boxes; i++)
            {
                ref Box b = ref _boxes[i];
                if (b.In == Who.Nobody) { b.Rest -= dt; if (b.Rest <= 0f) free++; continue; }
                b.Age += dt;
                if (b.Age >= b.Stay) { b.In = Who.Nobody; b.Rest = 0.35f; } else up++;
            }
            if (Over || _next > 0f || up >= _s.mostUp || free == 0) return -1;
            float late = 1f - Left / _s.seconds;
            _next = Mathf.Lerp(_s.between.x, _s.between.y, late) * (0.8f + 0.4f * (float)_dice.NextDouble());
            int pick = _dice.Next(free);
            for (int i = 0; i < Boxes; i++)
            {
                ref Box b = ref _boxes[i];
                if (b.In != Who.Nobody || b.Rest > 0f || pick-- > 0) continue;
                double roll = _dice.NextDouble();
                b.In = roll < _s.goldChance ? Who.Gold : roll < _s.goldChance + _s.friendChance ? Who.Friend : Who.Monster;
                b.Age = 0f; b.Hit = false; b.Stay = Mathf.Lerp(_s.stay.x, _s.stay.y, late) * (b.In == Who.Gold ? _s.goldStay : 1f);
                return i;
            }
            return -1;
        }

        /// <summary>False: too soon after the last swing. Otherwise <paramref name="hit"/> is who was hit, if anybody.</summary>
        public bool Swing(int box, out Who hit)
        {
            hit = Who.Nobody;
            if (Over || _swing > 0f) return false;
            ref Box b = ref _boxes[box];
            if (b.In == Who.Nobody || b.Hit || Out(box) < 0.3f) { _swing = _s.afterMiss; return true; }
            hit = b.In; b.Hit = true; b.Stay = Mathf.Min(b.Stay, b.Age + _s.rise); _swing = _s.afterHit; Hits++;
            Points = Mathf.Max(0, Points + (hit == Who.Gold ? _s.goldPoints : hit == Who.Friend ? _s.friendPoints : _s.monsterPoints));
            return true;
        }
    }
}
