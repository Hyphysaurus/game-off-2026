using UnityEngine;

namespace ShiftJam
{
    /// <summary>One walk up to the bear (D-0452), no scene objects: he looks away, turns round, looks, turns back.</summary>
    public sealed class StatueRun
    {
        public enum Phase { Away, Turning, Looking, Won, Seen, Late }
        private readonly StatueSettings _s;
        private readonly System.Random _dice;
        private readonly float _quick;
        private float _clock, _time;
        private Vector3 _stood;
        private bool _watching;
        public Phase Now { get; private set; }
        public bool Over => Now >= Phase.Won;
        public float Left => _s.seconds - _time;
        /// <summary>0 he looks away, 1 he looks at the line.</summary>
        public float Facing { get; private set; }

        public StatueRun(StatueSettings s, int wins, int seed) { _s = s; _dice = new System.Random(seed); _quick = Mathf.Pow(s.quicker, wins); _clock = R(s.away) * _quick; }
        private float R(Vector2 v) => v.x + (float)_dice.NextDouble() * (v.y - v.x);

        /// <param name="at">Where the toy is, with the bear at zero.</param>
        public void Tick(float dt, Vector3 at)
        {
            if (Over) return;
            _time += dt; _clock -= dt; Facing = Mathf.MoveTowards(Facing, Now == Phase.Away ? 0f : 1f, dt / (_s.turn * (Now == Phase.Away ? 0.6f : _quick)));
            if (new Vector2(at.x, at.z).magnitude <= _s.reach) { Now = Phase.Won; return; }
            if (_time >= _s.seconds) { Now = Phase.Late; return; }
            if (Now == Phase.Looking && _clock < _lookFor - _s.grace)
            {
                if (!_watching) { _watching = true; _stood = at; }
                else if ((at - _stood).magnitude > _s.still) { Now = Phase.Seen; return; }
            }
            if (_clock > 0f) return;
            if (Now == Phase.Away) { Now = Phase.Turning; _clock = _s.turn * _quick; }
            else if (Now == Phase.Turning) { Now = Phase.Looking; _clock = _lookFor = R(_s.look); _watching = false; }
            else { Now = Phase.Away; _clock = R(_s.away) * _quick; }
        }
        private float _lookFor;
    }
}
