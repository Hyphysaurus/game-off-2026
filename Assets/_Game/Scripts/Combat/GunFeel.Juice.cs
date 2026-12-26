using System.Collections.Generic;
using MoreMountains.Feedbacks;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0607, his "add some VFX and SFX feel and juice to shooting": what a shot leaves behind. A spent foam cap hops out of the gun, a hot
    /// barrel smokes once you let go, the last rounds of a magazine sound thinner and click, a miss sounds like what it hit, the crosshair
    /// opens as you fire (WeaponHud draws Bloom) and shuts on a hit, and a knock-down holds the picture for a blink.
    /// Numbers: Resources/GunFeel.
    /// </summary>
    public sealed partial class GunFeel
    {
        private const int CapsAtMost = 40, Speakers = 3;

        /// <summary>How far the crosshair is open, 0 (at rest) to 1.</summary>
        public float Bloom { get; private set; }

        private float _heat, _lastShot, _smokeTill, _capLandsAt = -1f;
        private ParticleSystem _smoke, _caps;
        private Transform _hotMuzzle;
        private AudioSource[] _surfaces; private int _nextSurface, _surfaceFrame = -1;
        private readonly Dictionary<Collider, int> _stuff = new Dictionary<Collider, int>();   // what each thing shot at is made of

        // ---------- as it fires ----------

        private void Leaves(BlasterWeapon gun, GunFeelSettings.Gun kind, Transform muzzle, float scale)
        {
            Bloom = Mathf.Clamp01(Bloom + kind.bloom);
            _heat = Mathf.Min(2f, _heat + kind.heat); _lastShot = Time.time; _hotMuzzle = muzzle;
            if (_smoke != null) _smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (kind.after == null) Cap(gun, kind, muzzle, scale);   // a pumped gun throws it as it is worked
        }

        /// <summary>How near the end of the magazine this shot was: 0, up to 1 for the last round.</summary>
        private float NearlyEmpty(BlasterWeapon gun)
        {
            Magazine m = gun.Magazine;
            if (_s.lastShots <= 0 || m.Endless || m.size < _s.lastShots * 2 || m.Rounds >= _s.lastShots) return 0f;
            return 1f - m.Rounds / (float)_s.lastShots;
        }

        private void Cap(BlasterWeapon gun, GunFeelSettings.Gun kind, Transform muzzle, float scale)
        {
            if (!kind.caps || _s.capMesh == null || _s.capLook == null) return;
            if (_caps == null) _caps = MakeCaps();
            Transform t = gun.transform; Vector3 along = muzzle.position - t.position;
            Vector3 way = along.sqrMagnitude > 1e-8f ? along.normalized : t.forward, side = Vector3.Cross(Vector3.up, way).normalized;
            ParticleSystem.MainModule m = _caps.main; m.gravityModifier = _s.capGravity * scale / Mathf.Max(0.01f, Mathf.Abs(Physics.gravity.y));
            _caps.Emit(new ParticleSystem.EmitParams
            {
                position = t.position + along * 0.35f + side * (0.04f * scale),
                velocity = (side * Random.Range(0.8f, 1.2f) + Vector3.up * Random.Range(0.9f, 1.3f) - way * Random.Range(0.1f, 0.5f)) * (_s.capSpeed * scale),
                startSize = _s.capSize * scale, startLifetime = _s.capSeconds * Random.Range(0.85f, 1.15f),
                rotation3D = Random.insideUnitSphere * 180f, angularVelocity3D = Random.insideUnitSphere * 900f,
            }, 1);
            if (kind.after != null) _capLandsAt = Time.time + _s.capLandsAfter;
        }

        private ParticleSystem MakeCaps()
        {
            var go = new GameObject("Spent caps"); go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = ps.main; m.playOnAwake = false; m.loop = false; m.maxParticles = CapsAtMost; m.startSpeed = 0f; m.startRotation3D = true;
            m.simulationSpace = ParticleSystemSimulationSpace.World; m.scalingMode = ParticleSystemScalingMode.Shape;   // the player shrinks and grows: a cap's size is its own
            ParticleSystem.EmissionModule e = ps.emission; e.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape; shape.enabled = false;
            ParticleSystem.CollisionModule c = ps.collision; c.enabled = true; c.type = ParticleSystemCollisionType.World; c.mode = ParticleSystemCollisionMode.Collision3D;
            c.quality = ParticleSystemCollisionQuality.High; c.bounce = 0.45f; c.dampen = 0.3f; c.radiusScale = 0.5f; c.enableDynamicColliders = false; c.collidesWith = _s.capsLandOn;
            ParticleSystem.SizeOverLifetimeModule z = ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.8f, 1f), new Keyframe(1f, 0f)));
            var r = go.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = _s.capMesh; r.sharedMaterial = _s.capLook; r.alignment = ParticleSystemRenderSpace.World; r.enableGPUInstancing = false;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        // ---------- after it ----------

        private void Cools(float dt)
        {
            Bloom = Mathf.MoveTowards(Bloom, 0f, dt * Mathf.Max(_s.bloomShuts * Bloom, 0.4f));
            if (_capLandsAt > 0f && Time.time >= _capLandsAt) { _capLandsAt = -1f; Play(_s.capLands, _s.capLandsVolume, Random.Range(1.1f, 1.3f)); }
            if (_heat > 0f && Time.time - _lastShot > 0.22f)
            {
                if (_heat >= 1f) Smokes(_heat);
                _heat = 0f;
            }
            if (_smoke != null && _smoke.isEmitting && (Time.time >= _smokeTill || _hotMuzzle == null || !_hotMuzzle.gameObject.activeInHierarchy)) _smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void Smokes(float heat)
        {
            if (_s.smoke == null || _hotMuzzle == null || !_hotMuzzle.gameObject.activeInHierarchy || _holder == null) return;
            if (_smoke == null)
            {
                _smoke = Make(_s.smoke, true);
                foreach (ParticleSystem p in _smoke.GetComponentsInChildren<ParticleSystem>(true)) { ParticleSystem.MainModule m = p.main; m.loop = true; m.simulationSpace = ParticleSystemSimulationSpace.World; Pale(p); }
            }
            Transform t = _smoke.transform; if (t.parent != _hotMuzzle) t.SetParent(_hotMuzzle, false);
            t.position = _hotMuzzle.position; t.rotation = _s.smoke.transform.rotation;
            float size = _s.smokeSize * _holder.Scale * (_holder.FirstPerson ? 0.6f : 1f);
            t.localScale = Vector3.one * (size / Mathf.Max(1e-5f, Mathf.Abs(_hotMuzzle.lossyScale.x)));
            _smoke.Play(true); _smokeTill = Time.time + _s.smokeSeconds * Mathf.Min(heat, 1.6f);
        }

        /// <summary>Our own look on the pack's smoke, which goes navy as it rises: pale, thinning out to nothing.</summary>
        private void Pale(ParticleSystem p)
        {
            if (_s.smokeLook == null || !p.TryGetComponent(out ParticleSystemRenderer r)) return;
            r.sharedMaterial = _s.smokeLook;
            ParticleSystem.MainModule m = p.main; m.startColor = Color.white; m.startLifetime = _s.smokeLives;
            var thins = new Gradient(); thins.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime; c.enabled = true; c.color = thins;
        }

        // ---------- where it lands ----------

        private void Lands(Vector3 at, bool counted, bool down, float scale, Collider on)
        {
            if (counted) { Bloom *= _s.bloomOnHit; if (down) Blink(on); return; }
            if (_surfaceFrame == Time.frameCount || on == null) return;   // a shotgun's pellets: one sound
            int i = StuffOf(on); if (i < 0) return;
            GunFeelSettings.Surface s = _s.surfaces[i]; if (s.clips.Length == 0) return;
            AudioClip clip = s.clips[Random.Range(0, s.clips.Length)]; if (clip == null) return;
            _surfaceFrame = Time.frameCount;
            if (_surfaces == null) { _surfaces = new AudioSource[Speakers]; for (int n = 0; n < Speakers; n++) _surfaces[n] = Speaker(n); }
            AudioSource a = _surfaces[_nextSurface]; _nextSurface = (_nextSurface + 1) % Speakers; if (a == null) return;
            a.transform.position = at; a.minDistance = 6f * scale; a.maxDistance = _s.surfaceReach * scale;
            a.pitch = s.pitch * Random.Range(0.93f, 1.08f); a.clip = clip; a.volume = s.volume; Earshot.Fit(a); a.Play();
        }

        /// <summary>A knock-down holds the whole game for a blink. Not for what pops (ToyBreak): its pop has a freeze of its own.</summary>
        private void Blink(Collider on)
        {
            if (_s.downFreeze <= 0f || (on != null && on.GetComponentInParent<ToyBreak>() != null) || !ToyBreak.MayStop()) return;
            MMFreezeFrameEvent.Trigger(_s.downFreeze);
        }

        /// <summary>What <paramref name="on"/> is made of, by its name, its parent's and its material's: a place in the settings' list, -1 for none of them.</summary>
        private int StuffOf(Collider on)
        {
            if (_stuff.TryGetValue(on, out int known)) return known;
            Renderer r = on.TryGetComponent(out Renderer own) ? own : on.GetComponentInChildren<Renderer>();
            string name = on.name + " " + (on.transform.parent != null ? on.transform.parent.name : "") + " " + (r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "");
            if (_stuff.Count > 400) _stuff.Clear();
            return _stuff[on] = _s.SurfaceOf(name);
        }

        private AudioSource Speaker(int n)
        {
            var go = new GameObject("Shot lands " + (n + 1)); go.transform.SetParent(transform, false);
            var a = go.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0f; a.priority = 180;
            return a;
        }
    }
}
