using UnityEngine;

namespace ShiftJam
{
    /// <summary>Half a peg picture is shown, the other half is to be put in, mirrored, later turned upside down too (D-0538). Columns
    /// from the left, rows from below; 0 is an empty hole.</summary>
    public sealed class MirrorRun
    {
        public enum Event { None, Put, Clear, Lost }
        public const int Half = 4, Wide = Half * 2, Rows = 6, Colours = 3;
        private readonly MirrorSettings _s;
        private readonly System.Random _dice;
        public readonly int[,] At = new int[Wide, Rows];
        public int Round { get; private set; }
        public float Seconds { get; private set; }
        public bool Clear { get; private set; }
        public bool Won => Round >= _s.pegs.Length;
        public bool Over => Won || Seconds <= 0f;
        public bool Turned => Round >= _s.turnedFrom;

        public MirrorRun(MirrorSettings s, int seed) { _s = s; _dice = new System.Random(seed); Seconds = s.seconds; Deal(); }
        private void Deal()
        {
            // pegs that touch, so that it looks like a figure
            System.Array.Clear(At, 0, At.Length); Clear = false; int want = Mathf.Min(_s.pegs[Round], Half * Rows - 2), n = 0, x = Half - 1 - _dice.Next(2), y = 1 + _dice.Next(Rows - 2); for (int tries = 0; n < want && tries < 4000; tries++) { if (At[x, y] == 0) { At[x, y] = 1 + _dice.Next(Colours); n++; } int way = _dice.Next(4); x = Mathf.Clamp(x + (way == 0 ? 1 : way == 1 ? -1 : 0), 0, Half - 1); y = Mathf.Clamp(y + (way == 2 ? 1 : way == 3 ? -1 : 0), 0, Rows - 1); }
            // a picture that is the same upside down would not show which rule holds
            bool same = true; for (int a = 0; a < Half; a++) for (int b = 0; b < Rows; b++) same &= At[a, b] == At[a, Rows - 1 - b]; if (same) Deal();
        }
        /// <summary>What belongs into a hole of the right half.</summary>
        public int Wanted(int x, int y) => At[Wide - 1 - x, Turned ? Rows - 1 - y : y];
        private bool Done() { for (int x = Half; x < Wide; x++) for (int y = 0; y < Rows; y++) if (At[x, y] != Wanted(x, y)) return false; return true; }
        public Event Put(int x, int y, int colour) { if (Over || Clear || x < Half || x >= Wide || y < 0 || y >= Rows || At[x, y] == colour) return Event.None; At[x, y] = colour; Clear = Done(); return Clear ? Event.Clear : Event.Put; }
        public Event Step(int x, int y) => x < Half || x >= Wide ? Event.None : Put(x, y, (At[x, y] + 1) % (Colours + 1));
        public Event Tick(float dt) { if (Over || Clear) return Event.None; return (Seconds -= dt) <= 0f ? Event.Lost : Event.None; }
        public void Next() { if (!Clear) return; Round++; if (!Won) Deal(); }
    }
}
