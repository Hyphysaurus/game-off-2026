using System.Collections.Generic;

namespace ShiftJam
{
    public enum BoardEnd { None, Won, Lost, Draw }

    /// <summary>One game played on the 8 x 8 board against the computer (D-0422): BoardTable shows it and plays it without
    /// knowing which it is. The player has the light pieces, at the bottom, and goes first. Square 0 is the near left corner,
    /// 7 the near right, 63 the far right. A piece is a number: the light ones above 0, the dark ones below.</summary>
    public interface IBoardGame
    {
        string Title { get; }
        int this[int square] { get; }
        bool PlayersTurn { get; }
        bool CanMove(int from);
        void Targets(int from, List<int> into);
        void Play(int from, int to);
        /// <summary>A square to mark red (a king in check), or -1.</summary>
        int Danger { get; }
        /// <summary>The piece that must go on moving (a checkers double jump), or -1.</summary>
        int MustGoOn { get; }
        BoardEnd Over { get; }
        void BeginThinking();
        bool Think(double milliseconds, out int from, out int to);
        void Restart();
        /// <summary>A puzzle is won by one move: a wrong one is taken back.</summary>
        bool TakesBack { get; }
        void TakeBack();
    }

    public class ChessBoard : IBoardGame
    {
        protected readonly ChessRules Rules = new ChessRules();
        private readonly ChessMind _mind;
        private readonly int _depth, _slack;
        private readonly List<ChessMove> _legal = new List<ChessMove>();
        private int _legalAt = -1;
        private ChessRules.Ending _over;

        public ChessBoard(string title, int depth, int slack, int seed) { Title = title; _depth = depth; _slack = slack; _mind = new ChessMind(Rules, seed); }

        public string Title { get; }
        public int this[int square] => Rules[square];
        public bool PlayersTurn => Rules.WhiteToMove;
        public int MustGoOn => -1;
        public int Danger => Rules.InCheck ? Rules.KingSquare(Rules.WhiteToMove) : -1;
        public virtual bool TakesBack => false;
        public void TakeBack() { Rules.TakeBack(); Fresh(); }

        protected void Fresh() { _legalAt = -1; _over = Rules.Over(); }
        private List<ChessMove> Legal { get { if (_legalAt != Rules.MovesMade) { Rules.Legal(_legal); _legalAt = Rules.MovesMade; } return _legal; } }

        public bool CanMove(int from) { foreach (ChessMove m in Legal) if (m.From == from) return true; return false; }
        public void Targets(int from, List<int> into) { into.Clear(); foreach (ChessMove m in Legal) if (m.From == from && !into.Contains(m.To)) into.Add(m.To); }

        public void Play(int from, int to)
        {
            // a pawn on the far row always becomes a queen (the computer says which itself)
            foreach (ChessMove m in Legal)
                if (m.From == from && m.To == to && (m.Promote == 0 || m.Promote == ChessRules.Queen)) { Rules.Play(m); Fresh(); return; }
        }

        public BoardEnd Over => _over == ChessRules.Ending.None ? BoardEnd.None : _over != ChessRules.Ending.Checkmate ? BoardEnd.Draw : Rules.WhiteToMove ? BoardEnd.Lost : BoardEnd.Won;
        public void BeginThinking() => _mind.Begin(_depth, _slack);
        public bool Think(double milliseconds, out int from, out int to)
        {
            bool done = _mind.Think(milliseconds);
            from = _mind.Choice.From; to = _mind.Choice.To;
            return done;
        }
        public virtual void Restart() { Rules.Load("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1"); Fresh(); }
    }

    /// <summary>Checkmate in one move: every position is checked by the rules outside the game to have such a move.</summary>
    public sealed class ChessPuzzles : ChessBoard
    {
        private readonly string[] _positions;
        private int _at = -1;
        public ChessPuzzles(string title, string[] positions) : base(title, 1, 0, 1) { _positions = positions; }
        public override bool TakesBack => true;
        /// <summary>The next puzzle; the last is followed by the first.</summary>
        public override void Restart() { _at = (_at + 1) % _positions.Length; Rules.Load(_positions[_at]); Fresh(); }
    }

    public sealed class CheckersBoard : IBoardGame
    {
        private readonly CheckersRules _rules;
        private readonly int _depth, _slack;
        private readonly List<CheckersRules.Step> _legal = new List<CheckersRules.Step>();

        public CheckersBoard(string title, int depth, int slack, int seed) { Title = title; _depth = depth; _slack = slack; _rules = new CheckersRules(seed); }

        public string Title { get; }
        public int this[int square] => _rules[square];
        public bool PlayersTurn => _rules.LightToMove;
        public int MustGoOn => _rules.Chained;
        public int Danger => -1;
        public bool TakesBack => false;
        public void TakeBack() { }
        public bool CanMove(int from) { _rules.Legal(_legal); foreach (var m in _legal) if (m.From == from) return true; return false; }
        public void Targets(int from, List<int> into) { into.Clear(); _rules.Legal(_legal); foreach (var m in _legal) if (m.From == from) into.Add(m.To); }
        public void Play(int from, int to) { _rules.Legal(_legal); foreach (var m in _legal) if (m.From == from && m.To == to) { _rules.Make(m); return; } }
        public BoardEnd Over => _rules.Quiet >= 80 ? BoardEnd.Draw : !_rules.Stuck ? BoardEnd.None : _rules.LightToMove ? BoardEnd.Lost : BoardEnd.Won;
        public void BeginThinking() => _rules.Begin(_depth, _slack);
        public bool Think(double milliseconds, out int from, out int to)
        {
            bool done = _rules.Think(milliseconds);
            from = _rules.Choice.From; to = _rules.Choice.To;
            return done;
        }
        public void Restart() => _rules.Setup();
    }
}
