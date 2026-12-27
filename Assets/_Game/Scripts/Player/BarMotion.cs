using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The way of a body along the monkey bars, as sums only (BarSwinger moves the player by it; a check can run it without Play). On a bar it is a pendulum:
    /// the middle of the body swings about the bar. Holding the stick forward, it takes the next bar at the front of the swing; over a wider gap it lets go and
    /// flies the rest, aimed, so it always arrives. A Jump at the front is a throw to the farthest bar in reach. World units; Scale is the body's size.
    /// </summary>
    public sealed class BarMotion
    {
        public enum Stage { Off, Hangs, Flies }
        /// <summary>What a step did: took the next bar, let go for a throw to one, or leapt off (Launch: how fast).</summary>
        public enum Did { Nothing, Grabbed, Threw, LeaptOff }
        /// <summary>The middle of the body over its feet, own units.</summary>
        public const float Waist = 0.9f;

        private readonly BarSettings _s; private readonly float _gravity;
        private float _press = -1f, _clock, _t, _seconds, _high, _fast, _entry; private Vector3 _off, _a, _b;

        public BarMotion(BarSettings settings, float ownGravity) { _s = settings; _gravity = ownGravity; }

        public float Scale = 1f;
        public Stage Now { get; private set; }
        public MonkeyBars Row { get; private set; }
        public int Bar { get; private set; }
        /// <summary>The bar the free hand comes from, and the one it goes to. Row null: none.</summary>
        public MonkeyBars FromRow { get; private set; }
        public int FromBar { get; private set; }
        public MonkeyBars ToRow { get; private set; }
        public int ToBar { get; private set; }
        /// <summary>The way it goes, flat; the angle of the swing (radians, in front of the bar above 0) and its speed.</summary>
        public Vector3 Way { get; private set; } = Vector3.forward;
        public float Angle { get; private set; }
        public float Spin { get; private set; }
        /// <summary>Where the next bar is taken.</summary>
        public float Front { get; private set; }
        /// <summary>From 0 to 1: how much of this swing, or of this flight, is done.</summary>
        public float Share => Now == Stage.Flies ? _t : Mathf.Clamp01(Mathf.InverseLerp(-Front, Front, Angle));
        /// <summary>Beside the middle of the bar.</summary>
        public float Side { get; private set; }
        public bool RightHolds { get; private set; } = true;
        /// <summary>Hand over hand: the stick is forward and there is a next bar.</summary>
        public bool Goes { get; private set; }
        /// <summary>The last throw was on time.</summary>
        public bool Timed { get; private set; }
        public Vector3 Launch { get; private set; }
        public Vector3 Middle { get; private set; }
        public Vector3 Velocity { get; private set; }

        private float Long => (_s.hang - Waist) * Scale;
        private float G => _gravity * Scale;
        /// <summary>How fast it goes through under the bar, or flies.</summary>
        public float Speed => Now == Stage.Flies ? _fast : Mathf.Sqrt(Spin * Spin * Long * Long + 2f * G * Long * (1f - Mathf.Cos(Angle)));
        private float Holds => _s.holds * Mathf.Deg2Rad;
        private float Ready => _s.ready * Mathf.Deg2Rad;

        /// <summary>A place on a bar as seen going this way: so far to the right of where the body hangs.</summary>
        public Vector3 Hold(MonkeyBars row, int bar, float right) { Vector3 a = row.Across(bar); return row.At(bar) + a * ((Side + right) * Mathf.Sign(Vector3.Dot(a, Vector3.Cross(Vector3.up, Way)))); }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        private Vector3 Grip(MonkeyBars row, int bar) => Hold(row, bar, 0f);
        private Vector3 Arc(Vector3 grip, float angle) => grip + (Way * Mathf.Sin(angle) + Vector3.down * Mathf.Cos(angle)) * Long;

        /// <summary>The hands close on a bar, with the speed the body has.</summary>
        public void Take(MonkeyBars row, int bar, Vector3 middle, Vector3 velocity, Vector3 faces)
        {
            Vector3 way = row.Ahead(bar); float along = Vector3.Dot(velocity, way); if (Mathf.Abs(along) < Scale) along = Vector3.Dot(faces, way); Way = along < 0f ? -way : way;
            Row = row; Bar = bar; FromRow = ToRow = null; Now = Stage.Hangs; Goes = false; Timed = false; _press = -1f; _clock = 0f; Front = Holds;
            Vector3 side = Vector3.Cross(Vector3.up, Way); float room = Mathf.Max(0f, row.Wide * 0.5f - 0.35f * Scale); Side = Mathf.Clamp(Vector3.Dot(middle - row.At(bar), side), -room, room);
            Vector3 grip = Grip(row, bar), rel = middle - grip; float most = _s.most * Mathf.Deg2Rad; Angle = Mathf.Clamp(Mathf.Atan2(Vector3.Dot(rel, Way), Mathf.Max(0.1f * Scale, -rel.y)), -most * 0.9f, most * 0.9f);
            float ahead = Vector3.Dot(velocity, Way); Spin = Mathf.Max(ahead * Mathf.Cos(Angle) + velocity.y * Mathf.Sin(Angle), ahead * 0.8f) / Long; Spin = Mathf.Min(Spin, _s.fastest * Scale / Long);
            _off = middle - Arc(grip, Angle); Middle = middle; Velocity = velocity;
        }

        public void LetGo() { Now = Stage.Off; Row = FromRow = ToRow = null; Goes = false; _press = -1f; }
        /// <summary>Jump. In a flight it is kept for the bar it comes to.</summary>
        public void Press() { if (Now != Stage.Off) _press = _clock; }

        /// <param name="stick">The way the stick points, flat, at most 1 long.</param>
        public Did Step(Vector3 stick, bool run, float dt)
        {
            Did did = Did.Nothing; Vector3 was = Middle;
            for (float left = dt; left > 1e-5f && Now != Stage.Off;) { float h = Mathf.Min(left, 1f / 120f); left -= h; _clock += h; Did d = Now == Stage.Hangs ? Hang(stick, run, h) : Fly(h); if (d != Did.Nothing) did = d; }
            if (did != Did.LeaptOff && dt > 1e-5f) Velocity = (Middle - was) / dt; return did;
        }

        // ---------- on a bar ----------

        private Did Hang(Vector3 stick, bool run, float dt)
        {
            float push = Vector3.Dot(stick, Way), l = Long; if (push < -0.3f && Spin <= 0f) { Way = -Way; Angle = -Angle; Spin = -Spin; Side = -Side; push = -push; FromRow = null; }
            bool goes = push > 0.3f; float speed = Speed, top = (run ? _s.fast : _s.cruise) * Scale; int next = goes ? Next(speed) : -1; Goes = next >= 0; ToRow = Goes ? Row : null; ToBar = next;
            Vector3 gap = Goes ? Flat(Row.At(next) - Row.At(Bar)) : Vector3.zero; Front = Goes ? FrontFor(gap.magnitude) : Holds;
            if (Goes) top = Mathf.Max(top, 1.15f * Mathf.Sqrt(2f * G * l * (1f - Mathf.Cos(Front))));   // enough to swing up to where he lets go, or a wide gap would hold him for good
            Vector3 to = Goes ? gap.normalized : Row.Ahead(Bar) * Mathf.Sign(Vector3.Dot(Row.Ahead(Bar), Way)); Way = Flat(Vector3.RotateTowards(Way, to, 5f * dt, 0f)).normalized; Side = Mathf.MoveTowards(Side, 0f, 0.6f * Scale * dt);

            float pull = -G / l * Mathf.Sin(Angle);
            if (Goes) { if (speed < top || Spin < 0f) pull += _s.push * Scale / l; else pull -= _s.loses * Scale / l; }
            else if (goes) { if (speed < top) pull += (Spin < 0f ? -1f : 1f) * _s.pump * Scale / l; }
            else if (push < -0.3f) pull -= _s.push * Scale / l;   // against the swing: it stops, and turns round
            Spin += pull * dt; if (!Goes) Spin *= Mathf.Exp(-_s.wears * (goes ? 0.3f : 1f) * dt); Angle += Spin * dt;
            float most = _s.most * Mathf.Deg2Rad; if (Mathf.Abs(Angle) > most) { Angle = Mathf.Sign(Angle) * most; if (Spin * Angle > 0f) Spin = 0f; }
            _off *= Mathf.Exp(-14f * dt); Middle = Arc(Grip(Row, Bar), Angle) + _off;

            if (_press >= 0f)
            {
                bool forward = Spin > 0.4f; if (!forward || Angle >= Ready) return Throw(stick, forward && _clock - _press <= _s.early);   // too soon in the swing: it waits for the front
            }
            if (!Goes || Angle < Front || Spin <= 0f) return Did.Nothing;
            if (gap.magnitude > 2f * l * Mathf.Sin(Holds) + 0.01f) { Leave(Row, next, Mathf.Max(speed, _s.least * 0.75f * Scale)); return Did.Nothing; }
            Vector3 middle = Middle; FromRow = Row; FromBar = Bar; Bar = next; Way = gap.normalized; Vector3 grip = Grip(Row, Bar), rel = middle - grip;
            Angle = Mathf.Clamp(Mathf.Atan2(Vector3.Dot(rel, Way), Mathf.Max(0.1f * Scale, -rel.y)), -most, 0f); _off = middle - Arc(grip, Angle); RightHolds = !RightHolds; return Did.Grabbed;
        }

        /// <summary>How far in front a bar is let go of for one so far away; the next one is taken as far behind.</summary>
        private float FrontFor(float gap) => Mathf.Min(Holds, Mathf.Asin(Mathf.Clamp01(gap * 0.5f / Long)));

        /// <summary>The bar the free hand goes to: the next one, or farther along the faster it is. -1: none that way in reach.</summary>
        private int Next(float speed)
        {
            foreach (int step in Both)
            {
                int first = Bar + step; if (first < 0 || first >= Row.Count || Vector3.Dot(Flat(Row.At(first) - Row.At(Bar)).normalized, Way) < 0.35f) continue; int best = -1;
                for (int k = first; k >= 0 && k < Row.Count; k += step) { float far = Flat(Row.At(k) - Row.At(Bar)).magnitude; if (far > Mathf.Max(speed * _s.stride, k == first ? _s.auto * Scale : 0f)) break; best = k; }
                return best;
            }
            return -1;
        }
        private static readonly int[] Both = { 1, -1 };

        // ---------- the throw ----------

        private Did Throw(Vector3 stick, bool timed)
        {
            _press = -1f; Way = Flat(Way).normalized; bool steers = stick.magnitude > 0.3f; Vector3 to = steers ? stick.normalized : Way; float fast = Fast(to, timed); Timed = timed;
            if (Aim(to, timed, out MonkeyBars row, out int bar)) { Leave(row, bar, fast); return Did.Threw; }
            Launch = to * fast + Vector3.up * Mathf.Sqrt(2f * G * (timed ? _s.leapTimed : _s.leapPlain) * Scale); LetGo(); return Did.LeaptOff;
        }

        private float Fast(Vector3 to, bool timed) => Vector3.Dot(to, Way) < 0.5f ? _s.sideways * Scale : Mathf.Min(_s.fastest * Scale, Mathf.Max(Speed, _s.least * Scale) + (timed ? _s.gains * Scale : 0f));

        /// <summary>The farthest bar of any row that a throw that way reaches.</summary>
        public bool Aim(Vector3 to, bool timed, out MonkeyBars row, out int bar)
        {
            row = null; bar = -1; if (Now != Stage.Hangs || Vector3.Dot(to, Way) < 0.5f) return false; Vector3 from = Row.At(Bar); float reach = Fast(to, timed) * (timed ? _s.reachTimed : _s.reachPlain), best = 0.6f * Scale, wide = Mathf.Cos(_s.aimWide * Mathf.Deg2Rad);
            foreach (MonkeyBars r in MonkeyBars.All)
            {
                if (r.Count == 0 || r.Box.SqrDistance(from) > reach * reach + 40f * Scale * Scale) continue;
                for (int i = 0; i < r.Count; i++)
                {
                    if (r == Row && i == Bar) continue; Vector3 gap = r.At(i) - from; float rise = gap.y, far = Flat(gap).magnitude; if (far <= best || far > reach || rise > 1.6f * Scale || rise < -5f * Scale || Vector3.Dot(Flat(gap) / far, to) < wide) continue;
                    if (Physics.Linecast(Middle, r.At(i) + Vector3.down * Long, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;   // something stands between
                    best = far; row = r; bar = i;
                }
            }
            return row != null;
        }

        /// <summary>A Jump now would be on time.</summary>
        public bool OnTime => Now == Stage.Hangs && Spin > 0.4f && Angle >= Ready;

        private void Leave(MonkeyBars row, int bar, float fast)
        {
            Vector3 gap = Flat(row.At(bar) - Row.At(Bar)); FromRow = Row; FromBar = Bar; ToRow = row; ToBar = bar; _a = Middle; _fast = fast; _entry = FrontFor(gap.magnitude); Way = gap.normalized; Side *= 0.5f; _b = Arc(Grip(row, bar), -_entry);
            _seconds = Mathf.Max(0.13f, Flat(_b - _a).magnitude / fast); _high = Mathf.Min(1.2f * Scale, G * _seconds * _seconds / 8f); _t = 0f; Front = _entry; Now = Stage.Flies; Goes = true;
        }

        private Did Fly(float dt)
        {
            _t = Mathf.Min(1f, _t + dt / _seconds); Middle = Vector3.Lerp(_a, _b, _t) + Vector3.up * (4f * _high * _t * (1f - _t)); if (_t < 1f) return Did.Nothing;
            Row = ToRow; Bar = ToBar; Angle = -_entry; Spin = Mathf.Sqrt(Mathf.Max(_fast * _fast - 2f * G * Long * (1f - Mathf.Cos(_entry)), 2.25f * Scale * Scale)) / Long; _off = Vector3.zero; Now = Stage.Hangs; FromRow = null; RightHolds = !RightHolds; return Did.Grabbed;
        }
    }
}
