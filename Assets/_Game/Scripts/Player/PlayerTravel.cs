using UnityEngine;

namespace ShiftJam
{
    /// <summary>A move that takes the player along a marked way (a rail, a wall, a climb): what a boost, the wind and the sounds ask of it (D-0641).</summary>
    public interface ITravels
    {
        /// <summary>It has the body now, and the speed it goes with (world units a second).</summary>
        bool Travelling { get; }
        Vector3 Going { get; }
        /// <summary>A climb: no wind, no burst at its end.</summary>
        bool Slow { get; }
        void Push(TravelSettings with);
    }

    /// <summary>
    /// The player's side of the ways through the house (D-0641): it knows which move travels now, hands a boost (BoostPad) to it, or in the air between
    /// two of them to the body, and lets it be seen and heard: a whoosh, a note that rises with every boost in a row, a burst as he flies off fast.
    /// Numbers: Resources/Travel.
    /// </summary>
    [DefaultExecutionOrder(5)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor), typeof(PlayerInput))]
    public sealed class PlayerTravel : MonoBehaviour
    {
        private TravelSettings _s; private PlayerMotor _motor; private PlayerInput _input; private ITravels[] _moves = new ITravels[0];
        private AudioSource _ear; private float _fast, _leftAt = -100f, _boostAt = -100f; private int _row; private bool _was;

        /// <summary>The move that has him now, or null.</summary>
        public ITravels Now { get; private set; }
        /// <summary>How many boosts in a row (0: the first).</summary>
        public int Row => _row;

        /// <summary>The moves the game's own player has (Resources/Travel), and this. A copy of somebody else's player has no input and gets none.</summary>
        internal static void Give(GameObject p)
        {
            TravelSettings s = TravelSettings.Load(); if (s == null || !p.TryGetComponent(out PlayerMotor _) || !p.TryGetComponent(out PlayerInput _)) return;
            if (s.climb && !p.TryGetComponent(out ClimbWall _)) p.AddComponent<ClimbWall>();
            if (s.trellis && !p.TryGetComponent(out TrellisClimber _)) p.AddComponent<TrellisClimber>();
            if (s.bars && !p.TryGetComponent(out BarSwinger _)) p.AddComponent<BarSwinger>();
            if (s.rails && !p.TryGetComponent(out RailGrinder _)) p.AddComponent<RailGrinder>();
            if (s.wallRun && !p.TryGetComponent(out WallRunner _)) p.AddComponent<WallRunner>();
            // D-0659, his rule of 30 Dec: what the body can do is there from the start, gear is found along the way
            if (s.bigJumps && !p.TryGetComponent(out Acrobat _)) p.AddComponent<Acrobat>();
            if (s.pound && !p.TryGetComponent(out GroundPound _)) p.AddComponent<GroundPound>();
            if (s.spin && !p.TryGetComponent(out AirSpin _)) p.AddComponent<AirSpin>();
            if (s.ball && p.TryGetComponent(out PlayerMoves _) && !p.TryGetComponent(out BallRoll _)) p.AddComponent<BallRoll>();
            if (s.jetpack && !p.TryGetComponent(out Jetpack _)) p.AddComponent<Jetpack>();   // not his until he finds it
            if (!p.TryGetComponent(out PlayerTravel _)) p.AddComponent<PlayerTravel>();
        }

        private void Awake() { _s = TravelSettings.Load(); _motor = GetComponent<PlayerMotor>(); _input = GetComponent<PlayerInput>(); if (_s == null) enabled = false; }
        private void Start() => _moves = GetComponents<ITravels>();

        private void Update()
        {
            Now = null; foreach (ITravels m in _moves) if (m.Travelling) { Now = m; break; }
            float s = Mathf.Max(1e-4f, _motor.Scale);
            if (Now != null) { _fast = Now.Slow ? 0f : Now.Going.magnitude / s; _was = true; return; }
            if (!_was) return; _was = false; if (_fast <= 0f) return; _leftAt = Time.time;
            if (_fast >= _s.leaveSpeed && !_motor.Grounded) MiniGameBursts.Play(_s.burst, transform.position + Vector3.up * (0.6f * s), _s.burstSize * s);
        }

        /// <summary>A boost: true when there was something to push.</summary>
        internal bool Boost()
        {
            if (_s == null || !isActiveAndEnabled) return false; float s = Mathf.Max(1e-4f, _motor.Scale); ITravels on = null; foreach (ITravels m in _moves) if (m.Travelling) { on = m; break; }
            if (on != null) on.Push(_s);
            else
            {
                if (_motor.Grounded || _motor.Pull.HasValue || Time.time - _leftAt > _s.airSeconds) return false;
                Vector3 flat = _motor.PlanarVelocity; float fast = flat.magnitude; if (fast < 1f * s) return false;
                if (fast < _s.airSpeed * s) _motor.Knock(flat * (_s.airSpeed * s / fast - 1f));
            }
            _row = Time.time - _boostAt <= _s.rowSeconds ? _row + 1 : 0; _boostAt = Time.time;
            if (_ear == null) { _ear = gameObject.AddComponent<AudioSource>(); _ear.playOnAwake = false; _ear.spatialBlend = 0f; }
            float up = _s.notes.Length > 0 ? _s.notes[Mathf.Min(_row, _s.notes.Length - 1)] : 0f; _ear.pitch = Mathf.Pow(2f, up / 12f);
            if (_s.boost != null) _ear.PlayOneShot(_s.boost, _s.boostLoud); if (_s.note != null) _ear.PlayOneShot(_s.note, _s.noteLoud);
            MiniGameBursts.Play(_s.burst, transform.position + Vector3.up * (0.9f * s), _s.burstSize * s);
            ShoulderCamera view = PlayerSlot.RigFor(_input); if (view != null) view.PunchFov(_s.view, 0.45f);
            return true;
        }
    }
}
