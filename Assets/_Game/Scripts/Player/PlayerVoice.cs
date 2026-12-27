using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0590: the toy has a voice. Sounds without words from the Character Voice Pack: a grunt now and then as it jumps, a whoop on a
    /// flip and on a fast swing, breath as it climbs, a cry in a long fall and an oof at the end of it, pain, a gasp when a monster has
    /// seen it, a "whoa" at an edge, sighs as it falls asleep. Its own pitch is a toy's, higher than the same voice life-size. It listens
    /// and says; it changes nothing. Added by the Shifter; this PC's player only. Which clips, how often: Resources/PlayerVoice.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerVoice : MonoBehaviour
    {
        private PlayerVoiceSettings _s; private PlayerMotor _motor; private PlayerBody _body; private PlayerHurt _hurt; private PlayerAntics _antics; private Grapple _hook; private LedgeGrip _ledge; private Glider _glider; private RopeRider _rope; private Respawn _respawn;
        private AudioSource _mouth; private float _next; private bool _fell, _held;
        private readonly Dictionary<PlayerVoiceSettings.Cue, float> _after = new Dictionary<PlayerVoiceSettings.Cue, float>();
        private readonly Dictionary<PlayerVoiceSettings.Cue, int> _last = new Dictionary<PlayerVoiceSettings.Cue, int>();

        private void Start()
        {
            _s = PlayerVoiceSettings.Load(); _motor = GetComponent<PlayerMotor>(); TryGetComponent(out PlayerInput keys);
            if (_s == null || _motor == null || keys == null || (TryGetComponent(out WeaponHolder holder) && holder.IsPuppet)) { enabled = false; return; }
            TryGetComponent(out _body); TryGetComponent(out _hurt); TryGetComponent(out _antics); TryGetComponent(out _hook); TryGetComponent(out _ledge); TryGetComponent(out _glider); TryGetComponent(out _rope); TryGetComponent(out _respawn);
            var mouth = new GameObject("Voice"); mouth.transform.SetParent(transform, false); mouth.transform.localPosition = Vector3.up * 1.5f;
            _mouth = mouth.AddComponent<AudioSource>(); _mouth.playOnAwake = false; _mouth.spatialBlend = 0f;   // flat: what the player does is heard on any floor (Earshot)
            _motor.Jumped += OnJump; _motor.Landed += OnLand;
            if (_antics != null) { _antics.Flipped += OnFlip; _antics.Swayed += OnSway; _antics.Slept += OnSleep; _antics.Woke += OnWake; }
            if (_hurt != null && _hurt.Health != null) { _hurt.Health.Damaged += OnHurt; _hurt.Health.Died += OnDown; }
            GameEvents.WeaponTaken += OnWeapon; GameEvents.MonsterSpotted += OnSpotted; GameEvents.GliderTaken += OnGlider;
        }

        private void OnDestroy()
        {
            if (_mouth == null) return;
            if (_motor != null) { _motor.Jumped -= OnJump; _motor.Landed -= OnLand; }
            if (_antics != null) { _antics.Flipped -= OnFlip; _antics.Swayed -= OnSway; _antics.Slept -= OnSleep; _antics.Woke -= OnWake; }
            if (_hurt != null && _hurt.Health != null) { _hurt.Health.Damaged -= OnHurt; _hurt.Health.Died -= OnDown; }
            GameEvents.WeaponTaken -= OnWeapon; GameEvents.MonsterSpotted -= OnSpotted; GameEvents.GliderTaken -= OnGlider;
        }

        // ---------- what it hears about ----------

        private void OnJump() => Say(_s.jump);
        private void OnFlip() => Say(_s.flip);
        private void OnSway() => Say(_s.edge);
        private void OnSleep() => Say(_s.sleep);
        private void OnWake() => Say(_s.wake);
        private void OnHurt(DamageInfo hit) { if (_hurt.Health.Health > 0f) Say(_s.hurt); }
        private void OnDown(DamageInfo hit) => Say(_s.down);
        private void OnWeapon(WeaponHolder who, Weapon what) { if (who != null && who.transform == transform && Time.timeSinceLevelLoad > 4f) Say(_s.got); }
        private void OnGlider(Glider who) { if (who != null && who.transform == transform) Say(_s.got); }
        private void OnSpotted(DarkMonster who) { if (who != null && (who.transform.position - transform.position).sqrMagnitude < 70f * 70f * Scale * Scale) Say(_s.spotted); }
        private void OnLand(float speed) { if (speed >= _s.landFrom && !(_respawn != null && _respawn.Busy)) Say(_s.land); }

        /// <summary>Hauling itself up a wall; losing its grip (climbing, D-0619).</summary>
        public void Strains() { if (_mouth != null) Say(_s.climb); }
        public void Slips() { if (_mouth != null) Say(_s.edge); }

        /// <summary>A mini game is won, goes well, goes wrong (MiniGameJuice, D-0592).</summary>
        public void Cheer() { if (_mouth != null) Say(_s.cheer); }
        public void Pleased() { if (_mouth != null) Say(_s.pleased); }
        public void Sulk() { if (_mouth != null) Say(_s.sulk); }

        private float Scale => Mathf.Max(1e-4f, _motor.Scale);

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;
            bool held = _ledge != null && _ledge.Holding && !_ledge.Hanging;   // hauling itself up over the edge
            if (held && !_held) Say(_s.climb);
            _held = held;
            float s = Scale;
            if (_hook != null && _hook.Now == Grapple.State.Swinging && _hook.Velocity.magnitude > _s.swingFrom * s && _hook.Velocity.y > -6f * s) Say(_s.swing);
            bool falls = !_motor.Grounded && _motor.enabled && !_motor.Pull.HasValue && !(_glider != null && _glider.Gliding) && !(_rope != null && _rope.Riding);
            if (!falls) { _fell = false; return; }
            if (_fell || _motor.AirTime < _s.fallAfter || _motor.Velocity.y > -_s.fallFrom * s) return;
            _fell = true; Say(_s.fall);
        }

        // ---------- saying it ----------

        private void Say(PlayerVoiceSettings.Cue cue)
        {
            if (!isActiveAndEnabled || cue == null) return;
            if (_after.TryGetValue(cue, out float free) && Time.time < free) return;
            if (!cue.cutsIn && (_mouth.isPlaying || Time.time < _next)) return;
            bool now = Random.value <= cue.chance;
            _after[cue] = Time.time + (now ? cue.wait : cue.wait * 0.4f);   // not this time: the next one may be sooner
            if (!now) return;
            AudioClip[] of = _body != null && _body.Index == 1 && cue.female.Length > 0 ? cue.female : cue.male; if (of.Length == 0) return;
            _last.TryGetValue(cue, out int was); int i = of.Length == 1 ? 0 : (was + Random.Range(1, of.Length)) % of.Length; _last[cue] = i;
            if (of[i] == null) return;
            if (cue.cutsIn) _mouth.Stop();
            _mouth.pitch = (Scale > 2f ? _s.lifePitch : _s.toyPitch) * (1f + Random.Range(-_s.spread, _s.spread));
            _mouth.clip = of[i]; _mouth.volume = _s.volume * cue.volume; _mouth.Play();
            _next = Time.time + _s.gap;
        }
    }
}
