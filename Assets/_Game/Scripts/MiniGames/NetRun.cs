using UnityEngine;

namespace ShiftJam
{
    /// <summary>Butterflies over a round meadow; they flee from the toy, and up out of reach when it sprints (D-0536). Places are seen from the
    /// meadow's middle, y is how high they fly.</summary>
    public sealed class NetRun
    {
        public enum Event { None, Caught, Won, Lost }
        public const int Count = 9;
        public const float Round = 11f;
        private readonly NetSettings _s;
        private readonly System.Random _dice;
        private readonly Vector2[] _go = new Vector2[Count];
        private readonly float[] _turn = new float[Count], _tired = new float[Count], _gone = new float[Count];
        public readonly Vector3[] At = new Vector3[Count];
        public readonly Vector2[] Pace = new Vector2[Count];
        public int Points { get; private set; }
        public int Last { get; private set; }
        public float Seconds { get; private set; }
        public bool Won => Points >= _s.points;
        public bool Over => Won || Seconds <= 0f;
        /// <summary>White, blue, gold: five, three, one.</summary>
        public static int Kind(int i) => i < 5 ? 0 : i < 8 ? 1 : 2;
        public bool There(int i) => _gone[i] <= 0f;

        public NetRun(NetSettings s, int seed) { _s = s; _dice = new System.Random(seed); Seconds = s.seconds; for (int i = 0; i < Count; i++) Come(i, Vector2.zero, 5f); }
        private float Between(float a, float b) => Mathf.Lerp(a, b, (float)_dice.NextDouble());
        private void Come(int i, Vector2 not, float far) { Vector2 p; int n = 0; do { float a = Between(0f, Mathf.PI * 2f), r = Between(3f, Round - 1f); p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; } while ((p - not).magnitude < far && n++ < 30); At[i] = new Vector3(p.x, 1.1f, p.y); _tired[i] = 0f; _go[i] = Vector2.zero; Pace[i] = Vector2.zero; }

        public Event Tick(float dt, Vector3 toy, float pace)
        {
            if (Over) return Event.None; if ((Seconds -= dt) <= 0f) return Event.Lost; var t = new Vector2(toy.x, toy.z); float sees = Mathf.Lerp(_s.seesWalking, _s.seesSprinting, Mathf.InverseLerp(_s.sprint - 1f, _s.sprint + 1.5f, pace)); Event what = Event.None;
            for (int i = 0; i < Count; i++)
            {
                if (_gone[i] > 0f) { if ((_gone[i] -= dt) <= 0f) Come(i, t, 6f); continue; } var p = new Vector2(At[i].x, At[i].z); Vector2 off = p - t; float far = off.magnitude; int kind = Kind(i);
                if (far < _s.reach && At[i].y < toy.y + 2.9f && At[i].y > toy.y - 0.5f) { Points += _s.worth[kind]; Last = i; _gone[i] = 1.6f; what = Won ? Event.Won : Event.Caught; if (Won) return what; continue; }
                // it flees until it is tired, then it has to rest
                bool scaredNow = pace > _s.sprint, flees = far < sees + (_tired[i] > 0.05f ? 1.2f : 0f) && _tired[i] < 1f; _tired[i] = Mathf.Clamp(_tired[i] + (!flees ? -dt / 2.2f : scaredNow ? 0f : dt / 1.5f), 0f, 1.35f); if (flees && _tired[i] >= 1f) _tired[i] = 1.35f;
                if ((_turn[i] -= dt) <= 0f) { _turn[i] = Between(0.25f, 0.9f); float a = Between(0f, Mathf.PI * 2f); _go[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); } Vector2 go = _go[i]; if (flees) go = (off / Mathf.Max(0.01f, far) + _go[i] * 0.55f).normalized; if (p.magnitude > Round - 1.5f) go = (go - p.normalized * Mathf.InverseLerp(Round - 1.5f, Round, p.magnitude) * 2f).normalized;
                Pace[i] = Vector2.MoveTowards(Pace[i], go * (flees ? _s.flees[kind] : _s.calm[kind]), 26f * dt); p += Pace[i] * dt; bool scared = flees && scaredNow; float high = (scared ? _s.up : flees ? 1.9f : 1.15f) + Mathf.Sin(Seconds * 5f + i * 1.9f) * 0.35f; At[i] = new Vector3(p.x, Mathf.MoveTowards(At[i].y, high, (scared ? 9f : 2.5f) * dt), p.y);
            }
            return what;
        }
    }
}
