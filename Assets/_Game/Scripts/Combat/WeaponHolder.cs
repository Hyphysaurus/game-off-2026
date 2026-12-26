using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The player's weapons. Carries up to a few (taken from WeaponPickups with E), shows the one in hand, fires it with
    /// Attack (tap, or hold for automatic), cycles with Previous / Next (1 / 2, or the mouse wheel while one is out), holsters or draws it with X and drops it
    /// with Z, and reloads a blaster with R (Reload keeps the time; an empty gun clicks and reloads by itself; a swap, a
    /// holster, a drop or a move stops it). A heavy gun out slows every step a little (Weapon > Move Speed). Holstered, the hands are empty (the player punches and kicks). Aim (right mouse) is held with a weapon
    /// drawn: the camera comes in and the body faces the aim. The kid's carry wins:
    /// while the Carrier holds something (the flashlight), Attack is the carried thing's and the weapon is put away; in
    /// first person, while the hands hold a prop, Attack throws it instead.
    /// Third person, a blaster (the test room's rule, numbers in WeaponHoldSettings): the gun is fixed in the right hand.
    /// At rest the arm is the animation's and the gun hangs with it. While aim is held, and for a moment after each
    /// shot, the arm comes up and points the gun at the crosshair (ArmAim), the body faces the aim, and a shot waits for
    /// the arm to be up so it leaves along the barrel. A long gun (Weapon.TwoHanded) has both hands on it the whole time
    /// it is out: carried low across the body, raised to the shoulder the same way. Melee (D-0106): the arm is raised
    /// through the Animator's Arms layer, like the Carrier; the weapon's handle sits in the closed fist along the hand's
    /// own directions (WeaponHoldSettings, a handle in the fist) and a swing turns the arm at the shoulder and the wrist,
    /// so the hand carries the weapon. A worn weapon (the foam finger) has the hand folded away inside it.
    /// First person (the test room's rule): a blaster sits low in front of the eye at its View Offset, the player's own
    /// body stands under the eye with its head hidden (ViewBody) and its hands on the gun (ArmAim.OnGun), and aim
    /// brings the gun's own sight to the middle of the view (Weapon.SightFit). Melee sits in front of the camera the
    /// same way, the swing turning it there, with the hand on its handle (no sight). Weapons are parented to the player
    /// so they shift size with it.
    /// In a Flat Zone's side view (D-0216) the aim ray is not the camera's (which looks into the far wall): while the zone
    /// holds this player its FlatAim gives the ray, from the chest on the lane toward the mouse cursor or the pad's
    /// stick, so the shots, the arm, the dart line, grenades and the flashlight's arm aim inside the side view, and a click
    /// fires with the cursor free.
    /// </summary>
    [DefaultExecutionOrder(100)]   // after the Carrier's arm weight and the cameras, so the weapon never lags a frame
    public sealed partial class WeaponHolder : MonoBehaviour
    {
        [SerializeField, Tooltip("Found on this object if empty.")] private PlayerInput input;
        [SerializeField, Tooltip("Found on this object if empty.")] private Shifter shifter;
        [SerializeField, Tooltip("Found on this object if empty.")] private Carrier carrier;
        [SerializeField, Tooltip("Found in children if empty.")] private Animator animator;
        [SerializeField, Tooltip("Aims along this camera. Main Camera if empty.")] private Camera aimCamera;
        [SerializeField, Min(1)] private int maxWeapons = 2;
        [SerializeField, Tooltip("Animator layer that raises the arm; shared with the Carrier.")] private string armsLayer = "Arms";
        [SerializeField, Tooltip("Palm centre in the hand bone's space (rig metres).")] private Vector3 palm = new Vector3(0f, 0.08f, 0f);
        [SerializeField, Tooltip("Chest height above the feet, units at scale 1: melee and the muzzle check start here.")] private float chestHeight = 1.15f;
        [SerializeField, Tooltip("Speed a dropped weapon is tossed forward, units per second at scale 1.")] private float dropToss = 3f;

        private readonly List<Weapon> _weapons = new List<Weapon>();
        private int _current = -1;
        private Transform _hand, _shoulder;
        private int _layer = -1;
        private float _arm;
        private AudioSource _audio;
        private Transform _fpBody, _fpView;
        private FirstPersonLook _fpLook;
        private PhysicsGrabber _fpHands;
        private ThirdPersonGrab _grab;   // the third-person grab: a held prop fills the hands, and its throw is not a shot
        private bool _waitRelease;   // Attack is still down from a click the hands used (a throw): no automatic fire yet
        private PlayerBody _wears;   // the body in use: its palm replaces the one measured for the old rig
        private int _handsFullFrame = -10;   // the last frame the hands held something: that press put it down, it does not holster
        private WeaponHoldSettings _hold;    // how a blaster is held in third person
        private ArmAim _armAim;              // bends the right arm to point the gun
        private float _raise;                // 0 the arm is the animation's (a long gun: carried), 1 it is up and on the crosshair
        private float _hands;                // a long gun, and any gun in first person: 0 the arms are the animation's, 1 the hands are on the gun
        private ViewBody _viewBody;          // first person: the player's own body under the eye, head hidden
        private PlayerMoves _strikes;        // the player's moves: a punch, a kick or a block in first person is drawn too (D-0195)
        private float _sight;                // first person: 0 the gun is at the hip, 1 its sight is at the eye
        private FingerCurl _fist, _support;  // the fingers of the gun hand, and of the hand under a long gun
        private float _grip;                 // 0 the gun hand is the animation's open hand, 1 it is closed round the grip
        private float _aimTime;              // seconds the arm stays up yet after a shot
        private bool _trigger;               // a click whose shot has not left: it waits for the arm
        private WeaponAmmoSettings _ammo;    // what an empty gun does, how a reload runs
        private readonly Reload _reload = new Reload();   // the reload under way, if any
        private bool _puppet;                // another player's copy on this PC (D-0128): shows their weapon, takes no keys
        private bool _puppetAim;             // their aim is held: the arm comes up
        private float _puppetPitch;          // degrees their aim is above level (below: negative)
        private float _reloadPose;           // 0 the normal hold, 1 the gun tipped in front of the chest for the reload
        private Interactor _interactor;      // what E / the pad's Y would use: that press is not a reload
        private PlayerMotor _motor;          // slowed a little by a heavy gun in the hands
        private FirstPersonBody _fpMotor;    // the same, for the first-person body
        private Vector3 _handScale = Vector3.one;   // the right hand bone's own scale, put back after a worn weapon
        private bool _folded;                // the right hand is folded away inside a worn weapon
        private Inventory _inventory;        // the slots (D-0108): how many it can carry, and the keys that choose
        private ToyBox _box;                 // all it has taken (D-0576): what the bar has no room for goes in there
        private bool _givingBack;            // the box or a door hands back what was already the player's: the bar's limit does not count
        private TakeOut _takes;              // the arm's way to the backpack and back (D-0590)
        private FlatAim _flat;               // the side view's aim (D-0216): the aim ray while a Flat Zone holds this player

        /// <summary>False while the weapon is holstered (X): it is carried but put away, and the hands are empty.</summary>
        public bool Drawn { get; private set; } = true;
        /// <summary>True with a weapon drawn and in the hand: the camera goes over the shoulder, Attack fires.</summary>
        public bool Armed => isActiveAndEnabled && Drawn && Current != null && !HandsFull;
        /// <summary>True while a drawn weapon is aimed (Aim held): the camera comes in, the body faces the aim.</summary>
        public bool AimHeld => Armed && !Locked && !Reloading && input != null && input.AimHeld && Time.timeScale > 0f;
        /// <summary>True while the gun is being pointed: aim is held, or the arm is still up after a shot. The body faces the aim.</summary>
        public bool Aiming => AimHeld || (Armed && !Locked && !FirstPerson && (_aimTime > 0f || _trigger));
        /// <summary>How far the gun arm is up: 0 at rest, 1 on the crosshair.</summary>
        public float Raise => _raise;
        /// <summary>First person: how far the gun's sight is up to the eye, 0 at the hip to 1.</summary>
        public float Sight => _sight;
        /// <summary>First person: true once the sight is far enough up that the gun's own sight takes over from the dot.</summary>
        public bool DownTheSight => FirstPerson && _sight > _hold.dotHidesAt;
        /// <summary>First person: true while the player's own body is drawn with its hands on the gun.</summary>
        public bool ArmsInView => _viewBody != null && _viewBody.Shown;
        /// <summary>True while the gun in hand is being reloaded: it cannot fire or aim.</summary>
        public bool Reloading => _reload.Active;
        /// <summary>How far through the reload we are, 0 to 1 (0 when none runs).</summary>
        public float ReloadDone => _reload.Done;
        /// <summary>How long the reload under way takes, seconds (0 when none runs): sent to the other players, whose PCs
        /// play it on this player's copy (D-0129).</summary>
        public float ReloadSeconds => _reload.Active ? _reload.Length : 0f;
        /// <summary>The player's moves set this while one is under way (a roll, a block, a hit, dead): no firing, the arm comes down.</summary>
        public bool Locked { get; set; }
        /// <summary>How fast the player moves with what is in the hands, as a share of normal: a heavy gun out is a
        /// little slower (the test room's rule); 1 with nothing out.</summary>
        public float MoveShare => Armed ? Current.MoveSpeed : 1f;
        /// <summary>The drawn weapon's own field of view while aimed in first person; 0 = it has none.</summary>
        public float SightFieldOfView => Armed ? Current.SightFieldOfView : 0f;

        public Weapon Current => _current >= 0 && _current < _weapons.Count ? _weapons[_current] : null;
        public int Count => _weapons.Count;
        public bool Full => _inventory != null ? _inventory.Full : _weapons.Count >= maxWeapons;
        /// <summary>First person with a prop in the hands: the wheel moves it, the keys are its.</summary>
        public bool HandsBusyInView => _fpHands != null && _fpHands.Held != null;
        /// <summary>First person's hands hold a prop, or let one go or threw one this frame: this frame's click was theirs.</summary>
        public bool ViewHandsBusy => _fpHands != null && _fpHands.BusyThisFrame;
        // Another player's copy: their Shifter does not run here, but the network scales the body with their shift.
        public float Scale => shifter != null && !_puppet ? shifter.Scale : Mathf.Max(0.001f, transform.lossyScale.y);
        public bool FirstPerson => _fpView != null;
        /// <summary>First person's eye, or null in third person (the Carrier aims a tool along it, D-0144).</summary>
        public Transform FirstPersonView => _fpView;
        /// <summary>The first-person body standing in for the player, when there is one: never shot by our own shots.</summary>
        public Transform FirstPersonBodyRoot => _fpBody;
        private Transform View => _fpView != null ? _fpView : (aimCamera != null ? aimCamera.transform : OwnView());
        private Transform OwnView() { Camera view = PlayerSlot.ViewFor(this); return view != null ? view.transform : null; }   // a party player's own (D-0110)
        /// <summary>True while a Flat Zone holds this player and the side view's aim gives the aim ray (D-0216).</summary>
        public bool AimsInSideView => _flat != null && _flat.Active && !_puppet && _fpView == null;
        /// <summary>The side view's aim (D-0216), for the HUD's reticle; null on a holder with no keys.</summary>
        public FlatAim SideAim => _flat;
        /// <summary>Where the aim ray starts: the camera; in a Flat Zone's side view the chest, on the lane (D-0216).</summary>
        public Vector3 AimOrigin => AimsInSideView ? _flat.Origin : View != null ? View.position : AttackOrigin;
        /// <summary>The way the aim ray runs: the view's; in a Flat Zone's side view toward the 2D aim point, in the lane's plane (D-0216).</summary>
        public Vector3 AimForward => _puppet ? PuppetForward : AimsInSideView ? _flat.Forward : View != null ? View.forward : transform.forward;
        /// <summary>Where melee and the muzzle check start: the eyes in first person, the chest in third.</summary>
        public Vector3 AttackOrigin => _fpView != null ? _fpView.position : transform.position + Vector3.up * (chestHeight * Scale);
        /// <summary>Which way melee hits: the view in first person, the body's facing in third.</summary>
        public Vector3 AttackForward => _fpView != null ? _fpView.forward : transform.forward;

        private void Awake()
        {
            if (input == null) input = GetComponent<PlayerInput>();
            if (shifter == null) shifter = GetComponent<Shifter>();
            if (carrier == null) carrier = GetComponent<Carrier>();
            _grab = GetComponent<ThirdPersonGrab>();
            _wears = GetComponent<PlayerBody>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null)
            {
                if (animator.isHuman)
                {
                    _hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                    _shoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                    if (_hand != null) _handScale = _hand.localScale;
                }
                _layer = animator.GetLayerIndex(armsLayer);
            }
            _hold = WeaponHoldSettings.Load();
            _ammo = WeaponAmmoSettings.Load();
            _interactor = GetComponent<Interactor>();
            _motor = GetComponent<PlayerMotor>();
            _armAim = new ArmAim(animator, transform);   // here, before the Animator poses the arm: it reads the rest pose
            _viewBody = new ViewBody(animator, transform);
            TryGetComponent(out _strikes);
            _fist = new FingerCurl(animator, right: true);
            _support = new FingerCurl(animator, right: false);
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0.6f;
            // A player's holder also throws grenades with the free hand (its own piece; numbers in Resources/Grenades).
            if (input != null && !TryGetComponent(out GrenadeThrower _)) gameObject.AddComponent<GrenadeThrower>();
            // ...and hears and feels its own shots land on things with health (its own piece; numbers in Resources/WeaponAmmo).
            if (input != null && !TryGetComponent(out HitConfirm _)) gameObject.AddComponent<HitConfirm>();
            // ...and each of its blasters flashes, cracks and lands in its own way (D-0591; numbers in Resources/GunFeel).
            if (input != null && !TryGetComponent(out GunFeel _)) gameObject.AddComponent<GunFeel>();
            // ...and carries what it holds in slots (D-0108): weapons and hand tools in one bar.
            if (input != null && !TryGetComponent(out _inventory)) _inventory = gameObject.AddComponent<Inventory>();
            if (input != null && !TryGetComponent(out _box)) _box = gameObject.AddComponent<ToyBox>();
            if (input != null && !TryGetComponent(out _takes)) _takes = gameObject.AddComponent<TakeOut>();
            // ...and aims inside a Flat Zone's side view while one holds it (D-0216; its own piece, numbers in Resources/FlatView).
            if (input != null && !TryGetComponent(out _flat)) _flat = gameObject.AddComponent<FlatAim>();
        }

        private void Start() { if (input != null) WeaponHud.Create(this); }   // a player's holder shows its ammo on screen

        private void OnEnable()
        {
            if (input == null) return;
            input.UseHeld += OnAttack; input.Previous += OnPrevious; input.Next += OnNext; input.DropWeapon += OnDropWeapon; input.Drop += OnHolster; input.Reload += OnReload;
            ShowCurrent();
        }

        private void OnDisable()
        {
            if (input != null) { input.UseHeld -= OnAttack; input.Previous -= OnPrevious; input.Next -= OnNext; input.DropWeapon -= OnDropWeapon; input.Drop -= OnHolster; input.Reload -= OnReload; }
            if (Current != null) { Current.Cancel(); Current.gameObject.SetActive(false); }   // seated, or the player is off
            if (animator != null && _layer >= 0 && carrier != null && carrier.Held == null) animator.SetLayerWeight(_layer, 0f);
            _arm = 0f;
            _raise = 0f;
            _hands = 0f;
            _grip = 0f;
            _sight = 0f;
            _viewBody.Show(false);
            FoldHand(false);
            StandDown();
            EndReload();
            SlowBy(1f);   // seated, or the player is off: nothing in the hands slows anything
        }

        /// <summary>Tells whatever moves the player how much of its speed it keeps with this in the hands.</summary>
        private void SlowBy(float share)
        {
            if (_motor != null) _motor.SpeedShare = share;
            if (_fpMotor != null) _fpMotor.SpeedShare = share;
        }

        /// <summary>The weapon in hand changed or went away: a click still waiting for the arm is dropped, and the arm
        /// does not stay up for a shot that is no longer coming.</summary>
        private void StandDown() { _trigger = false; _aimTime = 0f; }

        /// <summary>A blaster in third person is pointed by the arm; melee, first person and a body without a
        /// humanoid arm are not.</summary>
        private bool ByArm(Weapon w) => w != null && w.AimsWithView && !FirstPerson && _armAim != null && _armAim.Ready;

        /// <summary>A long gun on a body that can hold one in both hands.</summary>
        private bool InBothHands(Weapon w) => ByArm(w) && w.TwoHanded && _armAim.BothHands;

        /// <summary>First person, a weapon out and a body whose arms can hold it: the body is drawn under the eye
        /// with its hand on the weapon (a blaster's grip, a melee weapon's handle).</summary>
        private bool InView(Weapon w) => w != null && FirstPerson && _armAim != null && _armAim.Ready && _viewBody.Ready;

        /// <summary>Third person, a melee weapon on a body with a humanoid arm: its handle is seated in the fist.</summary>
        private bool InFist(Weapon w) => w != null && !w.AimsWithView && !FirstPerson && _armAim != null && _armAim.Ready;

        /// <summary>Called by FirstPersonMode: hold the weapon in front of <paramref name="view"/>, or back in
        /// the hand with nulls.</summary>
        public void SetFirstPerson(Transform body, Transform view, FirstPersonLook look, PhysicsGrabber hands)
        {
            if (_fpMotor != null) _fpMotor.SpeedShare = 1f;
            _viewBody.Show(false);   // the body goes back as first person hid it; Update shows it again if a gun is out
            _sight = 0f;
            _hands = 0f;
            _grip = 0f;
            _fpBody = body; _fpView = view; _fpLook = look; _fpHands = hands;
            _fpMotor = body != null ? body.GetComponent<FirstPersonBody>() : null;
            foreach (var w in _weapons) SetViewModel(w, view != null);
        }

        /// <summary>True for anything that is part of us (never a target).</summary>
        public bool IsSelf(Transform t) => t.IsChildOf(transform) || (_fpBody != null && t.IsChildOf(_fpBody));

        private readonly RaycastHit[] _crossHits = new RaycastHit[16];

        /// <summary>Where the crosshair's ray starts (D-0159): the eye in first person; in third person the point on the
        /// view's centre line level with the holder's chest (nothing between the camera and the player counts).</summary>
        public Vector3 CrosshairStart => FirstPerson ? AimOrigin : AimOrigin + AimForward * Mathf.Max(0f, Vector3.Dot(AttackOrigin - AimOrigin, AimForward));

        /// <summary>Where the crosshair lands (D-0147): the first thing on the view's centre ray, within
        /// <paramref name="reach"/>, that is not us (nor <paramref name="skipAlso"/>, a gun's own body), else the ray's far
        /// end. In third person the ray starts level with the holder, so nothing between the camera and the player is
        /// picked. A figure's walking capsule is passed for what is drawn. The guns and the hand tools (the flashlight)
        /// aim at this one point, so the light's pool and a shot land where the dot is, at any distance.</summary>
        public Vector3 CrosshairPoint(float reach, LayerMask mask, Transform skipAlso = null)
        {
            Vector3 eye = AimOrigin, look = AimForward;
            float skip = FirstPerson ? 0f : Mathf.Clamp(Vector3.Dot(AttackOrigin - eye, look), 0f, reach * 0.5f);
            Vector3 target = eye + look * reach;
            int n = Physics.RaycastNonAlloc(eye + look * skip, look, _crossHits, reach - skip, Layers.Seen(mask), QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                Transform t = _crossHits[i].transform;
                if (IsSelf(t) || (skipAlso != null && t.IsChildOf(skipAlso))) continue;
                if (HitShapes.BodyOnly(_crossHits[i].collider)) continue;
                if (_crossHits[i].distance < nearest) { nearest = _crossHits[i].distance; target = _crossHits[i].point; }
            }
            return target;
        }

        /// <summary>A recoil or impact kick for the first-person view; nothing in third person.</summary>
        public void Punch(Vector2 degrees) { if (_fpLook != null) _fpLook.Punch(degrees); }

        private ShoulderCamera _kickRig;   // the third-person camera a shot kicks, found once

        /// <summary>A shot's kick for the third-person camera (D-0177): the view widens a touch and rattles a little,
        /// sized by the gun's <paramref name="recoil"/> (1 is the pistol's), then settles. How much and for how long:
        /// WeaponHold > The kick of a shot. Nothing in first person (the view's own punch is its kick there), and
        /// nothing for another player's copy on this PC.</summary>
        public void Kick(float recoil)
        {
            if (FirstPerson || _puppet || recoil <= 0f || _hold == null || _hold.cameraKickSeconds <= 0f) return;
            if (_kickRig == null) _kickRig = PlayerSlot.RigFor(this);
            if (_kickRig == null || !_kickRig.isActiveAndEnabled) return;
            if (_hold.cameraKickFov > 0f) _kickRig.PunchFov(_hold.cameraKickFov * recoil, _hold.cameraKickSeconds);
            if (_hold.cameraKickShake > 0f) _kickRig.Shake(_hold.cameraKickShake * recoil, _hold.cameraKickSeconds);
        }

        public void PlayClip(AudioClip clip, float pitch)
        {
            if (clip == null || _audio == null) return;
            _audio.pitch = pitch;
            _audio.PlayOneShot(clip);
        }


        /// <summary>Attack (a click) belongs to us: on foot, in Play or first person, mouse captured, hands free.</summary>
        private bool CanAct()
        {
            if (!isActiveAndEnabled || Time.timeScale <= 0f || HandsFull || Locked) return false;
            if (GameMode.Current == GameMode.Mode.Build) return false;
            if (Cursor.lockState != CursorLockMode.Locked && !FlatAim.CursorTaken) return false;   // that click was to capture the mouse (in a Flat Zone the cursor is free on purpose, D-0216)
            if (_fpHands != null && _fpHands.BusyThisFrame) return false;    // the click threw the held prop
            if (_grab != null && _grab.BusyThisFrame) return false;
            return true;
        }

        private void OnAttack()
        {
            var w = Current;
            if (w == null || !Drawn || !CanAct()) return;
            PullTrigger();
        }

        /// <summary>One pull of the trigger on the weapon in hand, as a click makes it (the click's own checks are
        /// OnAttack's). The body turns to the aim; a blaster on the arm fires once the arm is up, anything else at once.
        /// False with no weapon out.</summary>
        public bool PullTrigger()
        {
            var w = Current;
            if (w == null || !Drawn || !w.gameObject.activeSelf || Locked || Reloading) return false;   // a click during a reload is dropped
            FaceAim();
            if (ByArm(w)) _trigger = true;   // the shot waits for the arm to be up (Update), so it leaves along the barrel
            else w.TriggerPressed();
            return true;
        }

        /// <summary>Third person: turn the body to the camera's heading so the attack goes where you look. Not in a Flat
        /// Zone's side view (D-0216): there FlatAim turns the body left or right toward the aim (never into the wall), and
        /// the shot runs along the side view's own ray whichever way the body is turned.</summary>
        private void FaceAim()
        {
            if (FirstPerson || AimsInSideView) return;
            Vector3 flat = Vector3.ProjectOnPlane(AimForward, Vector3.up);
            if (flat.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
        }

        private void Update()
        {
            if (_puppet) { PuppetUpdate(); return; }
            // The mouse wheel swaps weapons while one is out (the test room's rule): down for the next, up for the one
            // before. Not with a prop in the hands (the wheel moves or turns it), nor with the key sheet open.
            float wheel = input != null ? input.Scroll : 0f;
            if (wheel != 0f && _inventory == null && Drawn && !(_fpHands != null && _fpHands.Held != null) && !KeyHelp.IsOpen) Cycle(wheel < 0f ? 1 : -1);

            var w = Current;
            SlowBy(MoveShare);
            if (HandsFull) _handsFullFrame = Time.frameCount;
            bool visible = w != null && !HandsFull && Drawn;
            if (w != null && w.gameObject.activeSelf != visible && !(_takes != null && !HandsFull && _takes.Leaves(w)))
            {
                if (!visible) { w.Cancel(); if (_takes != null) _takes.Forget(w); }
                else if (_takes != null) _takes.Weapons(null, w);   // the hands are free again (off the hook, off a rope): out of the backpack with it
                w.gameObject.SetActive(visible);
            }
            RunReload(w, visible);
            bool held = input != null && input.AttackHeld;
            if (!held) _waitRelease = false;
            else if ((_fpHands != null && _fpHands.BusyThisFrame) || (_grab != null && _grab.BusyThisFrame)) _waitRelease = true;   // the press threw a prop: wait for a new one
            bool pulling = visible && held && !_waitRelease && CanAct() && !Reloading;

            // A blaster in third person: the arm is up while aim is held, the trigger is down or a click is waiting, and
            // for a moment after. The shot leaves once the arm is up.
            bool byArm = visible && ByArm(w);
            bool reaching = visible && _takes != null && _takes.Reaching(w);   // the hand is still at the backpack (D-0590)
            if (reaching && (pulling || _trigger || AimHeld)) { _takes.Hurry(); reaching = false; if (byArm && InBothHands(w)) _hands = Mathf.Max(_hands, 0.6f); }
            if (!byArm || Locked || Reloading) StandDown();
            else if (pulling || _trigger) _aimTime = _hold.lowerDelay;
            bool aiming = byArm && !Locked && (AimHeld || _aimTime > 0f);
            _aimTime = Mathf.Max(0f, _aimTime - Time.deltaTime);
            float seconds = aiming ? _hold.raiseTime : _hold.lowerTime;
            _raise = !byArm ? 0f : seconds > 0f ? Mathf.MoveTowards(_raise, aiming ? 1f : 0f, Time.deltaTime / seconds) : aiming ? 1f : 0f;
            // First person: the body is drawn under the eye while a blaster is out, and the gun's sight comes up to the
            // eye while aim is held (the test room's rule).
            bool inView = visible && InView(w);
            // First person with a tool up and no gun: the body is drawn under the eye too, for the hand holding it (D-0144).
            bool toolInView = FirstPerson && carrier != null && carrier.ToolUp && _armAim != null && _armAim.Ready && _viewBody.Ready;
            // First person, empty-handed, mid punch, kick or block (D-0195): the body is drawn under the eye for as long as
            // the move lasts, so the fist, the foot or the guard is seen. Pose stands it there (as for a tool).
            bool strikeInView = FirstPerson && _strikes != null && _armAim != null && _armAim.Ready && _viewBody.Ready
                && (_strikes.Current == PlayerMoves.Move.Punch || _strikes.Current == PlayerMoves.Move.Kick || _strikes.Current == PlayerMoves.Move.Block);
            _viewBody.Show(inView || toolInView || strikeInView);
            bool sighting = inView && AimHeld && w.AimsWithView;   // melee has no sight
            _sight = !inView ? 0f : _hold.sightTime > 0f ? Mathf.MoveTowards(_sight, sighting ? 1f : 0f, Time.deltaTime / _hold.sightTime) : sighting ? 1f : 0f;
            // A long gun: both hands come onto it as it is drawn and stay there; a move (a roll, a hit) takes them off.
            // In first person the hands are on any gun the same way.
            bool both = byArm && InBothHands(w);
            _hands = !both && !inView ? 0f : reaching ? 0f : _hold.holdTime > 0f ? Mathf.MoveTowards(_hands, Locked ? 0f : 1f, Time.deltaTime / _hold.holdTime) : Locked ? 0f : 1f;
            bool up = !byArm || (_raise >= _hold.raisedAt && (!both || _hands >= _hold.raisedAt));
            // The fingers close round the grip or the handle while a weapon is in the hand.
            _grip = !byArm && !inView && !(visible && InFist(w)) ? 0f : _hold.gripTime > 0f ? Mathf.MoveTowards(_grip, 1f, Time.deltaTime / _hold.gripTime) : 1f;
            if (_trigger && up && Time.timeScale > 0f)
            {
                _trigger = false;
                w.TriggerPressed();
            }
            else if (pulling && up) w.TriggerHeld();

            // Melee: the arm reaches out through the Arms layer while the weapon is in hand. A blaster's arm is ArmAim's.
            // The Carrier writes its own weight earlier this frame: keep the larger.
            if (animator != null && _layer >= 0)
            {
                _arm = Mathf.MoveTowards(_arm, visible && !byArm && !FirstPerson && !Locked ? 1f : 0f, Time.deltaTime / 0.15f);
                if (_arm > 0f) animator.SetLayerWeight(_layer, Mathf.Max(animator.GetLayerWeight(_layer), _arm));
            }
        }
    }
}
