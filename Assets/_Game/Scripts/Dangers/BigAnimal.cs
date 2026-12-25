using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0569: an animal of the house as it is to a toy: the cat, the hen (his parked idea of 4 Nov: "a monster at toy size, a cat at
    /// kid size"). It sleeps in its place and hears a toy come: a run from far, a walk nearer, a crouch hardly at all. It pricks up
    /// its ears (the "!"), comes after the toy and pounces at where the toy is as it crouches: step aside. It gets nowhere it does
    /// not fit, so under a chair or behind a leg is safe, and it never leaves the leash round its bed. The cat drops everything for
    /// a flashlight's spot on the floor. Life size strokes it with E: then it keeps still for a good while, for toys too.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class BigAnimal : Danger, IInteractable
    {
        [Header("Its parts")]
        [SerializeField, Tooltip("ithappy's animals: the floats Vert (how fast) and State (0 walks, 1 runs).")] private Animator animator;
        [SerializeField, Tooltip("Sinks this far into its bed while it sleeps.")] private Transform look;
        [SerializeField] private float sleepsLow = 4f;
        [SerializeField, Tooltip("Shown while it is asleep: the little Zs over it.")] private GameObject zzz;
        [Header("How far it hears a toy")]
        [SerializeField] private float hearsRun = 62f;
        [SerializeField] private float hearsWalk = 40f, hearsSneak = 11f;
        [SerializeField, Tooltip("Never farther from its bed than this.")] private float leash = 95f;
        [Header("Its pace (a toy walks 8, sprints 12)")]
        [SerializeField] private float walk = 8f;
        [SerializeField] private float run = 11f, turn = 260f;
        [SerializeField, Tooltip("Units a second its walk clip and its run clip cover at this size without the feet sliding: its legs go as fast as it does. The run clip is for paces well over a walk, and for a leap.")] private float walkStride = 7.8f, runStride = 34f;
        [SerializeField, Tooltip("While it goes its legs never go slower than this share of the clip (a hen's are quick).")] private float leastStep = 0.6f;
        [SerializeField, Tooltip("Seconds it pricks up its ears before it comes.")] private float ears = 0.9f;
        [SerializeField, Tooltip("Seconds without seeing the toy before it goes home.")] private float loses = 3f;
        [Header("The pounce")]
        [SerializeField] private float leapsFrom = 15f;
        [SerializeField, Tooltip("Seconds it crouches first: the time to step aside.")] private float crouch = 0.6f;
        [SerializeField] private float leapSeconds = 0.42f, high = 5f, reach = 5f, rests = 1.6f;
        [Header("At life size it is a pet")]
        [SerializeField] private string prompt = "Stroke the cat";
        [SerializeField, TextArea] private string calmWords = "Prrrr. The cat will let toys be for a while.";
        [SerializeField] private float calmSeconds = 90f;
        [SerializeField, Tooltip("It chases a flashlight's spot on the floor.")] private bool light = true;
        [Header("Its voice")]
        [SerializeField] private AudioClip[] notices = new AudioClip[0];
        [SerializeField] private AudioClip[] chases = new AudioClip[0], leaps = new AudioClip[0], calm = new AudioClip[0];

        public enum Mood { Sleeps, Listens, Chases, Crouches, Leaps, Rests, GoesHome, Calm }
        private static readonly int Vert = Animator.StringToHash("Vert"), State = Animator.StringToHash("State");
        private CharacterController _body; private MonsterMark _mark; private Mood _mood; private Vector3 _home, _prey, _from, _to, _heardAt; private Quaternion _homeTurn; private Transform _spotOf;
        private float _since, _lastSeen, _fall, _stuck, _side, _sideTill, _nextLook, _pace, _toyPace, _paceBefore, _heardWhen, _purr, _lookY; private bool _plays, _posed;

        private void Awake() { _body = GetComponent<CharacterController>(); _home = transform.position; _homeTurn = transform.rotation; if (look != null) _lookY = look.localPosition.y; _posed = TryGetComponent(out AnimalBody _); }
        private void To(Mood next) { _mood = next; _since = Time.time; if (zzz != null && zzz.activeSelf != (next == Mood.Sleeps)) zzz.SetActive(next == Mood.Sleeps); }
        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
        /// <summary>What it is doing, for how long, what it is after, how far its leap has got: for the pose of its body (AnimalBody).</summary>
        public Mood Now => _mood;
        protected override float Carries => 170f;   // a big thing, and it means the toy
        public float MoodSeconds => Time.time - _since;
        public Vector3 Prey => _mood == Mood.Listens && Own != null ? FeetOf(Own) : _prey;
        public float LeapShare => _mood == Mood.Leaps ? Mathf.Clamp01((Time.time - _since) / leapSeconds) : 0f;
        private bool Awake_ => _mood != Mood.Sleeps && _mood != Mood.Calm;

        public string PromptFor(Interactor who) => who != null && who.Shifter != null && who.Shifter.Size == ShiftSize.Kid && !who.Shifter.Shifting && _mood != Mood.Calm && _mood != Mood.Leaps ? prompt : "";
        public void Interact(Interactor who) { if (PromptFor(who).Length == 0) return; To(Mood.Calm); _purr = 0f; Toasts.Say(calmWords, SayStyle.Default); PlayLog.Tell("danger: " + name + " was stroked"); }

        private void Update()
        {
            if (_mood == Mood.Sleeps && Unseen(320f)) return;
            float t = Time.time - _since; Shifter s = Own; bool toy = s != null && Fits(s); Vector3 at = s != null ? FeetOf(s) : transform.position; _pace = 0f;
            // how fast the toy goes: the slower of two looks, by the time that really passed. One long frame made a walk sound like a run
            if (Time.time >= _nextLook) { _nextLook = Time.time + 0.15f; float now = Flat(at - _heardAt).magnitude / Mathf.Max(0.1f, Time.time - _heardWhen); _toyPace = Mathf.Min(now, _paceBefore); _paceBefore = now; _heardAt = at; _heardWhen = Time.time; }
            // a light on the floor comes before everything
            if (light && _mood != Mood.Calm && _mood != Mood.Crouches && _mood != Mood.Leaps && Spot(out Vector3 spot)) { _prey = spot; _lastSeen = Time.time; if (!_plays || _mood != Mood.Chases) { _plays = true; To(Mood.Chases); } } else if (_plays && _mood == Mood.Chases) { _plays = false; To(Mood.Rests); }
            switch (_mood)
            {
                case Mood.Sleeps: Fall(); if (toy && Hears(s, at, 1f)) { To(Mood.Listens); Sound(notices); Mark(); } break;
                case Mood.Listens: Turn(at - transform.position); Fall(); if (!toy) To(Mood.GoesHome); else if (t >= ears) { if (Hears(s, at, 1.35f) || Sees(at)) { _prey = at; _lastSeen = Time.time; Sound(chases); To(Mood.Chases); } else To(Mood.GoesHome); } break;
                case Mood.Chases:
                    if (!_plays) { if (toy && Flat(at - _home).magnitude < leash + leapsFrom && Sees(at)) { _prey = at; _lastSeen = Time.time; } if (!toy || Time.time - _lastSeen > loses) { To(Mood.GoesHome); break; } }
                    Go(_prey, run); float gap = Flat(_prey - transform.position).magnitude; if (gap < leapsFrom && (_plays || Time.time - _lastSeen < 0.3f) && Mathf.Abs(_prey.y - transform.position.y) < 9f) { if (_plays && gap < 3f) To(Mood.Rests); else To(Mood.Crouches); }
                    break;
                case Mood.Crouches:
                    if (t < crouch * 0.7f && !_plays && toy) _prey = at;   // where the toy is, not where it will be
                    Turn(_prey - transform.position); Fall(); if (t >= crouch) { _from = transform.position; _to = _from + Vector3.ClampMagnitude(Flat(_prey - _from), leapsFrom + 3f); _to.y = Mathf.Min(_prey.y, _from.y + 6f); Sound(leaps); To(Mood.Leaps); } break;
                case Mood.Leaps:
                    float k = Mathf.Clamp01(t / leapSeconds); _body.Move(Vector3.Lerp(_from, _to, k) + Vector3.up * (high * 4f * k * (1f - k)) - transform.position); _pace = run;
                    if (toy && Flat(at - transform.position).magnitude < reach && Mathf.Abs(at.y - transform.position.y) < 8f) Strike(s, transform.forward + Flat(at - transform.position).normalized);
                    if (k >= 1f) { _fall = 0f; To(Mood.Rests); } break;
                case Mood.Rests: Fall(); if (t >= rests) { if (toy && Sees(at) && Flat(at - _home).magnitude < leash) { _prey = at; _lastSeen = Time.time; To(Mood.Chases); } else To(Mood.GoesHome); } break;
                case Mood.GoesHome: if (toy && t > 1.5f && Hears(s, at, 0.8f)) { To(Mood.Listens); Sound(notices); Mark(); break; } if (Go(_home, walk) || t > 25f) { _body.enabled = false; transform.SetPositionAndRotation(_home, t > 25f ? _homeTurn : transform.rotation); _body.enabled = true; To(Mood.Sleeps); } break;
                case Mood.Calm: Fall(); if (Time.time >= _purr) { _purr = Time.time + 3.4f; Sound(calm, 0.8f); } if (t >= calmSeconds) To(Mood.GoesHome); break;
            }
            if (_mood == Mood.Sleeps) transform.rotation = Quaternion.RotateTowards(transform.rotation, _homeTurn, turn * 0.5f * Time.deltaTime);
            if (look != null && !_posed) { Vector3 p = look.localPosition; p.y = Mathf.MoveTowards(p.y, _lookY - (Awake_ ? _mood == Mood.Crouches ? sleepsLow * 0.45f : 0f : sleepsLow), Time.deltaTime * 14f); look.localPosition = p; }
            if (animator == null) return; bool goes = _pace > 0.1f, runs = _mood == Mood.Leaps || _pace > walkStride * 1.8f;
            animator.speed = _mood == Mood.Sleeps ? 0.35f : goes ? Mathf.Clamp(_pace / Mathf.Max(0.1f, runs ? runStride : walkStride), leastStep, 2.2f) : 1f; animator.SetFloat(Vert, goes ? 1f : 0f, 0.12f, Time.deltaTime); animator.SetFloat(State, runs ? 1f : 0f, 0.12f, Time.deltaTime);
        }

        private void Mark() { if (_mark == null) _mark = MonsterMark.Make(transform, _body); if (_mark != null) _mark.Pop(); Say(); }

        private bool Hears(Shifter s, Vector3 at, float more)
        {
            bool sneaks = _toyPace < 0.8f || s.TryGetComponent(out PlayerStance stance) && stance.Crouched; float far = (sneaks ? hearsSneak : _toyPace > 9.5f ? hearsRun : hearsWalk) * more;
            return (at - transform.position).sqrMagnitude < far * far && Mathf.Abs(at.y - transform.position.y) < 16f && Flat(at - _home).magnitude < leash;
        }

        private bool Sees(Vector3 at)
        {
            Vector3 eye = transform.position + Vector3.up * (_body.height * 0.85f), chest = at + Vector3.up * 1.2f, d = chest - eye; if (d.sqrMagnitude > hearsRun * hearsRun * 1.7f) return false;
            return !Physics.Raycast(eye + d.normalized * (_body.radius * 1.15f), d.normalized, out RaycastHit h, Mathf.Max(0f, d.magnitude - _body.radius * 1.15f - 0.8f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || h.collider.transform.IsChildOf(transform) || h.collider is CharacterController;
        }

        /// <summary>The spot of a lit flashlight on the floor near it.</summary>
        private bool Spot(out Vector3 spot)
        {
            spot = default;
            foreach (Flashlight torch in Flashlight.Lit)
            {
                if (torch == null || torch.Beam == null) continue; Transform b = torch.Beam.transform;
                if (!Physics.Raycast(b.position + b.forward * 0.5f, b.forward, out RaycastHit h, 130f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || h.normal.y < 0.6f) continue;
                if (Mathf.Abs(h.point.y - transform.position.y) > 6f || Flat(h.point - _home).magnitude > leash || (h.point - transform.position).sqrMagnitude > 80f * 80f) continue;
                spot = h.point; return true;
            }
            return false;
        }

        private void Turn(Vector3 to) { to = Flat(to); if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), turn * Time.deltaTime); }
        private void Fall() { _fall = _body.isGrounded ? -2f : _fall - 70f * Time.deltaTime; _body.Move(Vector3.up * (_fall * Time.deltaTime)); }

        /// <summary>A step on the way there; true when it is there. Where it gets no further it tries a little to one side.</summary>
        private bool Go(Vector3 to, float pace)
        {
            to = _home + Vector3.ClampMagnitude(Flat(to - _home), leash); Vector3 d = Flat(to - transform.position); if (d.magnitude < 1.5f) { Fall(); return true; }
            Turn(Time.time < _sideTill ? Quaternion.Euler(0f, _side, 0f) * d : d); _pace = pace * Mathf.Clamp01(1.2f - Vector3.Angle(transform.forward, d) / (Time.time < _sideTill ? 180f : 120f)); Vector3 was = transform.position;
            _fall = _body.isGrounded ? -2f : _fall - 70f * Time.deltaTime; _body.Move((transform.forward * _pace + Vector3.up * _fall) * Time.deltaTime);
            if (Flat(transform.position - was).magnitude < _pace * Time.deltaTime * 0.35f) { _stuck += Time.deltaTime; if (_stuck > 0.3f) { _stuck = 0f; _side = (Random.value < 0.5f ? 70f : -70f); _sideTill = Time.time + 0.7f; } } else _stuck = 0f;
            return false;
        }
    }
}
