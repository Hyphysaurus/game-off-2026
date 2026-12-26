using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// What the grappling hook looks and sounds like (D-0572), after his Goblin Adventure's HookshotFeel: the brass gun in both hands
    /// (aimed as it fires, overhead while the toy hangs from it, its crank turning as the winch reels), the grapple on its twisted rope
    /// that sags in flight, snaps tight with a bright kink and holds straight, sparks and a clank where it bites, the winch, the wind, the
    /// thud on arrival. It moves nothing: Grapple says what happened. Added by it. Numbers, models and clips: Resources/Grapple.
    /// </summary>
    [DefaultExecutionOrder(110)]   // after the animator, the body's lean and the hands
    [DisallowMultipleComponent]
    public sealed class GrappleLook : MonoBehaviour, ICarryHands
    {
        private const int Points = 20;
        private const float HandsFade = 0.1f;

        private Grapple _hook; private GrappleSettings _s; private PlayerBody _body; private CarryPose _pose;
        private Transform _gun, _muzzle, _grip, _fore, _crank, _loaded, _head, _ropeEnd;
        private LineRenderer _rope; private MaterialPropertyBlock _tint;
        private ParticleSystem _sparks;
        private AudioSource _one, _winch, _wind;
        private FingerCurl _fistR, _fistL; private Animator _fisted;
        private float _weight, _over, _snapAt = -9f, _gripApart = 0.2f, _nextCreak;
        private readonly Dictionary<AudioClip[], int> _last = new Dictionary<AudioClip[], int>();
        private ShoulderCamera _view; private bool _viewAsked;
        private AnticsSettings _a; private TakeOut _takes; private float _whippedAt = -9f;   // out of the backpack and back into it (D-0590)

        private void Awake() { _hook = GetComponent<Grapple>(); _s = GrappleSettings.Load(); _a = AnticsSettings.Load(); _body = GetComponent<PlayerBody>(); }
        private void OnEnable() { if (_hook != null) _hook.Happened += OnHappened; }
        private void OnDisable() { if (_hook != null) _hook.Happened -= OnHappened; Show(false); _weight = 0f; if (_winch != null) _winch.Stop(); if (_wind != null) _wind.Stop(); }
        private void OnDestroy() { if (_pose != null) _pose.Remove(this); if (_rope != null) Destroy(_rope.gameObject); if (_head != null) Destroy(_head.gameObject); if (_sparks != null) Destroy(_sparks.gameObject); }

        // ---------- what happened ----------

        private void OnHappened(Grapple.Moment what, Vector3 at, Vector3 normal)
        {
            if (_s == null) return;
            Build();
            switch (what)
            {
                case Grapple.Moment.Fired:
                    if (_takes == null) TryGetComponent(out _takes);
                    if (!_gun.gameObject.activeSelf || (_takes != null && _takes.Leaves(_gun))) { _whippedAt = Time.time; if (_takes != null) _takes.Forget(_gun); }
                    Pose(); Show(true); _over = 0f;
                    One(_s.fireCrack, _s.fireVolume, 0.06f); Any(_s.fireWhoosh, _s.whooshVolume, 0.08f); Shake(_s.shakeFire, 0.12f);
                    break;
                case Grapple.Moment.Bit:
                case Grapple.Moment.Chained:
                    Any(_s.bite, _s.biteVolume, 0.07f); Sparks(at, normal, 16); Shake(_s.shakeBite, 0.16f); break;
                case Grapple.Moment.Taut: _snapAt = Time.time; One(_s.twang, _s.twangVolume, 0.08f); break;
                case Grapple.Moment.Missed: Any(_s.miss, _s.missVolume, 0.1f); Sparks(at, normal, 5); break;
                case Grapple.Moment.Home: One(_s.clack, _s.clackVolume, 0.05f); break;
                case Grapple.Moment.Up: Any(_s.thud, _s.thudVolume, 0.08f); Shake(_s.shakeThud, 0.14f); break;
                case Grapple.Moment.Vaulted: One(_s.vault, _s.whooshVolume, 0.05f); break;
                case Grapple.Moment.LetGo:
                case Grapple.Moment.Flung: Any(_s.swingWhoosh, _s.whooshVolume, 0.08f); break;
            }
        }

        private void Pose()
        {
            Animator body = _body != null && _body.Animator != null ? _body.Animator : GetComponentInChildren<Animator>();
            if (body == null) return;
            CarryPose pose = CarryPose.On(body);
            if (pose != _pose && _pose != null) _pose.Remove(this);
            _pose = pose;
            if (_pose != null) _pose.Add(this);
            if (body != _fisted && body.isHuman) { _fisted = body; _fistR = new FingerCurl(body, right: true); _fistL = new FingerCurl(body, right: false); }
        }

        private void Shake(float amount, float seconds)
        {
            if (!_viewAsked) { _viewAsked = true; Transform v = GetComponent<PlayerMotor>().View; if (v != null) _view = v.GetComponentInParent<ShoulderCamera>(); if (_view == null) _view = FindFirstObjectByType<ShoulderCamera>(); }
            if (_view != null && _view.isActiveAndEnabled) _view.Shake(amount, seconds);
        }

        // ---------- every frame ----------

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _s == null || _gun == null) return;
            bool held = _hook.Out && _hook.Now != Grapple.State.Back;
            _weight = Mathf.MoveTowards(_weight, held && _hook.Now != Grapple.State.Over ? 1f : 0f, dt / HandsFade);
            _over = Mathf.MoveTowards(_over, _hook.Riding ? 1f : 0f, dt / 0.12f);
            float speed = _hook.Riding ? _hook.Velocity.magnitude / _hook.Scale : 0f;
            Loop(_winch, _hook.Reeling && _hook.Out ? _s.winchVolume : 0f, Mathf.Lerp(0.85f, 1.35f, speed / _s.pullSpeed), dt);
            Loop(_wind, _s.windVolume * Mathf.Clamp01((speed - 9f) / 24f), Mathf.Lerp(0.9f, 1.25f, speed / _s.pullSpeed), dt);
            if (_hook.Now == Grapple.State.Swinging && Time.time > _nextCreak) { _nextCreak = Time.time + Random.Range(1.1f, 2f); Any(_s.creak, _s.creakVolume, 0.1f); }
            if (_crank != null && _hook.Reeling) _crank.localRotation *= Quaternion.AngleAxis(_s.crankSpin * dt, Vector3.right);
        }

        private static void Loop(AudioSource a, float want, float pitch, float dt)
        {
            if (a == null || a.clip == null) return;
            a.volume = Mathf.MoveTowards(a.volume, want, dt * 3f); a.pitch = pitch;
            if (a.volume > 0f && !a.isPlaying) a.Play(); else if (a.volume <= 0f && a.isPlaying) a.Stop();
        }

        private void LateUpdate()
        {
            if (_gun == null) return;
            if (!_hook.Out) { PutBack(); return; }
            GunAt(out Vector3 at, out Quaternion turn);
            float size = Whip(ref at, ref turn) * _s.deviceSize;
            _gun.SetPositionAndRotation(at - turn * (Mid * (size * _hook.Scale)), turn);
            _gun.localScale = Vector3.one * size;
            Vector3 from = _muzzle != null ? _muzzle.position : at, tip = _hook.Tip;
            _head.position = tip;
            if ((tip - from).sqrMagnitude > 1e-4f) _head.rotation = Quaternion.LookRotation(tip - from);
            _head.localScale = Vector3.one * (_s.hookSize * _hook.Scale);
            if (_ropeEnd != null && _hook.Riding) _head.position += (tip - _ropeEnd.position) * 0.35f;   // its claws in, its ring out
            Rope(from, _ropeEnd != null ? _ropeEnd.position : tip);
            if (_fistR != null && _weight > 0f) { _fistR.Close(_weight, 70f, 70f, 35f); _fistL.Close(_weight, 70f, 70f, 35f); }
        }

        /// <summary>Just fired, the gun flies out of the backpack over the shoulder into the hands, turning over and growing (D-0590). Its size now.</summary>
        private float Whip(ref Vector3 at, ref Quaternion turn)
        {
            float k = _a.whip > 0f ? Mathf.Clamp01((Time.time - _whippedAt) / _a.whip) : 1f;
            if (k >= 1f) return 1f;
            float e = 1f - (1f - k) * (1f - k);
            Vector3 pack = transform.TransformPoint(_a.backpack), over = transform.TransformPoint(_a.backpack + new Vector3(0.14f, 0.85f, 0.2f));
            at = Vector3.Lerp(Vector3.Lerp(pack, over, e), Vector3.Lerp(over, at, e), e);
            turn *= Quaternion.AngleAxis((1f - e) * -230f, Vector3.right);
            return Mathf.Lerp(0.25f, 1f, e) * (1f + 0.35f * Mathf.Sin(e * Mathf.PI));
        }

        /// <summary>The hook is home: the right hand takes the gun back into the backpack (TakeOut); without it, it is just gone.</summary>
        private void PutBack()
        {
            if (!_gun.gameObject.activeSelf || (_takes != null && _takes.Leaves(_gun))) return;
            _head.gameObject.SetActive(false); _rope.enabled = false;
            if (_takes == null) TryGetComponent(out _takes);
            if (_takes == null || !_takes.HookAway(_gun)) Show(false);
        }

        private Vector3 Mid;   // between the two grips, in the gun's own space

        /// <summary>Where the middle of the hands is and how the gun is turned: aimed from the chest, then overhead along the line.</summary>
        private void GunAt(out Vector3 at, out Quaternion turn)
        {
            Vector3 hang = _hook.HandPoint, aim = transform.TransformPoint(new Vector3(0.06f, 1.28f, 0.42f));
            at = Vector3.Lerp(aim, hang, _over);
            Vector3 way = _hook.Tip - at;
            if (way.sqrMagnitude < 1e-4f) way = transform.forward;
            way.Normalize();
            Vector3 top = Vector3.Slerp(Vector3.up, -transform.forward, Mathf.Clamp01(way.y * 1.4f));
            turn = Quaternion.LookRotation(way, Vector3.ProjectOnPlane(top, way).sqrMagnitude > 1e-4f ? top : transform.right);
        }

        /// <summary>The rope: it sags and whips in flight, runs straight under load, and as it goes tight a bright kink runs down it.</summary>
        private void Rope(Vector3 from, Vector3 to)
        {
            float s = _hook.Scale, slack = _hook.Now == Grapple.State.Flying ? _s.ropeSlack * Mathf.Clamp01(1.2f - Vector3.Distance(from, to) / (_s.reach * s)) : _hook.Now == Grapple.State.Back || _hook.Now == Grapple.State.Over ? _s.ropeSlack * 0.8f : _hook.Now == Grapple.State.Latched ? _s.ropeSlack * 0.35f : 0f;
            float snap = Mathf.Clamp01((Time.time - _snapAt) / Mathf.Max(0.01f, _s.snapSeconds));
            bool snaps = snap < 1f && _hook.Riding;
            float flash = snaps ? Mathf.Lerp(_s.snapFlash, 1f, snap * snap) : 1f;
            _tint ??= new MaterialPropertyBlock();
            _tint.SetColor(BaseColor, new Color(_s.ropeColour.r * flash, _s.ropeColour.g * flash, _s.ropeColour.b * flash, 1f));
            _rope.SetPropertyBlock(_tint);
            _rope.startWidth = _s.ropeWidth.x * s; _rope.endWidth = _s.ropeWidth.y * s;
            Vector3 span = to - from, side = Vector3.Cross(span, Vector3.up);
            side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.right;
            Vector3 kick = Vector3.Cross(side, span).normalized;
            float wave = Time.time * 18f, front = 1f - snap;
            for (int i = 0; i < Points; i++)
            {
                float k = i / (Points - 1f), bow = Mathf.Sin(k * Mathf.PI);
                Vector3 off = (Vector3.down * 0.8f + side * (Mathf.Sin(wave + k * 9f) * 0.45f)) * (bow * slack * s);
                if (snaps) { float d = (k - front) / 0.12f; off += kick * (_s.snapKink * s * (1f - snap) * Mathf.Exp(-d * d) * bow); }
                _rope.SetPosition(i, Vector3.Lerp(from, to, k) + off);
            }
        }
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        // ---------- the hands (CarryPose) ----------

        public float CarryWeight => _weight;

        public bool CarryGoals(out HandGoal right, out HandGoal left)
        {
            right = left = default;
            if (_weight <= 0f || _hook == null) return false;
            GunAt(out Vector3 at, out Quaternion turn);
            // the right hand on the grip behind, the left ahead of it under the barrel
            RopeRider.HandMarks(at, turn * Vector3.forward, transform.right, transform.forward, -_gripApart * 0.5f * _hook.Scale, 0.04f * _hook.Scale, out right, out left);
            return true;
        }

        // ---------- made the first time it is fired ----------

        private void Build()
        {
            if (_gun != null || _s == null) return;
            _gun = Model(_s.device, "Grappling hook gun", transform);
            _head = Model(_s.hook, "Grappling hook head", null);
            foreach (Transform t in _gun.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Muzzle") _muzzle = t; else if (t.name == "Grip") _grip = t; else if (t.name == "Foregrip") _fore = t;
                else if (t.name == "Crank") _crank = t; else if (t.name.EndsWith("LoadedGrapple")) _loaded = t;
            }
            foreach (Transform t in _head.GetComponentsInChildren<Transform>(true)) if (t.name == "RopeEnd") _ropeEnd = t;
            if (_loaded != null) _loaded.gameObject.SetActive(false);   // it is only out while the hook is
            if (_grip != null && _fore != null)
            {
                Vector3 a = _gun.InverseTransformPoint(_grip.position), b = _gun.InverseTransformPoint(_fore.position);
                Mid = (a + b) * 0.5f; _gripApart = Vector3.Distance(a, b) * _s.deviceSize;
            }
            var line = new GameObject("Grappling hook rope");
            _rope = line.AddComponent<LineRenderer>();
            _rope.useWorldSpace = true; _rope.positionCount = Points; _rope.numCapVertices = 2; _rope.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _rope.textureMode = LineTextureMode.Tile; _rope.textureScale = new Vector2(_s.ropeTwists, 1f);
            if (_s.ropeMaterial != null) _rope.sharedMaterial = _s.ropeMaterial;
            var noise = new GameObject("Grappling hook sound"); noise.transform.SetParent(transform, false);
            _one = noise.AddComponent<AudioSource>(); _one.playOnAwake = false; _one.spatialBlend = 0f;
            _winch = noise.AddComponent<AudioSource>(); _winch.playOnAwake = false; _winch.loop = true; _winch.spatialBlend = 0f; _winch.volume = 0f; _winch.clip = _s.winch;
            _wind = noise.AddComponent<AudioSource>(); _wind.playOnAwake = false; _wind.loop = true; _wind.spatialBlend = 0f; _wind.volume = 0f; _wind.clip = _s.wind;
        }

        private Transform Model(GameObject prefab, string name, Transform under)
        {
            var root = new GameObject(name).transform;
            root.SetParent(under, false);
            if (prefab == null) return root;
            GameObject m = Instantiate(prefab, root, false);
            m.transform.localRotation = Quaternion.Euler(_s.modelEuler) * m.transform.localRotation;
            foreach (Collider c in m.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
            return root;
        }

        private void Show(bool on)
        {
            if (_gun == null) return;
            _gun.gameObject.SetActive(on);
            if (_head != null) _head.gameObject.SetActive(on);
            if (_rope != null) _rope.enabled = on;
        }

        private void Sparks(Vector3 at, Vector3 normal, int count)
        {
            if (_s.sparkMaterial == null) return;
            float s = _hook.Scale;
            if (_sparks == null)
            {
                _sparks = new GameObject("Grappling hook sparks").AddComponent<ParticleSystem>();
                _sparks.Stop();
                var main = _sparks.main; main.playOnAwake = false; main.loop = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.34f); main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 15f); main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.93f, 0.6f), new Color(1f, 0.62f, 0.2f)); main.gravityModifier = 1.6f;
                var rate = _sparks.emission; rate.enabled = false;
                var shape = _sparks.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 52f; shape.radius = 0.05f;
                var look = _sparks.GetComponent<ParticleSystemRenderer>(); look.sharedMaterial = _s.sparkMaterial; look.renderMode = ParticleSystemRenderMode.Stretch; look.velocityScale = 0.045f; look.lengthScale = 1.4f;
            }
            Transform t = _sparks.transform;
            t.SetPositionAndRotation(at, Quaternion.LookRotation(normal.sqrMagnitude > 0.01f ? normal : Vector3.up));
            t.localScale = Vector3.one * s;
            _sparks.Emit(count);
        }

        private void One(AudioClip clip, float volume, float spread)
        {
            if (clip == null || volume <= 0f || _one == null) return;
            _one.pitch = 1f + Random.Range(-spread, spread);
            _one.PlayOneShot(clip, volume);
        }

        private void Any(AudioClip[] of, float volume, float spread)
        {
            if (of == null || of.Length == 0) return;
            _last.TryGetValue(of, out int was);
            int i = of.Length == 1 ? 0 : (was + Random.Range(1, of.Length)) % of.Length;
            _last[of] = i;
            One(of[i], volume, spread);
        }
    }
}
