using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The air, made visible (D-0573), his "visual fx polish to using the airplane and the other devices": on the paper plane, under the
    /// parachute, on the grappling hook's line, on a rope and in a long fall, white ribbons of wind are drawn past the toy (some curl once
    /// round), more and faster with speed; near full speed streaks run in from the screen's edges; a ring bursts out as the plane or the
    /// parachute opens, as a dive starts and where the hook bites; the plane sheds scraps of paper as it opens and folds, and a hook's
    /// landing puffs up dust as a glide's does. It only looks: it changes nothing of how anything flies. Added to every player by the
    /// Shifter. Amounts: Resources/AirFx.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AirFx : MonoBehaviour
    {
        private const int Ribbons = 10, Rings = 4, RingPoints = 40, Slices = 5;

        private sealed class Ribbon { public TrailRenderer trail; public Vector3 from, way, side, up; public float length, seconds, age, curl; public bool runs; }
        private sealed class Ring { public LineRenderer line; public Vector3 at, normal; public float size, seconds, age; public Color colour; public bool runs; }

        private AirFxSettings _s;
        private PlayerMotor _motor; private Glider _glider; private Grapple _hook; private RopeRider _rope; private GlideJuice _juice; private ShiftCharge _charge; private PlayerBody _body; private PlayerTravel _travel;
        private Transform _root;
        private readonly Ribbon[] _ribbons = new Ribbon[Ribbons];
        private readonly Ring[] _rings = new Ring[Rings];
        private ParticleSystem _bits;
        private GameObject _canvas; private RawImage _edge;
        private float _next, _share, _streak;
        private bool _dived;

        private void Awake()
        {
            _s = AirFxSettings.Load();
            _motor = GetComponent<PlayerMotor>(); TryGetComponent(out _rope); TryGetComponent(out _body);
            if (_s == null) enabled = false;
        }

        private void Start() { TryGetComponent(out _glider); TryGetComponent(out _juice); TryGetComponent(out _charge); TryGetComponent(out _travel); if (TryGetComponent(out _hook)) _hook.Happened += OnHook; }
        private void OnEnable() => GameEvents.GlideChanged += OnGlide;
        private void OnDisable() { GameEvents.GlideChanged -= OnGlide; if (_canvas != null) _canvas.SetActive(false); }
        private void OnDestroy() { if (_hook != null) _hook.Happened -= OnHook; if (_root != null) Destroy(_root.gameObject); }

        private float Scale => Mathf.Max(1e-4f, _motor.Scale);

        // ---------- the moments ----------

        private void OnGlide(Glider who, bool open)
        {
            if (who != _glider || _s == null) return;
            float s = Scale; Vector3 at = transform.position;
            if (who.Chuting || (!open && who.WasParachute)) { if (open) Burst(at + Vector3.up * (3.4f * s), Vector3.up, 3.6f * s, 0.4f, _s.air); return; }
            Vector3 v = _motor.Velocity, way = new Vector3(v.x, 0f, v.z);
            way = way.sqrMagnitude > 0.01f ? way.normalized : transform.forward;
            if (open) { Burst(at + Vector3.up * (0.6f * s), way, 3.2f * s, 0.34f, _s.air); Bits(_s.bitsOpen, at, v, s); }
            else Bits(_s.bitsFold, at, v * 0.6f, s);
        }

        private void OnHook(Grapple.Moment what, Vector3 at, Vector3 normal)
        {
            float s = Scale;
            switch (what)
            {
                case Grapple.Moment.Bit: case Grapple.Moment.Chained: Burst(at + normal * (0.1f * s), normal, 1.7f * s, 0.26f, _s.spark); break;
                case Grapple.Moment.Vaulted: case Grapple.Moment.Flung: Burst(transform.position + Vector3.up * (0.7f * s), _motor.Velocity.sqrMagnitude > 0.01f ? _motor.Velocity.normalized : Vector3.up, 2f * s, 0.28f, _s.air); break;
                case Grapple.Moment.Up: if (_juice != null && _body != null && _body.Animator != null) _juice.Folded(_body.Animator.transform); break;   // the squash and the dust of a landing out of a glide
            }
        }

        // ---------- every frame ----------

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _s == null) return;
            float s = Scale;
            Vector3 v = _motor.Velocity / s;
            float speed = v.magnitude, want = 0f, edge = 0f;
            bool toy = s < 2f;
            if (_glider != null && _glider.Gliding && !_glider.Chuting)
            {
                GlideSettings g = _glider.Settings;
                want = Mathf.InverseLerp(5f, g.glideSpeed * Mathf.Max(1f, g.diveSpeed), speed); edge = Mathf.InverseLerp(0.62f, 1f, want);
                bool dives = _motor.GlideDiving && speed > g.glideSpeed * 0.9f;
                if (dives && !_dived) { Burst(transform.position + Vector3.up * (0.6f * s), v.normalized, 3.6f * s, 0.3f, _s.air); Bits(_s.bitsDive, transform.position, _motor.Velocity, s); }
                _dived = dives;
            }
            else
            {
                _dived = false;
                if (_glider != null && _glider.Gliding) want = 0.16f;                                                                    // the parachute: a breath of it, going up past
                else if (_hook != null && (_hook.Riding || _hook.Now == Grapple.State.Over)) { v = _hook.Velocity / s; speed = v.magnitude; want = Mathf.InverseLerp(7f, 48f, speed); edge = Mathf.InverseLerp(0.6f, 1f, want); }
                else if (_rope != null && _rope.Riding) want = Mathf.InverseLerp(8f, 26f, speed) * 0.7f;
                else if (_travel != null && _travel.Now != null) { if (!_travel.Now.Slow) { v = _travel.Now.Going / s; speed = v.magnitude; want = Mathf.InverseLerp(9f, 28f, speed); edge = Mathf.InverseLerp(0.45f, 1f, want) * 0.8f; } }   // a rail, a wall (D-0641)
                else if (toy && !_motor.Grounded && _motor.AirTime > 0.35f) { want = Mathf.InverseLerp(16f, 40f, speed); edge = Mathf.InverseLerp(0.75f, 1f, want) * 0.6f; }   // falling, or flung
            }
            _share = Mathf.MoveTowards(_share, want, dt * (want > _share ? 6f : 4f));
            if (_share > 0.02f && _s.ribbons > 0f && speed > 1f && (_next -= dt) <= 0f)
            {
                _next = Mathf.Lerp(_s.ribbonEvery.x, _s.ribbonEvery.y, Mathf.Sqrt(_share)) * Random.Range(0.7f, 1.3f);
                Launch(v / speed, speed, s);
            }
            Run(dt, s);
            Streaks(edge, dt);
        }

        /// <summary>One more ribbon: it starts ahead of the toy, off to a side, and is drawn back past it.</summary>
        private void Launch(Vector3 way, float speed, float s)
        {
            Make();
            foreach (Ribbon r in _ribbons)
            {
                if (r.runs || r.trail.positionCount > 0) continue;
                Vector3 any = Mathf.Abs(way.y) < 0.9f ? Vector3.up : Vector3.right;
                r.side = Vector3.Cross(way, any).normalized; r.up = Vector3.Cross(r.side, way);
                float turn = Random.value * Mathf.PI * 2f, off = Random.Range(1.3f, 3.6f) * s, ahead = Mathf.Clamp(speed * 0.3f, 2f, 11f) * s;
                r.from = transform.position + Vector3.up * (0.9f * s) + way * ahead + (r.side * Mathf.Cos(turn) + r.up * Mathf.Sin(turn)) * off;
                r.way = -way;
                r.length = Mathf.Lerp(2.4f, 7.5f, _share) * s * Random.Range(0.8f, 1.25f);
                r.seconds = Mathf.Lerp(0.5f, 0.2f, _share);
                r.curl = Random.value < _s.curls ? Random.Range(0.28f, 0.6f) * s * (Random.value < 0.5f ? -1f : 1f) : 0f;
                if (r.curl != 0f) r.seconds *= 1.5f;
                r.age = 0f; r.runs = true;
                TrailRenderer t = r.trail;
                t.transform.position = Along(r, 0f);
                t.Clear();
                t.time = Mathf.Lerp(0.6f, 0.34f, _share);
                t.widthMultiplier = _s.ribbonWidth * s * Random.Range(0.7f, 1.3f);
                Color c = _s.air * Mathf.Lerp(0.5f, 1f, _share); c.a = _s.ribbons * Mathf.Lerp(0.45f, 1f, _share);
                t.startColor = c; c.a = 0f; t.endColor = c;
                t.emitting = true;
                return;
            }
        }

        /// <summary>Where a ribbon is, 0..1 along it: straight back with a slow bend, and once round in the middle if it curls.</summary>
        private static Vector3 Along(Ribbon r, float k)
        {
            float go = k; Vector3 loop = Vector3.zero;
            if (r.curl != 0f)
            {
                float a = Mathf.Clamp01((k - 0.35f) / 0.4f);
                go = k < 0.35f ? k / 0.35f * 0.55f : k < 0.75f ? 0.55f : 0.55f + (k - 0.75f) / 0.25f * 0.45f;
                loop = r.way * (Mathf.Abs(r.curl) * Mathf.Sin(a * Mathf.PI * 2f)) + r.up * (r.curl * (1f - Mathf.Cos(a * Mathf.PI * 2f)));
            }
            return r.from + r.way * (r.length * go) + r.side * (Mathf.Sin(go * Mathf.PI) * r.length * 0.05f) + loop;
        }

        private void Run(float dt, float s)
        {
            if (_root == null) return;
            foreach (Ribbon r in _ribbons)
            {
                if (!r.runs) continue;
                float was = r.age; r.age += dt / r.seconds;
                for (int i = 1; i <= Slices; i++)
                {
                    Vector3 p = Along(r, Mathf.Clamp01(Mathf.Lerp(was, r.age, i / (float)Slices)));
                    if (i < Slices) r.trail.AddPosition(p); else r.trail.transform.position = p;
                }
                if (r.age >= 1f) { r.runs = false; r.trail.emitting = false; }
            }
            foreach (Ring r in _rings)
            {
                if (!r.runs) continue;
                r.age += dt / r.seconds;
                if (r.age >= 1f) { r.runs = false; r.line.enabled = false; continue; }
                float k = 1f - (1f - r.age) * (1f - r.age) * (1f - r.age), size = r.size * Mathf.Lerp(0.15f, 1f, k);
                Vector3 any = Mathf.Abs(r.normal.y) < 0.9f ? Vector3.up : Vector3.right, a = Vector3.Cross(r.normal, any).normalized, b = Vector3.Cross(a, r.normal);
                for (int i = 0; i < RingPoints; i++) { float t = i * Mathf.PI * 2f / RingPoints; r.line.SetPosition(i, r.at + (a * Mathf.Cos(t) + b * Mathf.Sin(t)) * size); }
                r.line.widthMultiplier = r.size * 0.16f * (1f - k * 0.85f);
                Color c = r.colour; c.a = _s.ring * (1f - r.age);
                r.line.startColor = r.line.endColor = c;
            }
        }

        /// <summary>A ring for somebody else's moment (MoveJuice).</summary>
        internal void Ringed(Vector3 at, Vector3 normal, float size, float seconds, Color colour) { if (isActiveAndEnabled && _s != null && _s.on) Burst(at, normal, size, seconds, colour); }

        private void Burst(Vector3 at, Vector3 normal, float size, float seconds, Color colour)
        {
            if (_s.ring <= 0f) return;
            Make();
            Ring best = _rings[0];
            foreach (Ring r in _rings) { if (!r.runs) { best = r; break; } if (r.age > best.age) best = r; }
            best.at = at; best.normal = normal.sqrMagnitude > 1e-4f ? normal.normalized : Vector3.up; best.size = size; best.seconds = seconds; best.age = 0f; best.colour = colour; best.runs = true;
            best.line.enabled = true;
        }

        /// <summary>Scraps of paper: thrown about, they flutter down.</summary>
        private void Bits(int count, Vector3 at, Vector3 speed, float s)
        {
            if (count <= 0 || _s.bitMaterial == null) return;
            Make();
            _bits.transform.position = at + Vector3.up * (0.3f * s);
            _bits.transform.localScale = Vector3.one * s;
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = true };
            for (int i = 0; i < count; i++) { p.velocity = speed * 0.45f + (Random.insideUnitSphere * 4.5f + Vector3.up * 2.4f) * s; p.rotation3D = Random.insideUnitSphere * 360f; p.angularVelocity3D = Random.insideUnitSphere * 540f; _bits.Emit(p, 1); }
        }

        // ---------- the screen's edge ----------

        private void Streaks(float edge, float dt)
        {
            bool mine = _charge != null && _charge.HasHud;
            _streak = Mathf.MoveTowards(_streak, mine ? edge * _s.streaks : 0f, dt * 2.4f);
            if (_streak <= 0.005f) { if (_canvas != null && _canvas.activeSelf) _canvas.SetActive(false); return; }
            if (_canvas == null)
            {
                _canvas = new GameObject("Air streaks (D-0573)", typeof(RectTransform));
                _canvas.transform.SetParent(transform, false);
                PixelKit.MakeCanvas(_canvas, 3);   // under everything on the screen
                _edge = BuildUiKit.Rect("Streaks", _canvas.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
                _edge.raycastTarget = false;
            }
            _canvas.SetActive(true);
            _edge.texture = AirborneHud.Streaks()[(int)(Time.unscaledTime * 16f) % 3];
            _edge.color = new Color(1f, 1f, 1f, _streak);
        }

        // ---------- made the first time ----------

        private void Make()
        {
            if (_root != null) return;
            _root = new GameObject("Air fx (D-0573)").transform;
            for (int i = 0; i < Ribbons; i++)
            {
                var go = new GameObject("Ribbon"); go.transform.SetParent(_root, false);
                var t = go.AddComponent<TrailRenderer>();
                t.emitting = false; t.sharedMaterial = _s.ribbonMaterial; t.minVertexDistance = 0.02f; t.numCapVertices = 1; t.alignment = LineAlignment.View; t.textureMode = LineTextureMode.Stretch;
                t.widthCurve = new AnimationCurve(new Keyframe(0f, 0.15f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0f));
                t.shadowCastingMode = ShadowCastingMode.Off; t.receiveShadows = false; t.generateLightingData = false;
                _ribbons[i] = new Ribbon { trail = t };
            }
            for (int i = 0; i < Rings; i++)
            {
                var go = new GameObject("Ring"); go.transform.SetParent(_root, false);
                var l = go.AddComponent<LineRenderer>();
                l.useWorldSpace = true; l.loop = true; l.positionCount = RingPoints; l.sharedMaterial = _s.ribbonMaterial; l.alignment = LineAlignment.View; l.textureMode = LineTextureMode.Stretch;
                l.shadowCastingMode = ShadowCastingMode.Off; l.receiveShadows = false; l.enabled = false;
                _rings[i] = new Ring { line = l };
            }
            var bits = new GameObject("Paper scraps"); bits.transform.SetParent(_root, false);
            _bits = bits.AddComponent<ParticleSystem>(); _bits.Stop();
            var main = _bits.main; main.playOnAwake = false; main.loop = false; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.7f); main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.26f); main.startRotation3D = true; main.gravityModifier = 0.32f; main.startColor = new ParticleSystem.MinMaxGradient(Color.white, new Color(0.86f, 0.93f, 1f)); main.maxParticles = 80;
            var rate = _bits.emission; rate.enabled = false;
            var shape = _bits.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.9f;
            var drag = _bits.limitVelocityOverLifetime; drag.enabled = true; drag.limit = 1.6f; drag.dampen = 0.12f;
            var flutter = _bits.noise; flutter.enabled = true; flutter.strength = 0.9f; flutter.frequency = 0.8f;
            var turn = _bits.rotationOverLifetime; turn.enabled = true; turn.separateAxes = true; turn.x = new ParticleSystem.MinMaxCurve(-6f, 6f); turn.y = new ParticleSystem.MinMaxCurve(-6f, 6f); turn.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            var fade = _bits.sizeOverLifetime; fade.enabled = true; fade.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.2f), new Keyframe(0.12f, 1f), new Keyframe(0.75f, 1f), new Keyframe(1f, 0f)));
            var look = _bits.GetComponent<ParticleSystemRenderer>(); look.sharedMaterial = _s.bitMaterial; look.renderMode = ParticleSystemRenderMode.Billboard; look.alignment = ParticleSystemRenderSpace.Local; look.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
