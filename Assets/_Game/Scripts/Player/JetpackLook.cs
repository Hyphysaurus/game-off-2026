using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The jetpack on the toy's back, seen and heard (D-0627): it hangs on the chest bone in the backpack's place. A small flame at each nozzle says that it
    /// is ready; the burst blows them up into jets while both hands hold its sticks; then they are out until the ground has filled it. Hands that hold
    /// something else stay there. Changes nothing of the flight. Added by Jetpack. Resources/Jetpack.
    /// </summary>
    [DefaultExecutionOrder(110)]   // after the Animator, the leans and the hands
    [DisallowMultipleComponent]
    public sealed class JetpackLook : MonoBehaviour
    {
        /// <summary>The pack as it hangs on a body.</summary>
        public sealed class Pack { public Transform at; public Vector3 rests; public MeshRenderer look; public Renderer like; public Renderer[] hidden; public ParticleSystem[] jets, pilots; }

        private JetpackSettings _s; private PlayerMotor _motor; private PlayerBody _body; private PlayerInput _input; private Carrier _carrier; private WeaponHolder _guns; private Grapple _hook; private Shifter _shifter; private Animator _on; private Pack _pack; private AudioSource _ear, _roar;
        private readonly HandsOn _hands = new HandsOn(); private readonly DangleLegs _legs = new DangleLegs(); private float _holds, _hangs, _coughs, _endedAt = -10f; private bool _worn, _burns, _hovers, _ready; private float _flames = 1f;

        private void Awake() { _s = JetpackSettings.Load(); TryGetComponent(out _motor); TryGetComponent(out _body); TryGetComponent(out _input); TryGetComponent(out _carrier); TryGetComponent(out _guns); TryGetComponent(out _shifter); }
        private void OnDestroy() => Off();
        private Animator Body => _body != null && _body.Animator != null ? _body.Animator : GetComponentInChildren<Animator>();
        private float Scale => _motor != null ? Mathf.Max(1e-4f, _motor.Scale) : 1f;

        internal void Wears(bool on, bool quiet = false) { _worn = on; _burns = false; _ready = on; _holds = _hangs = _coughs = 0f; if (_s == null) return; if (!quiet) Say(on ? _s.puts : _s.takes, 1f); if (on) PutOn(); else Off(); }

        internal void Fires(bool last)
        {
            _burns = true; _hovers = false; _ready = !last; Flames(1f); Lit();
            if (_s.dust != null) MiniGameBursts.Play(_s.dust, transform.position + Vector3.up * (0.1f * Scale), _s.dustSize * Scale);
            if (_s.view > 0f && _input != null) { ShoulderCamera rig = PlayerSlot.RigFor(_input); if (rig != null) rig.PunchFov(_s.view, 0.35f); }
            if (_s.burst == null) return; if (_roar == null) _roar = Ear(); _roar.loop = false; _roar.clip = _s.burst; _roar.volume = _s.burstLoud; _roar.pitch = Random.Range(0.96f, 1.06f); _roar.Play();
        }

        /// <summary>The burst is over, it holds him up now: smaller flames and a lower roar.</summary>
        internal void Hovers()
        {
            _hovers = true; Flames(_s.hoverFlames.x); if (_s.burst == null || _roar == null) return; _roar.loop = true; _roar.pitch = 0.8f; _roar.volume = _s.hoverLoud; if (!_roar.isPlaying) _roar.Play();
        }

        /// <summary>How long the hover still lasts: the flames shrink with it, and at the last they go on and off.</summary>
        internal void Runs(float left)
        {
            float k = Mathf.Clamp01(left / Mathf.Max(0.05f, _s.hover)), size = Mathf.Lerp(_s.hoverFlames.y, _s.hoverFlames.x, k); bool gap = left < _s.sputters && Mathf.Repeat(left * 11f, 1f) < 0.45f;
            Flames(gap ? size * 0.25f : size); if (_roar != null) _roar.volume = _s.hoverLoud * (gap ? 0.25f : 1f);
        }

        private void Flames(float share) { _flames = share; if (_pack == null) return; foreach (ParticleSystem j in _pack.jets) if (j != null) j.transform.localScale = Vector3.one * (_s.jetSize * share); }

        internal void Ends() { _burns = _hovers = false; if (_roar != null) _roar.loop = false; _endedAt = Time.time; Lit(); }
        internal void Dry() { _coughs = 1f; Say(_s.dry, Random.Range(0.95f, 1.05f)); }
        internal void Filled() { _ready = true; Lit(); Say(_s.refilled, 1f); }

        private AudioSource Ear() { var e = gameObject.AddComponent<AudioSource>(); e.playOnAwake = false; e.spatialBlend = 0f; return e; }
        private void Say(AudioClip c, float pitch) { if (c == null || !isActiveAndEnabled) return; if (_ear == null) _ear = Ear(); _ear.pitch = pitch; _ear.PlayOneShot(c, _s.smallLoud); }

        /// <summary>The flames as they should be now: jets, the small ones, or none.</summary>
        private void Lit() { if (_pack != null) Light(_pack, _burns, _ready && !_burns); }
        public static void Light(Pack p, bool jets, bool pilots) { foreach (ParticleSystem j in p.jets) Set(j, jets); foreach (ParticleSystem j in p.pilots) Set(j, pilots); }
        private static void Set(ParticleSystem p, bool on) { if (on) { if (!p.isEmitting) p.Play(true); } else p.Stop(true, ParticleSystemStopBehavior.StopEmitting); }

        // ---------- on the back ----------

        private void PutOn() { Off(); _on = Body; _pack = Fit(_s, _on); Lit(); }

        private void Off() { if (_pack != null) { foreach (Renderer r in _pack.hidden) if (r != null) r.enabled = true; if (_pack.at != null) Destroy(_pack.at.gameObject); } _pack = null; _on = null; }

        /// <summary>The model on this body's chest bone, turned as the body stands, and the backpack put away. The whole of it follows one bone, so it is a plain mesh.</summary>
        public static Pack Fit(JetpackSettings s, Animator body)
        {
            SkinnedMeshRenderer model = s.model != null ? s.model.GetComponentInChildren<SkinnedMeshRenderer>(true) : null; if (model == null || body == null || !body.isHuman) return null;
            Transform chest = body.GetBoneTransform(HumanBodyBones.Chest); if (chest == null) chest = body.GetBoneTransform(HumanBodyBones.Spine); if (chest == null || !RestPose.Turn(body, chest, out Quaternion rest)) return null;
            Quaternion turn = Quaternion.Inverse(rest); float bone = Mathf.Max(1e-4f, chest.lossyScale.x / Mathf.Max(1e-4f, body.transform.lossyScale.x));
            var o = new GameObject("Jetpack on", typeof(MeshFilter), typeof(MeshRenderer)) { layer = body.gameObject.layer }; o.transform.SetParent(chest, false); var p = new Pack { at = o.transform, look = o.GetComponent<MeshRenderer>(), rests = turn * s.place / bone };
            p.at.localRotation = turn; p.at.localPosition = p.rests; p.at.localScale = Vector3.one * (s.size / bone); o.GetComponent<MeshFilter>().sharedMesh = model.sharedMesh; p.look.sharedMaterials = model.sharedMaterials;
            Renderer[] all = body.GetComponentsInChildren<Renderer>(true); p.like = System.Array.Find(all, r => r is SkinnedMeshRenderer && r.enabled && !r.name.Contains("Backpack")); p.hidden = System.Array.FindAll(all, r => r is SkinnedMeshRenderer && r.enabled && r.name.Contains("Backpack")); foreach (Renderer r in p.hidden) r.enabled = false;
            p.jets = Two(s.jet, s.jetSize); p.pilots = Two(s.pilot, s.pilotSize); return p;
            ParticleSystem[] Two(ParticleSystem from, float size)
            {
                if (from == null) return new ParticleSystem[0]; var two = new ParticleSystem[2];
                for (int i = 0; i < 2; i++)
                {
                    ParticleSystem f = two[i] = Instantiate(from, p.at); f.transform.localPosition = new Vector3(i == 0 ? s.nozzle.x : -s.nozzle.x, s.nozzle.y, s.nozzle.z); f.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.back); f.transform.localScale = Vector3.one * size;
                    foreach (Transform t in f.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = o.layer; f.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
                return two;
            }
        }

        /// <summary>The hands on the sticks, as far as <paramref name="weight"/>.</summary>
        public static void Hold(JetpackSettings s, Pack p, HandsOn hands, Animator body, float weight)
            => hands.Put(body, p.at.TransformPoint(s.stickRight), p.at.TransformPoint(s.stickLeft), p.at.forward, p.at.up, s.stickThick * p.at.lossyScale.x, s.fingers, weight);

        /// <summary>The legs hang under it and trail behind the flight.</summary>
        public static void Hang(JetpackSettings s, DangleLegs legs, Animator body, Vector3 velocity, float weight, float dt)
        {
            var look = new DangleLegs.Look { trail = s.legsTrail, swing = s.legsSwing, settle = s.legsSettle, toes = s.toes }; legs.Put(body, -body.transform.up, body.transform.forward, velocity, s.legs * (1f + s.legsApart), s.legs * (1f - s.legsApart), look, weight, dt);
        }

        private bool HandsFree { get { if (_hook == null) TryGetComponent(out _hook); return !(_guns != null && _guns.Armed) && !(_carrier != null && _carrier.Held != null) && !(_hook != null && _hook.Out); } }

        private void LateUpdate()
        {
            if (!_worn || _s == null) return; if (_shifter != null && _shifter.Size != ShiftSize.Toy) { if (_pack != null) Off(); return; }   // a toy's jetpack
            if (_pack == null || _pack.at == null || _on != Body) { PutOn(); if (_pack == null) return; }
            float dt = Time.deltaTime; if (_pack.like != null && _pack.look.forceRenderingOff != _pack.like.forceRenderingOff) Shown(!_pack.like.forceRenderingOff);   // first person hides the body
            _coughs = Mathf.MoveTowards(_coughs, 0f, dt / 0.3f); float shakes = _burns ? _s.shakes * _flames : _coughs * _s.shakes; _pack.at.localPosition = _pack.rests + (shakes > 0f ? _pack.at.localRotation * (new Vector3(Mathf.Sin(Time.time * 91f), Mathf.Sin(Time.time * 113f), 0f) * shakes) : Vector3.zero);
            bool rides = _burns || Time.time - _endedAt < _s.holdsOn && !_motor.Grounded && !_motor.Pull.HasValue && !_motor.HoldAt.HasValue, holds = rides && HandsFree;
            float hung = _hangs; _hangs = Mathf.MoveTowards(_hangs, rides ? 1f : 0f, dt / (rides ? 0.12f : 0.25f)); if (_hangs > 0f) { if (hung <= 0f) _legs.Begin(); Hang(_s, _legs, _on, _motor.Velocity, Mathf.SmoothStep(0f, 1f, _hangs), dt); }
            _holds = Mathf.MoveTowards(_holds, holds ? 1f : 0f, dt / (holds ? 0.08f : 0.22f)); if (_holds > 0f) Hold(_s, _pack, _hands, _on, Mathf.SmoothStep(0f, 1f, _holds));
            if (_roar != null && _roar.isPlaying && !_burns) _roar.volume = Mathf.MoveTowards(_roar.volume, 0f, dt * _s.burstLoud / 0.35f);
        }

        private void Shown(bool on) { foreach (Renderer r in _pack.at.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = !on; }
    }
}
