using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0581: a crow on its perch, as it is to a toy. It sits and pecks. A toy that comes near, on foot or down a zipline, makes it caw and
    /// spread its wings (the "!"); then it swoops at where the toy was going to be, flies on past, and comes round to its perch again. So: brake,
    /// lean out, step aside. It lets life size be, and flies up when it comes too near.
    /// </summary>
    public sealed class Crow : Danger
    {
        [Header("The bird")]
        [SerializeField, Tooltip("States: Idle, Peck, Fly.")] private Animator animator;
        [SerializeField, Tooltip("Turns and tips as it flies.")] private Transform look;
        [Header("When it comes (units)")]
        [SerializeField, Tooltip("A toy this near its perch.")] private float sees = 46f;
        [SerializeField, Tooltip("Life size this near makes it fly up.")] private float shies = 95f;
        [SerializeField, Tooltip("Seconds it caws first.")] private float warns = 0.95f;
        [SerializeField, Tooltip("Units a second, down at the toy and home again.")] private float swoops = 34f, home = 24f;
        [SerializeField, Tooltip("How far past the toy it flies.")] private float past = 16f;
        [SerializeField, Tooltip("It gets a toy this near.")] private float reach = 2.3f;
        [SerializeField, Tooltip("Seconds before it looks round again.")] private float rests = 3.2f;
        [SerializeField, Tooltip("How high it circles on the way home.")] private float rises = 14f;
        [SerializeField] private AudioClip[] caws = new AudioClip[0], wings = new AudioClip[0];

        private enum Step { Sits, Caws, Swoops, GoesHome, FliesUp }
        private Step _step; private Vector3 _perch, _from, _to, _bend, _last; private Quaternion _sat; private float _since, _long = 1f, _due, _peck; private string _plays = "Idle"; private Collider _body; private MonsterMark _mark; private float _bank;

        private void Awake() { _perch = _last = transform.position; _sat = transform.rotation; _body = GetComponentInChildren<Collider>(); _peck = Time.time + Random.Range(1f, 4f); }
        private void To(Step s) { _step = s; _since = Time.time; }
        private void Play(string state, float fade = 0.12f) { if (animator == null || _plays == state || animator.runtimeAnimatorController == null) return; _plays = state; animator.CrossFadeInFixedTime(state, fade); }

        private void Way(Vector3 to, float speed, float arch) { _from = transform.position; _to = to; _bend = (_from + _to) * 0.5f + Vector3.up * arch; _long = Mathf.Max(0.15f, ((_bend - _from).magnitude + (_to - _bend).magnitude) / Mathf.Max(1f, speed)); }
        private Vector3 On(float k) { float j = 1f - k; return _from * (j * j) + _bend * (2f * j * k) + _to * (k * k); }

        private void Update()
        {
            if (_step == Step.Sits && Unseen(360f)) return;
            Shifter s = Own; bool toy = s != null && Fits(s); Vector3 at = s != null ? FeetOf(s) + Vector3.up * (0.95f * s.Scale) : _perch; float t = Time.time - _since, dt = Time.deltaTime;
            switch (_step)
            {
                case Step.Sits:
                    if (Time.time >= _peck) { Play(_plays == "Peck" ? "Idle" : "Peck", 0.2f); _peck = Time.time + (_plays == "Peck" ? 1.6f : Random.Range(2.5f, 5f)); }
                    if (s != null && !s.Shifting && s.Size == ShiftSize.Kid && (at - _perch).sqrMagnitude < shies * shies) { Sound(wings); Way(_perch + (_perch - at).normalized * 60f + Vector3.up * 110f, home, 20f); Play("Fly"); To(Step.FliesUp); break; }
                    if (toy && Time.time >= _due && (at - _perch).sqrMagnitude < sees * sees && Clear(at)) { Sound(caws); Mark(); Play("Idle"); To(Step.Caws); }
                    break;
                case Step.Caws:
                    Face(at - transform.position, 420f * dt); if (look != null) look.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(t * 14f)) * 0.35f);
                    if (t < warns) break;
                    if (look != null) look.localPosition = Vector3.zero;
                    if (!toy) { To(Step.GoesHome); Way(_perch, home, 2f); break; }
                    // where the toy will be, if it goes on as it goes now: on foot straight on, on a line along the line, round its posts too
                    LineRider ride = s.TryGetComponent(out LineRider r) && r.Riding ? r : null; Vector3 speed = ride == null && s.TryGetComponent(out PlayerMotor m) ? Vector3.ProjectOnPlane(m.Velocity, Vector3.up) : Vector3.zero; float pace = ride != null ? Vector3.Dot(ride.Velocity, ride.Current.Ahead(ride.At)) : 0f;
                    Vector3 Then(float by) => ride != null ? at + ride.Current.Point(Mathf.Clamp(ride.At + pace * by, 0f, ride.Current.End)) - ride.Current.Point(ride.At) : at + speed * by;
                    float meets = 0f; while (meets < 3f && (Then(meets) - transform.position).magnitude > swoops * meets) meets += 0.02f; Vector3 goal = Then(meets);
                    Sound(wings); Way(goal + (goal - transform.position).normalized * past, swoops, -1.5f); Play("Fly"); To(Step.Swoops);
                    break;
                case Step.Swoops:
                    Fly(t / _long, dt); if (toy && (transform.position - at).sqrMagnitude < reach * reach) Strike(s, _to - _from);
                    if (t >= _long) { Way(_perch, home, rises); To(Step.GoesHome); }
                    break;
                case Step.FliesUp:
                    Fly(t / _long, dt); if (t < _long) break;
                    transform.position = _to; if (t > _long + 2.5f && (s == null || s.Size == ShiftSize.Toy || (at - _perch).sqrMagnitude > shies * shies * 1.5f)) { Way(_perch, home, rises); To(Step.GoesHome); }
                    break;
                case Step.GoesHome:
                    Fly(t / _long, dt); if (t < _long) break;
                    transform.SetPositionAndRotation(_perch, _sat); if (look != null) look.localRotation = Quaternion.identity; Play("Idle", 0.2f); _due = Time.time + rests; To(Step.Sits);
                    break;
            }
            _last = transform.position;
        }

        private void Fly(float k, float dt)
        {
            transform.position = On(Mathf.Clamp01(k)); Vector3 way = transform.position - _last; if (way.sqrMagnitude < 1e-6f || dt <= 0f) return;
            float was = transform.eulerAngles.y; Face(way, 540f * dt, true); _bank = Mathf.Lerp(_bank, Mathf.Clamp(Mathf.DeltaAngle(was, transform.eulerAngles.y) / dt * -0.12f, -45f, 45f), 6f * dt);
            if (look != null) look.localRotation = Quaternion.Euler(0f, 0f, _bank);
        }

        private void Face(Vector3 way, float most, bool dives = false) { if (!dives) way.y = 0f; if (way.sqrMagnitude > 1e-5f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), most); }
        // it leans its head out over what it sits on
        private bool Clear(Vector3 at) => !Physics.Linecast(transform.position + Vector3.up * 2.4f + Vector3.ProjectOnPlane(at - transform.position, Vector3.up).normalized * 3f, at, out RaycastHit h, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || h.collider.GetComponentInParent<Shifter>() != null;
        private void Mark() { if (_mark == null && _body != null) _mark = MonsterMark.Make(transform, _body); if (_mark != null) _mark.Pop(); Say(); }
    }
}
