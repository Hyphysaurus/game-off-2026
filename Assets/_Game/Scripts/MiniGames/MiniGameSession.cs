using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShiftJam
{
    /// <summary>What the player pressed at a mini game this frame. Confirm, Back, Alt and Click are true only in the frame they
    /// go down; Step is one move of a cursor (held down it repeats).</summary>
    public struct MiniGameInput
    {
        public Vector2 Stick;
        public Vector2Int Step;
        public bool Confirm, ConfirmHeld, Back, Alt, Click, ClickHeld, PointerMoved, HasPointer;
        /// <summary>D-0557: held for guns, with or without a pointer: F or the left mouse button, the pad's right trigger.</summary>
        public bool FireHeld;
        public Vector2 Pointer;
    }

    /// <summary>
    /// Sitting down at a mini game and getting up again (D-0422), shared by every one of them: it swings the camera to a framed
    /// view, switches the player's own keys off and reads the game's keys itself, hides the body that would stand in the shot,
    /// and gives everything back exactly as it was. It ends by itself when the player is moved away, changes size, a menu opens
    /// or the game mode changes. It knows nothing about any game: the game calls <see cref="Begin"/>, reads
    /// <see cref="Read"/> each frame, and calls <see cref="End"/>. The take-over is the claw machine's (D-0229).
    /// Order -60: after the pause menu has looked at this frame's Esc, before first person.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ClawGameView))]
    public sealed class MiniGameSession : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float blendIn = 0.6f;
        [SerializeField, Min(0.05f)] private float blendOut = 0.45f;
        [SerializeField, Tooltip("Moved this far (world units) from where the player sat down, the game ends.")] private float leaveDistance = 25f;

        private const float FirstRepeat = 0.3f, NextRepeat = 0.13f, DeadZone = 0.45f, HideAt = 0.5f;

        private static int _escFrame = -1;
        /// <summary>D-0553: the mini game somebody on this PC sits at now, for its music (the game book is no game), or null.</summary>
        public static MiniGameSession Sitting { get; private set; }
        /// <summary>True for the rest of the frame in which a mini game took Esc, so first person does not leave on it too.</summary>
        public static bool TookEsc => _escFrame == Time.frameCount;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _escFrame = -1; Sitting = null; }

        private ClawGameView _view;
        private Interactor _user, _parked;
        private PlayerInput _input;
        private ShoulderCamera _rig;
        private BodyFade _fade;
        private PhysicsGrabber _hands;
        private Transform _fpRig;
        private GameMode.Mode _mode;
        private ShiftSize _size;
        private Vector3 _sat;
        private bool _active, _heldRig, _cursor, _bodyHidden, _hideBody, _armed, _wasCursor;
        private CursorLockMode _wasLock;
        private bool _wasConfirm, _wasBack, _wasAlt;
        private Vector2Int _heldStep;
        private float _repeatAt;
        private Vector2 _lastPointer;
        private MiniGameInput _now;
        private readonly List<Renderer> _hidden = new List<Renderer>(), _found = new List<Renderer>();

        public bool Active => _active;
        public Interactor User => _user;
        public Camera View { get; private set; }
        /// <summary>The frame's keys, read once in this object's own Update (before the games').</summary>
        public MiniGameInput Read => _active ? _now : default;
        /// <summary>The session is over, by the player or by itself (true: the player pressed leave).</summary>
        public event Action Ended;

        private void Awake() { _view = GetComponent<ClawGameView>(); }

        /// <summary>Could this player sit down now? Nothing else may be in the way: menus, moves, a held grenade.</summary>
        public bool CanBegin(Interactor who)
        {
            if (_active || who == null || Time.timeScale <= 0f || Menus) return false;
            if (GameMode.Current != GameMode.Mode.Play && GameMode.Current != GameMode.Mode.FirstPerson) return false;
            if (who.Shifter == null || who.Shifter.Shifting) return false;
            PlayerInput input = who.GetComponent<PlayerInput>();
            if (input == null || !input.enabled || input.GrenadeHeld) return false;
            PlayerMoves moves = who.GetComponent<PlayerMoves>();
            if (moves != null && !moves.Free) return false;
            Respawn respawn = who.GetComponent<Respawn>();
            return respawn == null || !respawn.Busy;
        }

        private static bool Menus => PauseMenu.IsOpen || DebugConsole.IsOpen || TitleMenu.IsOpen || Opening.Playing || KeyHelp.IsOpen;

        /// <summary>Sits the player down: the camera swings to <paramref name="shot"/>. <paramref name="cursor"/>: the mouse is
        /// shown and points.</summary>
        public bool Begin(Interactor who, Transform shot, float fov, bool cursor, bool hideBody = true)
        {
            if (shot == null || !CanBegin(who)) return false;
            Camera cam = PlayerSlot.ViewFor(who);
            if (cam == null) return false;
            if (_bodyHidden || _fade != null) ShowBody();   // still swinging back from the last game
            _user = who; View = cam; _mode = GameMode.Current; _size = who.Shifter.Size; _sat = who.transform.position;
            _input = who.GetComponent<PlayerInput>();
            _cursor = cursor && _input.UsesMouse;   // asked while the keys are still on
            _input.enabled = false;
            if (who.enabled) { who.enabled = false; _parked = who; }
            _wasLock = Cursor.lockState; _wasCursor = Cursor.visible;
            _rig = PlayerSlot.RigFor(who); _heldRig = false;
            if (_rig != null && _rig.isActiveAndEnabled && !_rig.MenuHeld) { _rig.SetMenuHold(true); _heldRig = true; }
            if (_rig == null || _rig.OwnsCursor)
            {
                Cursor.lockState = _cursor ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = _cursor;
            }
            _hideBody = hideBody;
            if (hideBody)
            {
                BodyFade fade = who.GetComponent<BodyFade>();
                if (fade != null && fade.enabled) { fade.enabled = false; _fade = fade; }
            }
            _fpRig = null;
            if (_mode == GameMode.Mode.FirstPerson && FirstPersonMode.Active != null && FirstPersonMode.Active.Body != null)
            {
                _fpRig = FirstPersonMode.Active.Body.transform;
                PhysicsGrabber hands = _fpRig.GetComponent<PhysicsGrabber>();
                if (hands != null && hands.enabled) { hands.enabled = false; _hands = hands; }
            }
            _view.Begin(cam, shot.position, shot.rotation, fov, blendIn);
            _armed = false; _heldStep = Vector2Int.zero; _now = default;
            _active = true;
            if (GetComponent<BookGame>() == null) Sitting = this;
            MiniGameTurn.Take(who, this, () => { if (_user == who) End(); });
            return true;
        }

        /// <summary>A short zoom in (degrees) or shake (degrees) of the framed view.</summary>
        public void Feel(float zoom, float shake, float seconds) { if (_active) _view.Feel(zoom, shake, seconds); }

        /// <summary>The framed view swings to another shot while the game goes on.</summary>
        public void Shot(Transform shot, float fov, float seconds) { if (_active && shot != null) _view.Shot(shot.position, shot.rotation, fov, seconds); }

        /// <summary>The framed view follows a moving shot (called each frame).</summary>
        public void Follow(Vector3 position, Quaternion rotation, float fov) { if (_active) _view.Shot(position, rotation, fov, 0.01f); }

        /// <summary>Gets the player up; everything taken is given back.</summary>
        public void End(bool atOnce = false)
        {
            if (!_active) return;
            _active = false;
            if (Sitting == this) Sitting = null;
            if (atOnce) _view.Stop(); else _view.End(blendOut);
            if (atOnce) ShowBody();
            if (_hands != null) { _hands.enabled = true; _hands = null; }
            if (_heldRig && _rig != null)
            {
                bool owns = _rig.OwnsCursor;
                _rig.SetMenuHold(false);
                if (owns && !Menus) { Cursor.lockState = _wasLock; Cursor.visible = _wasCursor; }
            }
            _heldRig = false; _rig = null;
            if (_parked != null) { _parked.enabled = true; _parked = null; }
            if (_input != null && !DebugConsole.IsOpen && !PauseMenu.IsOpen && !TitleMenu.IsOpen) _input.enabled = true;
            _input = null; _user = null; _now = default;
            Ended?.Invoke();
        }

        private void Update()
        {
            BodyFollowsView();
            if (!_active) return;
            if (!StillGood()) { End(GameMode.Current != _mode); return; }
            ReadKeys();
        }

        private void OnDisable()
        {
            if (_active) End(true);
            if (_bodyHidden || _fade != null) ShowBody();
        }

        private bool StillGood()
        {
            if (_user == null || _input == null || View == null || _input.enabled) return false;
            if (GameMode.Current != _mode || Menus || Time.timeScale <= 0f) return false;
            if (_user.Shifter == null || _user.Shifter.Size != _size || _user.Shifter.Shifting) return false;
            return (_user.transform.position - _sat).sqrMagnitude < leaveDistance * leaveDistance;
        }

        // ------------------------------------------------------------------------------------------------ the body

        private void BodyFollowsView()
        {
            if (_active && _hideBody) { if (!_bodyHidden && _view.Weight >= HideAt) HideBody(); }
            else if ((_bodyHidden || _fade != null) && _view.Weight < HideAt) ShowBody();
        }

        private void HideBody()
        {
            _bodyHidden = true;
            Hide(_user.transform);
            Carrier carrier = _user.GetComponent<Carrier>();
            if (carrier != null && carrier.Held != null) Hide(carrier.Held.transform);
            if (_fpRig != null) Hide(_fpRig);
        }

        private void Hide(Transform root)
        {
            root.GetComponentsInChildren(false, _found);
            foreach (Renderer r in _found) if (r.enabled && !r.forceRenderingOff) { r.forceRenderingOff = true; _hidden.Add(r); }
        }

        private void ShowBody()
        {
            foreach (Renderer r in _hidden) if (r != null) r.forceRenderingOff = false;
            _hidden.Clear();
            _bodyHidden = false;
            if (_fade != null) { _fade.enabled = true; _fade = null; }
        }

        // ------------------------------------------------------------------------------------------------ the keys

        private void ReadKeys()
        {
            Vector2 stick = Vector2.zero;
            bool confirm = false, back = false, alt = false, click = false;
            _now = default;
            InputDevice[] paired = _input.Paired;
            if (paired != null) foreach (InputDevice d in paired) ReadDevice(d, ref stick, ref confirm, ref back, ref alt, ref click);
            else foreach (InputDevice d in InputSystem.devices) ReadDevice(d, ref stick, ref confirm, ref back, ref alt, ref click);

            // the press that sat the player down counts only once it has been let go
            if (!_armed) { _armed = !confirm && !back && !alt; _wasConfirm = confirm; _wasBack = back; _wasAlt = alt; click = false; }
            _now.Confirm = confirm && !_wasConfirm; _now.ConfirmHeld = confirm && _armed;
            _now.Back = back && !_wasBack; _now.Alt = alt && !_wasAlt; _now.Click = click;
            _wasConfirm = confirm; _wasBack = back; _wasAlt = alt;
            if (_now.Back) _escFrame = Time.frameCount;

            _now.Stick = Vector2.ClampMagnitude(stick, 1f);
            if (_armed) { if (paired != null) foreach (InputDevice d in paired) _now.FireHeld |= Firing(d); else foreach (InputDevice d in InputSystem.devices) _now.FireHeld |= Firing(d); }
            var step = new Vector2Int(stick.x > DeadZone ? 1 : stick.x < -DeadZone ? -1 : 0, stick.y > DeadZone ? 1 : stick.y < -DeadZone ? -1 : 0);
            if (step == Vector2Int.zero) _heldStep = step;
            else if (step != _heldStep) { _heldStep = step; _now.Step = step; _repeatAt = Time.unscaledTime + FirstRepeat; }
            else if (Time.unscaledTime >= _repeatAt) { _now.Step = step; _repeatAt = Time.unscaledTime + NextRepeat; }

            Mouse mouse = _cursor ? MouseOf(_input) : null;
            if (mouse != null)
            {
                Vector2 at = mouse.position.ReadValue();
                _now.HasPointer = true; _now.Pointer = at; _now.ClickHeld = _armed && mouse.leftButton.isPressed;
                _now.PointerMoved = (at - _lastPointer).sqrMagnitude > 4f;
                if (_now.PointerMoved) _lastPointer = at;
            }
        }

        private static bool Firing(InputDevice d) => d != null && d.added && (d is Keyboard k ? k.fKey.isPressed : d is Gamepad p ? p.rightTrigger.isPressed || p.rightShoulder.isPressed : d is Mouse m && m.leftButton.isPressed);

        private static Mouse MouseOf(PlayerInput input)
        {
            if (input.Paired == null) return Mouse.current;
            foreach (InputDevice d in input.Paired) if (d is Mouse m && m.added) return m;
            return null;
        }

        private static void ReadDevice(InputDevice device, ref Vector2 stick, ref bool confirm, ref bool back, ref bool alt, ref bool click)
        {
            if (device == null || !device.added) return;
            Vector2 s = Vector2.zero;
            if (device is Keyboard k)
            {
                s.x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
                s.y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
                confirm |= k.enterKey.isPressed || k.numpadEnterKey.isPressed || k.spaceKey.isPressed || k.eKey.isPressed;
                back |= k.escapeKey.isPressed;
                alt |= k.qKey.isPressed || k.tabKey.isPressed;
            }
            else if (device is Gamepad p)
            {
                s = p.dpad.ReadValue();
                if (s.sqrMagnitude < 0.01f) s = p.leftStick.ReadValue();
                confirm |= p.buttonSouth.isPressed;
                back |= p.buttonEast.isPressed || p.startButton.isPressed;
                alt |= p.buttonNorth.isPressed || p.buttonWest.isPressed;
            }
            else if (device is Mouse m) click |= m.leftButton.wasPressedThisFrame;
            if (s.sqrMagnitude > stick.sqrMagnitude) stick = s;
        }
    }
}
