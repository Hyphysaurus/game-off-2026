using System;
using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>One chess move: from square, to square (0 = a1, 7 = h1, 63 = h8), and the piece a pawn turns into (0 = none).</summary>
    public readonly struct ChessMove : IEquatable<ChessMove>
    {
        public readonly byte From, To, Promote;
        public ChessMove(int from, int to, int promote = 0) { From = (byte)from; To = (byte)to; Promote = (byte)promote; }
        public bool Equals(ChessMove o) => From == o.From && To == o.To && Promote == o.Promote;
        public override bool Equals(object o) => o is ChessMove m && Equals(m);
        public override int GetHashCode() => From | To << 6 | Promote << 12;
        public override string ToString() => ChessRules.Name(From) + ChessRules.Name(To) + (Promote == 0 ? "" : "" + " pnbrqk"[Promote]);
    }

    /// <summary>
    /// The whole rules of chess, on their own (D-0422): no Unity in here, so they are checked outside the game (perft: the
    /// number of legal games to a depth, against the published counts). White pieces are +1..+6, black -1..-6.
    /// Castling, en passant, promotion, check, mate, stalemate, the fifty-move rule, a position met three times, and too few
    /// pieces left to mate are all here. The board is changed only by <see cref="Make"/> and <see cref="Undo"/>.
    /// </summary>
    public sealed class ChessRules
    {
        public const int Pawn = 1, Knight = 2, Bishop = 3, Rook = 4, Queen = 5, King = 6;
        public enum Ending { None, Checkmate, Stalemate, FiftyMoves, Threefold, TooFewPieces }

        private const int WhiteShort = 1, WhiteLong = 2, BlackShort = 4, BlackLong = 8;
        private static readonly int[] KnightDx = { 1, 2, 2, 1, -1, -2, -2, -1 }, KnightDy = { 2, 1, -1, -2, -2, -1, 1, 2 };
        private static readonly int[] RayDx = { 1, -1, 0, 0, 1, 1, -1, -1 }, RayDy = { 0, 0, 1, -1, 1, -1, 1, -1 };   // 0..3 straight, 4..7 slanted
        private static readonly ulong[] Keys = MakeKeys();

        private struct Past { public ChessMove move; public sbyte moved, taken; public int rights, passing, quiet; }

        private readonly sbyte[] _at = new sbyte[64];
        private readonly Stack<Past> _past = new Stack<Past>();
        private readonly List<ulong> _keys = new List<ulong>();
        private readonly List<ChessMove> _scratch = new List<ChessMove>(64);
        private int _rights, _passing = -1, _quiet;
        private readonly int[] _king = new int[2];   // where each king stands: white, black

        public bool WhiteToMove { get; private set; } = true;
        public int MovesMade => _past.Count;
        public sbyte this[int square] => _at[square];
        public static string Name(int square) => "" + (char)('a' + (square & 7)) + (char)('1' + (square >> 3));

        public ChessRules() { Load("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1"); }
        public ChessRules(string fen) { Load(fen); }

        /// <summary>Sets a position from its FEN line (the standard one-line way to write a chess position).</summary>
        public void Load(string fen)
        {
            string[] part = fen.Split(' ');
            Array.Clear(_at, 0, 64); _past.Clear(); _keys.Clear(); _king[0] = _king[1] = -1;
            int x = 0, y = 7;
            foreach (char c in part[0])
            {
                if (c == '/') { x = 0; y--; continue; }
                if (c >= '1' && c <= '8') { x += c - '0'; continue; }
                int kind = " pnbrqk".IndexOf(char.ToLowerInvariant(c));
                if (kind < 1 || x > 7 || y < 0) throw new FormatException("not a chess position: " + fen);
                int sq = y * 8 + x++;
                _at[sq] = (sbyte)(char.IsUpper(c) ? kind : -kind);
                if (kind == King) _king[char.IsUpper(c) ? 0 : 1] = sq;
            }
            WhiteToMove = part.Length < 2 || part[1] != "b";
            _rights = 0;
            if (part.Length > 2) foreach (char c in part[2]) _rights |= c == 'K' ? WhiteShort : c == 'Q' ? WhiteLong : c == 'k' ? BlackShort : c == 'q' ? BlackLong : 0;
            _passing = part.Length > 3 && part[3].Length == 2 ? (part[3][0] - 'a') + (part[3][1] - '1') * 8 : -1;
            _quiet = part.Length > 4 && int.TryParse(part[4], out int q) ? q : 0;
            _keys.Add(Key());
        }

        // ------------------------------------------------------------------------------------------------ moves

        /// <summary>Every legal move of the side to move, into <paramref name="into"/> (cleared first).</summary>
        public void Legal(List<ChessMove> into, bool takesOnly = false)
        {
            into.Clear();
            Rough(into, takesOnly);
            bool white = WhiteToMove;
            int keep = 0;
            for (int i = 0; i < into.Count; i++)
            {
                ChessMove m = into[i];
                Make(m);
                bool safe = !Attacked(_king[white ? 0 : 1], !white);
                Undo();
                if (safe) into[keep++] = m;
            }
            into.RemoveRange(keep, into.Count - keep);
        }

        /// <summary>Moves that fit how the pieces go; some may leave the own king in check (Legal throws those out).</summary>
        private void Rough(List<ChessMove> into, bool takesOnly)
        {
            int side = WhiteToMove ? 1 : -1;
            for (int sq = 0; sq < 64; sq++)
            {
                int p = _at[sq] * side;
                if (p <= 0) continue;
                int x = sq & 7, y = sq >> 3;
                switch (p)
                {
                    case Pawn:
                        int up = y + side;
                        if (up < 0 || up > 7) break;
                        bool last = up == (side > 0 ? 7 : 0);
                        if (_at[up * 8 + x] == 0 && (!takesOnly || last))
                        {
                            AddPawn(into, sq, up * 8 + x, last);
                            if (!takesOnly && y == (side > 0 ? 1 : 6) && _at[(up + side) * 8 + x] == 0) into.Add(new ChessMove(sq, (up + side) * 8 + x));
                        }
                        for (int dx = -1; dx <= 1; dx += 2)
                        {
                            if (x + dx < 0 || x + dx > 7) continue;
                            int to = up * 8 + x + dx;
                            if (_at[to] * side < 0 || to == _passing) AddPawn(into, sq, to, last);
                        }
                        break;
                    case Knight:
                        for (int i = 0; i < 8; i++) Step(into, sq, x + KnightDx[i], y + KnightDy[i], side, takesOnly);
                        break;
                    case King:
                        for (int i = 0; i < 8; i++) Step(into, sq, x + RayDx[i], y + RayDy[i], side, takesOnly);
                        if (!takesOnly) Castles(into, sq, side);
                        break;
                    default:
                        for (int i = p == Bishop ? 4 : 0; i < (p == Rook ? 4 : 8); i++)
                            for (int n = 1; n < 8 && Step(into, sq, x + RayDx[i] * n, y + RayDy[i] * n, side, takesOnly); n++) { }
                        break;
                }
            }
        }

        private static void AddPawn(List<ChessMove> into, int from, int to, bool last)
        {
            if (!last) { into.Add(new ChessMove(from, to)); return; }
            for (int kind = Queen; kind >= Knight; kind--) into.Add(new ChessMove(from, to, kind));
        }

        /// <summary>Adds the step if it can be taken; true while a long-range piece may go on past it.</summary>
        private bool Step(List<ChessMove> into, int from, int x, int y, int side, bool takesOnly)
        {
            if (x < 0 || x > 7 || y < 0 || y > 7) return false;
            int there = _at[y * 8 + x] * side;
            if (there > 0) return false;
            if (there < 0 || !takesOnly) into.Add(new ChessMove(from, y * 8 + x));
            return there == 0;
        }

        private void Castles(List<ChessMove> into, int sq, int side)
        {
            bool white = side > 0;
            int home = white ? 4 : 60;
            if (sq != home) return;
            bool shortSide = (_rights & (white ? WhiteShort : BlackShort)) != 0, longSide = (_rights & (white ? WhiteLong : BlackLong)) != 0;
            if ((!shortSide && !longSide) || Attacked(home, !white)) return;
            if (shortSide && _at[home + 3] == Rook * side && _at[home + 1] == 0 && _at[home + 2] == 0 && !Attacked(home + 1, !white)) into.Add(new ChessMove(home, home + 2));
            if (longSide && _at[home - 4] == Rook * side && _at[home - 1] == 0 && _at[home - 2] == 0 && _at[home - 3] == 0 && !Attacked(home - 1, !white)) into.Add(new ChessMove(home, home - 2));
        }

        /// <summary>Whether a piece of that colour could take on the square.</summary>
        public bool Attacked(int square, bool byWhite)
        {
            if (square < 0) return false;
            int side = byWhite ? 1 : -1, x = square & 7, y = square >> 3;
            int py = y - side;
            if (py >= 0 && py < 8 && ((x > 0 && _at[py * 8 + x - 1] == Pawn * side) || (x < 7 && _at[py * 8 + x + 1] == Pawn * side))) return true;
            for (int i = 0; i < 8; i++)
            {
                int kx = x + KnightDx[i], ky = y + KnightDy[i];
                if (kx >= 0 && kx < 8 && ky >= 0 && ky < 8 && _at[ky * 8 + kx] == Knight * side) return true;
                for (int n = 1; n < 8; n++)
                {
                    int rx = x + RayDx[i] * n, ry = y + RayDy[i] * n;
                    if (rx < 0 || rx > 7 || ry < 0 || ry > 7) break;
                    int p = _at[ry * 8 + rx] * side;
                    if (p == 0) continue;
                    if (p == Queen || p == (i < 4 ? Rook : Bishop) || (n == 1 && p == King)) return true;
                    break;
                }
            }
            return false;
        }

        /// <summary>Plays the move (it must come from <see cref="Legal"/>).</summary>
        public void Make(ChessMove m)
        {
            sbyte piece = _at[m.From], taken = _at[m.To];
            int kind = Math.Abs(piece), side = piece > 0 ? 1 : -1;
            _past.Push(new Past { move = m, moved = piece, taken = taken, rights = _rights, passing = _passing, quiet = _quiet });
            _at[m.From] = 0;
            _at[m.To] = m.Promote != 0 ? (sbyte)(m.Promote * side) : piece;
            if (kind == Pawn && m.To == _passing) _at[m.To - 8 * side] = 0;
            if (kind == King)
            {
                _king[side > 0 ? 0 : 1] = m.To;
                if (m.To - m.From == 2) { _at[m.To - 1] = _at[m.To + 1]; _at[m.To + 1] = 0; }
                else if (m.From - m.To == 2) { _at[m.To + 1] = _at[m.To - 2]; _at[m.To - 2] = 0; }
            }
            _passing = kind == Pawn && Math.Abs(m.To - m.From) == 16 ? (m.From + m.To) / 2 : -1;
            _rights &= ~(Lost(m.From) | Lost(m.To));
            _quiet = kind == Pawn || taken != 0 ? 0 : _quiet + 1;
            WhiteToMove = !WhiteToMove;
        }

        /// <summary>Takes the last move back.</summary>
        public void Undo()
        {
            Past p = _past.Pop();
            int side = p.moved > 0 ? 1 : -1, kind = Math.Abs(p.moved);
            WhiteToMove = !WhiteToMove;
            _rights = p.rights; _passing = p.passing; _quiet = p.quiet;
            _at[p.move.From] = p.moved;
            _at[p.move.To] = p.taken;
            if (kind == Pawn && p.move.To == _passing) _at[p.move.To - 8 * side] = (sbyte)(-Pawn * side);
            if (kind == King)
            {
                _king[side > 0 ? 0 : 1] = p.move.From;
                if (p.move.To - p.move.From == 2) { _at[p.move.To + 1] = _at[p.move.To - 1]; _at[p.move.To - 1] = 0; }
                else if (p.move.From - p.move.To == 2) { _at[p.move.To - 2] = _at[p.move.To + 1]; _at[p.move.To + 1] = 0; }
            }
        }

        private static int Lost(int square) => square switch
        {
            0 => WhiteLong, 7 => WhiteShort, 4 => WhiteLong | WhiteShort,
            56 => BlackLong, 63 => BlackShort, 60 => BlackLong | BlackShort, _ => 0
        };

        // ------------------------------------------------------------------------------------------------ how it stands

        public bool InCheck => Attacked(_king[WhiteToMove ? 0 : 1], !WhiteToMove);
        public int KingSquare(bool white) => _king[white ? 0 : 1];

        /// <summary>Plays a real move of the game (not one the computer is only thinking about): the position is remembered
        /// for the met-three-times rule.</summary>
        public void Play(ChessMove m) { Make(m); _keys.Add(Key()); }

        /// <summary>Takes the last real move back.</summary>
        public void TakeBack() { Undo(); _keys.RemoveAt(_keys.Count - 1); }

        /// <summary>How the game has ended with the side to move, or None.</summary>
        public Ending Over()
        {
            Legal(_scratch);
            if (_scratch.Count == 0) return InCheck ? Ending.Checkmate : Ending.Stalemate;
            if (_quiet >= 100) return Ending.FiftyMoves;
            ulong now = _keys[_keys.Count - 1];
            int met = 0;
            foreach (ulong k in _keys) if (k == now) met++;
            if (met >= 3) return Ending.Threefold;
            return TooFew() ? Ending.TooFewPieces : Ending.None;
        }

        /// <summary>King against king, with at most one bishop or knight on the board: nobody can mate.</summary>
        private bool TooFew()
        {
            int small = 0;
            for (int i = 0; i < 64; i++)
            {
                int k = Math.Abs(_at[i]);
                if (k == Pawn || k == Rook || k == Queen) return false;
                if (k == Knight || k == Bishop) small++;
            }
            return small <= 1;
        }

        private ulong Key()
        {
            ulong k = WhiteToMove ? 0UL : Keys[768];
            for (int i = 0; i < 64; i++) if (_at[i] != 0) k ^= Keys[i * 12 + (_at[i] > 0 ? _at[i] - 1 : 5 - _at[i])];
            k ^= Keys[769 + _rights];
            // The en passant square counts only when a pawn really stands ready to take there.
            if (_passing >= 0)
            {
                int side = WhiteToMove ? 1 : -1, x = _passing & 7, row = _passing - 8 * side;
                if ((x > 0 && _at[row - 1] == Pawn * side) || (x < 7 && _at[row + 1] == Pawn * side)) k ^= Keys[785 + x];
            }
            return k;
        }

        private static ulong[] MakeKeys()
        {
            var keys = new ulong[793];
            ulong s = 0x9E3779B97F4A7C15UL;
            for (int i = 0; i < keys.Length; i++)
            {
                ulong z = s += 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL; z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                keys[i] = z ^ (z >> 31);
            }
            return keys;
        }
    }
}
