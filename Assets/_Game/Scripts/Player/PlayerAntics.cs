using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0590: what the body does by itself, over what the player steers. Off the hook's line at speed, over an edge it was hauled to and
    /// on the spring shoes it turns a flip; a wall it kicks off gets both feet; standing at an edge it sways with its arms out; left alone
    /// it lies down and sleeps, and any key wakes it. It moves nothing and holds nobody up: the motor flies on as it did, and a landing, a
    /// roll, the plane, a hit or a step ends it. Clips: Mixamo (Front Flip, Jump From Wall, Teeter, Sleeping Idle), set in by Shift Jam >
    /// Player > Antics. Added by the Shifter. Numbers: Resources/Antics.
    /// </summary>
    [DefaultExecutionOrder(12)]   // after the motor (0) and PlayerAnimation (10)
    [DisallowMultipleComponent]
    public sealed class PlayerAntics : MonoBehaviour
    {
        private enum Act { None, Flip, Kick, Teeter, Sleep, Cheer }
        private static readonly int Cheers = Animator.StringToHash(StarGotSettings.CheerState);

        private AnticsSettings _s; private PlayerMotor _motor; private PlayerInput _input; private PlayerAnimation _animation; private PlayerMoves _moves; private PlayerStance _stance; private Shifter _shifter;
        private Glider _glider; private Grapple _hook; private SpringShoes _springs; private WallKick _wall; private WeaponHolder _holder; private Carrier _carrier; private PlayerBody _body; private Respawn _respawn;
        private Act _act; private float _till, _still, _alone, _look; private int _jumps; private bool _swayed, _gunOut; private Quaternion _seen; private ParticleSystem _zs; private Transform _head;
        private static readonly RaycastHit[] Hits = new RaycastHit[12];

        /// <summary>A flip has begun; it sways at an edge; it falls asleep; it wakes.</summary>
        public event Action Flipped, Swayed, Slept, Woke;
        public bool Asleep => _act == Act.Sleep;

        private void Awake()
        {
            _s = AnticsSettings.Load(); _motor = GetComponent<PlayerMotor>();
            TryGetComponent(out _input); TryGetComponent(out _animation); TryGetComponent(out _moves); TryGetComponent(out _stance); TryGetComponent(out _shifter); TryGetComponent(out _holder); TryGetComponent(out _carrier); TryGetComponent(out _body); TryGetComponent(out _respawn);
        }

        private void Start()
        {
            // the rest is put on the player while it wakes
            TryGetComponent(out _glider); TryGetComponent(out _springs); if (_springs != null) _jumps = _springs.Count;
            if (TryGetComponent(out _hook)) _hook.Happened += OnHook;
            if (TryGetComponent(out _wall)) _wall.Kicked += OnKick;
        }

        private void OnDestroy() { if (_hook != null) _hook.Happened -= OnHook; if (_wall != null) _wall.Kicked -= OnKick; if (_zs != null) Destroy(_zs.gameObject); }
        private void OnDisable() { if (_act == Act.Sleep) Wake(false); _act = Act.None; }

        private float Scale => Mathf.Max(1e-4f, _motor.Scale);
        private bool Toy => _shifter == null || _shifter.Size == ShiftSize.Toy;

        // ---------- in the air ----------

        private void OnHook(Grapple.Moment what, Vector3 at, Vector3 normal)
        {
            if (what == Grapple.Moment.Vaulted) Flip(false);
            else if (what == Grapple.Moment.LetGo || what == Grapple.Moment.Flung) { if (_motor.Velocity.magnitude >= _s.flipFrom * Scale) Flip(true); }
        }

        private void OnKick()
        {
            if (!Free(PlayerAnimation.WallJump)) return;
            _animation.Play(PlayerAnimation.WallJump, _s.kickClip / Mathf.Max(0.05f, _s.kickSeconds));
            _act = Act.Kick; _till = Time.time + _s.kickSeconds;
        }

        /// <summary>A flip now, if the body is free (the third jump of three, D-0618).</summary>
        public void FlipNow() => Flip(false);

        private void Flip(bool looks)
        {
            if (!_s.flips || !Free(PlayerAnimation.Flip) || (looks && Near(_s.flipRoom * Scale))) return;
            _animation.Play(PlayerAnimation.Flip, _s.flipClip / Mathf.Max(0.05f, _s.flipSeconds));
            _act = Act.Flip; _till = Time.time + _s.flipSeconds;
            Flipped?.Invoke();
        }

        /// <summary>The body is its own, and its controller knows the move.</summary>
        private bool Free(int state) => isActiveAndEnabled && _animation != null && _animation.Has(state) && _motor.enabled && !_motor.Pull.HasValue && (_moves == null || _moves.Free) && !(_glider != null && _glider.Gliding) && !(_respawn != null && _respawn.Busy);

        private bool Near(float far)
        {
            int n = Physics.RaycastNonAlloc(transform.position + Vector3.up * (0.2f * Scale), Vector3.down, Hits, far + 0.2f * Scale, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!Hits[i].transform.IsChildOf(transform)) return true;
            return false;
        }

        /// <summary>Both arms up for a moment, after a mini game won on its feet (D-0592). Any key ends it; the star's own moment has its own.</summary>
        public void Cheer()
        {
            if (!Free(Cheers) || !_motor.Grounded || StarGot.Playing || (_holder != null && _holder.Armed)) return;
            _animation.Play(Cheers, 1f); _act = Act.Cheer; _till = Time.time + 1.7f;
        }

        // ---------- every frame ----------

        private void Update()
        {
            if (_animation == null || Time.deltaTime <= 0f) return;
            if (_springs != null && _springs.Count != _jumps) { _jumps = _springs.Count; if (_s.flipOnSprings) Flip(false); }
            switch (_act)
            {
                case Act.Flip:
                    if (_animation.On != PlayerAnimation.Flip) _act = Act.None;   // something else has the body
                    else if (_motor.Grounded || Time.time >= _till) { _animation.ResumeInto(PlayerAnimation.Air); _act = Act.None; }
                    break;
                case Act.Kick:
                    if (_animation.On != PlayerAnimation.WallJump) _act = Act.None;
                    else if (_motor.Grounded || Time.time >= _till) { _animation.ResumeInto(PlayerAnimation.Air); _act = Act.None; }
                    break;
            }
            Alone(Time.deltaTime);
        }

        /// <summary>Nobody steers: at an edge it sways, and after a good while it sleeps.</summary>
        private void Alone(float dt)
        {
            bool keys = _input != null && (_input.Move.sqrMagnitude > 0.0025f || _input.AttackHeld || _input.AimHeld || _input.JumpHeld || _input.CrouchHeld || _input.BlockHeld || _input.Sprint);
            bool rests = !keys && _motor.enabled && _motor.Grounded && _motor.PlanarVelocity.magnitude < 0.06f * Scale && Toy && GameMode.OnFoot && (_moves == null || _moves.Free) && !(_stance != null && _stance.Crouched)
                && !(_glider != null && _glider.Gliding) && !_motor.Pull.HasValue && !_motor.HoldAt.HasValue && !(_holder != null && (_holder.Aiming || _holder.Reloading || _holder.FirstPerson)) && !(_respawn != null && _respawn.Busy);
            bool busy = _animation.Playing && _animation.On != PlayerAnimation.Fidget && _act != Act.Teeter && _act != Act.Sleep;
            if (_act == Act.Cheer && (_animation.On != Cheers || keys || !_motor.Grounded || Time.time >= _till)) { if (_animation.On == Cheers) _animation.Resume(); _act = Act.None; }
            if (_act == Act.Teeter && (_animation.On != PlayerAnimation.Teeter || !rests || Time.time >= _till)) { if (_animation.On == PlayerAnimation.Teeter) _animation.Resume(); _act = Act.None; }
            if (_act == Act.Sleep)
            {
                if (_animation.On != PlayerAnimation.Sleep || !rests) Wake(true);
                else if (_zs != null) _zs.transform.position = (_head != null ? _head.position : transform.position) + Vector3.up * (0.4f * Scale);
                return;
            }
            if (!rests || busy) { _still = _alone = 0f; _swayed = false; return; }
            _still += dt;
            // looking round is playing too: only a view that rests lets it fall asleep
            Quaternion view = _motor.View != null ? _motor.View.rotation : Quaternion.identity;
            if (Quaternion.Angle(view, _seen) > 0.4f) { _alone = 0f; _seen = view; } else _alone += dt;
            if (_act != Act.None) return;
            if (_s.teeters && !_swayed && _still >= _s.teeterAfter && Time.time >= _look && _animation.Has(PlayerAnimation.Teeter))
            {
                _look = Time.time + 0.15f;
                if (Drops()) { _swayed = true; _animation.Play(PlayerAnimation.Teeter, 1f, 0f, 0.18f); _act = Act.Teeter; _till = Time.time + _s.teeterSeconds; Swayed?.Invoke(); return; }
            }
            if (_s.sleepAfter > 0f && _alone >= _s.sleepAfter && _animation.Has(PlayerAnimation.Sleep)) Sleep();
        }

        /// <summary>A step ahead there is nothing in the way and nothing to stand on.</summary>
        private bool Drops()
        {
            float s = Scale; Vector3 up = Vector3.up * (0.6f * s), ahead = transform.forward * (_s.teeterAhead * s);
            if (Meets(transform.position + up, ahead, ahead.magnitude + 0.15f * s)) return false;
            return !Meets(transform.position + up + ahead, Vector3.down, (0.6f + _s.teeterDrop) * s);
        }

        private bool Meets(Vector3 from, Vector3 way, float far)
        {
            int n = Physics.RaycastNonAlloc(from, way.normalized, Hits, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!Hits[i].transform.IsChildOf(transform)) return true;
            return false;
        }

        private void Sleep()
        {
            _act = Act.Sleep;
            _gunOut = _holder != null && _holder.Armed; if (_gunOut) _holder.SetDrawn(false);   // into the backpack first
            _animation.Play(PlayerAnimation.Sleep, 1f, 0f, 0.7f);
            if (_s.zzz != null && _zs == null) { _zs = Instantiate(_s.zzz, transform); foreach (ParticleSystem p in _zs.GetComponentsInChildren<ParticleSystem>(true)) { ParticleSystem.MainModule m = p.main; m.stopAction = ParticleSystemStopAction.None; } }
            _head = _body != null && _body.Animator != null && _body.Animator.isHuman ? _body.Animator.GetBoneTransform(HumanBodyBones.Head) : null;
            if (_zs != null) { _zs.transform.localRotation = Quaternion.identity; _zs.transform.localScale = Vector3.one * _s.zzzSize; _zs.gameObject.SetActive(true); _zs.Play(true); }
            Slept?.Invoke();
        }

        private void Wake(bool stands)
        {
            _act = Act.None; _still = _alone = 0f; _swayed = true;
            if (_zs != null) { _zs.Stop(true, ParticleSystemStopBehavior.StopEmitting); }
            if (stands && _animation != null && _animation.On == PlayerAnimation.Sleep) _animation.Resume();
            if (_gunOut && _holder != null && !_holder.Drawn) _holder.SetDrawn(true);
            _gunOut = false;
            Woke?.Invoke();
        }
    }
}
