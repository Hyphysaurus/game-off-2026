using UnityEngine;
using UnityEngine.InputSystem;

namespace ShiftJam
{
    /// <summary>D-0665, his "add some vfx/sfx/juice/feel to each of the moves": the big jumps, flips, spin, ball, pound and dive say what they did, and this shows it:
    /// a burst, a ring, ribbons after hands and feet, a squash, a push of the view, the pad, a sound. All of it in Resources/MoveJuice. It changes nothing of how a move goes.</summary>
    [DisallowMultipleComponent]
    public sealed class MoveJuice : MonoBehaviour
    {
        public enum Move { Second, Third, Long, Back, Side, Skid, Spin, Roll, RollOn, RollLeap, PoundFlip, PoundFalls, PoundLands, PoundLeap, Dive, DiveLands }

        private MoveJuiceSettings _s; private PlayerMotor _motor; private PlayerInput _input; private PlayerBody _body; private PlayerAnimation _animation; private AirFx _air; private BallRoll _ball; private PlayerMoves _moves;
        private AudioSource _ear, _rolling; private readonly TrailRenderer[] _ribbons = new TrailRenderer[4]; private Animator _on; private float _hands = -1f, _feet = -1f, _still = -1f, _rumble = -1f, _puffAt; private Animator _held; private float _heldSpeed; private int _row; private Gamepad _pad;
        private static readonly HumanBodyBones[] Ends = { HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };

        /// <summary>The last thing shown (for checks).</summary>
        public Move Last { get; private set; } public int Shown { get; private set; }

        /// <summary>He did this. False: there is nothing to show it with, and the move shows itself as it used to.</summary>
        internal static bool Did(Component who, Move move, Vector3 way = default)
        {
            MoveJuiceSettings s = MoveJuiceSettings.Load(); if (s == null || !s.on || who == null) return false; if (!who.TryGetComponent(out MoveJuice me)) me = who.gameObject.AddComponent<MoveJuice>(); return me.Show(move, way);
        }

        private void Awake()
        {
            _s = MoveJuiceSettings.Load(); TryGetComponent(out _motor); TryGetComponent(out _input); TryGetComponent(out _body); TryGetComponent(out _animation); TryGetComponent(out _air); TryGetComponent(out _ball); TryGetComponent(out _moves);
            AudioSource Ear() { var e = gameObject.AddComponent<AudioSource>(); e.playOnAwake = false; e.spatialBlend = 0f; return e; } _ear = Ear(); _rolling = Ear(); _rolling.loop = true;
        }

        private Animator Body => _body != null && _body.Animator != null ? _body.Animator : _animation != null ? _animation.Animator : null;
        private float Scale => _motor != null ? Mathf.Max(1e-4f, _motor.Scale) : 1f;

        private bool Show(Move move, Vector3 way)
        {
            MoveJuiceSettings.Look l = _s.Of(move); if (l == null) return false; Last = move; Shown++; float s = Scale, tall = 1.8f * s; Vector3 feet = transform.position; Vector3 Up(float share) => feet + Vector3.up * (share * tall);
            _row = move == Move.RollOn ? _row + 1 : move == Move.Roll ? 0 : _row;
            MiniGameBursts.Play(l.burst, Up(l.burstAt), l.burstSize * s); MiniGameBursts.Play(l.more, Up(l.moreAt), l.moreSize * s);
            if (l.ring > 0f && _air != null) { Vector3 n = Vector3.up; if (l.ringFacesWay) { n = way.sqrMagnitude > 0.01f ? way : _motor.Velocity; if (n.sqrMagnitude < 0.01f) n = transform.forward; n.Normalize(); } _air.Ringed(Up(l.ringAt), n, l.ring * s, 0.32f, l.ringColour); }
            if (l.hands > 0f || l.feet > 0f) { _hands = Mathf.Max(_hands, l.hands > 0f ? Time.time + l.hands : 0f); _feet = Mathf.Max(_feet, l.feet > 0f ? Time.time + l.feet : 0f); Ribbons(l.ribbon); }
            Animator body = Body; if (body != null && l.squash > 0f) Squash.Hit(body.transform, l.squash, 0.34f);
            if (body != null && l.holds > 0f && _held == null) { _held = body; _heldSpeed = body.speed; body.speed = 0f; _still = Time.time + l.holds; }
            ShoulderCamera rig = _input != null ? PlayerSlot.RigFor(_input) : null; if (rig != null) { if (l.view != 0f) rig.PunchFov(l.view, 0.35f); if (l.shake > 0f) rig.Shake(l.shake, 0.18f); }
            if (l.rumble > 0f && _s.rumble && Gamepad.current != null && Gamepad.current.wasUpdatedThisFrame | Gamepad.current.lastUpdateTime > Time.realtimeSinceStartupAsDouble - 2d) { _pad = Gamepad.current; _pad.SetMotorSpeeds(l.rumble * 0.6f, l.rumble); _rumble = Time.unscaledTime + 0.06f + 0.14f * l.rumble; }
            AudioClip c = l.sounds != null && l.sounds.Length > 0 ? l.sounds[Random.Range(0, l.sounds.Length)] : null; if (c != null) { _ear.pitch = Random.Range(l.pitch.x, l.pitch.y) * (move == Move.RollOn || move == Move.RollLeap ? Mathf.Pow(2f, Mathf.Min(_row, 8) * _s.higher / 12f) : 1f); _ear.PlayOneShot(c, l.loud); }
            if (l.under != null) Low(l.under, l.underLoud, l.underPitch); return true;
        }

