using UnityEngine;
using UnityEngine.InputSystem;

namespace ShiftJam
{
    /// <summary>Kid-height desk interaction and a local, unsaved Paddle Rally session.</summary>
    [DefaultExecutionOrder(-60)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class FamilyComputer : MonoBehaviour, IInteractable
    {
        private enum State { Idle, Ready, Playing, Result, Releasing }

        [SerializeField, Tooltip("Canvas origin on the CRT glass, with local XY scale in world units per UI pixel.")]
        private Transform screenAnchor = null;

        private FamilyComputerSettings settings;
        private bool ownsSettings;
        private BoxCollider playSpot;
        private FamilyComputerMatch match;
        private FamilyComputerDisplay worldDisplay, overlay;
        private AudioSource bounceAudio;
        private State state;
        private bool wasAvailable, commandArmed;
        private Interactor pending, user;
        private bool parkedInteractor;
        private PlayerInput playerInput;
        private PlayerMoves moves;
        private Respawn respawn;
        private ShoulderCamera rig;
        private CursorLockMode priorCursorLock;
        private bool priorCursorVisible;

        private bool Available => settings != null && settings.on && (!NetSession.InParty || settings.online);
        private static bool MenuBusy => PauseMenu.IsOpen || TitleMenu.IsOpen || Opening.Playing || DebugConsole.IsOpen || KeyHelp.IsOpen;
        private static bool CanUseControls => GameMode.Current == GameMode.Mode.Play && Time.timeScale > 0f && !MenuBusy;

        private void Awake()
        {
            settings = FamilyComputerSettings.Load(out ownsSettings);
            playSpot = GetComponent<BoxCollider>();
            match = new FamilyComputerMatch(settings);
            match.Bounced += OnBounce;
        }

        private void OnEnable()
        {
            GameMode.Changed += OnModeChanged;
            if (screenAnchor != null && worldDisplay == null) worldDisplay = FamilyComputerDisplay.World(screenAnchor);
            wasAvailable = Available;
            worldDisplay?.Standby(wasAvailable, match);
            worldDisplay?.Show(true);
        }

        /// <summary>The game menu (ArcadeComputer, D-0424) stands in front of this one: it gives the prompt and starts the match.</summary>
        public bool Fronted { get; set; }

        /// <summary>Could this player start a match from where they stand?</summary>
        public bool CanUse(Interactor who) => isActiveAndEnabled && state == State.Idle && Available && CanUseControls && IsKid(who) && NearSpot(who, false);

        /// <summary>Starts a match next frame, asked by the game menu.</summary>
        public void Begin(Interactor who) { if (CanUse(who)) pending = who; }

        public Transform Glass => screenAnchor;

        /// <summary>Returns the desk prompt only for a kid in the playable approach to the desk.</summary>
        public string PromptFor(Interactor who)
        {
            if (Fronted || !CanUse(who)) return "";
            return string.IsNullOrWhiteSpace(settings.playPrompt) ? "Play Paddle Rally" : settings.playPrompt;
        }

        /// <summary>Queues entry outside the player's input action callback.</summary>
        public void Interact(Interactor who)
        {
            if (!string.IsNullOrEmpty(PromptFor(who))) pending = who;
        }

        private void Update()
        {
            if (state == State.Idle && wasAvailable != Available)
            {
                wasAvailable = Available;
                worldDisplay?.Standby(wasAvailable, match);
            }
            if (pending != null)
            {
                Interactor who = pending;
                pending = null;
                if (TryStart(who)) return;
            }
            if (state == State.Idle) return;
            if (!SessionValid()) { Finish(); return; }
            if (!ReadControls(out float steer, out bool confirm, out bool exit)) { Finish(); return; }
            if (state == State.Releasing)
            {
                if (!exit) Finish();
                return;
            }
            if (commandArmed && exit)
            {
                state = State.Releasing;
                StopBounceAudio();
                overlay.Show(false);
                worldDisplay?.Standby(Available, match);
                return;
            }
            if (commandArmed && confirm && (state == State.Ready || state == State.Result))
            {
                state = State.Playing;
                StopBounceAudio();
                match.Reset();
                DrawMatch();
            }
            commandArmed = !confirm && !exit;
            if (state != State.Playing) return;
            match.Tick(Time.deltaTime, steer);
            if (match.Finished) state = State.Result;
            DrawMatch();
        }

        private bool TryStart(Interactor who)
        {
            if (!CanUse(who)) return false;
            PlayerInput input = who.GetComponent<PlayerInput>();
            PlayerMoves playerMoves = who.GetComponent<PlayerMoves>();
            PlayerMotor motor = who.GetComponent<PlayerMotor>();
            Respawn playerRespawn = who.GetComponent<Respawn>();
            ShoulderCamera shoulder = PlayerSlot.RigFor(who);
            Camera view = shoulder != null ? shoulder.View : null;
            // Disabling an in-progress grenade action would fire its canceled/throw callback.
            if (input == null || !input.isActiveAndEnabled || input.GrenadeHeld || motor == null || !motor.isActiveAndEnabled || !motor.Grounded ||
                shoulder == null || !shoulder.isActiveAndEnabled || shoulder.MenuHeld || view == null ||
                (playerMoves != null && !playerMoves.Free) || (playerRespawn != null && playerRespawn.Busy)) return false;

            // Build the view before taking controls. If it cannot be made the house is still playable.
            if (overlay == null) overlay = FamilyComputerDisplay.Overlay(transform);
            overlay.SetViewport(view.rect);
            match.Reset();
            overlay.Attract(match);
            worldDisplay?.Attract(match);
            overlay.Show(true);

            user = who;
            playerInput = input;
            moves = playerMoves;
            respawn = playerRespawn;
            rig = shoulder;
            parkedInteractor = who.enabled;
            priorCursorLock = Cursor.lockState;
            priorCursorVisible = Cursor.visible;
            state = State.Ready;
            commandArmed = false; // release the entry press before the arcade takes commands
            playerInput.enabled = false;
            if (parkedInteractor) user.enabled = false;
            rig.SetMenuHold(true); // PauseMenu reads Esc / Start before this component; its guard leaves them to us.
            if (rig.OwnsCursor) { Cursor.lockState = priorCursorLock; Cursor.visible = priorCursorVisible; }
            return true;
        }

        private bool SessionValid() => Available && CanUseControls && IsKid(user) && NearSpot(user, true) &&
            playerInput != null && !playerInput.enabled && rig != null && rig.isActiveAndEnabled && rig.MenuHeld &&
            (moves == null || moves.Free) && (respawn == null || !respawn.Busy);

        private static bool IsKid(Interactor who) => who != null && who.gameObject.activeInHierarchy &&
            who.Shifter != null && who.Shifter.Size == ShiftSize.Kid && !who.Shifter.Shifting;

        private bool NearSpot(Interactor who, bool playing)
        {
            // Maker fits the trigger to the desk edge. This extra check excludes the desktop and anyone behind it.
            Vector3 feet = transform.InverseTransformPoint(who.transform.position) - playSpot.center;
            Vector3 size = playSpot.size;
            return Mathf.Abs(feet.x) < size.x * (playing ? 0.85f : 0.75f) &&
                feet.z > -size.z * (playing ? 1.1f : 0.65f) && feet.z < size.z * (playing ? 1.7f : 1.4f) &&
                feet.y > -size.y && feet.y < size.y * 0.30f;
        }

        private bool ReadControls(out float steer, out bool confirm, out bool exit)
        {
            steer = 0f;
            confirm = exit = false;
            bool hasDevice = false;
            var paired = playerInput.Paired;
            if (paired == null)
            {
                foreach (InputDevice device in InputSystem.devices)
                    hasDevice |= ReadDevice(device, ref steer, ref confirm, ref exit);
            }
            else
            {
                foreach (InputDevice device in paired)
                    hasDevice |= ReadDevice(device, ref steer, ref confirm, ref exit);
            }
            return hasDevice;
        }

        private bool ReadDevice(InputDevice device, ref float steer, ref bool confirm, ref bool exit)
        {
            if (device == null || !device.added) return false;
            float axis;
            if (device is Keyboard key)
            {
                bool up = key.wKey.isPressed || key.upArrowKey.isPressed;
                bool down = key.sKey.isPressed || key.downArrowKey.isPressed;
                axis = (up ? 1f : 0f) - (down ? 1f : 0f);
                confirm |= key.enterKey.isPressed || key.numpadEnterKey.isPressed;
                exit |= key.escapeKey.isPressed;
            }
            else if (device is Gamepad pad)
            {
                axis = pad.dpad.ReadValue().y;
                if (Mathf.Approximately(axis, 0f))
                {
                    float deadZone = Mathf.Clamp(settings.stickDeadZone, 0f, 0.55f);
                    float y = pad.leftStick.ReadValue().y;
                    axis = Mathf.Sign(y) * Mathf.InverseLerp(deadZone, 1f, Mathf.Abs(y));
                }
                confirm |= pad.buttonSouth.isPressed;
                exit |= pad.buttonEast.isPressed || pad.startButton.isPressed;
            }
            else return false;
            if (Mathf.Abs(axis) > Mathf.Abs(steer)) steer = axis;
            return true;
        }

        private void OnBounce(FamilyComputerMatch.Contact contact)
        {
            worldDisplay?.Bounce(contact);
            overlay.Bounce(contact);

            // Reuse the authored levels and clips, but keep playback local so exiting can stop its tail.
            UiSounds sounds = UiSounds.Load();
            if (sounds == null) return;
            CourseSounds.Cue cue = contact == FamilyComputerMatch.Contact.Paddle ? sounds.click : sounds.move;
            if (cue.clip == null || cue.volume <= 0f) return;
            if (bounceAudio == null)
            {
                bounceAudio = gameObject.AddComponent<AudioSource>();
                bounceAudio.playOnAwake = false;
                bounceAudio.spatialBlend = 0f;
            }
            // Default listener routing applies PlayerOptions master volume, mute and listener pause.
            bounceAudio.PlayOneShot(cue.clip, cue.volume);
        }

        private void StopBounceAudio()
        {
            if (bounceAudio != null) bounceAudio.Stop();
        }

        private void DrawMatch()
        {
            worldDisplay?.Game(match);
            overlay.Game(match);
        }

        private void OnApplicationFocus(bool focused) { if (!focused) Finish(); }
        private void OnApplicationPause(bool paused) { if (paused) Finish(); }
        private void OnModeChanged(GameMode.Mode from, GameMode.Mode to) => Finish();

        private void Finish()
        {
            pending = null;
            if (state == State.Idle) return;
            state = State.Idle;
            StopBounceAudio();
            overlay?.Show(false);
            wasAvailable = Available;
            worldDisplay?.Standby(wasAvailable, match);
            if (parkedInteractor && user != null) user.enabled = true;
            // Those menus manage their own input and cursor restoration.
            if (playerInput != null && !playerInput.enabled && !DebugConsole.IsOpen && !PauseMenu.IsOpen && !TitleMenu.IsOpen)
                playerInput.enabled = true;
            if (rig != null && rig.MenuHeld)
            {
                bool anotherCursorOwner = MenuBusy || GameMode.Current != GameMode.Mode.Play;
                CursorLockMode externalLock = Cursor.lockState;
                bool externalVisibility = Cursor.visible;
                rig.SetMenuHold(false);
                if (rig.OwnsCursor)
                {
                    Cursor.lockState = anotherCursorOwner ? externalLock : priorCursorLock;
                    Cursor.visible = anotherCursorOwner ? externalVisibility : priorCursorVisible;
                }
            }
            parkedInteractor = false;
            user = null;
            playerInput = null;
            moves = null;
            respawn = null;
            rig = null;
        }

        private void OnDisable()
        {
            GameMode.Changed -= OnModeChanged;
            Finish();
            worldDisplay?.Show(false);
        }

        private void OnDestroy()
        {
            overlay?.Destroy();
            worldDisplay?.Destroy();
            if (bounceAudio != null) Destroy(bounceAudio);
            if (ownsSettings && settings != null) Destroy(settings);
        }
    }
}
