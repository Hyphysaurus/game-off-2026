using UnityEngine;

namespace ShiftJam
{
    /// <summary>A colour made of a few drops, to be made again from the pots (D-0532). Paints mix as paints do: blue and yellow make
    /// green.</summary>
    public sealed class MixRun
    {
        public enum Event { None, Drop, Wrong, Emptied, Round, Won, Lost }
        private readonly MixSettings _s;
        private readonly System.Random _dice;
        private float _wait;
        private Color _before = Color.clear;
        public readonly int[] Bowl, Answer;
        public int In { get; private set; }
        public int Round { get; private set; }
        public float Seconds { get; private set; }
        public Color Target { get; private set; }
        public int Drops => _s.drops[Mathf.Min(Round, _s.drops.Length - 1)];
        public bool Won => Round >= _s.drops.Length;
        public bool Over => Won || Seconds <= 0f;
        /// <summary>A wrong mix is still shown.</summary>
        public bool Waits => _wait > 0f;

        public MixRun(MixSettings s, int seed) { _s = s; _dice = new System.Random(seed); Seconds = s.seconds; Bowl = new int[s.paints.Length]; Answer = new int[s.paints.Length]; Deal(); }
        private void Deal()
        {
            for (int again = 0; again < 200; again++)
            {
                System.Array.Clear(Answer, 0, Answer.Length); for (int i = 0; i < Drops; i++) Answer[_dice.Next(Answer.Length)]++; int kinds = 0, most = 0; foreach (int n in Answer) { if (n > 0) kinds++; most = Mathf.Max(most, n); }
                // black hides the others, so never much of it; and not all but the same colour as before
                Target = Colour(_s, Answer); if (kinds < 2 || kinds > 3 || Answer[Answer.Length - 1] > 1 || Far(Target, _before) < 0.15f) continue; break;
            }
            _before = Target; Pour();
        }
        private void Pour() { System.Array.Clear(Bowl, 0, Bowl.Length); In = 0; }

        public static Color Colour(MixSettings s, int[] drops)
        {
            int all = 0; float r = 0f, g = 0f, b = 0f; for (int i = 0; i < drops.Length; i++) { all += drops[i]; r += drops[i] * Mathf.Log(s.paints[i].r); g += drops[i] * Mathf.Log(s.paints[i].g); b += drops[i] * Mathf.Log(s.paints[i].b); } return all == 0 ? Color.clear : new Color(Mathf.Exp(r / all), Mathf.Exp(g / all), Mathf.Exp(b / all));
        }
        public static float Far(Color a, Color b) => new Vector3(a.r - b.r, a.g - b.g, a.b - b.b).magnitude;

        public Event Tick(float dt) { if (Over) return Event.None; Seconds -= dt; if (Seconds <= 0f) return Event.Lost; if (_wait > 0f && (_wait -= dt) <= 0f) { Pour(); return Event.Emptied; } return Event.None; }
        public Event Drop(int pot)
        {
            if (Over || _wait > 0f) return Event.None; Bowl[pot]++; if (++In < Drops) return Event.Drop; if (Far(Colour(_s, Bowl), Target) > _s.near) { _wait = _s.show; return Event.Wrong; } Round++; if (Won) return Event.Won; Deal(); return Event.Round;
        }
        public Event Empty() { if (Over || In == 0) return Event.None; _wait = 0f; Pour(); return Event.Emptied; }
    }
}