        private AudioSource _low; private void Low(AudioClip c, float loud, float pitch) { if (_low == null) { _low = gameObject.AddComponent<AudioSource>(); _low.playOnAwake = false; _low.spatialBlend = 0f; } _low.pitch = pitch; _low.PlayOneShot(c, loud); }

        // ---------- ribbons ----------

        private void Ribbons(Color colour)
        {
            Animator body = Body; if (body == null || !body.isHuman || _s.ribbonMaterial == null) return;
            if (body != _on) { foreach (TrailRenderer t in _ribbons) if (t != null) Destroy(t.gameObject); _on = body; for (int i = 0; i < Ends.Length; i++) { Transform b = body.GetBoneTransform(Ends[i]); if (b == null) { _ribbons[i] = null; continue; } var go = new GameObject("Move ribbon"); go.transform.SetParent(b, false); var t = _ribbons[i] = go.AddComponent<TrailRenderer>(); t.emitting = false; t.sharedMaterial = _s.ribbonMaterial; t.time = _s.ribbonSeconds; t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; t.numCapVertices = 2; t.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f); } }
            foreach (TrailRenderer t in _ribbons) if (t != null) { t.widthMultiplier = _s.ribbonWidth * Scale; t.minVertexDistance = 0.05f * Scale; Color end = colour; end.a = 0f; t.startColor = colour; t.endColor = end; }
        }

        private void LateUpdate()
        {
            for (int i = 0; i < _ribbons.Length; i++) if (_ribbons[i] != null) { bool runs = Time.time < (i < 2 ? _hands : _feet); if (runs && !_ribbons[i].emitting) _ribbons[i].Clear(); _ribbons[i].emitting = runs; }
            if (_held != null && Time.time >= _still) { _held.speed = _heldSpeed; _held = null; }
            if (_rumble > 0f && Time.unscaledTime >= _rumble) Quiet();
            // the ball: puffs behind it and its own rumble, higher with each roll kept going
            if (_ball == null) TryGetComponent(out _ball); bool rolls = _moves != null && _moves.Balling; float dt = Time.deltaTime;
            if (rolls && _motor.Grounded && _s.puff != null && Time.time >= _puffAt) { _puffAt = Time.time + _s.puffEvery; MiniGameBursts.Play(_s.puff, transform.position + Vector3.up * (0.12f * Scale) - Vector3.ProjectOnPlane(_motor.Velocity, Vector3.up).normalized * (0.35f * Scale), _s.puffSize * Scale); }
            if (_s.rolls != null) { if (rolls && !_rolling.isPlaying) { _rolling.clip = _s.rolls; _rolling.volume = 0f; _rolling.Play(); } if (_rolling.isPlaying) { _rolling.pitch = 1f + 0.06f * Mathf.Min(_row, 8); _rolling.volume = Mathf.MoveTowards(_rolling.volume, rolls && _motor.Grounded ? _s.rollsLoud : 0f, dt * 3f); if (!rolls && _rolling.volume <= 0f) _rolling.Stop(); } }
        }

        private void Quiet() { _rumble = -1f; if (_pad != null && _pad.added) _pad.SetMotorSpeeds(0f, 0f); }
        private void OnDisable() { if (_held != null) { _held.speed = _heldSpeed; _held = null; } if (_rumble > 0f) Quiet(); foreach (TrailRenderer t in _ribbons) if (t != null) t.emitting = false; if (_rolling != null) _rolling.Stop(); }
    }
}
