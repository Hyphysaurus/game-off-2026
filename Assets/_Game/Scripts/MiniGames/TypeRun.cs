using System.Collections.Generic;
using System.Linq;

namespace ShiftJam
{
    /// <summary>The words to type, one key after the other, against the clock (D-0480).</summary>
    public sealed class TypeRun
    {
        public enum Event { None, Wrong, Right, Word, Done }
        public readonly string[] Words;
        public int Word { get; private set; }
        public int At { get; private set; }
        public float Left { get; private set; }
        /// <summary>Seconds since the last right key.</summary>
        public float Since { get; private set; }
        public bool Done => Word >= Words.Length;
        public bool Over => Done || Left <= 0f;
        public char Next => Done ? ' ' : Words[Word][At];

        public TypeRun(TypeSettings s, int seed)
        {
            var dice = new System.Random(seed); var bag = new List<string>(s.words); Left = s.seconds; var pick = new List<string>();
            while (pick.Count < s.each && bag.Count > 0) { int i = dice.Next(bag.Count); pick.Add(bag[i]); bag.RemoveAt(i); } Words = pick.OrderBy(w => w.Length).ToArray();
        }
        public void Tick(float dt) { if (Over) return; Left -= dt; Since += dt; }
        public Event Press(char key)
        {
            if (Over) return Event.None; if (key != Next) return Event.Wrong; Since = 0f; if (++At < Words[Word].Length) return Event.Right; At = 0; Word++; return Done ? Event.Done : Event.Word;
        }
    }
}
