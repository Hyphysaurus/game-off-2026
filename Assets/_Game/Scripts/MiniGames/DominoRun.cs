using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>One board of the domino line (D-0445), no scene objects: a line that is steered past every pawn before the
    /// dominoes run out; it ends at the board's edge or at itself. Then it falls, one after the other.</summary>
    public sealed class DominoRun
    {
        public enum Phase { Ready, Laying, Falling, Over }
        public struct Piece { public Vector2 At; public float Way; }
        private readonly DominoSettings _s;
        public readonly List<Piece> Pieces = new List<Piece>();
        public readonly Vector2[] Pawns;
        private readonly int[] _passed;   // the domino that knocks it, or -1
        private float _gone, _clock;
        public Phase Now { get; private set; }
        public Vector2 Head { get; private set; }
        public float Way { get; private set; }
        public int Left { get; private set; }
        public int Passed { get; private set; }
        public bool Won => Passed == Pawns.Length;
        public int PassedAt(int pawn) => _passed[pawn];
        /// <summary>The shortest way past every pawn.</summary>
        public float Shortest { get; }
        public readonly int[] BestOrder;

        public DominoRun(DominoSettings s, int board, int seed)
        {
            _s = s; var dice = new System.Random(seed); Head = new Vector2(-s.half.x + 2.5f, -s.half.y + 2.5f); Way = 45f;
            Pawns = new Vector2[s.pawns]; _passed = new int[s.pawns];
            for (int i = 0; i < Pawns.Length; i++)
            {
                _passed[i] = -1; bool good = false;
                for (int t = 0; t < 300 && !good; t++)
                {
                    Pawns[i] = new Vector2(((float)dice.NextDouble() * 2f - 1f) * (s.half.x - 4f), ((float)dice.NextDouble() * 2f - 1f) * (s.half.y - 4f));
                    good = (Pawns[i] - Head).magnitude > 10f; for (int j = 0; j < i; j++) good &= (Pawns[i] - Pawns[j]).magnitude > 7.5f;
                }
            }
            Shortest = float.MaxValue; var order = new int[Pawns.Length]; for (int i = 0; i < order.Length; i++) order[i] = i; BestOrder = (int[])order.Clone();
            float best = float.MaxValue; Tour(order, 0, 0f, Head, ref best); Shortest = best;
            Left = Mathf.CeilToInt(Shortest / s.apart * Mathf.Lerp(s.spare.x, s.spare.y, Mathf.Clamp01(board / (float)Mathf.Max(1, s.starBoards - 1)))) + 2;
        }

        private void Tour(int[] order, int from, float sofar, Vector2 at, ref float best)
        {
            if (sofar >= best) return;
            if (from == order.Length) { best = sofar; order.CopyTo(BestOrder, 0); return; }
            for (int i = from; i < order.Length; i++)
            {
                (order[from], order[i]) = (order[i], order[from]);
                Tour(order, from + 1, sofar + (Pawns[order[from]] - at).magnitude, Pawns[order[from]], ref best);
                (order[from], order[i]) = (order[i], order[from]);
            }
        }

        public void Begin() { if (Now == Phase.Ready) { Now = Phase.Laying; Lay(); } }
        /// <summary>Lets the line fall as it is.</summary>
        public void Drop() { if (Now == Phase.Laying) { Now = Phase.Falling; _clock = 0f; } }

        /// <returns>1 a domino was laid, 2 and it passed a pawn, 0 nothing.</returns>
        public int Tick(float dt, float steer)
        {
            if (Now == Phase.Falling)
            {
                _clock += dt; if (_clock > Pieces.Count * _s.fallEach + _s.after) Now = Phase.Over;
                return 0;
            }
            if (Now != Phase.Laying) return 0;
            int what = 0; dt = Mathf.Min(dt, 0.1f);
            for (float left = dt; left > 0f && Now == Phase.Laying; left -= 0.01f)
            {
                float t = Mathf.Min(left, 0.01f); Way += Mathf.Clamp(steer, -1f, 1f) * _s.turn * t;
                float a = Way * Mathf.Deg2Rad; Head += new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (_s.speed * t); _gone += _s.speed * t;
                if (Mathf.Abs(Head.x) > _s.half.x - 0.8f || Mathf.Abs(Head.y) > _s.half.y - 0.8f || Crosses()) { Drop(); break; }
                if (_gone < _s.apart) continue;
                _gone -= _s.apart; what = Mathf.Max(what, Lay() ? 2 : 1);
                if (Left <= 0 || Won) Drop();
            }
            return what;
        }

        private bool Crosses()
        {
            for (int i = 0; i < Pieces.Count - 3; i++) if ((Pieces[i].At - Head).sqrMagnitude < _s.cross * _s.cross) return true;
            return false;
        }

        private bool Lay()
        {
            Pieces.Add(new Piece { At = Head, Way = Way }); Left--; bool any = false;
            for (int i = 0; i < Pawns.Length; i++) if (_passed[i] < 0 && (Pawns[i] - Head).magnitude <= _s.reach) { _passed[i] = Pieces.Count - 1; Passed++; any = true; }
            return any;
        }

        /// <summary>How far over domino <paramref name="i"/> is, 0 to 1.</summary>
        public float Fallen(int i) => Now < Phase.Falling ? 0f : Now == Phase.Over ? 1f : Mathf.Clamp01((_clock - i * _s.fallEach) / _s.fallSeconds);

        /// <summary>For the checks: steers at the pawns in the shortest order.</summary>
        public float Robot(float clumsy)
        {
            foreach (int p in BestOrder)
            {
                if (_passed[p] >= 0) continue;
                Vector2 to = Pawns[p] - Head; float off = Mathf.DeltaAngle(Way, Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg);
                return Mathf.Abs(off) < clumsy ? 0f : Mathf.Clamp(off / 12f, -1f, 1f);
            }
            return 0f;
        }
    }
}
