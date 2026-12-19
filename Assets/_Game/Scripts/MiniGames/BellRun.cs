using UnityEngine;

namespace ShiftJam
{
    /// <summary>First at the bell once the lamp is green (D-0521). Between two bells there is a pause to look at what happened.</summary>
    public sealed class BellRun
    {
        public enum Event { None, Ready, Trick, Green, First, Late, Early, Won, Lost }
        public enum Lamp { Off, Red, Blue, Green }
        private const float Pause = 1.5f, Flash = 0.35f;
        private readonly BellSettings _s;
        private readonly System.Random _dice;
        private float _left, _trickAt, _since;
        private bool _resting = true, _tricked;
        public Lamp Shows { get; private set; }
        public int Beaten { get; private set; }
        public int Lives { get; private set; }
        /// <summary>The last hit on the green light, and the quickest of all, in seconds.</summary>
        public float Took { get; private set; }
        public float Best { get; private set; } = 9f;
        /// <summary>Who was first at the last bell: 1 the player, -1 the rival, 0 nobody yet.</summary>
        public int Last { get; private set; }
        public bool Won => Beaten >= _s.rivals.Length;
        public bool Over => Won || Lives <= 0;
        public float Rival => _s.rivals[Mathf.Min(Beaten, _s.rivals.Length - 1)];

        public BellRun(BellSettings s, int seed) { _s = s; _dice = new System.Random(seed); Lives = s.lives; _left = 0.8f; }
        private float Between(float a, float b) => a + (float)_dice.NextDouble() * (b - a);

        public Event Tick(float dt, bool hit)
        {
            if (Over) return Event.None; _left -= dt;
            if (_resting) { if (_left > 0f) return Event.None; _resting = false; Last = 0; Shows = Lamp.Red; _left = Between(_s.wait.x, _s.wait.y); _tricked = Beaten < _s.tricksFrom || _dice.Next(3) == 0; _trickAt = Between(0.7f, Mathf.Max(0.75f, _left - 0.5f)); return Event.Ready; }
            if (Shows == Lamp.Green)
            {
                _since += dt; if (hit && _since <= Rival) { Took = _since; Best = Mathf.Min(Best, _since); Beaten++; Last = 1; Rest(); return Won ? Event.Won : Event.First; }
                return _since > Rival ? Miss(Event.Late) : Event.None;
            }
            if (hit) return Miss(Event.Early); if (_left <= 0f) { Shows = Lamp.Green; _since = 0f; return Event.Green; }
            if (!_tricked && _left <= _trickAt) { _tricked = true; Shows = Lamp.Blue; return Event.Trick; } if (Shows == Lamp.Blue && _left <= _trickAt - Flash) Shows = Lamp.Red; return Event.None;
        }
        private Event Miss(Event what) { Lives--; Last = -1; Rest(); return Lives <= 0 ? Event.Lost : what; }
        private void Rest() { _resting = true; _left = Pause; Shows = Lamp.Off; }
    }
}
