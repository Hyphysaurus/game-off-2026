using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The double jump (D-0582), kept for later in the game since D-0350: a pair of spring shoes, for sale at the cul-de-sac's yard sale. Once found
    /// (SpringPickup), a Jump press in the air jumps once more; the press after that is the plane's again, as it was. One jump each time off the
    /// ground; a wall, a bounce pad, a rope or a line winds them up again. Toy size only: they are toy shoes. PlayerMotor asks this after the wall
    /// kick and before the plane. In the flat zones too. Kept in the save slot as the plane and the hook are. Added to every player by the
    /// Shifter. Numbers: Resources/SpringShoes.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMotor))]
    public sealed class SpringShoes : MonoBehaviour
    {
        private const string SaveKey = "item:spring-shoes";   // cleared along with the slot's other finds (SaveGame.Clear)

        private SpringShoesSettings _s; private PlayerMotor _motor; private Shifter _shifter; private PlayerBody _body; private Animator _boned; private Transform _left, _right;
        private Transform[] _coils; private bool _free, _party, _slotOwned, _used; private bool? _live; private int _slot = -1; private float _at = -100f; private AudioSource _ear; private CharacterController _capsule;

        /// <summary>When the last second jump was (Time.time), and how many there were.</summary>
        public float LastTime => _at;
        public int Count { get; private set; }
        public SpringShoesSettings Settings => _s;
        /// <summary>The player has them: their slot's, or a local grant (the console, a party, the Workshop's loan).</summary>
        public bool Owned => _s != null && (_free || (_live ?? (_slotOwned && UsesSlot)));
        private bool UsesSlot => Application.isPlaying && !_free && !_party && !NetSession.InParty && PartyJoin.Current == null;
        /// <summary>The second jump is there to be used.</summary>
        public bool Wound => !_used;

        private void Awake()
        {
            _s = SpringShoesSettings.Load(); _motor = GetComponent<PlayerMotor>(); TryGetComponent(out _shifter); TryGetComponent(out _body);
            string scene = gameObject.scene.name; _free = scene == TitleMenu.WorkshopScene; _party = scene == NetSession.PartyScene || GetComponentInParent<NetPlayer>() != null;
        }

        private void OnEnable() { _motor.DoubleJump = TryJump; _motor.HopsOver = HopsOver; _motor.Landed += OnLanded; LaunchPad.Launched += OnPad; SaveGame.Changed += OnSave; OnSave(); }
        private void OnDisable() { if (_motor.DoubleJump == (System.Func<bool>)TryJump) _motor.DoubleJump = null; if (_motor.HopsOver == (System.Func<Vector3, bool>)HopsOver) _motor.HopsOver = null; _motor.Landed -= OnLanded; LaunchPad.Launched -= OnPad; SaveGame.Changed -= OnSave; Show(false); }

        // ---------- having them ----------

        public void Give()
        {
            if (_s == null || Owned) return; SetOwned(true); if (UsesSlot) SaveGame.MarkSeen(SaveGame.Slot, SaveKey); Boing(1f);
            if (TryGetComponent(out ShiftCharge charge)) charge.ShowHint(string.Format(_s.gotWords, DrivingHud.UsingPad() ? "A" : "Jump"), ToastKind.Got, _s.gotTitle);
        }

        /// <summary>Changes it live, without the save (the console, New Game's reset).</summary>
        public void SetOwned(bool owned) => _live = owned;
        internal void RestoreSlotOwnership(int slot) => Read(slot, true);
        private void OnSave() => Read(SaveGame.Slot, false);
        private void Read(int slot, bool force) { if (!UsesSlot) return; bool owned = SaveGame.Seen(slot, SaveKey); if (!force && _slot == slot && _slotOwned == owned) return; _slot = slot; _slotOwned = owned; _live = null; }

        // ---------- the jump ----------

        private void OnLanded(float speed) => _used = false;
        private void OnPad(LaunchPad pad, Shifter who, bool firstPerson) { if (who != null && who == _shifter) _used = false; }

        /// <summary>The motor asks on a Jump press in the air, past the coyote time, not on a line and not under the plane. True: it jumped.</summary>
        private bool TryJump()
        {
            if (!Owned || _used || _motor.AirTime < _s.after || _shifter != null && (_shifter.Size != ShiftSize.Toy || _shifter.Shifting) || !GameMode.OnFoot || Time.timeScale <= 0f) return false;
            float s = Mathf.Max(1e-4f, _motor.Scale); if (_motor.Velocity.y < -_s.tooFast * s || _motor.InAssistedStairwayDrop) return false;
            _used = true; _at = Time.time; Count++; _motor.AirHop(_s.height); Boing(Random.Range(0.94f, 1.08f));
            if (_s.puffEffect != null) MiniGameBursts.Play(_s.puffEffect, transform.position, _s.puff * s);
            return true;
        }

        /// <summary>Pushing this way there is something in front, and as high as the springs go there is nothing: a step, a box, a tin. The
        /// second jump takes the toy over it; without this the wall kick would throw it back off every step.</summary>
        private bool HopsOver(Vector3 wish)
        {
            if (!Owned || _used) return false; wish.y = 0f; if (wish.sqrMagnitude < 0.16f) return false; wish.Normalize(); if (_capsule == null && !TryGetComponent(out _capsule)) return false;
            float s = Mathf.Max(1e-4f, _motor.Scale), r = _capsule.radius * s * 0.9f; Vector3 low = transform.position + Vector3.up * (r + 0.1f * s), high = transform.position + Vector3.up * Mathf.Max(_capsule.height * s - r, r + 0.12f * s), up = Vector3.up * (_s.height * 0.94f * s);
            return Ahead(low, high, r, wish, 0.7f * s) && !Ahead(low + up, high + up, r, wish, 1.1f * s);
        }
        private bool Ahead(Vector3 low, Vector3 high, float r, Vector3 way, float reach) => Physics.CapsuleCast(low, high, r, way, out RaycastHit hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(transform);

        private void Boing(float pitch)
        {
            if (_s.boings.Length == 0) return; AudioClip c = _s.boings[Random.Range(0, _s.boings.Length)]; if (c == null) return;
            if (_ear == null) { _ear = gameObject.AddComponent<AudioSource>(); _ear.playOnAwake = false; _ear.spatialBlend = 0f; }
            _ear.pitch = pitch; _ear.PlayOneShot(c, _s.loud);
        }

        private void Update() { if (_used && (_motor.Grounded || _motor.OnLine || _motor.HoldAt.HasValue)) _used = false; }

        // ---------- the coils under the feet ----------

        private RailGrinder _rail; private Skates _skates;
        private void Show(bool on) { if (_coils != null) foreach (Transform c in _coils) if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }

        private void LateUpdate()
        {
            if (_s == null || _s.coil == null || _s.coilMaterial == null) return;
            if (Owned && _rail == null) TryGetComponent(out _rail); if (Owned && _skates == null) TryGetComponent(out _skates); if (_skates != null && _skates.Shown) { Show(false); return; }
            if (_rail != null && _rail.Riding && GrindSettings.Load() is GrindSettings grind && grind.showShoes)
            { Show(false); return; }
            bool on = Owned && (_shifter == null || _shifter.Size == ShiftSize.Toy) && Feet(); Show(on); if (!on) return; if (_coils == null) Make();
            float s = Mathf.Max(1e-4f, _motor.Scale), t = (Time.time - _at) / Mathf.Max(0.05f, _s.seconds);
            float out_ = t < 1f ? Mathf.Lerp(_s.walks, _s.shootsOut, Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI)) + Mathf.Sin(t * 34f) * 0.05f * (1f - t) : _s.walks;
            for (int i = 0; i < 2; i++)
            {
                float up = _plant != null && _plant.Ground(i == 0, out float under) ? under : transform.position.y;   // a foot on a lower stair has its coil there (D-0614)
                Transform foot = i == 0 ? _left : _right; Vector3 at = foot.position; at.y = Mathf.Max(up + 0.03f * s, at.y - 0.085f * s);
                // on the ground the coil is squeezed flat under the sole, in the air it hangs out
                float long_ = _motor.Grounded ? Mathf.Min(out_, Mathf.Max(0.02f, (at.y - up) / s)) : out_;
                _coils[i].SetPositionAndRotation(at, Quaternion.Euler(0f, transform.eulerAngles.y, 0f)); _coils[i].localScale = new Vector3(_s.wide * s, long_ * s, _s.wide * s);
            }
        }

        private FootPlant _plant;

        private bool Feet()
        {
            Animator body = _body != null && _body.Animator != null ? _body.Animator : _boned != null ? _boned : GetComponentInChildren<Animator>(); if (body == null || !body.isHuman) return false;
            if (body != _boned || _left == null) { _boned = body; body.TryGetComponent(out _plant); _left = body.GetBoneTransform(HumanBodyBones.LeftFoot); _right = body.GetBoneTransform(HumanBodyBones.RightFoot); }
            return _left != null && _right != null && body.isActiveAndEnabled;
        }

        /// <summary>Loose from the player (BodyFade fades what is under it, a shift scales it): they are put under the feet every frame.</summary>
        private void Make()
        {
            _coils = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                var on = new GameObject("Spring shoe") { hideFlags = HideFlags.DontSave }; _coils[i] = on.transform;
                var coil = new GameObject("Coil", typeof(MeshFilter), typeof(MeshRenderer)); coil.transform.SetParent(on.transform, false); coil.transform.localPosition = Vector3.down; coil.GetComponent<MeshFilter>().sharedMesh = _s.coil; coil.GetComponent<MeshRenderer>().sharedMaterial = _s.coilMaterial;
            }
        }

        private void OnDestroy() { if (_coils != null) foreach (Transform c in _coils) if (c != null) Destroy(c.gameObject); }
    }
}
