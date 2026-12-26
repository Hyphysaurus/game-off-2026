using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0591, his "our combat and shooting need a vfx, feel and sfx pass": every blaster has its own flash at the barrel, its own crack
    /// over the foam dart's pop, a flicker of light on what is round it, and a star where its dart lands; the shotgun is pumped and the
    /// sniper's bolt worked after the shot. Before, all of them made the one dart sound and a speck of dust. The BlasterWeapon says when it
    /// has fired and the Projectile where it has landed; it changes nothing about either. Added by the WeaponHolder of a player with keys.
    /// Which gun has what: Resources/GunFeel.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class GunFeel : MonoBehaviour
    {
        private const int StarsAFrame = 4;   // a shotgun's pellets land together

        private GunFeelSettings _s; private WeaponHolder _holder; private AudioSource _ear; private Light _light; private float _litTill;
        private readonly Dictionary<BlasterWeapon, GunFeelSettings.Gun> _kinds = new Dictionary<BlasterWeapon, GunFeelSettings.Gun>();
        private readonly Dictionary<BlasterWeapon, ParticleSystem> _flashes = new Dictionary<BlasterWeapon, ParticleSystem>();
        private GunFeelSettings.Gun _last, _due; private BlasterWeapon _dueGun, _worked; private float _dueAt, _workedAt; private int _frame, _stars, _lastClip;

        private void Awake() { _s = GunFeelSettings.Load(); _holder = GetComponent<WeaponHolder>(); if (_s == null) enabled = false; }

        // ---------- the shot ----------

        /// <summary>This gun has fired from <paramref name="muzzle"/>. False: it has no flash of its own.</summary>
        public bool Shot(BlasterWeapon gun, Transform muzzle, Vector3 way, float scale)
        {
            if (_s == null || gun == null) return false;
            if (!_kinds.TryGetValue(gun, out GunFeelSettings.Gun kind)) _kinds[gun] = kind = _s.Of(gun.name);
            _last = kind; if (kind == null) return false;
            if (kind.shot.Length > 0)
            {
                int i = kind.shot.Length == 1 ? 0 : (_lastClip + Random.Range(1, kind.shot.Length)) % kind.shot.Length; _lastClip = i;
                float empty = NearlyEmpty(gun), pitch = kind.shotPitch * Random.Range(0.95f, 1.06f) * (scale > 2f ? 0.8f : 1f) * Mathf.Lerp(1f, _s.lastPitch, empty);
                Play(kind.shot[i], kind.shotVolume, pitch);
                if (empty > 0f) Play(_s.lastClick, _s.lastClickVolume * empty, pitch);   // one speaker, one pitch
            }
            Leaves(gun, kind, muzzle, scale);
            Lights(muzzle.position + way * (0.25f * scale), kind.light, scale);
            if (kind.rumble > 0f) LightRumble.Kick(kind.rumble, 0.09f);
            if (kind.after != null) { _due = kind; _dueGun = gun; _dueAt = Time.time + kind.afterDelay; }
            return Flash(gun, kind, muzzle, way, scale);
        }

        private bool Flash(BlasterWeapon gun, GunFeelSettings.Gun kind, Transform muzzle, Vector3 way, float scale)
        {
            if (kind.flash == null) return false;
            if (!_flashes.TryGetValue(gun, out ParticleSystem f) || f == null) _flashes[gun] = f = Make(kind.flash);
            Transform t = f.transform; if (t.parent != muzzle) t.SetParent(muzzle, false);
            t.SetPositionAndRotation(muzzle.position, Quaternion.LookRotation(way) * Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.forward));
            float size = kind.flashSize * scale * Random.Range(0.88f, 1.14f); if (_holder != null && _holder.FirstPerson) size *= Mathf.Lerp(0.8f, _s.flashAtSight, _holder.Sight);
            t.localScale = Vector3.one * (size / Mathf.Max(1e-5f, Mathf.Abs(muzzle.lossyScale.x)));
            f.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); f.Play(true);
            return true;
        }

        /// <summary>The pack's flash, to be played again and again on the barrel: the flame stays with the gun, without its smoke (a foam gun has
        /// none), its own light and sounds.</summary>
        private static ParticleSystem Make(ParticleSystem prefab, bool smoke = false)
        {
            ParticleSystem f = Instantiate(prefab); f.name = prefab.name + " (gun)";
            foreach (MonoBehaviour m in f.GetComponentsInChildren<MonoBehaviour>(true)) Destroy(m);
            foreach (AudioSource a in f.GetComponentsInChildren<AudioSource>(true)) Destroy(a);
            foreach (Light l in f.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (ParticleSystem p in f.GetComponentsInChildren<ParticleSystem>(true))
            {
                p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); ParticleSystem.MainModule m = p.main; m.playOnAwake = false; m.loop = false; m.stopAction = ParticleSystemStopAction.None; m.scalingMode = ParticleSystemScalingMode.Hierarchy;
                bool sparks = p.name.ToLowerInvariant().Contains("spark"); m.simulationSpace = sparks ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
                if (!smoke && p.name.ToLowerInvariant().Contains("smoke")) { ParticleSystem.EmissionModule e = p.emission; e.enabled = false; }
                if (p.TryGetComponent(out ParticleSystemRenderer r)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return f;
        }

        private void Lights(Vector3 at, float share, float scale)
        {
            if (share <= 0f || _s.lightStrength <= 0f) return;
            if (_light == null) { var go = new GameObject("Muzzle light"); go.transform.SetParent(transform, false); _light = go.AddComponent<Light>(); _light.type = LightType.Point; _light.shadows = LightShadows.None; }
            _light.transform.position = at; _light.color = _s.lightColour; _light.range = _s.lightRange * scale; _light.intensity = _s.lightStrength * share * scale * scale; _light.enabled = true;
            _litTill = Time.time + _s.lightSeconds;
        }

        private void Update()
        {
            if (_light != null && _light.enabled && Time.time >= _litTill) _light.enabled = false;
            Cools(Time.deltaTime);
            if (_due == null || Time.time < _dueAt) return;
            GunFeelSettings.Gun kind = _due; _due = null;
            if (_dueGun == null || !_dueGun.gameObject.activeInHierarchy || _holder == null || _holder.Current != _dueGun || _holder.Reloading) return;   // put away meanwhile
            Play(kind.after, kind.afterVolume, kind.afterPitch * Random.Range(0.97f, 1.03f)); _worked = _dueGun; _workedAt = Time.time;
            if (_hotMuzzle != null) Cap(_dueGun, kind, _hotMuzzle, _holder.Scale);
        }

        private void OnDisable() { if (_light != null) _light.enabled = false; _due = null; _worked = null; _heat = Bloom = 0f; _capLandsAt = -1f; if (_smoke != null) _smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }

        // ---------- the pump, the bolt ----------

        private float Working(BlasterWeapon gun, out GunFeelSettings.Gun kind)
        {
            kind = null; if (_worked != gun || _worked == null || !_kinds.TryGetValue(gun, out kind) || kind == null) return 0f;
            float k = (Time.time - _workedAt) / kind.workSeconds; if (k >= 1f) { _worked = null; return 0f; }
            return Mathf.Sin(k * Mathf.PI);
        }
        /// <summary>How the gun is tipped and drawn back this frame as it is worked (added to its kick).</summary>
        public Quaternion Tip(BlasterWeapon gun) { float w = Working(gun, out GunFeelSettings.Gun kind); return w > 0f ? Quaternion.Euler(-kind.work.x * w, 0f, kind.work.y * w) : Quaternion.identity; }
        public Vector3 Draw(BlasterWeapon gun) { float w = Working(gun, out GunFeelSettings.Gun kind); return w > 0f ? Vector3.back * (kind.work.z * w) : Vector3.zero; }

        // ---------- where it lands ----------

        /// <summary>One of this player's shots has landed. <paramref name="counted"/>: on something with health; <paramref name="down"/>: that was the end of it.</summary>
        public void Landed(Vector3 at, bool counted, bool down, float scale, Collider on)
        {
            if (_s == null || !isActiveAndEnabled) return;
            Lands(at, counted, down, scale, on);
            if (_frame != Time.frameCount) { _frame = Time.frameCount; _stars = 0; }
            if (++_stars > StarsAFrame) return;
            if (counted && down && _s.down != null) MiniGameBursts.Play(_s.down, at, _s.downSize * scale);
            else if (counted && _last != null && _last.hit != null) MiniGameBursts.Play(_last.hit, at, _last.hitSize * scale * Random.Range(0.85f, 1.2f));
            else if (!counted) MiniGameBursts.Play(_s.wall, at, _s.wallSize * scale * Random.Range(0.8f, 1.15f));
        }

        private void Play(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || volume <= 0f) return;
            if (_ear == null) { var noise = new GameObject("Gun sound"); noise.transform.SetParent(transform, false); _ear = noise.AddComponent<AudioSource>(); _ear.playOnAwake = false; _ear.spatialBlend = 0f; }
            _ear.pitch = pitch; _ear.PlayOneShot(clip, volume);
        }
    }
}
