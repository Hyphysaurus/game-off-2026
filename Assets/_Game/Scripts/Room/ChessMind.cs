using System;
using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>
    /// The computer's side of the chess board (D-0422). It looks a set number of moves ahead and follows captures to their
    /// end, then picks among the moves that came out nearly as good as the best (Slack), so it is beatable and does not play
    /// the same game twice. The thinking is cut into slices: <see cref="Think"/> does one first move at a time until the
    /// frame's time is used up, because a web build has no second thread. No Unity in here.
    /// </summary>
    public sealed class ChessMind
    {
        private const int Mate = 100000;
        private static readonly int[] Worth = { 0, 100, 320, 330, 500, 900, 0 };

        private readonly ChessRules _board;
        private readonly Random _dice;
        private readonly List<ChessMove> _first = new List<ChessMove>();
        private readonly List<int> _score = new List<int>();
        private readonly List<List<ChessMove>> _lists = new List<List<ChessMove>>();
        private readonly System.Diagnostics.Stopwatch _clock = new System.Diagnostics.Stopwatch();
        private int _depth, _slack, _next, _best;

        public ChessMove Choice { get; private set; }
        public bool Done { get; private set; } = true;

        public ChessMind(ChessRules board, int seed) { _board = board; _dice = new Random(seed); }

        /// <summary>Starts on the side to move. Depth: moves ahead (1 to 4). Slack: how much worse than the best (100 = a
        /// pawn) a move may be and still get picked.</summary>
        public void Begin(int depth, int slack)
        {
            _depth = Math.Max(1, Math.Min(4, depth)); _slack = Math.Max(0, slack);
            _board.Legal(_first);
            Order(_first);
            _score.Clear(); _next = 0; _best = -Mate * 2;
            Done = _first.Count == 0;
        }

        /// <summary>Goes on for about this long; true once the move is chosen.</summary>
        public bool Think(double milliseconds)
        {
            if (Done) return true;
            _clock.Restart();
            while (_next < _first.Count)
            {
                _board.Make(_first[_next]);
                // The window is kept Slack wide, so a move that is only a little worse still gets its true score.
                int s = -Search(_depth - 1, -Mate * 2, -(_best - _slack - 1), 1);
                _board.Undo();
                _score.Add(s);
                _best = Math.Max(_best, s);
                _next++;
                if (_clock.Elapsed.TotalMilliseconds >= milliseconds && _next < _first.Count) return false;
            }
            // A mate in hand is always played; otherwise any move within Slack of the best.
            int floor = _best > Mate / 2 ? _best : _best - _slack, count = 0;
            for (int i = 0; i < _score.Count; i++) if (_score[i] >= floor && _dice.Next(++count) == 0) Choice = _first[i];
            Done = true;
            return true;
        }

        private int Search(int depth, int low, int high, int ply)
        {
            if (depth <= 0) return Quiet(low, high, ply, 6);
            List<ChessMove> moves = ListFor(ply);
            _board.Legal(moves);
            if (moves.Count == 0) return _board.InCheck ? -Mate + ply : 0;
            Order(moves);
            for (int i = 0; i < moves.Count; i++)
            {
                _board.Make(moves[i]);
                int s = -Search(depth - 1, -high, -low, ply + 1);
                _board.Undo();
                if (s >= high) return s;
                if (s > low) low = s;
            }
            return low;
        }

        /// <summary>Follows captures to their end, so it does not stop thinking in the middle of a trade.</summary>
        private int Quiet(int low, int high, int ply, int left)
        {
            int still = Value();
            if (still >= high || left == 0) return still;
            if (still > low) low = still;
            List<ChessMove> moves = ListFor(ply);
            _board.Legal(moves, true);
            Order(moves);
            for (int i = 0; i < moves.Count; i++)
            {
                _board.Make(moves[i]);
                int s = -Quiet(-high, -low, ply + 1, left - 1);
                _board.Undo();
                if (s >= high) return s;
                if (s > low) low = s;
            }
            return low;
        }

        /// <summary>How good the position is for the side to move: what is on the board, and a little for where it stands.</summary>
        private int Value()
        {
            int sum = 0, heavy = 0;
            for (int i = 0; i < 64; i++) { int k = Math.Abs(_board[i]); if (k > ChessRules.Pawn && k < ChessRules.King) heavy += Worth[k]; }
            bool late = heavy < 2600;
            for (int i = 0; i < 64; i++)
            {
                int p = _board[i];
                if (p == 0) continue;
                bool white = p > 0;
                int k = white ? p : -p, x = i & 7, y = white ? i >> 3 : 7 - (i >> 3);
                int middle = Math.Min(x, 7 - x) + Math.Min(y, 7 - y);   // 0 in a corner, 6 in the centre
                int v = Worth[k];
                switch (k)
                {
                    case ChessRules.Pawn: v += late ? y * y * 3 : y * 4 + (x == 3 || x == 4 ? y * 5 : 0); break;
                    case ChessRules.Knight: v += middle * 9 - 25; break;
                    case ChessRules.Bishop: v += middle * 4 - (y == 0 ? 12 : 0); break;
                    case ChessRules.Rook: v += y == 6 ? 20 : 0; break;
                    case ChessRules.Queen: v += middle * 2; break;
                    default: v += late ? middle * 8 : (y == 0 ? (x == 6 || x == 2 ? 35 : 10) : -y * 20); break;
                }
                sum += white ? v : -v;
            }
            return _board.WhiteToMove ? sum : -sum;
        }

        /// <summary>The biggest captures by the smallest pieces first: the search throws more away that way.</summary>
        private void Order(List<ChessMove> moves)
        {
            for (int i = 1; i < moves.Count; i++)
            {
                ChessMove m = moves[i];
                int r = Rank(m), j = i - 1;
                while (j >= 0 && Rank(moves[j]) < r) { moves[j + 1] = moves[j]; j--; }
                moves[j + 1] = m;
            }
        }

        private int Rank(ChessMove m)
        {
            int taken = Math.Abs(_board[m.To]);
            return (taken != 0 ? 10 * Worth[taken] - Worth[Math.Abs(_board[m.From])] + 1000 : 0) + (m.Promote != 0 ? Worth[m.Promote] : 0);
        }

        private List<ChessMove> ListFor(int ply)
        {
            while (_lists.Count <= ply) _lists.Add(new List<ChessMove>(48));
            return _lists[ply];
        }
    }
}
