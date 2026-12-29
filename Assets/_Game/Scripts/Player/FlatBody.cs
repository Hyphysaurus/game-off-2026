using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0351, his "running on the flat zone areas look awkward when jumping, we might need a new jump animation or to
    /// blend the movements a bit neater". Seen from the side, two things showed that the shoulder camera hides:
    /// - The turn-about: the body turned round at the walk's turn speed, so going back the other way (on the ground or in
    ///   a jump) swung it through facing the camera. In a Flat Zone it now turns like a paper cut-out: it goes thin along
    ///   the lane, flips to the new way at the thinnest, and comes back out (Flip Seconds), the moment its speed along the
    ///   lane changes sign.
    /// - The jump read stiff: the air pose is the running jump's, made for the shoulder camera. It now stretches up as it
    ///   takes off and squashes as it lands (harder landings squash more), settling on a spring, so the clip's joins are
    ///   carried by the body's own give.
    /// Only in a Flat Zone, and never while the body's facing belongs to something else (a rope or a line, aiming, a held
    /// heading, the glider). Works on the body's model (the Animator's object: the size shift scales the player's root,
    /// not this), and gives its scale back exactly on the way out. Added by PlayerMotor (no prefab change). A pose made
    /// later in Animation Workbench plays under it unchanged.
    /// </summary>
    [DefaultExecutionOrder(6)]   // after the motor (0) has turned the body and the rope's body (5)
    public sealed class FlatBody : MonoBehaviour
    {
        private const float FlipSeconds = 0.16f;
        private const float Thinnest = 0.06f;
        private const float TurnSpeed = 0.6f;      // own units a second along the lane: slower is no way at all
        private const float TakeOffStretch = 0.22f;
        private const float LandSquash = 0.05f;    // per own unit a second of landing speed
        private const float MostSquash = 0.32f;
        private const float Stiffness = 260f, Damping = 16f;

        private PlayerMotor _motor;
        private PlayerBody _body;
        private RopeRider _rope;
        private Acrobat _flips;          // a flip turns him itself (D-0648)
        private Transform _model;
        private Vector3 _restScale;
        private bool _on;
        private int _way;                // +1 / -1 along the lane: the way the body shows
        private int _goingTo;            // the way it is flipping to (0 = not flipping)
        private float _flipAt;
        private float _squash, _squashVel;   // + = stretched up, - = squashed

        private void Awake()
        {
            _motor = GetComponent<PlayerMotor>();
            TryGetComponent(out _body);
            TryGetComponent(out _rope);
        }

        private void OnEnable()
        {
            if (_motor == null) return;
            _motor.Jumped += OnJumped;
            _motor.Landed += OnLanded;
        }

        private void OnDisable()
        {
            if (_motor != null) { _motor.Jumped -= OnJumped; _motor.Landed -= OnLanded; }
            Off();
        }

        private void OnJumped() { if (_on) _squashVel += TakeOffStretch * 18f; }

        private void OnLanded(float speed)
        {
            if (!_on) return;
            _squashVel -= Mathf.Min(MostSquash, speed * LandSquash) * 18f;
        }

        private Animator Body => _body != null && _body.Animator != null ? _body.Animator : GetComponentInChildren<Animator>();

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _motor == null) return;
            bool want = _motor.isActiveAndEnabled && _motor.InFlat && GameMode.Current == GameMode.Mode.Play;
            Animator body = Body;
            if (!want || body == null) { Off(); return; }
            if (!_on || _model != body.transform)
            {
                Off();
                _model = body.transform;
                _restScale = _model.localScale;
                _on = true;
                _squash = _squashVel = 0f;
                _goingTo = 0;
                Vector3 a = _motor.LaneAlong;
                _way = Vector3.Dot(transform.forward, a) >= 0f ? 1 : -1;
            }

            Vector3 along = _motor.LaneAlong;
            bool facingOwned = _motor.Pull.HasValue || _motor.HoldAt.HasValue || _motor.ViewYaw.HasValue || _motor.FaceYaw.HasValue
                               || _motor.Glide != null || (_rope != null && _rope.Riding) || along.sqrMagnitude < 0.5f;
            float flipScale = 1f;
            if (!facingOwned)
            {
                float go = Vector3.Dot(_motor.Velocity, along) / Mathf.Max(1e-3f, _motor.Scale);
                int now = go > TurnSpeed ? 1 : go < -TurnSpeed ? -1 : 0;
                if (_flips == null) TryGetComponent(out _flips);
                if (_flips != null && _flips.Backwards)   // a backflip goes the way his back points: he turns only when the stick says so
                {
                    float asks = _motor.Controls != null && !_flips.Flipping ? Vector3.Dot(_motor.Stick(_motor.Controls.Move), along) : 0f;
                    now = asks > 0.3f ? 1 : asks < -0.3f ? -1 : 0;
                }
                else if (_flips != null && _flips.Flipping) { if (now != 0) _way = now; _goingTo = now = 0; }   // the side flip turns the body as it goes over: no paper flip on top
                if (now != 0 && now != _way && _goingTo != now) { _goingTo = now; _flipAt = Time.time; }
                if (_goingTo != 0)
                {
                    float k = Mathf.Clamp01((Time.time - _flipAt) / FlipSeconds);
                    if (k >= 0.5f) _way = _goingTo;              // the flip: the new way shows from the thinnest moment on
                    flipScale = Mathf.Max(Thinnest, Mathf.Abs(Mathf.Cos(k * Mathf.PI)));
                    if (k >= 1f) _goingTo = 0;
                }
                transform.rotation = Quaternion.LookRotation(along * _way, Vector3.up);   // held square to the lane
            }
            else
            {
                _goingTo = 0;
                _way = Vector3.Dot(transform.forward, along) >= 0f ? 1 : -1;
            }

            // the give: a spring round 0, kicked by take-offs and landings
            _squashVel += (-_squash * Stiffness - _squashVel * Damping) * dt;
            _squash = Mathf.Clamp(_squash + _squashVel * dt, -MostSquash, MostSquash);
            float up = 1f + _squash, wide = 1f / Mathf.Sqrt(Mathf.Max(0.2f, up));
            _model.localScale = Vector3.Scale(_restScale, new Vector3(wide, up, wide * flipScale));
        }

        /// <summary>Out of the zone: the model's own scale back.</summary>
        private void Off()
        {
            if (_on && _model != null) _model.localScale = _restScale;
            _on = false;
            _goingTo = 0;
        }
    }
}
