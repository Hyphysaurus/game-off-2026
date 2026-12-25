using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0569 (his "does the cat have any animations to it? its reading stiff"): ithappy's animals only stand, walk and run. Everything
    /// else of a BigAnimal is posed here on its bones, over what the animator plays, every frame: asleep it is curled up and breathes,
    /// an ear twitches; it lifts its head and looks at what it heard; before a leap it goes down on its legs, wriggles and flicks its
    /// tail; in the air it stretches out; stroked, it lies down, half shuts its eyes and purrs. The hen tucks her head in, runs with her wings out and pecks.
    /// The feet stay where the animator put them (two-bone reach), so a lower body bends the legs instead of sinking into the floor.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class AnimalBody : MonoBehaviour
    {
        public enum Kind { Cat, Hen, Dog }

        [SerializeField] private Kind kind;
        [SerializeField, Tooltip("The node its model hangs on: moved and tipped.")] private Transform look;
        [SerializeField, Tooltip("How far it lies down while asleep, in units.")] private float sleepsLow = 4.9f;
        [SerializeField, Tooltip("How low it goes before a leap.")] private float crouchesLow = 3.2f;
        [SerializeField, Min(0.1f), Tooltip("How many times the cat's height it stands: a dog about 1.8 (D-0583). The cat's own poses, that much bigger.")] private float size = 1f;
        [SerializeField, Tooltip("Which side it curls up to: 1 its right, -1 its left.")] private float side = 1f;
        [SerializeField, Tooltip("Its eyelids, as they are when shut: each hangs from the top of its eye and is drawn down over it by its scale.")] private Transform[] lids = new Transform[0];

        // what a mood asks of the body; eased from one to the next
        private struct Pose
        {
            public float low, pitch, curl, tuck, aim, ears, tail, sway, rate, stretch, feet, wings, wriggle, jaw, breath, neck, sit, shut;
            public static Pose Between(in Pose a, in Pose b, float k)
            {
                float L(float x, float y) => x + (y - x) * k;
                return new Pose { low = L(a.low, b.low), pitch = L(a.pitch, b.pitch), curl = L(a.curl, b.curl), tuck = L(a.tuck, b.tuck), aim = L(a.aim, b.aim), ears = L(a.ears, b.ears), tail = L(a.tail, b.tail), sway = L(a.sway, b.sway), rate = L(a.rate, b.rate), stretch = L(a.stretch, b.stretch), feet = L(a.feet, b.feet), wings = L(a.wings, b.wings), wriggle = L(a.wriggle, b.wriggle), jaw = L(a.jaw, b.jaw), breath = L(a.breath, b.breath), neck = L(a.neck, b.neck), sit = L(a.sit, b.sit), shut = L(a.shut, b.shut) };
            }
        }

        private sealed class Leg { public Transform hip, knee, foot; public Vector3 at; public Quaternion turn; }

        private BigAnimal _animal; private Pose _now; private bool _began; private SkinnedMeshRenderer _skin;
        private readonly Dictionary<string, Transform> _bones = new Dictionary<string, Transform>(); private Transform[] _all; private Quaternion[] _before, _after; private Leg[] _legs;
        private Vector3 _lookAt; private Quaternion _lookTurn; private Vector3 _lookScale; private float _yaw, _nod, _swing, _jerkAt, _jerkYaw, _twitchAt, _twitch, _blinkAt, _shut; private Vector3[] _lidSize;

        private void Awake()
        {
            _animal = GetComponent<BigAnimal>(); if (look == null) { enabled = false; return; }
            _lookAt = look.localPosition; _lookTurn = look.localRotation; _lookScale = look.localScale; _skin = look.GetComponentInChildren<SkinnedMeshRenderer>();
            _lidSize = new Vector3[lids.Length]; for (int i = 0; i < lids.Length; i++) if (lids[i] != null) _lidSize[i] = lids[i].localScale;
            var all = new List<Transform>(); foreach (Transform t in look.GetComponentsInChildren<Transform>(true)) { if (t == look || t.GetComponent<Renderer>() != null || t.GetComponent<ParticleSystem>() != null) continue; all.Add(t); _bones[t.name] = t; }
            _all = all.ToArray(); _before = new Quaternion[_all.Length]; _after = new Quaternion[_all.Length]; for (int i = 0; i < _all.Length; i++) _before[i] = _after[i] = _all[i].localRotation;
            var legs = new List<Leg>(); foreach (string s in new[] { "L", "R" }) { Add(legs, "thigh." + s, "shin." + s, "foot." + s); if (kind != Kind.Hen) Add(legs, "front_thigh." + s, "front_shin." + s, "front_foot." + s); } _legs = legs.ToArray();
        }

        private void Add(List<Leg> legs, string hip, string knee, string foot) { if (_bones.TryGetValue(hip, out Transform a) && _bones.TryGetValue(knee, out Transform b) && _bones.TryGetValue(foot, out Transform c)) legs.Add(new Leg { hip = a, knee = b, foot = c }); }
        /// <summary>The dog's spine is the cat's with one bone less in the tail: the same place, another number.</summary>
        private string Named(string bone)
        {
            if (kind != Kind.Dog) return bone;
            switch (bone) { case "spine.008": return "spine.007"; case "spine.007": return "spine.006"; case "spine.006": return "spine.005"; case "spine.004": return "spine.003"; case "spine.003": return "spine.002"; case "spine.002": return "spine.001"; case "spine.001": return "spine"; case "spine": return ""; default: return bone; }
        }

        private void Bend(string bone, float x, float y = 0f, float z = 0f) { if (_bones.TryGetValue(Named(bone), out Transform t)) t.localRotation *= Quaternion.Euler(x, y, z); }
        private void Turn(string bone, Quaternion world) { if (_bones.TryGetValue(Named(bone), out Transform t)) t.rotation = world * t.rotation; }

        private void LateUpdate()
        {
            // out of every camera's sight nothing is worked out, and the last pose stays on: taking it off showed a sleeping cat on its feet
            if (_animal == null || _began && _skin != null && !_skin.isVisible) return;
            // what the animator did not write this frame still has last frame's pose on it: off with it first
            for (int i = 0; i < _all.Length; i++) if (_all[i].localRotation.Equals(_after[i])) _all[i].localRotation = _before[i]; else _before[i] = _all[i].localRotation;
            look.SetLocalPositionAndRotation(_lookAt, _lookTurn); look.localScale = _lookScale;

            float dt = Time.deltaTime, t = _animal.MoodSeconds; Pose want = kind != Kind.Hen ? Cat(_animal.Now, t, out float quick) : Hen(_animal.Now, t, out quick); _now = _began ? Pose.Between(_now, want, 1f - Mathf.Exp(-quick * dt)) : want; _began = true; Pose p = _now;
            foreach (Leg l in _legs) { l.at = l.foot.position; l.turn = l.foot.rotation; }

            // the whole body: down, tipped about the front feet (or the middle), wriggling
            Vector3 pivot = new Vector3(0f, 0f, kind != Kind.Hen ? 2.4f * size : -1.2f); float hips = p.wriggle * Mathf.Sin(Time.time * 26f) * 5f;
            Quaternion tip = Quaternion.Euler(-p.pitch, hips, hips * 0.5f); look.localRotation = tip * _lookTurn; look.localPosition = _lookAt + pivot - tip * pivot + Vector3.down * (p.low * size);
            float breath = Mathf.Sin(Time.time * Mathf.PI * 2f / (p.breath > 0.6f ? 3.4f : 1.5f)); look.localScale = Vector3.Scale(_lookScale, new Vector3(1f + 0.012f * breath, 1f + 0.026f * p.breath * breath, 1f));
            if (Time.time >= _twitchAt) { _twitchAt = Time.time + Random.Range(2.5f, 7f); _twitch = 1f; } _twitch = Mathf.MoveTowards(_twitch, 0f, dt * 3.5f);
            _swing += dt * p.rate * Mathf.PI * 2f; Lids(p, dt); Head(p, dt); if (kind != Kind.Hen) CatBones(p, breath); else HenBones(p, breath);

            if (p.feet > 0.01f) foreach (Leg l in _legs) { Reach(l.hip, l.knee, l.foot, Vector3.Lerp(l.foot.position, l.at, p.feet)); l.foot.rotation = Quaternion.Slerp(l.foot.rotation, l.turn, p.feet); }
            for (int i = 0; i < _all.Length; i++) _after[i] = _all[i].localRotation;
        }

        // ---- the eyes: shut in sleep, half shut when it is stroked, a blink now and then

        private void Lids(in Pose p, float dt)
        {
            if (Time.time >= _blinkAt + 0.13f) _blinkAt = Time.time + Random.Range(1.8f, 5.5f); bool blink = Time.time >= _blinkAt; _shut = dt > 0f ? Mathf.MoveTowards(_shut, blink ? 1f : p.shut, dt * 14f) : p.shut;
            for (int i = 0; i < lids.Length; i++) { if (lids[i] == null) continue; Vector3 size = _lidSize[i]; bool on = _shut > 0.04f; if (lids[i].gameObject.activeSelf != on) lids[i].gameObject.SetActive(on); if (on) lids[i].localScale = new Vector3(size.x, size.y, size.z * _shut); }
        }

        // ---- the head: towards what it is after

        private void Head(in Pose p, float dt)
        {
            if (!_bones.TryGetValue("scull", out Transform skull)) return; Vector3 to = transform.InverseTransformDirection(_animal.Prey + Vector3.up * 1.2f - skull.position); float yaw = 0f, nod = 0f;
            if (p.aim > 0.02f && to.sqrMagnitude > 0.5f) { yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -80f, 80f); nod = Mathf.Clamp(Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -42f, 25f); }
            if (kind == Kind.Hen) { if (Time.time >= _jerkAt) { _jerkAt = Time.time + Random.Range(0.18f, 0.55f); _jerkYaw = Random.Range(-22f, 22f); } yaw += _jerkYaw * p.aim; }   // a hen looks in jerks
            float pace = (kind == Kind.Hen ? 900f : 260f) * dt; _yaw = Mathf.MoveTowards(_yaw, yaw * p.aim, pace); _nod = Mathf.MoveTowards(_nod, nod * p.aim, pace);
            Vector3 up = transform.up, right = transform.right; Quaternion neck = Quaternion.AngleAxis(_yaw * 0.4f, up) * Quaternion.AngleAxis(-_nod * 0.35f, right), head = Quaternion.AngleAxis(_yaw * 0.6f, up) * Quaternion.AngleAxis(-_nod * 0.65f - p.pitch * 0f, right);
            if (kind != Kind.Hen) { Turn("spine.008", neck); Turn("scull", Quaternion.AngleAxis(p.pitch * 0.8f, right) * head); } else { Turn("spine.006", neck); Turn("scull", head); }
        }

        // ---- the cat

        private Pose Cat(BigAnimal.Mood mood, float t, out float quick)
        {
            switch (mood)
            {
                case BigAnimal.Mood.Sleeps: quick = 2.6f; return new Pose { low = sleepsLow, curl = 1f, tuck = 1f, ears = 0.1f, rate = 0.2f, sway = 2f, breath = 1f, shut = 1f };
                case BigAnimal.Mood.Listens: quick = 8f; return new Pose { pitch = 3f, aim = 1f, ears = -0.5f, tail = 42f, sway = 12f, rate = 1.3f, feet = 1f, breath = 0.3f };
                case BigAnimal.Mood.Chases: quick = 9f; return new Pose { aim = 0.85f, ears = 0.25f, tail = -24f, sway = 10f, rate = 2.2f };
                case BigAnimal.Mood.Crouches: quick = 13f; return new Pose { low = crouchesLow, pitch = -4f, aim = 1f, ears = 0.85f, tail = 6f, sway = 30f, rate = 2.8f, feet = 1f, wriggle = t > 0.18f ? 1f : 0f, shut = 0.22f };
                case BigAnimal.Mood.Leaps: { float k = _animal.LeapShare; quick = 24f; return new Pose { pitch = Mathf.Lerp(26f, -24f, k), aim = 0.6f, ears = 1f, tail = -50f, rate = 1f, stretch = k < 0.6f ? 1f : 0.35f, jaw = 1f }; }
                case BigAnimal.Mood.Rests: quick = t < 0.2f ? 26f : 7f; return new Pose { low = t < 0.22f ? crouchesLow * 0.8f : 0.6f, aim = 1f, ears = 0.1f, tail = 14f, sway = 24f, rate = 1.7f, feet = 1f, breath = 0.5f };
                case BigAnimal.Mood.Calm: quick = 4f; return new Pose { low = 3.1f, pitch = 1f, sit = 1f, ears = 0.05f, sway = 7f, rate = 0.45f, feet = 1f, breath = 0.55f, neck = 1f, shut = 0.72f };
                default: quick = 5f; return new Pose { tail = 26f, sway = 10f, rate = 0.8f };   // on its way home
            }
        }

        private static readonly string[] Tail = { "spine.004", "spine.003", "spine.002", "spine.001", "spine" };

        private static readonly float[] CurlUp = { 14f, 5f, 0f, -2f, -4f }, SitUp = { 8f, 4f, 0f, -2f, -4f };   // lying down it would hang into the floor

        private void CatBones(in Pose p, float breath)
        {
            float s = side * p.curl; Bend("spine.006", breath * 1.6f * p.breath, 0f, 17f * s); Bend("spine.007", 0f, 0f, 15f * s);
            Bend("spine.008", -52f * p.tuck, 0f, 26f * s); Bend("scull", 34f * p.tuck, 0f, 16f * s);
            if (p.neck > 0.01f) { float rub = Mathf.Sin(Time.time * 1.7f); Turn("scull", Quaternion.AngleAxis(rub * 13f * p.neck, transform.forward) * Quaternion.AngleAxis(rub * 9f * p.neck, transform.up)); }
            for (int i = 0; i < Tail.Length; i++) Bend(Tail[i], (i == 0 ? -p.tail : -p.tail * 0.12f) - CurlUp[i] * p.curl - SitUp[i] * p.sit, 0f, side * (p.curl * 37f + p.sit * 26f) + Mathf.Sin(_swing - i * 0.75f) * p.sway * (0.35f + 0.22f * i) + (i > 2 ? _twitch * p.curl * 16f : 0f));
            float back = p.ears * 34f; Bend("ear.L", back + _twitch * 26f * Mathf.Clamp01(1f - Mathf.Abs(p.ears))); Bend("ear.R", back); Bend("jaw", -17f * p.jaw);
            if (p.stretch > 0.01f)
                foreach (string l in new[] { "L", "R" }) { float k = p.stretch * (l == "L" ? 1f : 0.88f); Bend("front_shoulder." + l, 38f * k); Bend("front_thigh." + l, 34f * k); Bend("front_shin." + l, 22f * k); Bend("shoulder." + l, -20f * k); Bend("thigh." + l, -58f * k); Bend("shin." + l, -12f * k); Bend("foot." + l, -36f * k); }
        }

        // ---- the hen

        private Pose Hen(BigAnimal.Mood mood, float t, out float quick)
        {
            switch (mood)
            {
                case BigAnimal.Mood.Sleeps: quick = 2.4f; return new Pose { low = sleepsLow, tuck = 1f, breath = 1f, shut = 1f };
                case BigAnimal.Mood.Listens: quick = 10f; return new Pose { pitch = 5f, aim = 1f, feet = 1f, breath = 0.3f };
                case BigAnimal.Mood.Chases: quick = 10f; return new Pose { pitch = -6f, aim = 0.5f, wings = 1f, rate = 5.5f, neck = 0.55f };
                case BigAnimal.Mood.Crouches: quick = 14f; return new Pose { pitch = 12f, aim = 0.8f, wings = 0.5f, rate = 4f, neck = -0.5f, feet = 1f };
                case BigAnimal.Mood.Leaps: quick = 40f; return new Pose { pitch = -40f, wings = 0.6f, rate = 4f, neck = 1f, feet = 1f, jaw = 1f };
                case BigAnimal.Mood.Rests: quick = 12f; return new Pose { pitch = 2f, aim = 1f, wings = 0.15f, rate = 3f, feet = 1f, breath = 0.4f };
                case BigAnimal.Mood.Calm: quick = 3.5f; return new Pose { low = sleepsLow * 0.75f, aim = 0f, feet = 1f, breath = 0.6f, shut = 0.6f };
                default: quick = 5f; return new Pose { aim = 0f, rate = 1f };
            }
        }

        private void HenBones(in Pose p, float breath)
        {
            Bend("spine.004", breath * 1.6f * p.breath);
            float nod = p.tuck * breath * 2.5f; Bend("spine.005", 42f * p.tuck - 34f * p.neck); Bend("spine.006", 30f * p.tuck - 20f * p.neck, 0f, 7f * side * p.tuck); Bend("spine.007", -58f * p.tuck + nod + 12f * p.neck, 0f, 9f * side * p.tuck); Bend("scull", -22f * p.tuck + 16f * p.neck);   // asleep: the neck drawn in between the shoulders
            if (p.wings < 0.01f && _twitch < 0.01f) return; float flap = Mathf.Sin(_swing) * 32f * p.wings, open = 46f * p.wings + 9f * _twitch * p.breath;
            foreach (int s in new[] { -1, 1 }) Turn(s < 0 ? "Wing.L" : "Wing.R", Quaternion.AngleAxis(-s * (12f * p.wings + flap) * -1f, look.forward) * Quaternion.AngleAxis(-s * open, look.up));
        }

        // ---- a leg bent so that its foot is somewhere: the knee keeps to the side it is on

        private static void Reach(Transform a, Transform b, Transform c, Vector3 target)
        {
            Vector3 ba = a.position - b.position, bc = c.position - b.position; float ab = ba.magnitude, cb = bc.magnitude; if (ab < 1e-5f || cb < 1e-5f) return;
            float d = Mathf.Clamp((target - a.position).magnitude, Mathf.Abs(ab - cb) * 1.05f + 1e-4f, (ab + cb) * 0.998f); float now = Vector3.Angle(ba, bc), want = Mathf.Acos(Mathf.Clamp((ab * ab + cb * cb - d * d) / (2f * ab * cb), -1f, 1f)) * Mathf.Rad2Deg;
            Vector3 axis = Vector3.Cross(ba, bc); if (axis.sqrMagnitude < 1e-10f) axis = b.right; b.rotation = Quaternion.AngleAxis(want - now, axis.normalized) * b.rotation;
            Vector3 has = c.position - a.position, wish = target - a.position; if (has.sqrMagnitude > 1e-8f && wish.sqrMagnitude > 1e-8f) a.rotation = Quaternion.FromToRotation(has, wish) * a.rotation;
        }
    }
}
