using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The toy's way into the claw machine's glass case and out again (D-0421). Use the sliding service hatch on the roof
    /// to drop into the case. Out: E at the chute's hole (ClawCaseExit) and you slide out of the
    /// machine's flap. Toy only; nothing happens while a claw round runs. A drop either way is never a fall that resets you.
    /// The case's checkpoint is never set, so a reset from inside goes back to where you were before. Made by
    /// Shift Jam > Mini Games > Land Claw Star (D-0421).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ClawCaseDoor : MonoBehaviour, ISizeGated, IInteractable
    {
        private const string ToldKey = "claw-case:told";

        [SerializeField] private ClawGame game;
        [SerializeField, Tooltip("Where the toy drops into the case: position and facing.")] private Transform inside;
        [SerializeField, Tooltip("Where the toy comes out, in front of the flap: position and facing.")] private Transform outside;
        [SerializeField, Min(0.1f)] private float cooldown = 1f;
        [SerializeField] private Transform leftPanel, rightPanel;
        [SerializeField, Min(0.1f)] private float slideSeconds = 0.24f;
        [SerializeField, Min(0f)] private float travel = 1.55f;

        private ClawGameSettings _s;
        private AudioSource _voice;
        private Interactor _leaving, _entering;
        private Vector3 _leftClosed, _rightClosed;
        private float _slide;
        private float _readyAt;

        public bool AnySize => false;
        public ShiftSize RequiredSize => ShiftSize.Toy;

        private void Awake()
        {
            _s = ClawGameSettings.Load();
            GetComponent<Collider>().isTrigger = true;
            if (leftPanel != null) _leftClosed = leftPanel.localPosition;
            if (rightPanel != null) _rightClosed = rightPanel.localPosition;
        }

        private static bool IsToy(Shifter s) => s != null && !s.Shifting && s.Size == ShiftSize.Toy;

        private bool CanEnter(Interactor who)
        {
            if (who == null || !IsToy(who.Shifter) || game == null || game.Occupied ||
                inside == null || Time.time < _readyAt || _leaving != null) return false;
            Vector3 delta = who.transform.position - transform.position;
            return Mathf.Abs(delta.y) < 1.5f && delta.x * delta.x + delta.z * delta.z <= 2.6f * 2.6f;
        }

        public string PromptFor(Interactor who) =>
            _entering == null && CanEnter(who) ? "Drop into the claw machine" : "";

        public void Interact(Interactor who)
        {
            if (_entering == null && CanEnter(who)) _entering = who;
        }

        private void Slide()
        {
            // Recheck at the end of the animation. A size shift or a new round cancels entry.
            if (!CanEnter(_entering)) _entering = null;
            _slide = Mathf.MoveTowards(_slide, _entering != null ? 1f : 0f, Time.deltaTime / Mathf.Max(0.1f, slideSeconds));
            Vector3 shift = Vector3.right * (travel * Mathf.SmoothStep(0f, 1f, _slide));
            if (leftPanel != null) leftPanel.localPosition = _leftClosed - shift;
            if (rightPanel != null) rightPanel.localPosition = _rightClosed + shift;
            if (_entering == null || _slide < 1f) return;
            var who = _entering;
            _entering = null;
            Enter(who.Shifter);
        }

        private void Enter(Shifter shifter)
        {
            if (!Move(shifter, inside)) return;
            game.ToyCameIn();
            Play(_s.toyIn);
            if (!SaveGame.Seen(SaveGame.Slot, ToldKey))
            {
                SaveGame.MarkSeen(SaveGame.Slot, ToldKey);
                Toasts.Show(_s.insideToast);
            }
            PlayLog.Tell("claw case: the toy dropped in");
        }

        /// <summary>The words beside E at the chute, for the toy.</summary>
        public string ExitPromptFor(Interactor who) =>
            who != null && IsToy(who.Shifter) && game != null && !game.Occupied ? _s.chutePrompt : "";

        /// <summary>Only noted: the move happens from Update, outside the player's input callback.</summary>
        public void Leave(Interactor who) => _leaving = who;

        private void Update()
        {
            if (_entering != null || _slide > 0f) Slide();
            if (_leaving == null) return;
            Interactor who = _leaving;
            _leaving = null;
            if (ExitPromptFor(who).Length == 0 || !Move(who.Shifter, outside)) return;
            game.SwingFlap();
            Play(_s.toyIn);
            PlayLog.Tell("claw case: the toy slid out of the chute");
        }

        /// <summary>The toy is put out of the chute (the hunt's end, D-0432).</summary>
        public void PutOut(Interactor who)
        {
            if (who == null || !IsToy(who.Shifter) || !Move(who.Shifter, outside)) return;
            game.SwingFlap();
            Play(_s.toyIn);
        }

        private bool Move(Shifter shifter, Transform to)
        {
            if (to == null || !shifter.TryGetComponent(out PlayerMotor motor)) return false;
            _readyAt = Time.time + cooldown;
            motor.Warp(to.position, Quaternion.Euler(0f, to.eulerAngles.y, 0f));
            if (shifter.TryGetComponent(out Respawn respawn)) respawn.SoftLandingOnce();   // after the warp, which forgets it
            ShoulderCamera cam = PlayerSlot.RigFor(motor);
            if (cam != null) cam.Warp(to.eulerAngles.y);
            return true;
        }

        private void Play(CourseSounds.Cue cue)
        {
            if (cue.clip == null) return;
            if (_voice == null) { _voice = gameObject.AddComponent<AudioSource>(); _voice.playOnAwake = false; _voice.spatialBlend = 0f; }
            _voice.pitch = 1f + Random.Range(-cue.pitchSpread, cue.pitchSpread);
            _voice.PlayOneShot(cue.clip, cue.volume);
        }
    }
}
