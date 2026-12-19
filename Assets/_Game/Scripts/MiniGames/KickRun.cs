using UnityEngine;

namespace ShiftJam
{
    /// <summary>One round of penalties (D-0448), no scene objects. Places are on the goal's plane: x from its middle, y up.</summary>
    public sealed class KickRun
    {
        public enum Phase { Aim, Flight, After, Over }
        public enum End { None, Goal, Saved, Wide }
        private readonly KickSettings _s;
        private float _clock, _seconds, _turn;
        public Phase Now { get; private set; }
        public End Last { get; private set; }
        public Vector2 Aim { get; private set; }
        /// <summary>Where this ball crosses the goal's plane.</summary>
        public Vector2 Target { get; private set; }
        public float Keeper { get; private set; }
        public float Strength { get; private set; }
        public bool Pulling { get; private set; }
        public int Goals { get; private set; }
        public int Missed { get; private set; }
        /// <summary>The ball's way to the goal, 0 to 1 (past 1 once it is through).</summary>
        public float Way { get; private set; }
        /// <summary>How far the keeper is stretched, -1 to 1.</summary>
        public float Stretch { get; private set; }

        public KickRun(KickSettings s, int seed) { _s = s; _turn = (float)new System.Random(seed).NextDouble() * 6.28f; Ready(); }
        private void Ready() { Now = Phase.Aim; Last = End.None; Aim = new Vector2(0f, _s.goal.y * 0.4f); Strength = 0f; Way = 0f; Pulling = false; Stretch = 0f; }

        /// <returns>True in the step in which the ball is decided.</returns>
        public bool Tick(float dt, Vector2 stick, bool hold)
        {
            if (Now == Phase.Aim)
            {
                _turn += dt * Mathf.PI * 2f / _s.walkSeconds; Keeper = Mathf.MoveTowards(Keeper, Mathf.Sin(_turn) * _s.walk, _s.dive * dt);
                Vector2 a = Aim + Vector2.ClampMagnitude(stick, 1f) * (_s.aimSpeed * (Pulling ? 0.5f : 1f) * dt);
                Aim = new Vector2(Mathf.Clamp(a.x, -_s.goal.x * 0.5f - 2f, _s.goal.x * 0.5f + 2f), Mathf.Clamp(a.y, _s.ball, _s.goal.y + 2f));
                if (hold) { if (!Pulling) { Pulling = true; _clock = 0f; } _clock += dt; Strength = Mathf.PingPong(_clock / _s.strengthSeconds, 1f); }
                else if (Pulling)
                {
                    Pulling = false; Now = Phase.Flight; _clock = 0f; _seconds = Mathf.Lerp(_s.flight.x, _s.flight.y, Strength);
                    Target = Aim + Vector2.up * (Mathf.InverseLerp(_s.tooHard, 1f, Strength) * _s.climbs);
                }
                return false;
            }
            if (Now == Phase.Flight)
            {
                _clock += dt; Way = _clock / _seconds;
                if (_clock > _s.react)
                {
                    float was = Keeper; Keeper = Mathf.MoveTowards(Keeper, Mathf.Clamp(Target.x, -_s.goal.x * 0.5f, _s.goal.x * 0.5f), _s.dive * (1f + _s.faster * Goals) * dt);
                    Stretch = Mathf.MoveTowards(Stretch, Keeper == was ? 0f : Mathf.Sign(Keeper - was), dt * 5f);
                }
                if (Way < 1f) return false;
                bool inside = Mathf.Abs(Target.x) <= _s.goal.x * 0.5f - _s.ball && Target.y <= _s.goal.y - _s.ball, held = Mathf.Abs(Target.x - Keeper) <= _s.reach.x + _s.ball && Target.y <= _s.reach.y + _s.ball;
                Last = held && (inside || Mathf.Abs(Target.x) < _s.goal.x * 0.5f) ? End.Saved : inside ? End.Goal : End.Wide;
                if (Last == End.Goal) Goals++; else Missed++;
                Now = Phase.After; _clock = 0f; return true;
            }
            if (Now == Phase.After)
            {
                _clock += dt; if (Last != End.Saved) Way += dt / _seconds;
                if (_clock >= _s.after) { if (Missed >= _s.misses) Now = Phase.Over; else Ready(); }
            }
            return false;
        }
    }
}
