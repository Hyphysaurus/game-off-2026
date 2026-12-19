using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Blocks walk a road to the castle, posts beside it stop them (D-0533). Places are in cells, x across and y away, 0,0 the
    /// near left one.</summary>
    public sealed class GuardRun
    {
        public enum Event { None, Built, Stronger, Wrong, Wave, Hurt, Won, Lost }
        public const int Wide = 11, Deep = 7, MostBlocks = 24;
        /// <summary>The corners of the road, from where they come to the castle.</summary>
        public static readonly Vector2Int[] Road = { new Vector2Int(0, 5), new Vector2Int(3, 5), new Vector2Int(3, 1), new Vector2Int(6, 1), new Vector2Int(6, 5), new Vector2Int(9, 5), new Vector2Int(9, 1), new Vector2Int(10, 1) };
        public static readonly float Long = Length();
        public struct Block { public bool On; public float Far, Health, Full; public Vector2 At; public int Kind; }
        public struct Shot { public int Cell, Post; public Vector2 To; }
        private readonly GuardSettings _s;
        private float _next;
        private int _toCome;
        public readonly Block[] Blocks = new Block[MostBlocks];
        /// <summary>For each cell the post on it, or -1, and how strong it is.</summary>
        public readonly int[] Post = new int[Wide * Deep], Level = new int[Wide * Deep];
        private readonly float[] _wait = new float[Wide * Deep];
        public readonly bool[] OnRoad = new bool[Wide * Deep];
        /// <summary>What was fired in the last step.</summary>
        public readonly List<Shot> Shots = new List<Shot>();
        public int Fell { get; private set; }
        public int Wave { get; private set; }
        public int Coins { get; private set; }
        public int Lives { get; private set; }
        public float Rest { get; private set; }
        public bool Won { get; private set; }
        public bool Over => Won || Lives <= 0;

        public GuardRun(GuardSettings s) { _s = s; Coins = s.coins; Lives = s.lives; Rest = s.first; for (int i = 0; i < Post.Length; i++) Post[i] = -1; for (float d = 0f; d <= Long; d += 0.5f) { Vector2 p = Along(d); OnRoad[Mathf.RoundToInt(p.y) * Wide + Mathf.RoundToInt(p.x)] = true; } }
        private static float Length() { float n = 0f; for (int i = 1; i < Road.Length; i++) n += ((Vector2)(Road[i] - Road[i - 1])).magnitude; return n; }
        public static Vector2 Along(float far) { for (int i = 1; i < Road.Length; i++) { Vector2 a = Road[i - 1], b = Road[i]; float n = (b - a).magnitude; if (far <= n) return Vector2.Lerp(a, b, far / n); far -= n; } return Road[Road.Length - 1]; }
        public static Vector2 Cell(int c) => new Vector2(c % Wide, c / Wide);
        public int Price(int cell, int post) => Post[cell] < 0 ? _s.posts[post].cost : Mathf.RoundToInt(_s.posts[Post[cell]].cost * _s.strongerCosts * Level[cell]);

        public Event Build(int cell, int post)
        {
            if (Over || OnRoad[cell]) return Event.Wrong; int price = Price(cell, post); bool there = Post[cell] >= 0; if (Coins < price || (there && Level[cell] >= _s.levels)) return Event.Wrong; Coins -= price; if (there) { Level[cell]++; return Event.Stronger; } Post[cell] = post; Level[cell] = 1; _wait[cell] = 0f; return Event.Built;
        }

        public Event Tick(float dt)
        {
            Shots.Clear(); Fell = 0; if (Over) return Event.None; Event what = Event.None;
            if (Rest > 0f) { if ((Rest -= dt) <= 0f) { _toCome = Mathf.Min(_s.blocks + _s.more * Wave, 60); _next = 0f; what = Event.Wave; } }
            else if (_toCome > 0 && (_next -= dt) <= 0f) for (int i = 0; i < Blocks.Length; i++) if (!Blocks[i].On) { int kind = _toCome % 5 == 1 && Wave > 1 ? 2 : Wave % 3 == 1 ? 1 : 0; float full = _s.tough * Mathf.Pow(_s.tougher, Wave) * (kind == 2 ? 2.6f : kind == 1 ? 0.65f : 1f); Blocks[i] = new Block { On = true, Kind = kind, Full = full, Health = full, At = Along(0f) }; _toCome--; _next = kind == 1 ? 0.55f : 0.85f; break; }
            int alive = 0; for (int i = 0; i < Blocks.Length; i++)
            {
                if (!Blocks[i].On) continue; float slow = 1f; for (int c = 0; c < Post.Length; c++) if (Post[c] >= 0 && _s.posts[Post[c]].slow < 1f && (Cell(c) - Blocks[i].At).magnitude <= _s.posts[Post[c]].range) slow = Mathf.Min(slow, Mathf.Pow(_s.posts[Post[c]].slow, 1f + (Level[c] - 1) * 0.35f));
                Blocks[i].Far += _s.pace * (Blocks[i].Kind == 1 ? 1.45f : Blocks[i].Kind == 2 ? 0.75f : 1f) * slow * dt; Blocks[i].At = Along(Blocks[i].Far); if (Blocks[i].Far < Long) { alive++; continue; } Blocks[i].On = false; Lives -= Blocks[i].Kind == 2 ? 2 : 1; what = Event.Hurt; if (Lives <= 0) { Lives = 0; return Event.Lost; }
            }
            for (int c = 0; c < Post.Length; c++)
            {
                if (Post[c] < 0) continue; GuardSettings.Post p = _s.posts[Post[c]]; if (p.damage <= 0f || (_wait[c] -= dt) > 0f) continue; int first = -1; for (int i = 0; i < Blocks.Length; i++) if (Blocks[i].On && (Blocks[i].At - Cell(c)).magnitude <= p.range && (first < 0 || Blocks[i].Far > Blocks[first].Far)) first = i; if (first < 0) { _wait[c] = 0f; continue; }
                _wait[c] = p.every; Vector2 to = Blocks[first].At; float hit = p.damage * Mathf.Pow(_s.stronger, Level[c] - 1); Shots.Add(new Shot { Cell = c, Post = Post[c], To = to }); for (int i = 0; i < Blocks.Length; i++) if (Blocks[i].On && (i == first || (p.splash > 0f && (Blocks[i].At - to).magnitude <= p.splash)) && (Blocks[i].Health -= hit) <= 0f) { Blocks[i].On = false; alive--; Fell++; Coins += _s.perBlock * (Blocks[i].Kind == 2 ? 3 : 1); }
            }
            if (Rest > 0f || _toCome > 0 || alive > 0) return what; Wave++; if (Wave >= _s.waves) { Won = true; return Event.Won; } Coins += _s.perWave; Rest = _s.between; return what;
        }
    }
}
