using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftJam
{
    /// <summary>
    /// How a grind is seen, heard and felt, never how it goes (RailGrinder does that, and tells this one when it lands, jumps and leaves). A stream of sparks
    /// off the feet, more of them with speed, in a bend and on the brake; a hot streak left along the rail; the scrape of metal, and a ring over it that comes
    /// in with speed; the view wider with speed; a kick, a rattle and a squash as the feet come down. Numbers: Resources/Grind. OFF SWITCH: juice there.
    /// </summary>
    [DefaultExecutionOrder(11)]   // the motor has moved the body: the sparks are where the feet are now
    [DisallowMultipleComponent]
    public sealed class GrindJuice : MonoBehaviour
    {
        private GrindSettings _s; private PlayerMotor _motor; private RailGrinder _rail; private GlideJuice _body; private ParticleSystem _stream; private TrailRenderer _glow; private AudioSource _scrape, _ring; private float _share, _strain;

        /// <summary>Degrees the view is wider by now.</summary>
        public float ViewWiden { get; private set; }
        /// <summary>The body finding its balance: degrees to add to its lean.</summary>
        public float Sway { get; private set; }

        private bool On => _s != null && _s.juice;
        private void Awake() { _s = GrindSettings.Load(); _motor = GetComponent<PlayerMotor>(); _rail = GetComponent<RailGrinder>(); TryGetComponent(out _body); }
        private void OnDisable() { ViewWiden = Sway = _share = 0f; Quiet(_scrape); Quiet(_ring); Stream(false, Vector3.forward, 1f); if (_glow != null) _glow.emitting = false; }
        private void OnDestroy() { if (_stream != null) Destroy(_stream.gameObject); if (_glow != null) Destroy(_glow.gameObject); }
        private static void Quiet(AudioSource a) { if (a != null) a.Stop(); }

        // ---------- told by the rider ----------

        /// <summary>The feet are on it: <paramref name="hard"/> 0..1, from how fast they came down.</summary>
        internal void Lands(Transform rider, float hard)
        {
            if (!On) return; float k = Mathf.Lerp(0.5f, 1f, hard); Kick(_s.landKick * k, _s.landShake * k, _s.landRumble * k); if (_body != null) _body.Plop(rider, _s.landSquash * k, 0f);
            if (_glow != null) _glow.Clear();
        }

        internal void Jumps() { if (On) Kick(_s.jumpKick, 0f, _s.landRumble * 0.6f); }

        private void Kick(float degrees, float shake, float rumble)
        {
            ShoulderCamera view = PlayerSlot.RigFor(this); if (view != null) { view.PunchFov(degrees, 0.35f); view.Shake(shake, 0.18f); }
            LightRumble.Kick(rumble, 0.12f);
        }

        // ---------- every frame ----------

        private void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || _s == null) return; bool on = On && _rail != null && _rail.Riding; float s = Mathf.Max(1e-4f, _motor.Scale);
            float share = on ? Mathf.InverseLerp(_s.braked, _s.sprint, _rail.Speed / s) : 0f; _share = Mathf.MoveTowards(_share, share, dt * 5f); _strain = Mathf.MoveTowards(_strain, on ? _rail.Strain : 0f, dt * 6f);
            ViewWiden = Mathf.Lerp(ViewWiden, on ? _s.speedView * share * share : 0f, 1f - Mathf.Exp(-4f * dt)); if (!on && ViewWiden < 0.01f) ViewWiden = 0f;
            Sway = on ? _s.sway * (Mathf.PerlinNoise(Time.time * 1.9f, 0.71f) * 2f - 1f) : 0f;
            Vector3 way = on ? _rail.Way : Vector3.forward; Stream(on, way, s); Glow(on, s); Sounds(on, dt);
            if (on && _s.rideRumble > 0f) LightRumble.Want(_s.rideRumble * 0.4f * _share, _s.rideRumble * Mathf.Max(_share, _strain));
        }

        private void Stream(bool on, Vector3 way, float s)
        {
            if (_stream == null)
            {
                if (!on || _s.stream == null) return; _stream = Instantiate(_s.stream); _stream.name = "Grind sparks"; ParticleSystem.ShapeModule shape = _stream.shape; shape.rotation = Vector3.zero; shape.angle = _s.sparkWide; ParticleSystem.MainModule one = _stream.main; one.startSizeMultiplier *= _s.sparkBig; one.startSpeedMultiplier *= _s.sparkQuick; one.maxParticles = 400;
                foreach (ParticleSystem part in _stream.GetComponentsInChildren<ParticleSystem>(true)) { part.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear); ParticleSystem.MainModule m = part.main; m.loop = true; m.playOnAwake = false; m.stopAction = ParticleSystemStopAction.None; m.scalingMode = ParticleSystemScalingMode.Hierarchy; m.simulationSpace = part == _stream ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local; }
            }
            if (!on) { if (_stream.isEmitting) _stream.Stop(true, ParticleSystemStopBehavior.StopEmitting); return; }
            Transform t = _stream.transform; t.SetPositionAndRotation(transform.position, Quaternion.LookRotation(-way + Vector3.up * _s.streamUp, Vector3.up)); t.localScale = Vector3.one * (_s.streamSize * s);
            ParticleSystem.EmissionModule e = _stream.emission; e.rateOverTime = Mathf.Lerp(_s.streamSlow, _s.streamFast, Mathf.Clamp01(Mathf.Max(_share, _strain))); if (!_stream.isEmitting) _stream.Play(true);
        }

        private void Glow(bool on, float s)
        {
            if (_glow == null)
            {
                if (!on || _s.glowLook == null || _s.glowWide <= 0f) return; _glow = new GameObject("Grind glow").AddComponent<TrailRenderer>(); _glow.transform.position = transform.position; _glow.sharedMaterial = _s.glowLook; _glow.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.15f));
                _glow.alignment = LineAlignment.View; _glow.textureMode = LineTextureMode.Stretch; _glow.shadowCastingMode = ShadowCastingMode.Off; _glow.receiveShadows = false; _glow.autodestruct = false; _glow.emitting = false;
            }
            if (on && !_glow.emitting) { _glow.transform.position = transform.position; _glow.Clear(); } _glow.emitting = on; if (!on) return;
            _glow.transform.position = transform.position; _glow.time = _s.glowSeconds; _glow.widthMultiplier = _s.glowWide * s; _glow.minVertexDistance = 0.3f * s;
            Color c = _s.glowColour; c.a *= Mathf.Lerp(0.35f, 1f, Mathf.Max(_share, _strain)); _glow.startColor = c; c.a = 0f; _glow.endColor = c;
        }

        private void Sounds(bool on, float dt)
        {
            float work = Mathf.Clamp01(_share + 0.35f * _strain); Loop(ref _scrape, _s.rolls, on, on ? _s.rollsLoud * Mathf.Lerp(0.45f, 1f, work) : 0f, 0.82f + 0.36f * _share - 0.1f * _strain, dt);
            Loop(ref _ring, _s.rings, on, on ? _s.ringsLoud * _share * _share : 0f, 0.9f + 0.25f * _share, dt);
        }

        private void Loop(ref AudioSource a, AudioClip clip, bool on, float loud, float pitch, float dt)
        {
            if (clip == null) return; if (a == null) { if (!on) return; a = gameObject.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 0f; a.clip = clip; a.loop = true; a.volume = 0f; }
            a.volume = Mathf.MoveTowards(a.volume, loud, dt * (loud > a.volume ? 6f : 9f)); if (on) a.pitch = pitch;   // in at once, gone at once: the quiet after the jump is half of it
            if (a.volume > 0.003f) { if (!a.isPlaying) { a.time = Random.value * clip.length * 0.9f; a.Play(); } } else if (a.isPlaying && !on) a.Stop();
        }
    }
}
