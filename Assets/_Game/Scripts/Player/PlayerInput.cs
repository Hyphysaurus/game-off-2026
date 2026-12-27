using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace ShiftJam
{
    /// <summary>
    /// The only script that knows about devices. It turns the Input System asset's "Player" map into
    /// intents the rest of the game reads: Move, Sprint, a look delta, and Jump / Interact presses. On foot the keys
    /// follow the test room: C crouch (hold), Left Ctrl dodge roll, Q block (hold), left mouse fire or punch, right mouse
    /// aim or kick, X put down what is carried or holster / draw, Z drop the weapon, R reload, G throw a grenade.
    /// A car reads it as its driver (ICarDriver: Move, JumpHeld and Sprint, as they are).
    /// The look: a stick's held value comes through the Look action; a mouse's movement is read from the mouse itself,
    /// once a frame, when a camera asks for it (ConsumeLook, D-0174). The side view's aim (D-0216) reads the stick as held
    /// (LookStick) and where this player's mouse points (PointerAt), without using up the look.
    /// </summary>
    public sealed class PlayerInput : MonoBehaviour, ICarDriver
    {
        [SerializeField, Tooltip("The project's InputSystem_Actions asset. A private copy is made at runtime.")]
        private InputActionAsset actions;

        private InputActionAsset _instance;
        private InputActionMap _player;
        private InputActionMap _extras;   // the actions made in code below: their own map, so pairing reaches them too
        private InputAction _move, _look, _jump, _sprint, _interact, _use, _drop, _previous, _next, _shift, _crouch, _aim, _dodge, _block;
        // Workshop extras the asset has no actions for: made here so this stays the only script that knows devices.
        private InputAction _dropWeapon, _swapItem, _scroll, _rotate, _reload, _grenade, _grenadePad, _grenadePadHold, _light;
        private int _mouseReadFrame = -1;   // the frame the mouse's movement was last handed out in: once a frame
        private readonly InputAction[] _slots = new InputAction[4];   // 1 to 4: the inventory slots
        private Vector2 _stickLook;   // current right-stick value, -1..1

        /// <summary>Stick or WASD direction, clamped to length 1.</summary>
        public Vector2 Move => _move != null ? Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f) : Vector2.zero;
        public bool Sprint => _sprint != null && _sprint.IsPressed();
        /// <summary>Running on foot, swimming or riding: Sprint held, or on a pad the left stick clicked in once (D-0623). That click lasts until the
        /// stick is let go, or a second click. Not for what Sprint does elsewhere (a dive on the plane, up a rope, a car's boost): those stay held.</summary>
        public bool Run => Sprint || _running;
        private bool _running; private float _clickedAt;
        private const float StillStick = 0.25f, ClickGrace = 0.3f;   // the stick's push that counts as let go; and the moment after a click in which it may still be
        /// <summary>True while the Jump button is still down; the motor cuts a jump short when it is let go early.</summary>
        public bool JumpHeld => _jump != null && _jump.IsPressed();
        internal InputAction JumpAction => _jump;
        /// <summary>Raised once per press of the Jump action.</summary>
        public event Action Jump;
        /// <summary>Raised once per press of the Interact action (on the press, not after the asset's Hold).</summary>
        public event Action Interact;
        /// <summary>Raised once per press of the Attack action: use whatever is carried (the flashlight's switch).</summary>
        public event Action UseHeld;
        /// <summary>Raised once per press of the Holster action (X, pad B): put the carried thing down; with empty hands
        /// the WeaponHolder holsters or draws.</summary>
        public event Action Drop;
        /// <summary>Asked first on that press (D-0579): in the air the same button is the toy's parachute (Glider). True: it was that, and no Drop.</summary>
        public Func<bool> AirDrop { get; set; }
        internal InputAction DropAction => _drop;
        /// <summary>True while Attack is held: automatic weapons keep firing.</summary>
        public bool AttackHeld => _use != null && _use.IsPressed();
        /// <summary>True while Crouch is held (C, pad R3): the player crouches, in third and first person.</summary>
        public bool CrouchHeld => _crouch != null && _crouch.IsPressed();
        /// <summary>True while Aim is held (right mouse, pad LT): a drawn weapon aims.</summary>
        public bool AimHeld => _aim != null && _aim.IsPressed();
        /// <summary>The light key (D-0144): L, or the pad's D-pad up held this long (a tap still changes the ammo).</summary>
        public event Action LightToggle;
        public const float PadHoldSeconds = 0.35f;
        /// <summary>Raised once per press of the Aim action: with empty hands it is the kick.</summary>
        public event Action AimPressed;
        /// <summary>True while Block is held (Q, pad LB).</summary>
        public bool BlockHeld => _block != null && _block.IsPressed();
        /// <summary>The same button going down (Q, LB): in the air, where there is nothing to block, it fires the grappling hook (D-0572).</summary>
        public event Action BlockPressed;
        /// <summary>Raised once per press of the Dodge action (Left Ctrl, pad RT): the dodge roll.</summary>
        public event Action Dodge;
        /// <summary>True while the rotate key (R or the right mouse button) is held: the first-person grab turns the held thing.</summary>
        public bool RotateHeld => _rotate != null && _rotate.IsPressed();
        /// <summary>Mouse wheel notches this frame (+1 up, -1 down), 0 when still.</summary>
        public float Scroll { get { float y = _scroll != null ? _scroll.ReadValue<float>() : 0f; return Mathf.Abs(y) < 0.01f ? 0f : Mathf.Sign(y); } }
        /// <summary>Raised on Previous and Next from the pad (D-pad left / right): step through the inventory's slots.
        /// The keyboard's 1 and 2 (their keys in the asset) are slot keys now (Slot).</summary>
        public event Action Previous, Next;
        /// <summary>Raised on 1 to 4: take out the thing in that inventory slot (0 to 3).</summary>
        public event Action<int> Slot;
        /// <summary>Raised once per press of the Shift action (F, pad RB): the carried shift (ShiftCharge).</summary>
        public event Action Shift;
        /// <summary>Raised on Z (pad: D-pad down): drop the weapon in hand.</summary>
        public event Action DropWeapon;
        /// <summary>Raised on B, and on the pad's D-pad down held: swap what is in the item slot (D-0610).</summary>
        public event Action SwapItem;
        /// <summary>Raised on R, and on the pad's Y: reload the gun in hand. The bool is true when the press came from
        /// the button that is also Interact (the pad has no button to spare): the listener leaves it alone when there
        /// is something to use.</summary>
        public event Action<bool> Reload;
        /// <summary>Raised on G: throw a grenade. The pad has no button to spare, so there it is two at once: hold
        /// Crouch (the right stick pressed in) and press Sprint (the left stick in).</summary>
        public event Action Grenade;
        /// <summary>True while a throw is being lined up (D-0148): G held, or the pad's right stick held in (its half of
        /// the throw). The arc shows meanwhile; G's throw goes on letting go.</summary>
        public bool GrenadeHeld => (_grenade != null && _grenade.IsPressed()) || (_grenadePadHold != null && _grenadePadHold.IsPressed());

        private void Awake()
        {
            _instance = Instantiate(actions);
            _player = _instance.FindActionMap("Player", throwIfNotFound: true);
            _move = _player.FindAction("Move", true);
            _look = _player.FindAction("Look", true);
            _jump = _player.FindAction("Jump", true);
            _sprint = _player.FindAction("Sprint", true);
            _interact = _player.FindAction("Interact", true);
            _use = _player.FindAction("Attack", true);
            _drop = _player.FindAction("Holster", true);
            _crouch = _player.FindAction("Crouch", true);
            _aim = _player.FindAction("Aim", true);
            _dodge = _player.FindAction("Dodge", true);
            _block = _player.FindAction("Block", true);
            _previous = _player.FindAction("Previous", true);
            _next = _player.FindAction("Next", true);
            _shift = _player.FindAction("Shift", true);
            _extras = new InputActionMap("Extras");
            _dropWeapon = _extras.AddAction("DropWeapon", InputActionType.Button, "<Keyboard>/z");
            string hold = PadHoldSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _dropWeapon.AddBinding("<Gamepad>/dpad/down").WithInteraction("tap(duration=" + hold + ")");   // a tap drops, held it swaps the item (D-0610)
            _swapItem = _extras.AddAction("SwapItem", InputActionType.Button, "<Keyboard>/b");
            _swapItem.AddBinding("<Gamepad>/dpad/down").WithInteraction("hold(duration=" + hold + ")");
            _swapItem.performed += _ => SwapItem?.Invoke();
            _scroll = _extras.AddAction("Scroll", InputActionType.Value, "<Mouse>/scroll/y");
            _rotate = _extras.AddAction("RotateHeld", InputActionType.Button, "<Keyboard>/r");
            _rotate.AddBinding("<Mouse>/rightButton");
            _rotate.AddBinding("<Gamepad>/leftShoulder");
            _reload = _extras.AddAction("Reload", InputActionType.Button, "<Keyboard>/r");
            _reload.AddBinding("<Gamepad>/buttonNorth");
            _grenade = _extras.AddAction("Grenade", InputActionType.Button, "<Keyboard>/g");
            _light = _extras.AddAction("Light", InputActionType.Button, "<Keyboard>/l");
            _light.AddBinding("<Gamepad>/dpad/up").WithInteraction("hold(duration=" + PadHoldSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")");
            _light.performed += _ => LightToggle?.Invoke();
            for (int i = 0; i < _slots.Length; i++)
            {
                int slot = i;
                _slots[i] = _extras.AddAction("Slot" + (i + 1), InputActionType.Button, "<Keyboard>/" + (i + 1));
                _slots[i].performed += _ => Slot?.Invoke(slot);
            }
            // The pad: both sticks pressed in, the right one first. The only pair on the pad whose own jobs are both
            // "hold" (crouch, run), so the press that throws does nothing else.
            _grenadePadHold = _extras.AddAction("GrenadePadHold", InputActionType.Button, "<Gamepad>/rightStickPress");
            _grenadePad = _extras.AddAction("GrenadePad", InputActionType.Button, "<Gamepad>/leftStickPress");
        }

        private void OnEnable()
        {
            _jump.performed += OnJump;
            _sprint.performed += OnRunClick;
            _interact.started += OnInteract;
            _use.performed += OnUse;
            _drop.performed += OnDrop;
            _aim.performed += OnAim;
            _dodge.performed += OnDodge;
            _block.performed += OnBlock;
            _look.performed += OnLook;
            _look.canceled += OnLook;
            _previous.performed += OnPrevious;
            _next.performed += OnNext;
            _shift.performed += OnShift;
            _dropWeapon.performed += OnDropWeapon;
            _reload.performed += OnReload;
            _grenade.canceled += OnGrenade;   // G throws on letting go: held, it lines up the arc (D-0148)
            _grenadePad.performed += OnGrenadePad;
            _player.Enable();
            _extras.Enable();
        }

        private void OnDisable()
        {
            _player.Disable();
            _extras.Disable();
            _reload.performed -= OnReload;
            _grenade.canceled -= OnGrenade;
            _grenadePad.performed -= OnGrenadePad;
            _previous.performed -= OnPrevious;
            _next.performed -= OnNext;
            _shift.performed -= OnShift;
            _dropWeapon.performed -= OnDropWeapon;
            _jump.performed -= OnJump;
            _sprint.performed -= OnRunClick; _running = false;
            _interact.started -= OnInteract;
            _use.performed -= OnUse;
            _drop.performed -= OnDrop;
            _aim.performed -= OnAim;
            _dodge.performed -= OnDodge;
            _block.performed -= OnBlock;
            _look.performed -= OnLook;
            _look.canceled -= OnLook;
            _stickLook = Vector2.zero;
        }

        private void OnDestroy()
        {
            if (_instance != null) Destroy(_instance);
            _extras?.Dispose();
        }

        private void OnJump(InputAction.CallbackContext _) => Jump?.Invoke();
        private void OnRunClick(InputAction.CallbackContext ctx)
        {
            if (!(ctx.control?.device is Gamepad) || _grenadePadHold.IsPressed()) return;   // both sticks in throws a grenade
            _running = !_running; _clickedAt = Time.unscaledTime;
        }
        private void Update() { if (_running && Time.unscaledTime - _clickedAt > ClickGrace && Move.sqrMagnitude < StillStick * StillStick) _running = false; }
        private void OnInteract(InputAction.CallbackContext _) => Interact?.Invoke();
        private void OnUse(InputAction.CallbackContext _) => UseHeld?.Invoke();
        private void OnDrop(InputAction.CallbackContext _) { if (AirDrop == null || !AirDrop()) Drop?.Invoke(); }
        private void OnAim(InputAction.CallbackContext _) => AimPressed?.Invoke();
        private void OnDodge(InputAction.CallbackContext _) => Dodge?.Invoke();
        private void OnBlock(InputAction.CallbackContext _) => BlockPressed?.Invoke();
        private void OnPrevious(InputAction.CallbackContext ctx) { if (!(ctx.control?.device is Keyboard)) Previous?.Invoke(); }   // 1 is a slot key
        private void OnNext(InputAction.CallbackContext ctx) { if (!(ctx.control?.device is Keyboard)) Next?.Invoke(); }           // 2 is a slot key
        private void OnShift(InputAction.CallbackContext _) => Shift?.Invoke();
        private void OnDropWeapon(InputAction.CallbackContext _) => DropWeapon?.Invoke();
        private void OnGrenade(InputAction.CallbackContext _) => Grenade?.Invoke();
        private void OnGrenadePad(InputAction.CallbackContext _) { if (_grenadePadHold.IsPressed()) Grenade?.Invoke(); }
        private void OnReload(InputAction.CallbackContext ctx) => Reload?.Invoke(ctx.control != null && ctx.control.device is Gamepad);

        private void OnLook(InputAction.CallbackContext ctx)
        {
            // The action has come to rest: nothing bound to it is moved or held, so the stick is at rest too.
            if (ctx.canceled) { _stickLook = Vector2.zero; return; }
            // A stick gives a held value: keep the latest. A mouse is not read here but once a frame, in MouseMoved.
            if (ctx.control == null || ctx.control.device is Pointer) return;
            _stickLook = ctx.ReadValue<Vector2>();
        }

        /// <summary>
        /// The pixels the mouse moved this frame (every pointer that drives this player), handed out once: a second ask
        /// in the same frame gets nothing. Read from the devices themselves when a camera asks, not added up from the
        /// Look action's calls (D-0174). The Input System keeps a running total of a pointer's movement through each
        /// frame and hands the action that total again every time it grows, and it grows more than once in any frame
        /// where a mouse button or a key went down or up while the mouse was moving (such an event is never merged with
        /// the moves either side of it). Adding those totals up counted the first part of that frame's movement twice:
        /// every click and every key press while the view was turning turned it a little further the same way.
        /// </summary>
        private Vector2 MouseMoved()
        {
            if (_mouseReadFrame == Time.frameCount) return Vector2.zero;
            _mouseReadFrame = Time.frameCount;
            if (_look == null || !_look.enabled) return Vector2.zero;   // the keys are switched off (this script is): so is the mouse
            Vector2 moved = Vector2.zero;
            if (Paired != null)
            {
                foreach (InputDevice device in Paired)
                    if (device is Pointer pointer && pointer.added) moved += pointer.delta.ReadValue();
            }
            else
            {
                ReadOnlyArray<InputDevice> devices = InputSystem.devices;
                for (int i = 0; i < devices.Count; i++)
                    if (devices[i] is Pointer pointer) moved += pointer.delta.ReadValue();
            }
            return moved;
        }

        /// <summary>
        /// Party play (D-0110): only these devices drive this player, e.g. one pad, or the keyboard and mouse. With no
        /// devices (the default, and single player) every connected device does, as before. Call after Awake.
        /// </summary>
        public void PairWith(params InputDevice[] devices)
        {
            ReadOnlyArray<InputDevice>? only = devices != null && devices.Length > 0 ? new ReadOnlyArray<InputDevice>(devices) : (ReadOnlyArray<InputDevice>?)null;
            Paired = only.HasValue ? devices : null;
            if (_instance != null) _instance.devices = only;
            if (_extras != null) _extras.devices = only;
            _stickLook = Vector2.zero;
            _mouseReadFrame = Time.frameCount;   // what the mouse moved before the pairing is not this player's
        }

        /// <summary>The devices this player is paired with; null when every device drives it (single player).</summary>
        public InputDevice[] Paired { get; private set; }

        /// <summary>True when the mouse drives this player (single player, or the party's keyboard-and-mouse seat).</summary>
        public bool UsesMouse
        {
            get
            {
                if (Paired == null) return true;
                foreach (var d in Paired) if (d is Mouse) return true;
                return false;
            }
        }

        /// <summary>The look stick as it is held now (the pad's right stick; -1 to 1 each way), the mouse left out. Read,
        /// never used up: the side view's aim reads it (D-0216, FlatAim) while the rail camera drops the look.</summary>
        public Vector2 LookStick => _stickLook;

        /// <summary>Where the mouse that drives this player points on the screen, pixels from the bottom left (D-0216: the
        /// side view's aim). False with no such mouse (a party's pad seat, no mouse plugged in) or the keys switched off.</summary>
        public bool PointerAt(out Vector2 pixels)
        {
            pixels = default;
            if (_look == null || !_look.enabled) return false;
            Mouse mouse = null;
            if (Paired != null) { foreach (InputDevice device in Paired) if (device is Mouse m && m.added) { mouse = m; break; } }
            else mouse = Mouse.current;
            if (mouse == null) return false;
            pixels = mouse.position.ReadValue();
            return true;
        }

        /// <summary>
        /// The look turn for this frame, in degrees: mouse pixels times sensitivity plus stick times degrees per second times dt.
        /// The mouse's part is handed out once a frame: whoever asks first gets it (a held thing being turned takes it
        /// before the camera), a second ask in the same frame gets the stick's part only.
        /// </summary>
        public Vector2 ConsumeLook(float degreesPerPixel, float padDegreesPerSecond, float deltaTime)
        {
            return MouseMoved() * degreesPerPixel + _stickLook * (padDegreesPerSecond * deltaTime);
        }
    }
}
