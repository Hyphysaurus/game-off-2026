using UnityEngine;

namespace ShiftJam
{
    /// <summary>Blocks fall on a square mat, each with its shadow first (D-0503). Places are seen from the mat's middle.</summary>
    public sealed class HailRun
    {
        public enum Event { None, Landed, Hit, Off, Won, Lost }
        public const int Most = 14;
        public const float Half = 7f, Lies = 0.5f;
        public struct Block { public Vector2 At; public float Left, Warns; public bool Falls; }
        private readonly HailSettings _s;
        private readonly System.Random _dice;
        private float _next = 1.2f, _spare;
        private Vector2 _was, _goes;
        private float _turns;
        private bool _knows;
        /// <summary>Left over 0: so long until it lands; under 0: it lies there for a moment.</summary>
        public readonly Block[] Blocks = new Block[Most];
        public float Time { get; private set; }
        public int Lives { get; private set; }
        public bool Won => Time >= _s.starSeconds;
        public bool Over => Won || Lives <= 0;

        public HailRun(HailSettings s, int seed) { _s = s; _dice = new System.Random(seed); Lives = s.lives; }
        private float Roll(float a, float b) => Mathf.Lerp(a, b, (float)_dice.NextDouble());

        public Event Tick(float dt, Vector2 toy)
        {
            if (Over) return Event.None; Time += dt; _spare -= dt; if (dt > 0f) { Vector2 goes = _knows ? (toy - _was) / dt : Vector2.zero; float turn = goes.magnitude > 1f && _goes.magnitude > 1f ? Mathf.Clamp(Vector2.SignedAngle(_goes, goes) / dt, -200f, 200f) : 0f; _turns = Mathf.Lerp(_turns, turn, 1f - Mathf.Exp(-6f * dt)); _goes = Vector2.ClampMagnitude(goes, 13f); _was = toy; _knows = true; } Event what = Event.None; if (Won) return Event.Won;
            for (int i = 0; i < Most; i++)
            {
                if (!Blocks[i].Falls) continue; bool up = Blocks[i].Left > 0f; Blocks[i].Left -= dt; if (Blocks[i].Left < -Lies) { Blocks[i].Falls = false; continue; } if (!up || Blocks[i].Left > 0f) continue;
                if (what == Event.None) what = Event.Landed; if (_spare <= 0f && (Blocks[i].At - toy).magnitude < _s.wide) { what = Lose(Event.Hit); if (Over) return what; }
            }
            if (_spare <= 0f && (Mathf.Abs(toy.x) > Half + 0.4f || Mathf.Abs(toy.y) > Half + 0.4f)) { what = Lose(Event.Off); if (Over) return what; }
            if ((_next -= dt) > 0f) return what; float hard = Mathf.Clamp01(Time / _s.starSeconds); _next = Mathf.Lerp(_s.every.x, _s.every.y, hard);
            for (int i = 0; i < Most; i++) if (!Blocks[i].Falls) { float warns = Mathf.Lerp(_s.warns.x, _s.warns.y, hard); Vector2 at = _dice.NextDouble() < _s.aimed ? Ahead(toy, warns * Roll(0.2f, 1.1f)) : new Vector2(Roll(-Half, Half), Roll(-Half, Half)); at.x = Mathf.Clamp(at.x, -Half + 0.6f, Half - 0.6f); at.y = Mathf.Clamp(at.y, -Half + 0.6f, Half - 0.6f); Blocks[i] = new Block { At = at, Left = warns, Warns = warns, Falls = true }; break; }
            return what;
        }
        /// <summary>Where the toy will be if it goes on as it does, turning as it turns.</summary>
        private Vector2 Ahead(Vector2 at, float time) { Vector2 goes = _goes; const float Bit = 0.1f; for (float t = 0f; t < time; t += Bit) { at += goes * Bit; goes = Quaternion.Euler(0f, 0f, _turns * Bit) * goes; } return at; }
        private Event Lose(Event what) { Lives--; _spare = 1f; return Lives <= 0 ? Event.Lost : what; }
    }
}
