using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A toy sword / knife / foam finger / pillow / bat. A swing has a windup (readable anticipation), an active window
    /// during which a sphere in front of the holder hits each target at most once (knockback plus a little knockup, never
    /// through walls), and a recovery. A connecting hit freezes the swing for a moment (hit-stop) so it lands with weight.
    /// Reach and shove scale with the holder. Loose props are batted too. Online (D-0130), each swing is told to the other
    /// PCs (Swung), where the copy in this player's hand swings the same way and hits nothing (SwingLook, StepLook).
    /// D-0258 (MeleeFeelSettings, master Feel On): each weapon has a Weight (its whoosh, trail and plain hit-stop), a Stuff
    /// (its burst of bits and impact sound) and a Launch (a monster it knocks out flies off). A press during a swing is kept
    /// and swings again from the recovery (a chain; every Finisher Every-th is a finisher). The swing turns a little toward
    /// the nearest monster in front as it starts (MeleeAssist). A Charge weapon (the bat) charges while Fire is held: it
    /// rears back, shakes and glows, sparkles at its tip, the pad hums; let go, it swings at once from the top, harder and
    /// further the longer it was held, and a full charge is a home run (the big hit-stop, the camera kick, the launch).
    /// A roll may cut the recovery or a charge short (PlayerMoves; Committed says when it may not).
    /// D-0304 (his "melee combat still feels very stiff"; MeleeFeelSettings, each part its own switch): the weapon rears
    /// back past its windup pose and settles (anticipation), then snaps through (fast out of the windup, easing into the
    /// follow-through); a chain goes forehand, backhand, then the finisher overhead with a longer wind-up; the player
    /// steps into the strike (a push forward on the ground, small when something is already in reach); and moving cuts the
    /// recovery short once the hit is out (a press kept for the next swing wins).
    /// </summary>
    public sealed class MeleeWeapon : Weapon
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private const float FullShare = 0.95f;   // a charge held to this share of Charge Seconds counts as full (the home run)

        [Header("Swing (seconds)")]
        [SerializeField] private float windup = 0.12f;
        [SerializeField] private float active = 0.12f;
        [SerializeField] private float recovery = 0.22f;
        [Header("Hit (units at scale 1)")]
        [SerializeField] private float damage = 30f;
        [SerializeField, Tooltip("Centre of the hit sphere, in front of the chest.")] private float reach = 0.9f;
        [SerializeField] private float hitRadius = 0.8f;
        [SerializeField, Tooltip("Horizontal shove, units per second at scale 1.")] private float knockback = 8f;
        [SerializeField, Tooltip("Upward shove, units per second at scale 1.")] private float knockup = 4f;
        [SerializeField, Tooltip("Swing freeze on a connecting hit, seconds. 0 = none. With Resources/MeleeFeel's Feel On the hit's class decides instead (D-0258).")] private float hitStop = 0.06f;
        [SerializeField, Range(-1f, 1f), Tooltip("How far round to the side a target may be and still be hit (dot with facing).")] private float minFacing = 0.2f;
        [SerializeField] private LayerMask hitMask = ~0;
        [Header("Look")]
        [SerializeField, Tooltip("Blade angle at the top of the windup (pitch, yaw, roll) in the hold frame.")] private Vector3 windupPose = new Vector3(-70f, 40f, 0f);
        [SerializeField, Tooltip("Blade angle at the end of the sweep.")] private Vector3 followPose = new Vector3(60f, -50f, 0f);
        [SerializeField, Tooltip("D-0268 (the bat: \"two hands\", a baseball grip): the free (left) hand holds the handle too, just below the main hand, and goes round with the swing. Third person only; skipped while the left hand carries something. Off = one hand, as before.")]
        private bool twoHandGrip;
        [SerializeField, Min(0f), Tooltip("How far below the main hand the second hand holds, along the handle (metres at scale 1).")]
        private float secondHandBelow = 0.09f;
        [SerializeField, Tooltip("The whoosh, heard here and by other players (D-0130). Light weapons play it a little higher, heavy ones lower.")] private AudioClip swingClip;
        [SerializeField, Tooltip("The hit, when Resources/MeleeFeel's Feel On is off (on: the feel's own impact sounds by Stuff).")] private AudioClip hitClip;
        [Header("Feel (D-0258; the shared numbers are on Resources/MeleeFeel)")]
        [SerializeField, Tooltip("Light: a high whoosh, a thin trail, the jab's hit-stop. Heavy: the low whoosh, a wide trail, the heavy hit-stop, the body stretches on the swing.")] private MeleeWeight weight = MeleeWeight.Light;
        [SerializeField, Tooltip("What it is made of: the burst of bits and the impact sound.")] private MeleeStuff stuff = MeleeStuff.Plastic;
        [SerializeField, Tooltip("A monster this knocks out flies off at this speed, forward and up, units a second at scale 1 (MeleeFeel > Launch On). Zero = it drops where it stood.")] private Vector2 launch;
        [SerializeField, Min(0f), Tooltip("How much a loose thing it knocks spins (1 = MeleeFeel's Tumble).")] private float tumble = 1f;
        [Header("Charge (hold Fire; D-0258)")]
        [SerializeField, Min(0f), Tooltip("Seconds of holding Fire to a full charge (a home run). 0 = no charge: a press swings at once.")] private float chargeSeconds;
        [SerializeField, Min(0f), Tooltip("Let go sooner than this and it is a plain swing (with its windup).")] private float chargeMinimum = 0.15f;
        [SerializeField, Min(1f), Tooltip("A full charge's damage, times the plain swing's (in between, in proportion).")] private float chargeDamage = 2.5f;
        [SerializeField, Min(1f), Tooltip("A full charge's shove, times the plain swing's.")] private float chargeKnock = 2.5f;
        [SerializeField, Tooltip("A full charge's launch, forward and up, units a second at scale 1 (in between, from Launch toward this).")] private Vector2 chargeLaunch = new Vector2(16f, 11f);

        private readonly Collider[] _overlap = new Collider[32];
        private readonly HashSet<Object> _struck = new HashSet<Object>();
        private readonly RaycastHit[] _los = new RaycastHit[8];
        private readonly MeleeHits _hits = new MeleeHits();
        private float _t = -1f;     // seconds into the swing; < 0 = idle
        private float _frozenUntil; // hit-stop: game time without the feel, real time with it
        private bool _frozenReal;
        // D-0258
        private MeleeFeelSettings _feel;
        private MeleeJuice _juice;
        private Vector3 _forward;   // the way this swing goes (the aim pull's), fixed at its start
        private bool _aimed;
        private float _queuedAt = -10f;
        private int _chain;
        private bool _finisher;
        private float _power;       // 0 = a plain swing, 1 = a full charge
        private bool _charging, _full;
        private float _charge;      // seconds held so far
        private int _heldFrame;
        private Transform _tip;
        private Renderer[] _renderers;
        private Color[] _colours;
        private MaterialPropertyBlock _block;
        private bool _glowing;
        private ParticleSystem _sparkle, _ready;
        // D-0304
        private float _wu;          // this swing's windup, seconds (the finisher's is longer)
        private int _step;          // 0 forehand, 1 backhand, 2 overhead
        private bool _lunged;
        private PlayerMotor _motor;
        private PlayerInput _input;

        private float Total => _wu + active + recovery;
        public override bool Busy => _t >= 0f || _charging;
        /// <summary>D-0258: the swing's windup and active window, when the hit is not yet out (a roll is kept for after).</summary>
        public bool Committed => !_charging && _t >= 0f && _t < _wu + active;
        /// <summary>D-0258: Fire is being held to charge.</summary>
        public bool Charging => _charging;
        public override string HowTo => !string.IsNullOrEmpty(base.HowTo) || chargeSeconds <= 0f ? base.HowTo : "Hold <b>Fire</b> to charge, let go to swing";

        private bool FeelOn => _feel != null && _feel.feelOn;
        private bool ShapeOn => FeelOn && _feel.swingShapeOn;   // D-0304
        private MeleeJuice Juice => _juice != null ? _juice : (_juice = Holder != null ? MeleeJuice.Of(Holder) : null);

        /// <summary>Raised as a swing starts (online: NetCombat has the other PCs play it on this player's copy, D-0130).</summary>
        public static event System.Action<MeleeWeapon> Swung;

        protected override void Awake()
        {
            base.Awake();
            _feel = MeleeFeelSettings.Load();
            _wu = windup;
            _tip = transform.Find("Muzzle");
            if (_tip == null) _tip = transform;
        }

        public override void TriggerPressed()
        {
            if (Holder == null) return;
            if (_charging) return;
            if (_t >= 0f)
            {
                // D-0258: a press during a swing is kept; it swings again from the recovery (Update).
                if (FeelOn && _feel.bufferSeconds > 0f) _queuedAt = Time.time;
                return;
            }
            Press(false);
        }

        /// <summary>Fire is held this frame (WeaponHolder): a charge goes on while it is.</summary>
        public override void TriggerHeld() => _heldFrame = Time.frameCount;

        /// <summary>A press: a charge weapon starts charging, anything else swings at once. <paramref name="chained"/>: it
        /// came from a press kept during the last swing.</summary>
        private void Press(bool chained)
        {
            _chain = chained ? _chain + 1 : 1;
            if (chargeSeconds > 0f)
            {
                _charging = true; _full = false; _charge = 0f;
                _heldFrame = Time.frameCount;
                if (FeelOn && Juice != null) Juice.Cue(_feel.chargeRise);
                Sparkle(true);
                return;
            }
            Swing(0f, false);
        }

        /// <summary>The swing itself: from the start, or (<paramref name="fromTop"/>, a charge let go) from the top of the
        /// windup it was held at. <paramref name="power"/>: the charge, 0..1.</summary>
        private void Swing(float power, bool fromTop)
        {
            _power = Mathf.Clamp01(power);
            _struck.Clear();
            _finisher = FeelOn && chargeSeconds <= 0f && _feel.finisherEvery > 1 && _chain % _feel.finisherEvery == 0;
            // D-0304: the finisher winds up longer; a chain alternates forehand and backhand, its finisher overhead.
            _wu = !fromTop && _finisher && ShapeOn ? windup * Mathf.Max(1f, _feel.finisherWindup) : windup;
            _step = ShapeOn && _feel.comboPoses && chargeSeconds <= 0f ? (_finisher ? 2 : (_chain - 1) % 2) : 0;
            _lunged = false;
            _t = fromTop ? _wu : 0f;
            _aimed = false;
            // A charge let go: the body turns to where the camera looks now (it was turned at the press, and the view may
            // have moved while it charged), as a press turns it (WeaponHolder).
            if (fromTop && !Holder.FirstPerson && !Holder.AimsInSideView)
            {
                Vector3 look = Vector3.ProjectOnPlane(Holder.AimForward, Vector3.up);
                if (look.sqrMagnitude > 1e-6f) Holder.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
            }
            if (FeelOn)
            {
                float body = Mathf.Max(0.01f, Scale * 1.8f);   // the toy is 1.8 tall at scale 1
                _forward = MeleeAssist.Pull(Holder.AttackOrigin, Holder.AttackForward, body);
                _aimed = true;
                // Third person: the body turns with the pull, so the swing is seen going there.
                Vector3 flat = Vector3.ProjectOnPlane(_forward, Vector3.up);
                if (!Holder.FirstPerson && flat.sqrMagnitude > 1e-6f) Holder.transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
            }
            Holder.PlayClip(swingClip, WhooshPitch());
            if (FeelOn && Juice != null)
            {
                bool heavy = weight == MeleeWeight.Heavy || _power > 0f || _finisher;
                bool homeRun = _power >= FullShare;
                Juice.Trail(_tip, true, heavy, homeRun);
                if (heavy) Juice.Stretch(homeRun);
            }
            Swung?.Invoke(this);
        }

        private float WhooshPitch() => weight == MeleeWeight.Heavy ? Random.Range(0.8f, 0.9f) : Random.Range(1.1f, 1.2f);

        public override void Cancel()
        {
            bool was = _t >= 0f || _charging;
            _t = -1f; _struck.Clear();
            _charging = false; _full = false; _charge = 0f;
            _queuedAt = -10f;
            _frozenUntil = 0f;
            Glow(0f);
            Sparkle(false);
            if (was && _juice != null) _juice.Trail(_tip, false);
        }

        /// <summary>Another player's swing, on the copy in their hand on this PC (D-0130): the same moves and swing sound,
        /// no hit (their PC does the hitting). A copy's own Update does not run, so its holder steps it (StepLook). One
        /// already under way starts over.</summary>
        public void SwingLook()
        {
            _t = 0f;
            _wu = windup; _step = 0;   // D-0304: a copy plays the plain swing
            _struck.Clear();
            if (Holder != null) Holder.PlayClip(swingClip, WhooshPitch());
        }

        /// <summary>One step of a swing on a copy: the time only, no hit and no hit-stop.</summary>
        public void StepLook(float deltaTime)
        {
            if (_t < 0f) return;
            _t += deltaTime;
            if (_t >= Total) _t = -1f;
        }

        /// <summary>D-0268: the second hand holds the handle too (Two Hand Grip).</summary>
        public bool TwoHandGrip => twoHandGrip;
        /// <summary>D-0268: how far below the main hand the second hand holds, metres at scale 1.</summary>
        public float SecondHandBelow => secondHandBelow;

        public override Quaternion PoseRotation
        {
            get
            {
                if (_charging)
                {
                    // Reared back at the top of the windup, shaking harder as it charges.
                    float share = ChargeShare;
                    Vector3 held = Vector3.Lerp(Vector3.zero, windupPose, Smooth(_charge / Mathf.Max(0.001f, windup)));
                    if (FeelOn && _feel.chargeShake > 0f)
                    {
                        float a = _feel.chargeShake * share, w = Time.time * _feel.chargeShakeRate;
                        held += new Vector3(Mathf.Sin(w * 1.3f) * a, Mathf.Sin(w) * a, Mathf.Sin(w * 0.7f) * a * 0.5f);
                    }
                    return Quaternion.Euler(held);
                }
                if (_t < 0f) return Quaternion.identity;
                Vector3 e;
                Vector3 wind = WindPose, follow = FollowPose;
                bool shape = ShapeOn;
                float wu = Mathf.Max(0.001f, _wu);
                if (_t < _wu) e = Vector3.LerpUnclamped(Vector3.zero, wind, shape ? Back(_t / wu, _feel.windupOvershoot) : Smooth(_t / wu));
                else if (_t < _wu + active) e = Vector3.Lerp(wind, follow, shape ? Snap((_t - _wu) / Mathf.Max(0.001f, active)) : Smooth((_t - _wu) / Mathf.Max(0.001f, active)));
                else e = Vector3.Lerp(follow, Vector3.zero, Smooth((_t - _wu - active) / Mathf.Max(0.001f, recovery)));
                return Quaternion.Euler(e);
            }
        }

        private float ChargeShare => chargeSeconds > 0f ? Mathf.Clamp01(_charge / chargeSeconds) : 0f;

        private static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        /// <summary>D-0304: Penner's back ease: past 1 near the end, then settling on 1 (the rear-back of a wind-up).
        /// <paramref name="over"/> 0.18 peaks about a tenth past.</summary>
        private static float Back(float x, float over)
        {
            x = Mathf.Clamp01(x);
            float c = Mathf.Max(0f, over) * 9f;   // 0.18 gives Penner's own 1.62
            float u = x - 1f;
            return 1f + (c + 1f) * u * u * u + c * u * u;
        }

        /// <summary>D-0304: fast at the start, easing into the end (the strike snaps out of the wind-up).</summary>
        private static float Snap(float x) { x = 1f - Mathf.Clamp01(x); return 1f - x * x * x; }

        /// <summary>D-0304: this swing's wind-up pose: the weapon's own (forehand), mirrored (backhand), or lifted straight
        /// over the head (the finisher).</summary>
        private Vector3 WindPose =>
            _step == 1 ? new Vector3(windupPose.x, -windupPose.y, -windupPose.z)
            : _step == 2 ? new Vector3(-Mathf.Abs(windupPose.x) * _feel.overheadLift, 0f, windupPose.z)
            : windupPose;

        /// <summary>D-0304: this swing's follow-through pose (as Wind Pose).</summary>
        private Vector3 FollowPose =>
            _step == 1 ? new Vector3(followPose.x, -followPose.y, -followPose.z)
            : _step == 2 ? new Vector3(Mathf.Abs(followPose.x) * _feel.overheadDrop, 0f, followPose.z)
            : followPose;

        private void Update()
        {
            if (Holder == null) return;
            if (_charging) { Charge(); return; }
            if (_t < 0f) return;
            if ((_frozenReal ? Time.unscaledTime : Time.time) < _frozenUntil) return;   // hit-stop
            _t += Time.deltaTime;
            if (_t >= _wu && !_lunged) { _lunged = true; Lunge(); }   // D-0304: the step goes with the strike
            if (_t >= _wu && _t <= _wu + active) Strike();
            // D-0258: a press kept from this swing swings again from the recovery.
            if (FeelOn && _feel.bufferSeconds > 0f && Time.time - _queuedAt <= _feel.bufferSeconds && _t >= _wu + active + recovery * _feel.swingChainFrom)
            {
                _queuedAt = -10f;
                if (_juice != null) _juice.Trail(_tip, false);
                _t = -1f;
                Press(true);
                return;
            }
            // D-0304: moving cuts the recovery short once the hit is out (a press kept for the next swing waits for it above).
            bool kept = FeelOn && _feel.bufferSeconds > 0f && Time.time - _queuedAt <= _feel.bufferSeconds;
            if (!kept && FeelOn && _feel.moveCancelOn && _t >= _wu + active + recovery * _feel.moveCancelFrom && Moving())
            {
                _t = -1f;
                if (_juice != null) _juice.Trail(_tip, false);
                return;
            }
            if (_t >= Total)
            {
                _t = -1f;
                if (_juice != null) _juice.Trail(_tip, false);
            }
        }

        /// <summary>D-0304: the step into the strike: a push forward along the swing (on the ground only), bigger for a
        /// finisher or a charged swing, small when something to hit is already in reach.</summary>
        private void Lunge()
        {
            if (!FeelOn || !_feel.lungeOn || _feel.lungeSpeed <= 0f) return;
            if (_motor == null) _motor = Holder.GetComponentInParent<PlayerMotor>();
            if (_motor == null || !_motor.isActiveAndEnabled || !_motor.Grounded) return;
            Vector3 forward = _aimed ? _forward : Holder.AttackForward;
            Vector3 flat = Vector3.ProjectOnPlane(forward, Vector3.up);
            if (flat.sqrMagnitude < 1e-6f) return;
            flat.Normalize();
            float scale = Scale;
            float speed = _feel.lungeSpeed * scale * (_finisher || _power > 0f ? _feel.finisherLunge : 1f);
            if (SomethingInReach(Holder.AttackOrigin + forward * (reach * scale), hitRadius * scale)) speed *= _feel.lungeInReach;
            if (speed > 0f) _motor.Knock(flat * speed);
        }

        /// <summary>D-0304: something with health (not the holder) inside the swing's sphere now.</summary>
        private bool SomethingInReach(Vector3 centre, float radius)
        {
            int count = Physics.OverlapSphereNonAlloc(centre, radius, _overlap, hitMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider c = _overlap[i];
                if (Holder.IsSelf(c.transform) || c.transform.IsChildOf(transform)) continue;
                Damageable d = Damageable.Find(c);
                if (d != null && !d.Dead) return true;
            }
            return false;
        }

        /// <summary>D-0304: the holder's player is pushing the move keys or stick past Move Cancel Input.</summary>
        private bool Moving()
        {
            if (_input == null) _input = Holder.GetComponentInParent<PlayerInput>();
            if (_input == null || !_input.isActiveAndEnabled) return false;
            float least = _feel.moveCancelInput;
            return _input.Move.sqrMagnitude >= least * least;
        }

        /// <summary>A charge under way: it builds while Fire is held (the bat rears back, shakes, glows, sparkles, the pad
        /// hums; full: a pop and a chime) and swings when Fire is let go.</summary>
        private void Charge()
        {
            if (Holder.Locked) { Cancel(); return; }   // a hit reaction, a roll: the charge is lost, not swung
            if (Time.frameCount - _heldFrame > 1)
            {
                // Let go: held long enough, it swings from the top with the charge; a tap is a plain swing.
                float held = _charge;
                float share = ChargeShare;
                _charging = false;
                Glow(0f);
                Sparkle(false);
                if (held < chargeMinimum) Swing(0f, false);
                else Swing(Mathf.Max(share, 0.01f), true);
                return;
            }
            _charge += Time.deltaTime;
            float s = ChargeShare;
            if (!FeelOn) return;
            Glow(s * _feel.chargeGlowShare);
            if (Juice != null) Juice.ChargeHum(s);
            if (!_full && s >= FullShare)
            {
                _full = true;
                if (Juice != null) Juice.Cue(_feel.chargeFull);
                Pop();
            }
        }

        private void Strike()
        {
            float scale = Scale;
            Vector3 origin = Holder.AttackOrigin;
            Vector3 forward = _aimed ? _forward : Holder.AttackForward;
            Vector3 centre = origin + forward * (reach * scale);
            int count = Physics.OverlapSphereNonAlloc(centre, hitRadius * scale, _overlap, hitMask, QueryTriggerInteraction.Ignore);
            Vector3 flat = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            if (flat.sqrMagnitude < 0.5f) flat = forward;
            // D-0258: a charge and a finisher take and shove more; the launch grows toward the charge's.
            float hitDamage = damage * Mathf.Lerp(1f, chargeDamage, _power) * (_finisher ? _feel.finisherDamage : 1f);
            float shoveScale = Mathf.Lerp(1f, chargeKnock, _power) * (_finisher ? _feel.finisherShove : 1f);
            Vector2 fly = Vector2.Lerp(launch, chargeLaunch, _power) * scale;
            Vector3 flyWay = flat * fly.x + Vector3.up * fly.y;
            float spin = tumble * (1f + _power * 2f);
            _hits.Clear();
            for (int i = 0; i < count; i++)
            {
                var col = _overlap[i];
                if (Holder.IsSelf(col.transform) || col.transform.IsChildOf(transform)) continue;
                var health = Damageable.Find(col);
                var body = col.attachedRigidbody;
                Object key = health != null ? health : (Object)body;
                if (key == null || !_struck.Add(key)) continue;
                Vector3 at = ColliderPoint.Nearest(col, origin);
                Vector3 to = at - origin;
                if (to.sqrMagnitude > 1e-6f && Vector3.Dot(to.normalized, forward) < minFacing) { _struck.Remove(key); continue; }
                if (Blocked(origin, at, col)) { _struck.Remove(key); continue; }
                Vector3 shove = (flat * (knockback * scale) + Vector3.up * (knockup * scale)) * shoveScale;
                if (health != null) MeleeStrike.Hit(health, hitDamage, shove, at, Holder.transform, flyWay, spin, _hits);
                else MeleeStrike.Shove(col, shove, at, spin, _hits);
            }
            if (_hits.Count <= 0) return;
            if (FeelOn && Juice != null)
            {
                MeleeClass kind = _power >= FullShare ? MeleeClass.HomeRun : _finisher ? MeleeClass.Finisher
                    : weight == MeleeWeight.Heavy || _power > 0f ? MeleeClass.Heavy : MeleeClass.Jab;
                float stop = Juice.Landed(_hits, kind, stuff);
                if (stop > 0f) { _frozenUntil = Time.unscaledTime + stop; _frozenReal = true; }
                return;
            }
            if (hitStop > 0f) { _frozenUntil = Time.time + hitStop; _frozenReal = false; }
            Holder.PlayClip(hitClip, 1f);
            Holder.Punch(new Vector2(-2f, 1.5f));
        }

        /// <summary>True if a wall stands between the swing and the target.</summary>
        private bool Blocked(Vector3 from, Vector3 to, Collider target)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len < 1e-4f) return false;
            int n = Physics.RaycastNonAlloc(from, d / len, _los, len, Layers.Seen(hitMask), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var t = _los[i].transform;
                if (Holder.IsSelf(t) || t.IsChildOf(transform) || _los[i].collider == target) continue;
                if (target.attachedRigidbody != null && _los[i].rigidbody == target.attachedRigidbody) continue;
                if (Damageable.Find(_los[i].collider) == Damageable.Find(target) && Damageable.Find(target) != null) continue;
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------------------------------------ the charge's look (D-0258)

        /// <summary>Pulls the weapon's own colour toward Charge Glow by <paramref name="share"/> (0 = its own colour again).</summary>
        private void Glow(float share)
        {
            if (share <= 0f)
            {
                if (!_glowing) return;
                _glowing = false;
                if (_renderers != null) foreach (Renderer r in _renderers) if (r != null) r.SetPropertyBlock(null);
                return;
            }
            if (_renderers == null)
            {
                var all = new List<Renderer>();
                foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                    if (!(r is ParticleSystemRenderer) && !(r is TrailRenderer) && r.sharedMaterial != null && r.sharedMaterial.HasProperty(BaseColorId)) all.Add(r);
                _renderers = all.ToArray();
                _colours = new Color[_renderers.Length];
                for (int i = 0; i < _renderers.Length; i++) _colours[i] = _renderers[i].sharedMaterial.GetColor(BaseColorId);
                _block = new MaterialPropertyBlock();
            }
            _glowing = true;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                _block.Clear();
                _block.SetColor(BaseColorId, Color.Lerp(_colours[i], _feel.chargeGlow, Mathf.Clamp01(share)));
                _renderers[i].SetPropertyBlock(_block);
            }
        }

        /// <summary>The sparkles at the tip while charging (made the first time, under the tip).</summary>
        private void Sparkle(bool on)
        {
            if (!on) { if (_sparkle != null) _sparkle.Stop(true, ParticleSystemStopBehavior.StopEmitting); return; }
            if (!FeelOn) return;
            if (_sparkle == null) _sparkle = Effect(_feel.chargeSparkle, "ChargeSparkle (D-0258)");
            if (_sparkle == null) return;
            Size(_sparkle, _feel.chargeSparkle.size);
            _sparkle.Play(true);
        }

        /// <summary>The pop at the tip when the charge is full.</summary>
        private void Pop()
        {
            if (_ready == null) _ready = Effect(_feel.chargeReady, "ChargeReady (D-0258)");
            if (_ready == null) return;
            Size(_ready, _feel.chargeReady.size);
            _ready.Play(true);
        }

        private ParticleSystem Effect(MeleeFeelSettings.Burst b, string name)
        {
            if (b == null || b.prefab == null || b.size <= 0f) return null;
            ParticleSystem ps = Instantiate(b.prefab, _tip, false);
            ps.name = name;
            ps.transform.localPosition = Vector3.zero;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        /// <summary>World size <paramref name="size"/> times the holder's, against the tip's own scale.</summary>
        private void Size(ParticleSystem ps, float size)
        {
            Transform parent = ps.transform.parent;
            Vector3 p = parent != null ? parent.lossyScale : Vector3.one;
            float want = size * Scale;
            ps.transform.localScale = new Vector3(want / Mathf.Max(1e-5f, p.x), want / Mathf.Max(1e-5f, p.y), want / Mathf.Max(1e-5f, p.z));
        }

        private void OnDisable()
        {
            // Put away, dropped or switched off mid-charge: the colour and the sparkles go back.
            if (_charging) Cancel();
            Glow(0f);
        }
    }
}
