using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>One go at the cans (D-0464), no scene objects. Zero is the table top under the middle of the stack. A can falls when
    /// it is hit, or when one of the two cans it stands on is gone.</summary>
    public sealed class TinsRun
    {
        private readonly TinsSettings _s;
        private readonly System.Random _dice;
        private readonly Vector2[] _spots;
        private readonly int[] _row, _left;
        private float _fly, _held;
        private bool _ready;
        public readonly bool[] Down;
        public Vector2 Aim { get; private set; }
        public Vector2 Target { get; private set; }
        public int Thrown { get; private set; }
        public int Standing { get; private set; }
        /// <summary>The cans the last ball brought down.</summary>
        public readonly List<int> Fell = new List<int>();
        public bool Flying => _fly > 0f;
        public float Way => _fly <= 0f ? 1f : 1f - _fly / _s.flight;
        public float Strength => Mathf.PingPong(_held / _s.fills, 1f);
        public bool Won => Standing == 0;
        public bool Over => !Flying && (Won || Thrown >= _s.balls);

        /// <summary>The cans' middles, the lowest row first, each row from left to right.</summary>
        public static Vector2[] Spots(TinsSettings s)
        {
            var spots = new List<Vector2>(); for (int row = 0; row < s.lowest; row++) for (int i = 0; i < s.lowest - row; i++) spots.Add(new Vector2((i - (s.lowest - row - 1) * 0.5f) * s.can.x * 1.04f, (row + 0.5f) * s.can.y));
            return spots.ToArray();
        }

        public TinsRun(TinsSettings s, int seed)
        {
            _s = s; _dice = new System.Random(seed); _spots = Spots(s); Standing = _spots.Length; Down = new bool[Standing]; _row = new int[Standing]; _left = new int[Standing]; Aim = new Vector2(0f, s.can.y * s.lowest * 0.5f);
            for (int row = 0, n = 0, below = 0; row < s.lowest; row++) { int first = n; for (int i = 0; i < s.lowest - row; i++, n++) { _row[n] = row; _left[n] = below + i; } below = first; }
        }

        /// <returns>1 a ball was thrown, 2 it has arrived, 0 neither.</returns>
        public int Tick(float dt, Vector2 stick, bool hold)
        {
            if (Over) return 0;
            if (Flying) { if ((_fly -= dt) > 0f) return 0; _fly = 0f; _ready = false; Land(); return 2; }
            float wide = _s.can.x * (_s.lowest * 0.5f + 1f), high = _s.can.y * (_s.lowest + 0.5f);
            Aim += Vector2.ClampMagnitude(stick, 1f) * (_s.aimSpeed * dt); Aim = new Vector2(Mathf.Clamp(Aim.x, -wide, wide), Mathf.Clamp(Aim.y, 0f, high));
            if (hold) { if (_ready) _held += dt; return 0; }   // the press that began the game does not count
            bool let = _ready && _held > 0.05f; _ready = true; if (!let) { _held = 0f; return 0; }
            float R() => ((float)_dice.NextDouble() * 2f - 1f) * _s.scatter;
            Target = Aim + new Vector2(R(), (Strength - _s.right) * _s.strength + R()); _held = 0f; Thrown++; _fly = _s.flight; return 1;
        }

        private void Land()
        {
            Fell.Clear(); if (Target.y < 0f) return;   // into the table
            for (int i = 0; i < Down.Length; i++)
            {
                if (Down[i]) continue; Vector2 off = Target - _spots[i]; off = new Vector2(Mathf.Max(0f, Mathf.Abs(off.x) - _s.can.x * 0.5f), Mathf.Max(0f, Mathf.Abs(off.y) - _s.can.y * 0.5f));
                if (off.magnitude < _s.ball * 0.8f || (_row[i] > 0 && (Down[_left[i]] || Down[_left[i] + 1]))) { Down[i] = true; Fell.Add(i); Standing--; }   // the rows come from below, so a fall travels up in one go
            }
        }
    }
}
