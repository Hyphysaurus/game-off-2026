using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ShiftJam
{
    /// <summary>
    /// D-0596: the toy had no feet to hear. Every time a foot comes down in the run (read off the animation's own cycle, so step and leg
    /// agree at any speed, in first person too) the ground under it answers: wood, carpet, tiles, metal, grass, earth or sand, found by the
    /// name of what is underfoot. Running kicks up a little of it, a jump and a landing more, and a landing squashes the body a little
    /// (GlideJuice's squash). It listens and shows; it changes nothing. Added by the Shifter; this PC's player only. Resources/Steps.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerSteps : MonoBehaviour
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[12];
        private static readonly int Crouch = Animator.StringToHash("Crouch");

        private StepSettings _s; private PlayerMotor _motor; private PlayerBody _body; private PlayerAnimation _moves; private PlayerStance _stance; private Swimmer _swims; private Respawn _respawn; private Glider _glider; private GlideJuice _juice;
        private readonly AudioSource[] _feet = new AudioSource[2]; private int _foot; private ParticleSystem _dust; private float _was = -1f, _quiet, _wide = 1f;
        private readonly Dictionary<Collider, StepSettings.Ground> _known = new Dictionary<Collider, StepSettings.Ground>();
        private readonly Dictionary<TerrainData, StepSettings.Ground[]> _layers = new Dictionary<TerrainData, StepSettings.Ground[]>();
        private readonly Dictionary<StepSettings.Ground, int> _last = new Dictionary<StepSettings.Ground, int>();

        /// <summary>What was heard last: the ground's name and what the feet did (for checks).</summary>
        public string Heard { get; private set; } = "";
        /// <summary>What that ground was, by name (for checks).</summary>
        public string On { get; private set; } = "";
        public int Steps { get; private set; }

        private void Start()
        {
            _s = StepSettings.Load(); _motor = GetComponent<PlayerMotor>();
            if (_s == null || _motor == null || GetComponent<PlayerInput>() == null || (TryGetComponent(out WeaponHolder holder) && holder.IsPuppet)) { enabled = false; return; }
            TryGetComponent(out _body); TryGetComponent(out _moves); TryGetComponent(out _stance); TryGetComponent(out _swims); TryGetComponent(out _respawn); TryGetComponent(out _glider); TryGetComponent(out _juice);
            for (int i = 0; i < 2; i++) { var a = new GameObject("Foot").AddComponent<AudioSource>(); a.transform.SetParent(transform, false); a.playOnAwake = false; a.spatialBlend = 0f; a.priority = 170; _feet[i] = a; }
            _motor.Jumped += OnJump; _motor.Landed += OnLand; _motor.Warped += OnWarp; _quiet = Time.time + 1f;
        }

        private void OnDestroy()
        {
            if (_feet[0] == null) return;
            if (_motor != null) { _motor.Jumped -= OnJump; _motor.Landed -= OnLand; _motor.Warped -= OnWarp; }
            if (_dust != null) Destroy(_dust.gameObject);
        }

        private float Scale => Mathf.Max(1e-4f, _motor.Scale);
        private static bool Big(float s) => s > 6f;
        /// <summary>In first person another body walks: that one, while it does.</summary>
        private FirstPersonBody Eyes { get { FirstPersonMode m = FirstPersonMode.Active; return !_motor.enabled && m != null && m.gameObject == gameObject ? m.Body : null; } }

        // ---------- a step ----------

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;
            FirstPersonBody eyes = Eyes; Animator a = _body != null ? _body.Animator : null; float s = Scale;
            bool stands = eyes != null ? eyes.Grounded && !eyes.Riding : _motor.enabled && _motor.Grounded;
            if (!stands || a == null || !a.isActiveAndEnabled || (_moves != null && _moves.Riding) || (_swims != null && _swims.Swimming)) { _was = -1f; return; }
            Vector3 v = eyes != null ? eyes.Velocity : _motor.PlanarVelocity; v.y = 0f; float speed = v.magnitude / s;
            AnimatorStateInfo now = a.GetCurrentAnimatorStateInfo(0); bool low = now.shortNameHash == Crouch;
            if (speed < _s.from || (!low && now.shortNameHash != PlayerAnimation.Locomotion)) { _was = -1f; return; }
            float p = Mathf.Repeat(now.normalizedTime, 1f), was = _was; _was = p;
            if (was < 0f || Mathf.Repeat(p - was, 1f) > 0.45f) return;
            if (Passed(was, p, _s.left)) Step(false, v, speed, low, eyes, a, s); else if (Passed(was, p, _s.right)) Step(true, v, speed, low, eyes, a, s);
        }

        private static bool Passed(float a, float b, float at) { at = Mathf.Repeat(at, 1f); return b >= a ? at > a && at <= b : at > a || at <= b; }

        private void Step(bool right, Vector3 v, float speed, bool low, FirstPersonBody eyes, Animator a, float s)
        {
            Vector3 root = eyes != null ? eyes.transform.position : transform.position; StepSettings.Ground g = Under(root, s, out float y); if (g == null) return;
            float fast = Mathf.InverseLerp(3f, _s.run, speed);
            Sound(g, g.steps, low ? _s.crouched : Mathf.Lerp(_s.slow, 1f, fast), s); Steps++; Heard = g.name + " step";
            if (low || eyes != null || fast < 0.35f || _s.runDust <= 0f || g.kicksUp <= 0f) return;
            Transform foot = a.isHuman ? a.GetBoneTransform(right ? HumanBodyBones.RightFoot : HumanBodyBones.LeftFoot) : null; Vector3 at = foot != null ? foot.position : root; if ((at - root).sqrMagnitude > 4f * s * s) at = root; at.y = y;
            float many = _s.runDust * g.kicksUp * fast; int n = Mathf.FloorToInt(many) + (Random.value < many % 1f ? 1 : 0);
            for (int i = 0; i < n; i++) Puff(g, at + Flat(0.12f * s), -v * Random.Range(0.02f, 0.1f) + Vector3.up * (Random.Range(0.5f, 1.3f) * s) + Flat(1.1f * s), Random.Range(0.35f, 0.85f), s);
        }

        // ---------- a jump, a landing ----------

        private void OnJump()
        {
            if (Time.time < _quiet || _motor.AirTime > 0.25f) return;   // the second jump of the spring shoes is in the air
            float s = Scale; StepSettings.Ground g = Under(transform.position, s, out float y); if (g == null) return;
            Sound(g, g.steps, _s.jump, s); Heard = g.name + " jump"; Vector3 at = transform.position; at.y = y; Ring(g, at, Mathf.RoundToInt(_s.jumpDust * g.kicksUp), 1.6f, 0.7f, s);
        }

        private void OnLand(float speed)
        {
            if (Time.time < _quiet || (_respawn != null && _respawn.Busy) || (_swims != null && _swims.Swimming)) return;
            float s = Scale; StepSettings.Ground g = Under(transform.position, s, out float y); if (g == null) return;
            float hard = Mathf.InverseLerp(_s.softLanding, _s.hardLanding, speed); Vector3 at = transform.position; at.y = y;
            Sound(g, g.lands.Length > 0 ? g.lands : g.steps, Mathf.Lerp(_s.landing, 1f, hard) * (speed < 2f ? 0.4f : 1f), s); Heard = $"{g.name} landing {speed:F0}"; _was = -1f;
            if (hard <= 0f) return;
            Ring(g, at, Mathf.RoundToInt(_s.landDust * g.kicksUp * hard) + 2, Mathf.Lerp(2f, 5f, hard), Mathf.Lerp(_s.landSoft, _s.landHard, hard), s);
            if (_juice != null && _body != null && _body.Animator != null && !Eyes) _juice.Plop(_body.Animator.transform, _s.squash * Mathf.Lerp(0.3f, 1f, hard) * (Big(s) ? _s.lifeSquash : 1f), 0f);
        }

        private void OnWarp(Vector3 at, Quaternion turn) { _quiet = Time.time + 0.3f; _was = -1f; }

        // ---------- the ground ----------

        /// <summary>The ground right under a foot, and how high it lies.</summary>
        private StepSettings.Ground Under(Vector3 feet, float s, out float y)
        {
            y = feet.y; int n = Physics.RaycastNonAlloc(feet + Vector3.up * (0.6f * s), Vector3.down, Hits, 1.5f * s, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), best = -1;
            for (int i = 0; i < n; i++) if ((best < 0 || Hits[i].distance < Hits[best].distance) && !Hits[i].transform.IsChildOf(transform)) best = i;
            if (best < 0) return _s.grounds[_s.grounds.Length - 1];
            RaycastHit h = Hits[best]; y = h.point.y;
            if (h.collider is TerrainCollider) return Layer(h);
            if (_known.TryGetValue(h.collider, out StepSettings.Ground g)) return g;
            Renderer r = h.collider.GetComponent<Renderer>(); if (r == null) r = h.collider.GetComponentInParent<Renderer>();
            Material[] wears = r != null ? r.sharedMaterials : Array.Empty<Material>(); int part = 0; bool parts = wears.Length > 1 && h.collider is MeshCollider && h.triangleIndex >= 0;
            if (parts) { Mesh m = ((MeshCollider)h.collider).sharedMesh; int first = h.triangleIndex * 3; for (int i = 0; i < m.subMeshCount && i < wears.Length; i++) { UnityEngine.Rendering.SubMeshDescriptor d = m.GetSubMesh(i); if (first >= d.indexStart && first < d.indexStart + d.indexCount) part = i; } }
            g = Named((wears.Length > 0 && wears[part] != null ? wears[part].name : "") + " " + h.collider.name);
            if (!parts) { if (_known.Count > 400) _known.Clear(); _known[h.collider] = g; }
            return g;
        }

        private StepSettings.Ground Layer(RaycastHit h)
        {
            Terrain t = h.collider.GetComponent<Terrain>(); if (t == null) return _s.grounds[0]; TerrainData d = t.terrainData;
            if (!_layers.TryGetValue(d, out StepSettings.Ground[] of)) { TerrainLayer[] l = d.terrainLayers; of = new StepSettings.Ground[l.Length]; for (int i = 0; i < l.Length; i++) of[i] = Named(l[i] != null ? l[i].name : ""); _layers[d] = of; }
            Vector3 p = h.point - t.transform.position; int u = Mathf.Clamp((int)(p.x / d.size.x * d.alphamapWidth), 0, d.alphamapWidth - 1), v = Mathf.Clamp((int)(p.z / d.size.z * d.alphamapHeight), 0, d.alphamapHeight - 1);
            float[,,] a = d.GetAlphamaps(u, v, 1, 1); int best = 0; for (int i = 1; i < of.Length; i++) if (a[0, 0, i] > a[0, 0, best]) best = i;
            return of.Length > 0 ? of[best] : _s.grounds[0];
        }

        private StepSettings.Ground Named(string name)
        {
            On = name; foreach (StepSettings.Ground g in _s.grounds) foreach (string w in g.words) if (w.Length > 0 && name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) return g;
            return _s.grounds[_s.grounds.Length - 1];
        }

        // ---------- heard and seen ----------

        private void Sound(StepSettings.Ground g, AudioClip[] of, float loud, float s)
        {
            if (of.Length == 0) return;
            _last.TryGetValue(g, out int was); int i = of.Length == 1 ? 0 : (was + Random.Range(1, of.Length)) % of.Length; _last[g] = i; if (of[i] == null) return;
            AudioSource a = _feet[_foot]; _foot = 1 - _foot; a.pitch = (Big(s) ? _s.lifePitch : _s.toyPitch) * (1f + Random.Range(-_s.spread, _s.spread));
            a.PlayOneShot(of[i], _s.volume * g.volume * loud * (Big(s) ? 1f : _s.toyVolume) * Random.Range(0.85f, 1f));
        }

        private static Vector3 Flat(float r) { Vector2 c = Random.insideUnitCircle * r; return new Vector3(c.x, 0f, c.y); }

        private void Ring(StepSettings.Ground g, Vector3 at, int many, float fast, float size, float s)
        {
            if (many <= 0 || g.kicksUp <= 0f || Eyes != null) return; float turn = Random.value * Mathf.PI * 2f;
            for (int i = 0; i < many; i++) { float a = turn + i * Mathf.PI * 2f / many; var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); Puff(g, at + o * (0.25f * s), (o * fast * Random.Range(0.7f, 1.1f) + Vector3.up * Random.Range(0.3f, 1f)) * s, size * Random.Range(0.7f, 1f), s); }
        }

        private void Puff(StepSettings.Ground g, Vector3 at, Vector3 way, float size, float s)
        {
            if (_dust == null) Make(); if (_dust == null) return; float life = Big(s) ? _s.lifeDust : 1f;
            var e = new ParticleSystem.EmitParams { position = at + Vector3.up * (0.1f * s * life), velocity = way * life, startSize = _s.dustSize * size * s * life * _wide, startLifetime = _s.dustSeconds * Random.Range(0.75f, 1.15f), startColor = g.dust, rotation = Random.value * 360f };
            _dust.Emit(e, 1);
        }

        private void Make()
        {
            if (_s.puff == null) return; var go = new GameObject("Step dust"); go.SetActive(false); _dust = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule m = _dust.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.playOnAwake = false; m.loop = false; m.maxParticles = 160; m.startSpeed = 0f; m.scalingMode = ParticleSystemScalingMode.Shape;
            ParticleSystem.EmissionModule em = _dust.emission; em.enabled = false; ParticleSystem.ShapeModule sh = _dust.shape; sh.enabled = false;
            ParticleSystem.SizeOverLifetimeModule z = _dust.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f, 0f, 5f), new Keyframe(0.22f, 1f, 0f, 0f), new Keyframe(1f, 0f, -1.6f, 0f)));
            ParticleSystem.LimitVelocityOverLifetimeModule d = _dust.limitVelocityOverLifetime; d.enabled = true; d.dampen = 0.14f; d.limit = 0f; ParticleSystem.RotationOverLifetimeModule ro = _dust.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = _s.puff; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; if (_s.puffShape != null) { r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = _s.puffShape; r.alignment = ParticleSystemRenderSpace.World; } else r.renderMode = ParticleSystemRenderMode.Billboard;
            _wide = _s.puffShape != null ? 1f / Mathf.Max(0.01f, _s.puffShape.bounds.size.x) : 1f; go.SetActive(true);
        }
    }
}
