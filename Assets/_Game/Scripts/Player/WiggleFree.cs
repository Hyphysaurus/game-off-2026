using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0570 (the jam page: "getting stuck in the scenery"): a way out of a gap the body does not fit through any more. While the
    /// stick is pushed and the body has gone nowhere for a moment, it feels round itself: when no way is open, not even over a jump,
    /// it hops back to the last place it stood with room to walk (it remembers the way it came), and says so in its own words. It
    /// never does anything while one way is open: pushing against a wall is not being stuck. A bigger pocket (the top of a castle, the
    /// back of a row of books) is found the slow way: some seconds of going round in it, then a look at every spot the body gets to
    /// from there; if that ends within a few steps, it is the same hop back. A place that goes on past Reach is no pocket, however few
    /// spots a big body needs to cross it, and stairs are a way (Strides). The hop is a short one, and never back to where it was just
    /// stuck. Rides on every player (Shifter).
    /// OFF SWITCH: On.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class WiggleFree : MonoBehaviour
    {
        public const bool On = true;
        private const float Tries = 1.5f, Again = 0.5f, Still = 0.35f, Open = 2.5f, Hop = 0.3f;   // seconds of pushing, seconds between looks, own units it may drift, own body widths that count as a way, seconds the hop takes
        private const float Round = 8f, RoundToy = 6f, RoundKid = 1.5f;   // seconds of pushing without leaving a circle this wide (own units) before the slow look
        private const int Pocket = 220;                                    // spots a pocket may have; more is a place
        private const float ReachToy = 24f, ReachKid = 3f;                 // own units from where it stands: ground further off than this makes it a place, not a pocket
        private const float Stride = 0.5f, Lately = 20f;                   // body radii walked at a time up and down stairs; seconds it does not hop back to where it was just stuck
        private const string Words = "Phew! I was stuck.";   // PLACEHOLDER, his to rewrite

        private PlayerMotor _motor;
        private PlayerInput _input;
        private CharacterController _body;
        private Shifter _shifter;
        private SafeGround _ground;
        private readonly Vector3[] _trail = new Vector3[24];
        private int _trailed;
        private readonly Vector3[] _marks = new Vector3[8];   // the same way in long strides: going round in a pocket for some seconds wipes the trail, not these
        private int _marked;
        private float _nextStep, _pushed, _round;
        private Vector3 _roundAt;
        private readonly System.Collections.Generic.List<Vector3> _spots = new System.Collections.Generic.List<Vector3>();
        private Vector3 _from, _hopFrom, _hopTo, _stuckAt;
        private float _stuckTill;
        private float _hop = -1f;
        private static readonly RaycastHit[] Hits = new RaycastHit[24];

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>(); _input = GetComponent<PlayerInput>(); _body = GetComponent<CharacterController>();
            _shifter = GetComponent<Shifter>(); _ground = GetComponent<SafeGround>();
            _from = transform.position;
        }

        private void OnEnable() { _motor.Warped += OnWarped; }
        private void OnDisable() { _motor.Warped -= OnWarped; }
        /// <summary>Put somewhere else (a reset, a door, a save): the way it came leads from there now.</summary>
        private void OnWarped(Vector3 at, Quaternion facing) { if (_hop < 0f) { _trailed = _marked = 0; _from = _roundAt = at; _pushed = _round = 0f; } }

        private float Size => _shifter != null ? _shifter.Scale : 1f;
        private bool Kid => _shifter != null && _shifter.Size == ShiftSize.Kid;
        private float Reach(float s) => (Kid ? ReachKid : ReachToy) * s;

        private void Update()
        {
            if (_hop >= 0f) { Hopping(); return; }
            if (!On || _input == null || _body == null || !_motor.enabled || !_body.enabled || Time.timeScale <= 0f || (_shifter != null && _shifter.Shifting)
                || GameMode.Current != GameMode.Mode.Play || _motor.Pull.HasValue || _motor.HoldAt.HasValue) { _pushed = _round = 0f; _from = _roundAt = transform.position; return; }
            float s = Size;
            Vector3 at = transform.position;
            Remember(at, s);
            bool pushes = _input.Move.sqrMagnitude > 0.25f;
            float wide = (Kid ? RoundKid : RoundToy) * s;
            if ((at - _roundAt).sqrMagnitude > wide * wide) { _roundAt = at; _round = 0f; }
            else if (pushes) _round += Time.deltaTime;
            if ((at - _from).sqrMagnitude > Still * Still * s * s) { _from = at; _pushed = 0f; }
            else if (pushes) _pushed += Time.deltaTime;
            _spots.Clear();
            if (_pushed >= Tries)
            {
                _pushed = Tries - Again;
                if (AnyWay(at, s)) return;
            }
            else if (_round >= Round && _motor.Grounded)
            {
                _round = 0f;
                if (BoxBurst.Holds(at + Vector3.up * s) || !InPocket(at, s)) return;   // the toy box is one on purpose
            }
            else return;
            if (!Back(at, s, out Vector3 to)) return;
            _hopFrom = at; _hopTo = to; _hop = 0f; _stuckAt = at; _stuckTill = Time.time + Lately;
            Toasts.Say(Words, SayStyle.Default);
            Debug.Log("Wiggle free: " + at + " to " + to + " at size " + s);
        }

        /// <summary>The way it came: every body width or so, where it stood on the ground with room.</summary>
        private void Remember(Vector3 at, float s)
        {
            if (Time.time < _nextStep || !_motor.Grounded) return;
            _nextStep = Time.time + 0.2f;
            float w = _body.radius * 2f * s;
            if (_trailed > 0 && (_trail[(_trailed - 1) % _trail.Length] - at).sqrMagnitude < w * w) return;
            if (_ground != null && !_ground.Fits(at)) return;
            _trail[_trailed++ % _trail.Length] = at;
            float stride = ((Kid ? RoundKid : RoundToy) * 2f + 1f) * s;   // further than a pocket is wide
            if (_marked == 0 || (_marks[(_marked - 1) % _marks.Length] - at).sqrMagnitude > stride * stride) _marks[_marked++ % _marks.Length] = at;
        }

        /// <summary>One of eight ways is open for Open body widths, along the ground, over a step, over a jump, or up or down stairs.</summary>
        private bool AnyWay(Vector3 feet, float s)
        {
            float r = _body.radius * s * 0.9f, tall = _body.height * s, far = _body.radius * 2f * s * Open;
            for (int k = 0; k < 3; k++)
            {
                float lift = k == 0 ? 0.05f * s : k == 1 ? _body.stepOffset * s : 1.9f * s;
                Vector3 low = feet + Vector3.up * (r + 0.05f * s), high = feet + Vector3.up * Mathf.Max(r + 0.05f * s, tall - r);
                if (k > 0 && Blocked(low, high, r, Vector3.up, lift)) break;   // it cannot even rise that far
                low.y += lift; high.y += lift;
                for (int i = 0; i < 8; i++)
                    if (!Blocked(low, high, r, Way(i), far)) return true;
            }
            for (int i = 0; i < 8; i++) if (Strides(feet, Way(i), far, s, out _)) return true;
            return false;
        }

        private static Vector3 Way(int i) => Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;

        /// <summary>That far one way in short strides, each up or down a step at most, as the body walks stairs. Left in
        /// <paramref name="spot"/>; an edge on the way ends it below, and is a way too.</summary>
        private bool Strides(Vector3 feet, Vector3 way, float far, float s, out Vector3 spot)
        {
            float r = _body.radius * s * 0.9f, tall = _body.height * s, step = _body.stepOffset * s, stride = _body.radius * s * Stride;
            spot = feet;
            for (float gone = 0f; gone < far; gone += stride)
            {
                Vector3 low = spot + Vector3.up * (r + 0.05f * s), high = spot + Vector3.up * Mathf.Max(r + 0.05f * s, tall - r);
                float up = 0f;
                if (Blocked(low, high, r, way, stride))
                {
                    // a round foot resting on a stair's edge hangs below it, so one step can be nearly two up (BigStep); by halves, for a low ceiling
                    float half = step * 0.5f;
                    for (int k = 1; ; k++)
                    {
                        if (k > 4 || Blocked(low, high, r, Vector3.up, half)) return false;
                        up += half; low.y += half; high.y += half;
                        if (!Blocked(low, high, r, way, stride)) break;
                    }
                }
                Vector3 over = low + way * stride;
                if (!Physics.SphereCast(over, r, Vector3.down, out RaycastHit floor, up + 12f * s, ~0, QueryTriggerInteraction.Ignore)) { spot = Vector3.positiveInfinity; return true; }   // it can jump off
                spot = new Vector3(over.x, over.y - floor.distance - r, over.z);
                if (floor.distance > up + step + 0.1f * s) return true;
            }
            return true;
        }

        /// <summary>Every spot the body gets to from here on foot, over steps, jumps and stairs, the furthest first: true when there are
        /// only a few, none further than Reach, and no edge to jump off. Left in _spots.</summary>
        private bool InPocket(Vector3 at, float s)
        {
            float r = _body.radius * s * 0.9f, tall = _body.height * s, cell = _body.radius * 4f * s, step = _body.stepOffset * s, jump = 1.9f * s, reach = Reach(s);
            _spots.Add(at);
            for (int n = 0; n < _spots.Count; n++)
            {
                if (_spots.Count > Pocket) return false;
                int next = n;
                for (int j = n + 1; j < _spots.Count; j++) if ((_spots[j] - at).sqrMagnitude > (_spots[next] - at).sqrMagnitude) next = j;
                Vector3 feet = _spots[next]; _spots[next] = _spots[n]; _spots[n] = feet;
                int went = 0;   // the ways that led somewhere, a bit each
                for (int k = 0; k < 3; k++)
                {
                    float lift = k == 0 ? 0.05f * s : k == 1 ? step : jump;
                    Vector3 low = feet + Vector3.up * (r + 0.05f * s), high = feet + Vector3.up * Mathf.Max(r + 0.05f * s, tall - r);
                    if (k > 0 && Blocked(low, high, r, Vector3.up, lift)) break;
                    low.y += lift; high.y += lift;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 way = Way(i);
                        if (Blocked(low, high, r, way, cell)) continue;
                        Vector3 over = low + way * cell;
                        if (!Physics.SphereCast(over, r, Vector3.down, out RaycastHit floor, lift + 12f * s, ~0, QueryTriggerInteraction.Ignore)) return false;   // an edge: it can jump off
                        went |= 1 << i;
                        if (!Found(new Vector3(over.x, over.y - floor.distance - r, over.z), at, cell, reach)) return false;
                    }
                }
                for (int i = 0; i < 8; i++)
                    if ((went & (1 << i)) == 0 && Strides(feet, Way(i), cell, s, out Vector3 spot) && !Found(spot, at, cell, reach)) return false;
            }
            return true;
        }

        /// <summary>One more spot, unless it is known. False: it is too far off for a pocket.</summary>
        private bool Found(Vector3 spot, Vector3 at, float cell, float reach)
        {
            if ((spot - at).sqrMagnitude > reach * reach) return false;
            if (!Known(spot, cell * 0.55f)) _spots.Add(spot);
            return true;
        }

        private bool Blocked(Vector3 low, Vector3 high, float r, Vector3 way, float far)
        {
            int n = Physics.CapsuleCastNonAlloc(low, high, r, way, Hits, far, ~0, QueryTriggerInteraction.Ignore);
            ShiftSize size = _shifter != null ? _shifter.Size : ShiftSize.Kid;
            for (int i = 0; i < n; i++)
            {
                Collider c = Hits[i].collider;
                if (c.transform.IsChildOf(transform) || HitShapes.IsShape(c)) continue;
                Rigidbody b = c.attachedRigidbody;
                if (b != null && !b.isKinematic && b.TryGetComponent(out Pushable p) && p.PushableBy(size)) continue;   // it goes when pushed
                return true;
            }
            return false;
        }

        /// <summary>The last place on the way it came with room to stand and a way to go, not far off; else the nearest such place round here.</summary>
        private bool Back(Vector3 at, float s, out Vector3 to)
        {
            float w = _body.radius * 2f * s, most = Reach(s) * 2f;
            if (Newest(_trail, _trailed, at, w, most, s, out to) || Newest(_marks, _marked, at, w, most, s, out to)) return true;
            to = default;
            if (_spots.Count > 0) return false;   // a pocket it did not walk into (it shrank there): growing again, or the pause menu's Return to checkpoint
            for (int ring = 1; ring <= 8; ring++)
                for (int i = 0; i < 12; i++)
                {
                    Vector3 p = at + Quaternion.Euler(0f, i * 30f + ring * 15f, 0f) * Vector3.forward * (ring * w) + Vector3.up * _body.height * s;
                    if (!Physics.Raycast(p, Vector3.down, out RaycastHit floor, _body.height * s * 2f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if ((_ground != null && !_ground.Fits(floor.point)) || JustStuck(floor.point, w) || !AnyWay(floor.point, s)) continue;
                    to = floor.point; return true;
                }
            return false;
        }

        private bool Newest(Vector3[] way, int count, Vector3 at, float w, float most, float s, out Vector3 to)
        {
            for (int i = count - 1; i >= 0 && i > count - 1 - way.Length; i--)
            {
                Vector3 p = way[i % way.Length];
                float off = (p - at).sqrMagnitude;
                if (off < w * w || off > most * most || JustStuck(p, w) || Known(p, w * 1.5f) || (_ground != null && !_ground.Fits(p)) || !AnyWay(p, s)) continue;
                to = p; return true;
            }
            to = default;
            return false;
        }

        private bool JustStuck(Vector3 p, float w) => Time.time < _stuckTill && (p - _stuckAt).sqrMagnitude < w * w * 2.25f;

        private bool Known(Vector3 p, float near)
        {
            for (int i = 0; i < _spots.Count; i++) if ((_spots[i] - p).sqrMagnitude < near * near) return true;
            return false;
        }

        /// <summary>A quick arc back, through whatever held it.</summary>
        private void Hopping()
        {
            _hop = Mathf.Min(1f, _hop + Time.deltaTime / Hop);
            Vector3 p = Vector3.Lerp(_hopFrom, _hopTo, Mathf.SmoothStep(0f, 1f, _hop)) + Vector3.up * (Mathf.Sin(_hop * Mathf.PI) * Size);
            if (_hop < 1f) { transform.position = p; Physics.SyncTransforms(); return; }
            _motor.Warp(_hopTo, transform.rotation);   // at rest there, and everyone who follows the player knows
            _hop = -1f; _pushed = _round = 0f; _from = _roundAt = _hopTo;
        }
    }
}
