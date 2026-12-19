using System.Collections.Generic;

namespace ShiftJam
{
    /// <summary>The code safe's rules (D-0438), no Unity objects: four different digits, and after every try how many are in
    /// their place and how many are in the code but elsewhere.</summary>
    public sealed class SafeRun
    {
        public const int Digits = 4;
        public struct Try { public int[] Code; public int Place, Elsewhere; }
        public readonly int[] Code = new int[Digits];
        public readonly List<Try> Tries = new List<Try>();
        public readonly List<int> Now = new List<int>();
        private readonly int _most;
        public int Left => _most - Tries.Count;
        public bool Open { get; private set; }
        public bool Over => Open || Left <= 0;

        public SafeRun(int tries, int seed)
        {
            _most = tries; var dice = new System.Random(seed); var bag = new List<int> { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            for (int i = 0; i < Digits; i++) { int at = dice.Next(bag.Count); Code[i] = bag[at]; bag.RemoveAt(at); }
        }

        /// <summary>False when it cannot be: four are in already, or that one is.</summary>
        public bool Press(int digit)
        {
            if (Over || Now.Count >= Digits || Now.Contains(digit)) return false;
            Now.Add(digit); return true;
        }
        public void Clear() => Now.Clear();

        public static void Judge(int[] code, IList<int> guess, out int place, out int elsewhere)
        {
            place = elsewhere = 0;
            for (int i = 0; i < Digits; i++) { if (guess[i] == code[i]) place++; else if (System.Array.IndexOf(code, guess[i]) >= 0) elsewhere++; }
        }

        /// <summary>Tries the four digits; false when there are not four yet.</summary>
        public bool Enter()
        {
            if (Over || Now.Count < Digits) return false;
            Judge(Code, Now, out int place, out int elsewhere);
            Tries.Add(new Try { Code = Now.ToArray(), Place = place, Elsewhere = elsewhere });
            Now.Clear(); Open = place == Digits;
            return true;
        }
    }
}
