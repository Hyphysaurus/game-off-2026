using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0608, his "Borrow the DK Bananza npc behavior" and "they flop, get up and complain": a house character answers being hit. A fist
    /// gets a fist bump back (PlayerStrike asks Bump). A shot, a blast, a bat or a car knocks it floppy (ToyRagdoll); it lies a moment, its
    /// bones blend from how it fell into the get-up clip, and it says something. Nothing hurts it: its Damageable hands every hit here.
    /// One that stands about walks back to its spot, one that strolls picks its round up again, and one thrown too far pops back.
    /// HouseCharacter puts this on as it wakes. Scenery like its owner: each PC runs its own. Resources/CharacterFlop.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterFlop : MonoBehaviour
    {
        public const string GetUpState = "GetUp", BumpState = "Bump";
        private static readonly int GetUp = Animator.StringToHash(GetUpState), BumpHash = Animator.StringToHash(BumpState), Idle = Animator.StringToHash(HouseCharacter.IdleState), Walking = Animator.StringToHash(CharacterStroll.WalkingBool);
        private const float LyingAt = 0.1f;   // the fall played backwards: here the body lies still (PlayerPortBuilder.WakeStartAt)

        private enum Phase { Up, Down, Rising, WalkingHome }

        private CharacterFlopSettings _s; private HouseCharacter _house; private CharacterStroll _stroll; private Animator _anim; private ToyRagdoll _rag;
        private Phase _phase; private float _at, _landed = -1f, _bumped = -10f, _said = -100f;
        private Vector3 _home; private Quaternion _homeFacing;
        private Transform _by, _hips; private Transform[] _bones; private Quaternion[] _fell; private Vector3 _fellHips; private Quaternion _fellHipsTurn;
        private AnimatorCullingMode _culling; private int _nextLine;
        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        /// <summary>True from the knock until it stands again.</summary>
        public bool Floored => _phase == Phase.Down || _phase == Phase.Rising;

        /// <summary>Puts it on <paramref name="house"/> (nothing with the settings off or missing).</summary>
        public static void On(HouseCharacter house)
        {
            CharacterFlopSettings s = CharacterFlopSettings.Load(); if (s == null || house.GetComponent<CharacterFlop>() != null) return;
            if (!house.TryGetComponent(out Damageable health)) health = house.gameObject.AddComponent<Damageable>();
            var f = house.gameObject.AddComponent<CharacterFlop>(); f._s = s; f._house = house; health.Relay = f.Hit;
        }

        private void Start()
        {
            _stroll = GetComponent<CharacterStroll>(); _anim = GetComponentInChildren<Animator>();
            _home = transform.position; _homeFacing = transform.rotation;
            _hips = _anim != null && _anim.isHuman ? _anim.GetBoneTransform(HumanBodyBones.Hips) : null;
            if (_hips == null) return;
            _bones = _hips.GetComponentsInChildren<Transform>(true); _fell = new Quaternion[_bones.Length];
        }

        private float Size => Mathf.Max(1e-3f, Mathf.Abs(transform.lossyScale.y));

        // ---------- hit ----------

        /// <summary>Every hit on it comes here and stops here. True: it counts (the shooter's marker shows).</summary>
        private bool Hit(DamageInfo hit)
        {
            if (_bones == null || !isActiveAndEnabled) return false;
            ToyPopSettings numbers = ToyPopSettings.Load(); if (numbers == null) return false;
            Vector3 from; float push;
            if (Grenade.Blasting) { from = Grenade.BlastAt; push = Grenade.BlastPush; }
            else
            {
                Vector3 way = Vector3.ProjectOnPlane(hit.Knock, Vector3.up); if (way.sqrMagnitude < 1e-6f) way = -transform.forward;
                from = transform.position - way.normalized * Size; push = hit.Knock.magnitude;
            }
            push = Mathf.Clamp(push * _s.fling, _s.flingLimits.x * Size, _s.flingLimits.y * Size);
            _by = hit.Source;
            if (_phase == Phase.Down) { _rag.Shove((transform.position - from).normalized * (push * 0.4f) + Vector3.up * (push * 0.3f), hit.Point); _landed = -1f; return true; }
            if (_phase == Phase.Rising) _anim.cullingMode = _culling;
            Busy(true);
            _rag = ToyRagdoll.Of(this);
            if (!_rag.Go(from, push, numbers)) { Busy(false); return false; }
            _phase = Phase.Down; _landed = -1f; Sound(_s.downClips, _s.volume);
            return true;
        }

        /// <summary>A player's fist met it at <paramref name="at"/>: it gives one back. False while it is on the floor.</summary>
        public bool Bump(Transform who, Vector3 at)
        {
            if (_phase == Phase.Down || _phase == Phase.Rising || !isActiveAndEnabled || Time.time - _bumped < 0.35f) return false;
            _bumped = Time.time; _by = who; _house.Attend(who);
            if (Has(BumpHash)) _anim.CrossFade(BumpHash, 0.08f, 0, _s.bumpFrom);
            MiniGameBursts.Play(_s.bumpStar, at, _s.bumpStarSize * Size); Sound(_s.bumpClips, _s.bumpVolume); LightRumble.Kick(0.4f, 0.08f);
            if (Time.time - _said >= _s.bumpLineEvery) Say(_s.bumpLines);
            return true;
        }

        // ---------- over time ----------

        private void Update()
        {
            switch (_phase)
            {
                case Phase.Up:
                    if (Time.time - _bumped < 0.3f && _by != null) TurnTo(_by.position - transform.position, 720f);
                    return;
                case Phase.Down:
                    if (_rag.Flying) { _landed = -1f; return; }
                    if (_landed < 0f) _landed = Time.time;
                    if (Time.time - _landed >= _s.lieSeconds) Rise();
                    return;
                case Phase.Rising:
                    if (Time.time - _at < _s.riseSeconds) return;
                    _anim.cullingMode = _culling; _anim.CrossFadeInFixedTime(Idle, 0.2f, 0);
                    _house.Facing = transform.rotation; Busy(false); Sound(_s.upClips, _s.volume);
                    if (_by != null) _house.Attend(_by);
                    Say(_s.upLines);
                    _phase = _stroll == null && (transform.position - _home).sqrMagnitude > 0.1f * Size * Size ? Phase.WalkingHome : Phase.Up;
                    return;
                case Phase.WalkingHome:
                    WalkHome();
                    return;
            }
        }

        private void WalkHome()
        {
            Vector3 way = _home - transform.position; way.y = 0f;
            bool there = (transform.position - _home).sqrMagnitude < 0.01f, steps = !there && _house.Target == null;
            if (steps && way.sqrMagnitude > 1e-4f) { Quaternion want = Quaternion.LookRotation(way); _house.Facing = want; steps = Quaternion.Angle(transform.rotation, want) < 40f; }
            if (steps) transform.position = Vector3.MoveTowards(transform.position, _home, _s.walkHome * Size * Time.deltaTime);
            if (Has(Idle)) _anim.SetBool(Walking, steps);
            if (there) { _house.Facing = _homeFacing; _phase = Phase.Up; }
        }

        /// <summary>From lying as it fell to its feet: its own object is brought to where the body lies, facing the way the head points, the
        /// get-up starts from lying down, and LateUpdate blends the bones over.</summary>
        private void Rise()
        {
            Transform head = _anim.GetBoneTransform(HumanBodyBones.Head);
            _fellHips = _hips.position; _fellHipsTurn = _hips.rotation;
            for (int i = 0; i < _bones.Length; i++) _fell[i] = _bones[i].localRotation;
            Vector3 way = head != null ? Vector3.ProjectOnPlane(head.position - _fellHips, Vector3.up) : transform.forward;
            bool ground = Ground(_fellHips, out Vector3 floor);
            _rag.Undo();
            if (!ground || Mathf.Abs(floor.y - _home.y) > _s.levelLeash * Size || (floor - _home).magnitude > _s.leash * Size) { PopHome(); return; }
            transform.SetPositionAndRotation(floor, way.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(way) : transform.rotation);
            _culling = _anim.cullingMode; _anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;   // the blend reads its pose, seen or not
            if (Has(GetUp)) _anim.Play(GetUp, 0, LyingAt);
            _anim.Update(0f);
            Vector3 off = _fellHips - _hips.position; off.y = 0f; transform.position += off;   // the clip lies beside its own middle
            _phase = Phase.Rising; _at = Time.time;
        }

        private void LateUpdate()
        {
            if (_phase != Phase.Rising) return;
            float k = Mathf.SmoothStep(0f, 1f, (Time.time - _at) / Mathf.Max(0.01f, _s.blendSeconds)); if (k >= 1f) return;
            Vector3 hips = Vector3.Lerp(_fellHips, _hips.position, k); Quaternion turn = Quaternion.Slerp(_fellHipsTurn, _hips.rotation, k);
            for (int i = 0; i < _bones.Length; i++) if (_bones[i] != _hips) _bones[i].localRotation = Quaternion.Slerp(_fell[i], _bones[i].localRotation, k);
            _hips.SetPositionAndRotation(hips, turn);
        }

        /// <summary>Too far off to walk: a puff where it lay, and it stands at its spot again.</summary>
        private void PopHome()
        {
            Puff(_fellHips); transform.SetPositionAndRotation(_home, _homeFacing); Puff(_home + Vector3.up * Size);
            _house.Facing = _homeFacing; Busy(false); Sound(_s.upClips, _s.volume); Say(_s.upLines); _phase = Phase.Up;
        }

        private void OnDisable()
        {
            if (!Floored || _rag == null) return;
            _rag.Undo(); if (_phase == Phase.Rising) _anim.cullingMode = _culling;
            transform.SetPositionAndRotation(_home, _homeFacing); Busy(false); _phase = Phase.Up;
        }

        // ---------- bits ----------

        /// <summary>While it is on the floor it neither looks about, talks nor walks.</summary>
        private void Busy(bool on)
        {
            if (on && _anim.isInitialized && Has(Idle)) _anim.SetBool(Walking, false);
            _house.enabled = !on; if (_stroll != null) _stroll.enabled = !on;
        }

        private bool Has(int state) => _anim != null && _anim.runtimeAnimatorController != null && _anim.isActiveAndEnabled && _anim.HasState(0, state);

        private void TurnTo(Vector3 way, float speed)
        {
            way.y = 0f; if (way.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), speed * Time.deltaTime);
        }

        /// <summary>The floor under <paramref name="at"/>: the nearest solid thing that is neither itself nor loose.</summary>
        private bool Ground(Vector3 at, out Vector3 floor)
        {
            floor = at; float near = float.MaxValue;
            int n = Physics.RaycastNonAlloc(at + Vector3.up * (0.5f * Size), Vector3.down, Hits, 4f * Size, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = Hits[i]; if (h.distance >= near || h.transform.IsChildOf(transform) || (h.rigidbody != null && !h.rigidbody.isKinematic)) continue;
                near = h.distance; floor = h.point;
            }
            return near < float.MaxValue;
        }

        private void Say(string[] lines)
        {
            if (lines == null || lines.Length == 0 || _by == null) return;
            _said = Time.time; _house.Speak(_by, lines[_nextLine++ % lines.Length]);
        }

        private void Puff(Vector3 at) => PaintSplats.InScene().Puff(at, Vector3.up, new Color(1f, 0.95f, 0.85f), 14, 2.5f * Size, 0.09f * Size, 0f, 0.45f);

        private void Sound(AudioClip[] clips, float volume)
        {
            if (clips == null || clips.Length == 0) return;
            AudioClip clip = clips[Random.Range(0, clips.Length)]; if (clip != null) PaintSplats.InScene().Play(clip, transform.position, volume);
        }
    }
}
