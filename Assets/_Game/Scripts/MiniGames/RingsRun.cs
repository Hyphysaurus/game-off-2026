using UnityEngine;

namespace ShiftJam
{
    /// <summary>Rings thrown at nine pegs (D-0535). Places are seen from the thrower's spot on the floor, z towards the pegs.</summary>
    public sealed class RingsRun
    {
        public enum Event { None, Toss, Ringed, Missed, Won, Lost }
        public enum State { Aiming, Winding, Flying, Dropping, Over }
        public const float Hand = 1.3f, PegHigh = 1.5f, Gravity = 22f, Thick = 0.17f;
        private static readonly float Rise = 52f * Mathf.Deg2Rad;
        /// <summary>The pegs, the near row first.</summary>
        public static readonly Vector2[] Pegs = { new Vector2(-1.5f, 7f), new Vector2(0f, 7f), new Vector2(1.5f, 7f), new Vector2(-2.1f, 9.6f), new Vector2(0f, 9.6f), new Vector2(2.1f, 9.6f), new Vector2(-2.7f, 12.2f), new Vector2(0f, 12.2f), new Vector2(2.7f, 12.2f) };
        private readonly RingsSettings _s;
        private readonly int[] _on = new int[Pegs.Length];
        private float _wound, _wait, _fall;
        private Vector3 _pace;
        private bool _ringed;
        public State Now { get; private set; }
        public float Yaw { get; private set; }
        public float Power { get; private set; }
        public int Thrown { get; private set; }
        public int Points { get; private set; }
        /// <summary>The ring in the hand or in the air.</summary>
        public Vector3 At { get; private set; }
        public int Left => _s.rings - Thrown;
        public bool Won => Points >= _s.points;

        public RingsRun(RingsSettings s) { _s = s; Ready(); }
        private void Ready() { Now = State.Aiming; Power = _wound = 0f; At = new Vector3(0f, Hand, 0f); }
        /// <summary>The speed that comes down so far away at the height of the pegs.</summary>
        private static float Speed(float far) { float up = Hand - PegHigh; return Mathf.Sqrt(Gravity * far * far / (2f * Mathf.Cos(Rise) * Mathf.Cos(Rise) * (far * Mathf.Tan(Rise) + up))); }
        public float Far => Mathf.Lerp(_s.far.x, _s.far.y, Power);
        public Vector3 Way => new Vector3(Mathf.Sin(Yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(Yaw * Mathf.Deg2Rad));
        public void Aim(float yaw) { if (Now == State.Aiming || Now == State.Winding) Yaw = Mathf.Clamp(yaw, -_s.side, _s.side); }

        public Event Tick(float dt, bool held, float steer)
        {
            switch (Now)
            {
                case State.Aiming: Aim(Yaw + steer * _s.turn * dt); if (held) Now = State.Winding; return Event.None;
                case State.Winding: Aim(Yaw + steer * _s.turn * 0.5f * dt); if (held) { _wound += dt / _s.fill; Power = Mathf.PingPong(_wound, 1f); return Event.None; } if (_wound < 0.03f) { Ready(); return Event.None; } float v = Speed(Far); _pace = Way * (v * Mathf.Cos(Rise)) + Vector3.up * (v * Mathf.Sin(Rise)); Now = State.Flying; return Event.Toss;
                case State.Flying:
                {
                    float was = At.y; _pace += Vector3.down * (Gravity * dt); At += _pace * dt; if (!(was >= PegHigh && At.y < PegHigh && _pace.y < 0f)) { if (At.y > Thick) return Event.None; At = new Vector3(At.x, Thick * 0.5f, At.z); _ringed = false; Now = State.Dropping; _wait = 0.6f; return Event.Missed; }
                    for (int i = 0; i < Pegs.Length; i++) { if ((new Vector2(At.x, At.z) - Pegs[i]).sqrMagnitude > _s.catches * _s.catches) continue; _ringed = true; _fall = Thick * (0.5f + _on[i]++); Points += _s.row[Mathf.Min(i / 3, _s.row.Length - 1)]; At = new Vector3(Pegs[i].x, PegHigh, Pegs[i].y); Now = State.Dropping; _wait = 0.6f; return Event.Ringed; } return Event.None;
                }
                case State.Dropping: if (_ringed) At = new Vector3(At.x, Mathf.MoveTowards(At.y, _fall, 7f * dt), At.z); if ((_wait -= dt) > 0f) return Event.None; Thrown++; if (Left > 0 && !Won) { Ready(); return Event.None; } Now = State.Over; return Won ? Event.Won : Event.Lost;
            }
            return Event.None;
        }
    }
}
