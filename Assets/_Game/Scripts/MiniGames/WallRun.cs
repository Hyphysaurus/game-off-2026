using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Walls slide over the floor towards the toy; whoever is not in the gap when one comes past is hit (D-0518). Places are
    /// seen from the floor's middle, the walls come from far z.</summary>
    public sealed class WallRun
    {
        public enum Event { None, Through, Hit, Won, Lost }
        public const float HalfX = 5f, HalfZ = 6f, Far = 24f, High = 4.6f, Body = 0.3f, Tall = 1.8f;
        /// <summary>The gap from Left to Right and from Low to Top.</summary>
        public sealed class Wall { public float Z, Left, Right, Low, Top; public bool Met, Struck; }
        private readonly WallSettings _s;
        private readonly System.Random _dice;
        private float _was, _next;
        private bool _known;
        public readonly List<Wall> Walls = new List<Wall>();
        public int Sent { get; private set; }
        public int Met { get; private set; }
        public int Clean { get; private set; }
        public int Lives { get; private set; }
        public bool Won { get; private set; }
        public bool Over => Won || Lives <= 0;
        public float Speed => Mathf.Lerp(_s.speed.x, _s.speed.y, Met / (float)Mathf.Max(1, _s.walls - 1));

        public WallRun(WallSettings s, int seed) { _s = s; _dice = new System.Random(seed); Lives = s.lives; }

        private Wall Make(int n)
        {
            float at = ((float)_dice.NextDouble() * 2f - 1f) * (HalfX - _s.gap * 0.5f - 0.2f); int kind = n < _s.lowFrom ? 0 : n < _s.windowFrom ? _dice.Next(2) : _dice.Next(3); var w = new Wall { Z = Far, Left = at - _s.gap * 0.5f, Right = at + _s.gap * 0.5f, Low = 0f, Top = High };
            if (kind == 1) { w.Left = -HalfX; w.Right = HalfX; w.Low = _s.edge; } else if (kind == 2) { w.Low = _s.edge; w.Top = _s.edge + 3.2f; } return w;
        }

        /// <param name="toy">x and z on the floor, y the height of the feet.</param>
        public Event Tick(float dt, Vector3 toy)
        {
            if (Over) return Event.None; float go = Speed * dt; if (Sent < _s.walls && (_next -= go) <= 0f) { Walls.Add(Make(Sent++)); _next = _s.apart; } float was = _known ? _was : toy.z; _was = toy.z; _known = true; Event what = Event.None;
            for (int i = Walls.Count - 1; i >= 0; i--)
            {
                Wall w = Walls[i]; float before = w.Z; w.Z -= go; if (w.Z < -HalfZ - 5f) { Walls.RemoveAt(i); continue; } if (w.Met || before - was < 0f || w.Z - toy.z > 0f) continue; w.Met = true; Met++;
                // a hand's breadth is forgiven on every side
                bool fits = Mathf.Abs(toy.x) <= HalfX + 0.5f && toy.x - Body >= w.Left - 0.15f && toy.x + Body <= w.Right + 0.15f && toy.y >= w.Low - 0.15f && toy.y + Tall <= w.Top + 0.15f; if (fits) { Clean++; what = Event.Through; } else { w.Struck = true; Lives--; what = Event.Hit; } if (Lives <= 0) return Event.Lost; if (Met >= _s.walls) { Won = true; return Event.Won; }
            }
            return what;
        }
    }
}
