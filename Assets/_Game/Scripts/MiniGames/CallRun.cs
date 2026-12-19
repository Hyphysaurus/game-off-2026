using UnityEngine;

namespace ShiftJam
{
    /// <summary>A floor of coloured tiles; one colour is called, and after a moment all the others are gone (D-0520). Places are seen
    /// from the floor's middle; tiles are y * 6 + x from the near left one.</summary>
    public sealed class CallRun
    {
        public enum Event { None, Call, Safe, Wrong, Won, Lost }
        public const int Side = 6, Tiles = Side * Side, Colours = 5;
        public const float Step = 2.1f;
        private readonly CallSettings _s;
        private readonly System.Random _dice;
        private readonly int[] _order = new int[Tiles];
        public readonly int[] Is = new int[Tiles];
        public int Called { get; private set; } = -1;
        public int Round { get; private set; }
        public int Lives { get; private set; }
        /// <summary>The wrong tiles are away right now.</summary>
        public bool Gone { get; private set; }
        public float Left { get; private set; }
        public bool Won { get; private set; }
        public bool Over => Won || Lives <= 0;

        public CallRun(CallSettings s, int seed) { _s = s; _dice = new System.Random(seed); Lives = s.lives; for (int i = 0; i < Tiles; i++) { _order[i] = i; Is[i] = _dice.Next(Colours); } Gone = true; Left = 1f; Called = -1; }
        public static Vector3 At(int tile) => new Vector3((tile % Side - (Side - 1) * 0.5f) * Step, 0f, (tile / Side - (Side - 1) * 0.5f) * Step);
        public static int Under(Vector2 p) { int x = Mathf.FloorToInt(p.x / Step + Side * 0.5f), y = Mathf.FloorToInt(p.y / Step + Side * 0.5f); return x < 0 || y < 0 || x >= Side || y >= Side ? -1 : y * Side + x; }
        private float Along => Round / (float)Mathf.Max(1, _s.rounds - 1);

        private void Deal()
        {
            int was = Called; do Called = _dice.Next(Colours); while (Called == was); for (int i = Tiles - 1; i > 0; i--) { int k = _dice.Next(i + 1); (_order[i], _order[k]) = (_order[k], _order[i]); }
            int right = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(_s.right.x, _s.right.y, Along)), 1, Tiles); for (int i = 0; i < Tiles; i++) { int c = Called; if (i >= right) { c = _dice.Next(Colours - 1); if (c >= Called) c++; } Is[_order[i]] = c; } Gone = false; Left = Mathf.Lerp(_s.seconds.x, _s.seconds.y, Along);
        }

        public Event Tick(float dt, Vector2 toy)
        {
            if (Over || (Left -= dt) > 0f) return Event.None; if (Gone) { Deal(); return Event.Call; }
            Gone = true; Left = _s.gone; Round++; int on = Under(toy); bool safe = on >= 0 && Is[on] == Called; if (!safe && --Lives <= 0) return Event.Lost; if (Round >= _s.rounds) { Won = true; return Event.Won; } return safe ? Event.Safe : Event.Wrong;
        }
    }
}
