using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0570 (the jam page: "getting stuck in the scenery"): a way out of a gap the body does not fit through any more. While the
    /// stick is pushed and the body has gone nowhere for a moment, it feels round itself: when no way is open, not even over a jump,
    /// it hops back to the last place it stood with room to walk (it remembers the way it came), and says so in its own words. It
    /// never does anything while one way is open: pushing against a wall is not being stuck. A bigger pocket (the top of a castle, the
    /// back of a row of books) is found the slow way: some seconds of going round in it, then a look at every spot the body gets to
    /// from there; if that ends within a few steps, it is the same hop back. Rides on every player (Shifter).
    /// OFF SWITCH: On.
    /// </summary>
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class WiggleFree : MonoBehaviour
    {
        public const bool On = true;
        private const float Tries = 1.5f, Again = 0.5f, Still = 0.35f, Open = 2.5f, Hop = 0.3f;   // seconds of pushing, seconds between looks, own units it may drift, own body widths that count as a way, seconds the hop takes
        private const float Round = 8f, RoundToy = 6f, RoundKid = 1.5f;   // seconds of pushing without leaving a circle this wide (own units) before the slow look
        private const int Pocket = 220;                                    // spots a pocket may have; more is a place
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
        private Vector3 _from, _hopFrom, _hopTo;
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

        private void Update()
        {
            if (_hop >= 0f) { Hopping(); return; }
            if (!On || _input == null || _body == null || !_motor.enabled || !_body.enabled || Time.timeScale <= 0f || (_shifter != null && _shifter.Shifting)
                || GameMode.Current != GameMode.Mode.Play || _motor.Pull.HasValue || _motor.HoldAt.HasValue) { _pushed = _round = 0f; _from = _roundAt = transform.position; return; }
            float s = Size;
            Vector3 at = transform.position;
            Remember(at, s);
            bool pushes = _input.Move.sqrMagnitude > 0.25f;
            float wide = (_shifter != null && _shifter.Size == ShiftSize.Kid ? RoundKid : RoundToy) * s;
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
            _hopFrom = at; _hopTo = to; _hop = 0f;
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
            float stride = ((_shifter != null && _shifter.Size == ShiftSize.Kid ? RoundKid : RoundToy) * 2f + 1f) * s;   // further than a pocket is wide
            if (_marked == 0 || (_marks[(_marked - 1) % _marks.Length] - at).sqrMagnitude > stride * stride) _marks[_marked++ % _marks.Length] = at;
        }

        /// <summary>One of eight ways is open for Open body widths, along the ground, over a step or over a jump.</summary>
        private bool AnyWay(Vector3 feet, float s)
        {
            float r = _body.radius * s * 0.9f, tall = _body.height * s, far = _body.radius * 2f * s * Open;
            for (int k = 0; k < 3; k++)
            {
                float lift = k == 0 ? 0.05f * s : k == 1 ? _body.stepOffset * s : 1.9f * s;
                Vector3 low = feet + Vector3.up * (r + 0.05f * s), high = feet + Vector3.up * Mathf.Max(r + 0.05f * s, tall - r);
                if (k > 0 && Blocked(low, high, r, Vector3.up, lift)) return false;   // it cannot even rise that far
                low.y += lift; high.y += lift;
                for (int i = 0; i < 8; i++)
                    if (!Blocked(low, high, r, Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward, far)) return true;
            }
            return false;
        }

        /// <summary>Every spot the body gets to from here on foot, over steps and jumps: true when there are only a few and no edge to
        /// jump off. Left in _spots.</summary>
        private bool InPocket(Vector3 at, float s)
        {
            float r = _body.radius * s * 0.9f, tall = _body.height * s, cell = _body.radius * 4f * s, step = _body.stepOffset * s, jump = 1.9f * s;
            _spots.Add(at);
            for (int n = 0; n < _spots.Count; n++)
            {
                if (_spots.Count > Pocket) return false;
                Vector3 feet = _spots[n];
                for (int k = 0; k < 3; k++)
                {
                    float lift = k == 0 ? 0.05f * s : k == 1 ? step : jump;
                    Vector3 low = feet + Vector3.up * (r + 0.05f * s), high = feet + Vector3.up * Mathf.Max(r + 0.05f * s, tall - r);
                    if (k > 0 && Blocked(low, high, r, Vector3.up, lift)) break;
                    low.y += lift; high.y += lift;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 way = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward;
                        if (Blocked(low, high, r, way, cell)) continue;
                        Vector3 over = low + way * cell;
                        if (!Physics.SphereCast(over, r, Vector3.down, out RaycastHit floor, lift + 12f * s, ~0, QueryTriggerInteraction.Ignore)) return false;   // an edge: it can jump off
                        var spot = new Vector3(over.x, over.y - floor.distance - r, over.z);
                        bool known = false;
                        for (int j = 0; j < _spots.Count && !known; j++) known = (_spots[j] - spot).sqrMagnitude < cell * cell * 0.3f;
                        if (!known) _spots.Add(spot);
                    }
                }
            }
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

        /// <summary>The last place on the way it came with room to stand and a way to go; else the nearest such place round here.</summary>
        private bool Back(Vector3 at, float s, out Vector3 to)
        {
            float w = _body.radius * 2f * s;
            if (Newest(_trail, _trailed, at, w, s, out to) || Newest(_marks, _marked, at, w, s, out to)) return true;
            to = default;
            if (_spots.Count > 0) return false;   // a pocket it did not walk into (it shrank there): growing again, or the pause menu's Return to checkpoint
            for (int ring = 1; ring <= 8; ring++)
                for (int i = 0; i < 12; i++)
                {
                    Vector3 p = at + Quaternion.Euler(0f, i * 30f + ring * 15f, 0f) * Vector3.forward * (ring * w) + Vector3.up * _body.height * s;
                    if (!Physics.Raycast(p, Vector3.down, out RaycastHit floor, _body.height * s * 2f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if ((_ground != null && !_ground.Fits(floor.point)) || !AnyWay(floor.point, s)) continue;
                    to = floor.point; return true;
                }
            return false;
        }

        private bool Newest(Vector3[] way, int count, Vector3 at, float w, float s, out Vector3 to)
        {
            for (int i = count - 1; i >= 0 && i > count - 1 - way.Length; i--)
            {
                Vector3 p = way[i % way.Length];
                if ((p - at).sqrMagnitude < w * w || Known(p, w * 1.5f) || (_ground != null && !_ground.Fits(p)) || !AnyWay(p, s)) continue;
                to = p; return true;
            }
            to = default;
            return false;
        }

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
