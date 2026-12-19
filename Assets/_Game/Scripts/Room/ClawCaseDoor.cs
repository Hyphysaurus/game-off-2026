using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The toy's way into the claw machine's glass case and out again (D-0421). In: hop into the bucket on the machine's roof
    /// (this object's trigger) and you drop into the case. Out: E at the chute's hole (ClawCaseExit) and you slide out of the
    /// machine's flap. Toy only; nothing happens while a claw round runs. A drop either way is never a fall that resets you.
    /// The case's checkpoint is never set, so a reset from inside goes back to where you were before. Made by
    /// Shift Jam > Mini Games > Land Claw Star (D-0421).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ClawCaseDoor : MonoBehaviour, ISizeGated
    {
        private const string ToldKey = "claw-case:told";

        [SerializeField] private ClawGame game;
        [SerializeField, Tooltip("Where the toy drops into the case: position and facing.")] private Transform inside;
        [SerializeField, Tooltip("Where the toy comes out, in front of the flap: position and facing.")] private Transform outside;
        [SerializeField, Min(0.1f)] private float cooldown = 1f;

        private ClawGameSettings _s;
        private AudioSource _voice;
        private Interactor _leaving;
        private float _readyAt;

        public bool AnySize => false;
        public ShiftSize RequiredSize => ShiftSize.Toy;

        private void Awake()
        {
            _s = ClawGameSettings.Load();
            GetComponent<Collider>().isTrigger = true;
        }

        private static bool IsToy(Shifter s) => s != null && !s.Shifting && s.Size == ShiftSize.Toy;

        private void OnTriggerEnter(Collider other) => TryIn(other);
        private void OnTriggerStay(Collider other) => TryIn(other);

        private void TryIn(Collider other)
        {
            if (Time.time < _readyAt || game == null || game.Occupied) return;
            Shifter shifter = other.GetComponentInParent<Shifter>();
            if (!IsToy(shifter)) return;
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
