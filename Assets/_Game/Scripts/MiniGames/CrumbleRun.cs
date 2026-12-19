using UnityEngine;

namespace ShiftJam
{
    /// <summary>A square floor of tiles that crack, drop and come back (D-0494).</summary>
    public sealed class CrumbleRun
    {
        public enum Tile : byte { Whole, Cracked, Gone }
        public const int Side = 7;
        private readonly CrumbleSettings _s;
        private readonly System.Random _dice;
        private readonly Tile[] _tiles = new Tile[Side * Side];
        private readonly float[] _left = new float[Side * Side];
        private float _next;
        public float Time { get; private set; }
        /// <summary>Tiles that dropped in the last tick.</summary>
        public int Dropped { get; private set; }
        public bool Won => Time >= _s.starSeconds;

        public CrumbleRun(CrumbleSettings s, int seed) { _s = s; _dice = new System.Random(seed); _next = s.ready; }
        public Tile this[int i] => _tiles[i];
        public float Left(int i) => _left[i];

        /// <param name="on">The tile stood on, or -1 in the air.</param>
        public void Tick(float dt, int on)
        {
            Time += dt; Dropped = 0;
            for (int i = 0; i < _tiles.Length; i++)
            {
                if (_tiles[i] == Tile.Whole || (_left[i] -= dt) > 0f) continue;
                if (_tiles[i] == Tile.Cracked) { _tiles[i] = Tile.Gone; _left[i] = _s.back; Dropped++; } else _tiles[i] = Tile.Whole;
            }
            if (Time < _s.ready) return;
            if (on >= 0 && _tiles[on] == Tile.Whole) Crack(on, _s.holds);
            if ((_next -= dt) > 0f) return; _next = Mathf.Lerp(_s.others.x, _s.others.y, Time / _s.starSeconds);
            int whole = 0; foreach (Tile t in _tiles) if (t == Tile.Whole) whole++; if (whole == 0) return; int pick = _dice.Next(whole); for (int i = 0; i < _tiles.Length; i++) if (_tiles[i] == Tile.Whole && pick-- == 0) { Crack(i, _s.holds * _s.warning); break; }
        }
        private void Crack(int i, float left) { _tiles[i] = Tile.Cracked; _left[i] = left; }
    }
}
