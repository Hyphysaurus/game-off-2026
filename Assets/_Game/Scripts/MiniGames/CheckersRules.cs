using System;
using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>
    /// The rules of checkers (English draughts) and its computer player, on their own (D-0422): no Unity in here, checked
    /// outside the game against the published game counts. Light men are +1, light kings +2, dark -1 and -2. They stand on the
    /// board's dark squares; light goes first and up the board. A move is one step or one jump: a piece that can jump must, and
    /// a piece that has jumped and can jump on keeps the turn (<see cref="Chained"/>). A man that reaches the far row becomes a
    /// king and its turn ends.
    /// </summary>
    public sealed class CheckersRules
    {
        public readonly struct Step
        {
            public readonly sbyte From, To, Over;   // Over: the square jumped, -1 for a plain step
            public Step(int from, int to, int over) { From = (sbyte)from; To = (sbyte)to; Over = (sbyte)over; }
        }

        private struct Past { public Step step; public sbyte moved, taken, chained; public bool light; public int quiet; }

        private readonly sbyte[] _at = new sbyte[64];
        private readonly Stack<Past> _past = new Stack<Past>();
        private readonly List<List<Step>> _lists = new List<List<Step>>();
        private readonly List<Step> _scratch = new List<Step>(), _first = new List<Step>();
        private readonly List<int> _score = new List<int>();
        private readonly System.Diagnostics.Stopwatch _clock = new System.Diagnostics.Stopwatch();
        private readonly Random _dice;
        private int _chained = -1, _quiet, _depth, _slack, _next, _best;

        public bool LightToMove { get; private set; } = true;
        public int Chained => _chained;
        public Step Choice { get; private set; }
        public sbyte this[int square] => _at[square];
        /// <summary>Turns in a row with no jump and no man moved; 80 (forty each) is a draw.</summary>
        public int Quiet => _quiet;

        public CheckersRules(int seed) { _dice = new Random(seed); Setup(); }

        public static bool Dark(int square) => (((square & 7) + (square >> 3)) & 1) == 0;   // a1 is a dark square

        public void Setup()
        {
            Clear();
            for (int s = 0; s < 64; s++) if (Dark(s)) _at[s] = (sbyte)(s < 24 ? 1 : s >= 40 ? -1 : 0);
        }

        public void Clear() { Array.Clear(_at, 0, 64); _past.Clear(); _chained = -1; _quiet = 0; LightToMove = true; }
        public void Put(int square, int piece) => _at[square] = (sbyte)piece;
        public void SetTurn(bool light) => LightToMove = light;

        public void Legal(List<Step> into)
        {
            into.Clear();
            int side = LightToMove ? 1 : -1;
            bool jumps = false;
            for (int s = 0; s < 64; s++)
            {
                if (_at[s] * side <= 0 || (_chained >= 0 && s != _chained)) continue;
                int x = s & 7, y = s >> 3;
                bool king = Math.Abs(_at[s]) == 2;
                for (int d = 0; d < 4; d++)
                {
                    int dx = (d & 1) == 0 ? 1 : -1, dy = (d & 2) == 0 ? side : -side;
                    if (!king && dy != side) continue;
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || nx > 7 || ny < 0 || ny > 7) continue;
                    int n = ny * 8 + nx;
                    if (_at[n] == 0)
                    {
                        if (!jumps && _chained < 0) into.Add(new Step(s, n, -1));
                        continue;
                    }
                    if (_at[n] * side > 0) continue;
                    int fx = nx + dx, fy = ny + dy;
                    if (fx < 0 || fx > 7 || fy < 0 || fy > 7 || _at[fy * 8 + fx] != 0) continue;
                    if (!jumps) { into.Clear(); jumps = true; }   // a jump is there: the plain steps no longer count
                    into.Add(new Step(s, fy * 8 + fx, n));
                }
            }
        }

        public void Make(Step m)
        {
            sbyte piece = _at[m.From];
            _past.Push(new Past { step = m, moved = piece, taken = m.Over >= 0 ? _at[m.Over] : (sbyte)0, chained = (sbyte)_chained, light = LightToMove, quiet = _quiet });
            _at[m.From] = 0;
            if (m.Over >= 0) _at[m.Over] = 0;
            bool crowned = Math.Abs(piece) == 1 && (m.To >> 3) == (piece > 0 ? 7 : 0);
            _at[m.To] = crowned ? (sbyte)(piece * 2) : piece;
            _quiet = m.Over >= 0 || Math.Abs(piece) == 1 ? 0 : _quiet + 1;
            if (m.Over >= 0 && !crowned && CanJump(m.To)) { _chained = m.To; return; }
            _chained = -1;
            LightToMove = !LightToMove;
        }

        public void Undo()
        {
            Past p = _past.Pop();
            _at[p.step.To] = 0;
            _at[p.step.From] = p.moved;
            if (p.step.Over >= 0) _at[p.step.Over] = p.taken;
            _chained = p.chained; _quiet = p.quiet; LightToMove = p.light;
        }

        private bool CanJump(int s)
        {
            int side = _at[s] > 0 ? 1 : -1, x = s & 7, y = s >> 3;
            bool king = Math.Abs(_at[s]) == 2;
            for (int d = 0; d < 4; d++)
            {
                int dx = (d & 1) == 0 ? 1 : -1, dy = (d & 2) == 0 ? side : -side;
                if (!king && dy != side) continue;
                int fx = x + dx * 2, fy = y + dy * 2;
                if (fx < 0 || fx > 7 || fy < 0 || fy > 7) continue;
                if (_at[(y + dy) * 8 + x + dx] * side < 0 && _at[fy * 8 + fx] == 0) return true;
            }
            return false;
        }

        /// <summary>The side to move has nothing it can play: it has lost.</summary>
        public bool Stuck { get { Legal(_scratch); return _scratch.Count == 0; } }

        // ------------------------------------------------------------------------------------------------ the computer

        public void Begin(int depth, int slack)
        {
            _depth = Math.Max(1, Math.Min(10, depth)); _slack = Math.Max(0, slack);
            Legal(_first); _score.Clear(); _next = 0; _best = -1000000;
        }

        public bool Think(double milliseconds)
        {
            _clock.Restart();
            while (_next < _first.Count)
            {
                bool me = LightToMove;
                Make(_first[_next]);
                int alpha = _best - _slack - 1;
                int s = LightToMove == me ? Search(_depth - 1, alpha, 1000000, 1) : -Search(_depth - 1, -1000000, -alpha, 1);
                Undo();
                _score.Add(s); _best = Math.Max(_best, s); _next++;
                if (_clock.Elapsed.TotalMilliseconds >= milliseconds && _next < _first.Count) return false;
            }
            int floor = _best > 50000 ? _best : _best - _slack, count = 0;
            for (int i = 0; i < _score.Count; i++) if (_score[i] >= floor && _dice.Next(++count) == 0) Choice = _first[i];
            return true;
        }

        private int Search(int depth, int alpha, int beta, int ply)
        {
            while (_lists.Count <= ply) _lists.Add(new List<Step>(16));
            List<Step> moves = _lists[ply];
            Legal(moves);
            if (moves.Count == 0) return -100000 + ply;
            if (depth <= 0 && (moves[0].Over < 0 || ply > 24)) return Worth();   // never stops in the middle of an exchange
            bool me = LightToMove;
            for (int i = 0; i < moves.Count; i++)
            {
                Make(moves[i]);
                int s = LightToMove == me ? Search(depth - 1, alpha, beta, ply + 1) : -Search(depth - 1, -beta, -alpha, ply + 1);
                Undo();
                if (s > alpha) alpha = s;
                if (alpha >= beta) break;
            }
            return alpha;
        }

        private int Worth()
        {
            int sum = 0;
            for (int s = 0; s < 64; s++)
            {
                int p = _at[s];
                if (p == 0) continue;
                int y = s >> 3, x = s & 7;
                if (p == 1) sum += 100 + y * 3 + (y == 0 ? 8 : 0);
                else if (p == -1) sum -= 100 + (7 - y) * 3 + (y == 7 ? 8 : 0);
                else sum += (p > 0 ? 1 : -1) * (165 + (x > 1 && x < 6 && y > 1 && y < 6 ? 8 : 0));
            }
            return LightToMove ? sum : -sum;
        }
    }
}
