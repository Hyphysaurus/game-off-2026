using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>The marble maze's rules (D-0433), no Unity objects: a maze from a seed (its dead ends are holes), and a marble
    /// rolling in it. Cells are Across x Down; the board's middle is 0, 0, x to the right, y away.</summary>
    public sealed class MazeRun
    {
        public const int Across = 15, Down = 11;
        private readonly MazeSettings _s;
        private readonly bool[] _wall = new bool[Across * Down];
        public readonly List<Vector2Int> Holes = new List<Vector2Int>();
        /// <summary>The way from the start to the goal, cell by cell.</summary>
        public readonly List<Vector2Int> Way = new List<Vector2Int>();
        public Vector2Int Goal => Way[Way.Count - 1];
        public Vector2 Marble { get; private set; }
        public Vector2 Speed { get; private set; }
        public Vector2 Tilt { get; private set; }   // -1 to 1 each way
        public bool Fell { get; private set; }
        public Vector2 FellAt { get; private set; }
        public bool Done { get; private set; }
        /// <summary>The hardest knock against a wall in the last tick.</summary>
        public float Knock { get; private set; }

        public MazeRun(MazeSettings s, int seed)
        {
            _s = s;
            // the best of a few: a long way with plenty of holes beside it
            int best = -1, chosen = seed;
            for (int i = 0; i < 24; i++)
            {
                Carve(seed * 31 + i);
                int worth = Way.Count + Holes.Count * 4 + (Holes.Count >= 3 ? 100 : 0);
                if (worth > best) { best = worth; chosen = seed * 31 + i; }
            }
            Carve(chosen);
            Again();
        }

        public bool Wall(int x, int y) => x < 0 || y < 0 || x >= Across || y >= Down || _wall[y * Across + x];
        public Vector2 At(Vector2Int c) => new Vector2((c.x - (Across - 1) * 0.5f) * _s.cell, (c.y - (Down - 1) * 0.5f) * _s.cell);
        public void Again() { Marble = At(Way[0]); Speed = Vector2.zero; Fell = false; }

        private static readonly Vector2Int[] Sides = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        private void Carve(int seed)
        {
            var dice = new System.Random(seed);
            for (int i = 0; i < _wall.Length; i++) _wall[i] = true;
            var start = new Vector2Int(1, Down - 2); var goal = new Vector2Int(Across - 2, 1);
            var from = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
            var stack = new Stack<Vector2Int>(); stack.Push(start); _wall[start.y * Across + start.x] = false;
            while (stack.Count > 0)
            {
                Vector2Int at = stack.Peek(); int turn = dice.Next(4); bool went = false;
                for (int i = 0; i < 4 && at != goal; i++)   // nothing leads on from the goal: it is always an end
                {
                    Vector2Int d = Sides[(turn + i) & 3], to = at + d * 2;
                    if (to.x < 1 || to.y < 1 || to.x > Across - 2 || to.y > Down - 2 || from.ContainsKey(to)) continue;
                    _wall[(at.y + d.y) * Across + at.x + d.x] = false; _wall[to.y * Across + to.x] = false;
                    from[to] = at; stack.Push(to); went = true;
                    break;
                }
                if (!went) stack.Pop();
            }
            Way.Clear(); Holes.Clear();
            for (Vector2Int at = goal; at != start; at = from[at]) { Way.Add(at); Way.Add(at + (from[at] - at) / 2); }
            Way.Add(start); Way.Reverse();
            foreach (Vector2Int c in from.Keys)
            {
                if (c == start || c == goal) continue;
                int open = 0; foreach (Vector2Int d in Sides) if (!Wall(c.x + d.x, c.y + d.y)) open++;
                if (open == 1) Holes.Add(c);
            }
        }

        public void Tick(float dt, Vector2 stick)
        {
            Knock = 0f;
            if (Fell || Done) return;
            dt = Mathf.Min(dt, 0.1f);
            Tilt = Vector2.Lerp(Tilt, Vector2.ClampMagnitude(stick, 1f), 1f - Mathf.Exp(-_s.tiltEase * dt));
            int steps = Mathf.CeilToInt(dt / 0.004f);
            for (int i = 0; i < steps && !Fell && !Done; i++) Roll(dt / steps);
        }

        private void Roll(float dt)
        {
            Speed += Tilt * (_s.push * dt);
            Speed *= Mathf.Exp(-_s.drag * dt);
            Vector2 p = Marble + Speed * dt; float r = _s.marble * _s.cell, half = _s.cell * 0.5f;
            int cx = Mathf.RoundToInt(p.x / _s.cell + (Across - 1) * 0.5f), cy = Mathf.RoundToInt(p.y / _s.cell + (Down - 1) * 0.5f);
            // flat sides first, corners after, so a marble rolling along blocks does not catch on their joints
            for (int pass = 0; pass < 2; pass++)
                for (int y = cy - 1; y <= cy + 1; y++)
                    for (int x = cx - 1; x <= cx + 1; x++)
                    {
                        if (!Wall(x, y) || ((x == cx || y == cy) ? 0 : 1) != pass) continue;
                        Vector2 c = At(new Vector2Int(x, y)), near = new Vector2(Mathf.Clamp(p.x, c.x - half, c.x + half), Mathf.Clamp(p.y, c.y - half, c.y + half));
                        Vector2 off = p - near; float d = off.magnitude;
                        if (d >= r || d < 1e-5f) continue;
                        Vector2 n = off / d; p = near + n * r;
                        float into = Vector2.Dot(Speed, n);
                        if (into < 0f) { Speed -= n * (into * (1f + _s.bounce)); Knock = Mathf.Max(Knock, -into); }
                    }
            Marble = p;
            foreach (Vector2Int h in Holes) if ((At(h) - p).magnitude < _s.hole * _s.cell) { Fell = true; FellAt = At(h); return; }
            if ((At(Goal) - p).magnitude < _s.cell * 0.4f) Done = true;
        }

        /// <summary>A player for the checks: steers for the next cell of the way, easing off as it gets fast.</summary>
        public Vector2 Robot(float care)
        {
            int near = 0; float best = float.MaxValue;
            for (int i = 0; i < Way.Count; i++) { float d = (At(Way[i]) - Marble).sqrMagnitude; if (d < best) { best = d; near = i; } }
            Vector2 to = At(Way[Mathf.Min(near + 1, Way.Count - 1)]) - Marble;
            return Vector2.ClampMagnitude((to * (2.2f / care) - Speed) * 0.45f, 1f);
        }
    }
}
