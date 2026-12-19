using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>Letter by letter, so many words in a row (D-0499).</summary>
    public sealed class WordRun
    {
        public enum Phase { Guess, Tell, Won, Lost }
        public const int Longest = 9, Letters = 26;
        private readonly WordSettings _s;
        private readonly List<string> _words = new List<string>();
        private float _clock;
        public readonly bool[] Used = new bool[Letters];
        public int Done { get; private set; }
        public int Left { get; private set; }
        public string Word => _words[System.Math.Min(Done, _words.Count - 1)];
        public Phase Now { get; private set; }
        public bool Over => Now == Phase.Won || Now == Phase.Lost;
        private int Goal => System.Math.Min(_s.inARow, _words.Count);

        public WordRun(WordSettings s, int seed)
        {
            _s = s; var dice = new System.Random(seed); foreach (string w in s.words) if (Fits(w)) _words.Add(w); if (_words.Count == 0) _words.Add("TOY");
            for (int i = _words.Count - 1; i > 0; i--) { int j = dice.Next(i + 1); (_words[i], _words[j]) = (_words[j], _words[i]); } Left = s.wrongs;
        }
        public static bool Fits(string w) { if (string.IsNullOrEmpty(w) || w.Length > Longest) return false; foreach (char c in w) if (c < 'A' || c > 'Z') return false; return true; }
        public bool Shown(int i) => Used[Word[i] - 'A'];
        /// <summary>1 it is in the word, -1 it is not, 0 tried before.</summary>
        public int Try(int letter)
        {
            if (Now != Phase.Guess || Used[letter]) return 0; Used[letter] = true; bool all = true; for (int i = 0; i < Word.Length; i++) all &= Shown(i);
            if (Word.IndexOf((char)('A' + letter)) < 0) { if (--Left <= 0) Now = Phase.Lost; return -1; } if (all) { Now = Phase.Tell; _clock = _s.tells; } return 1;
        }
        /// <summary>True when something new begins.</summary>
        public bool Tick(float dt) { if (Now != Phase.Tell || (_clock -= dt) > 0f) return false; if (++Done >= Goal) { Now = Phase.Won; return true; } System.Array.Clear(Used, 0, Letters); Left = _s.wrongs; Now = Phase.Guess; return true; }
    }
}
