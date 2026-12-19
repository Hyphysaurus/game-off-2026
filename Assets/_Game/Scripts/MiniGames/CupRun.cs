using UnityEngine;

namespace ShiftJam
{
    /// <summary>The cup shuffle's rules (D-0441), no scene objects: three cups, a ball under one, swaps that get quicker.</summary>
    public sealed class CupRun
    {
        public const int Cups = 3;
        public enum Phase { Show, Shuffle, Pick, Reveal, Over }
        private readonly CupSettings _s;
        private readonly System.Random _dice;
        private readonly int[] _place = { 0, 1, 2 };   // where each cup stands
        private float _clock;
        private int _a, _b, _swapsLeft;
        public Phase Now { get; private set; }
        /// <summary>The cup with the ball.</summary>
        public int Ball { get; private set; }
        /// <summary>The cup last lifted by the player.</summary>
        public int Picked { get; private set; } = -1;
        public int Right { get; private set; }
        public int Wrong { get; private set; }
        public bool WasRight => Picked == Ball;

        public CupRun(CupSettings s, int seed) { _s = s; _dice = new System.Random(seed); Ball = _dice.Next(Cups); }

        private float Hard => Mathf.Clamp01((Right + Wrong) / (float)Mathf.Max(1, _s.hardestRound - 1));
        private float SwapSeconds => Mathf.Lerp(_s.swapSeconds.x, _s.swapSeconds.y, Hard);
        public int CupAt(int place) => System.Array.IndexOf(_place, place);

        /// <returns>True when a new swap begins in this tick.</returns>
        public bool Tick(float dt)
        {
            _clock += dt;
            switch (Now)
            {
                case Phase.Show:
                    if (_clock < _s.showSeconds) return false;
                    Now = Phase.Shuffle; _swapsLeft = Mathf.RoundToInt(Mathf.Lerp(_s.swaps.x, _s.swaps.y, Hard)); Swap(); return true;
                case Phase.Shuffle:
                    if (_clock < SwapSeconds) return false;
                    (_place[_a], _place[_b]) = (_place[_b], _place[_a]);
                    if (--_swapsLeft <= 0) { Now = Phase.Pick; _clock = 0f; return false; }
                    Swap(); return true;
                case Phase.Reveal:
                    if (_clock < _s.revealSeconds) return false;
                    _clock = 0f; Picked = -1; Now = Wrong >= _s.wrongs ? Phase.Over : Phase.Show; return false;
            }
            return false;
        }

        private void Swap() { _clock = 0f; _a = _dice.Next(Cups); _b = (_a + 1 + _dice.Next(Cups - 1)) % Cups; }

        public bool Pick(int place)
        {
            if (Now != Phase.Pick) return false;
            Picked = CupAt(place); if (WasRight) Right++; else Wrong++;
            Now = Phase.Reveal; _clock = 0f;
            return true;
        }

        /// <summary>x: where between the places 0 to 2; y: how far in front (+) or behind (-) of the row, 0 to 1.</summary>
        public Vector2 Spot(int cup)
        {
            if (Now != Phase.Shuffle || (cup != _a && cup != _b)) return new Vector2(_place[cup], 0f);
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_clock / SwapSeconds));
            return new Vector2(Mathf.Lerp(_place[cup], _place[cup == _a ? _b : _a], t), Mathf.Sin(t * Mathf.PI) * (cup == _a ? 1f : -1f));
        }

        /// <summary>How far up a cup is, 0 to 1.</summary>
        public float Lift(int cup)
        {
            float all = Now == Phase.Show ? _s.showSeconds : _s.revealSeconds;
            if (!(Now == Phase.Show && cup == Ball) && !(Now == Phase.Reveal && (cup == Picked || cup == Ball))) return 0f;
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(_clock, all - _clock) / 0.28f));
        }
    }
}
