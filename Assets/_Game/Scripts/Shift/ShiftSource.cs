using UnityEngine;
using UnityEngine.Events;

namespace ShiftJam
{
    /// <summary>
    /// The glowing thing in the room that changes the player's size when used. A core is a battery: it can
    /// start dormant (dark, unusable) until something wakes it (a flashlight switched on, a beam held on it),
    /// and it can be spent after a number of uses. The rule lives here, on the thing, so a dormant core on a
    /// bed and a core inside a flashlight behave the same way.
    /// </summary>
    public sealed class ShiftSource : MonoBehaviour, IInteractable
    {
        /// <summary>ChargeOnly (D-0090): no shift at all, E fills the charge the player carries (the hallway's lesson core).</summary>
        public enum Mode { Toggle, GrowOnly, ShrinkOnly, ChargeOnly }

        [SerializeField] private Mode mode = Mode.Toggle;
        [SerializeField, Tooltip("D-0570: this core keeps to its Mode even while Shift Settings > Cores Work Both Ways is on.")] private bool oneWay;
        [SerializeField, Tooltip("Shown when the player is the wrong size for this source (\"Too big to hold\"). Empty hides the prompt.")]
        private string wrongSizePrompt = "";
        [Header("Power")]
        [SerializeField, Tooltip("Dark and unusable until Awaken() is called (by a Flashlight or a LightSensor).")] private bool startDormant;
        [SerializeField, Tooltip("Shown while dormant. Empty hides the prompt (and E does nothing: the core is not a target). A Sleep Hint beside it can bring a line back later (D-0215).")] private string dormantPrompt = "Dark";
        [SerializeField, Tooltip("D-0253 (his 26 Nov: \"the toast shouldnt TELL us what to do ... it should be a hint thats dialogue based out of the character\"): E on it while dormant, the player says this in its speech card (a thought, not an order), at most once every Thought Every seconds. Empty = none (the prompt alone shakes, as before). PLACEHOLDER words.")]
        private string dormantThought = "";
        [SerializeField, Tooltip("The word in the thought that wobbles (empty = none).")] private string thoughtWobble = "";
        [SerializeField, Min(0f), Tooltip("Seconds before the thought can come again.")] private float thoughtEvery = 8f;
        [SerializeField, Tooltip("While dormant (and not spent) its orb breathes and hums so it can be found in the dark (D-0214; the breath and the hum's numbers are on the orb, Resources/FX/ShiftOrbVisual). Off = dark and silent.")] private bool sleepCues = true;
        [SerializeField, Tooltip("Shifts this core gives before it is spent. 0 = unlimited.")] private int uses = 0;
        [SerializeField, Tooltip("Shown once spent. Empty hides the prompt.")] private string spentPrompt = "";
        [Header("Where it is used from")]
        [SerializeField, Min(0f), Tooltip("Above 0: the player must stand up where the core is (on the bed, on the sill) to use it: feet no more than this far below the core's middle (world units), and on the ground. From the floor below it reads Climb Prompt and does nothing. 0 = usable from anywhere in reach.")]
        private float standWithin;
        [SerializeField, Tooltip("Shown to a player below the core when Stand Within is set.")] private string climbPrompt = "Climb up to reach it";
        [Header("Looks")]
        [SerializeField, Tooltip("Active only while awake and not spent: the glow, the sparks.")] private GameObject[] awakeOnly;
        [SerializeField, Tooltip("Active only while dormant: a dim ember so the player can find it in the dark.")] private GameObject[] dormantOnly;
        [SerializeField, Tooltip("Optional. The core's solid body: gets the lit material when awake, the dark one otherwise.")] private Renderer marble;
        [SerializeField] private Material marbleAwake;
        [SerializeField] private Material marbleDark;
        [Header("Events")]
        [SerializeField, Tooltip("Hook Feel feedbacks here: the flash, the punch, the sound.")] private UnityEvent onUsed;
        // Waking is communicated by the orb and its interaction prompt, not a global success toast.
        [SerializeField] private UnityEvent onAwaken;
        [SerializeField] private UnityEvent onSleep;
        [SerializeField] private UnityEvent onSpent;

        private int _used;
        private ShiftOrb _orb;   // its look, once Dress has hung it (Start)

        /// <summary>A ChargeOnly core's prompts (placeholder wording, his to change).</summary>
        public const string ChargePrompt = "Take the shift charge", ChargeFullPrompt = "Charge full";

        /// <summary>Raised each time this core shifts the player (after the size has changed). The orb's strike listens here.</summary>
        public event System.Action Used;

        public bool Dormant { get; private set; }
        public bool Spent => uses > 0 && _used >= uses;
        public bool Usable => !Dormant && !Spent;

        /// <summary>The line shown while dormant (empty: no prompt, and E finds nothing here). A Sleep Hint sets it when the
        /// player has lingered by the sleeping core (D-0215).</summary>
        public string DormantPrompt
        {
            get => dormantPrompt;
            set => dormantPrompt = value ?? "";
        }

        /// <summary>Asleep: dormant, not spent, and it says so in the dark (D-0214).</summary>
        public bool Sleeping => Dormant && !Spent && sleepCues;

        private void Awake()
        {
            Dormant = startDormant;
            ApplyLooks();
        }

        private void Start()
        {
            // Every core wears the shift orb (D-0062). One that was not built with it gets it here, so the course,
            // the Workshop and the Pocket Core need no rebuild.
            ShiftOrbLink.Dress(this);
            _orb = GetComponentInChildren<ShiftOrb>(true);
            if (_orb != null) _orb.SetSleeping(Sleeping);
        }

        /// <summary>Hands the looks to something else (the orb): the old glow, sparks, ember and marble are switched
        /// off and no longer follow this core's state.</summary>
        public void RetireLooks()
        {
            if (awakeOnly != null) foreach (var go in awakeOnly) if (go != null) go.SetActive(false);
            if (dormantOnly != null) foreach (var go in dormantOnly) if (go != null) go.SetActive(false);
            awakeOnly = null;
            dormantOnly = null;
            marble = null;
        }

        private static ShiftSettings _rules;
        private static bool _rulesLooked;
        /// <summary>The shift settings' core rules (the first Shifter's ShiftSettings; null before any player wakes).</summary>
        private static ShiftSettings Rules
        {
            get
            {
                if (_rules == null && !_rulesLooked)
                {
                    _rulesLooked = true;
                    Shifter s = FindFirstObjectByType<Shifter>();
                    _rules = s != null ? s.Settings : null;
                }
                return _rules;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetRules() { _rules = null; _rulesLooked = false; }

        /// <summary>Power on: the core lights up and can be used. Nothing happens if already awake.</summary>
        public void Awaken()
        {
            if (!Dormant) return;
            Dormant = false;
            ApplyLooks();
            // D-0261: waking a core gives this PC's player its carried charge.
            if (Rules != null && Rules.wakingRefills)
                foreach (ShiftCharge c in FindObjectsByType<ShiftCharge>(FindObjectsSortMode.None))
                    if (c.HasHud) c.Refill(RefillFrom.Core);
            onAwaken?.Invoke();
            GameEvents.RaiseSourceAwakened(this);
        }

        /// <summary>Power off: back to dark. A spent core stays spent.</summary>
        public void Sleep()
        {
            if (Dormant) return;
            if (Rules == null || Rules.coresStayAwake) return;   // D-0261: once woken, awake for good
            Dormant = true;
            ApplyLooks();
            onSleep?.Invoke();
        }

        private void ApplyLooks()
        {
            bool awake = !Dormant && !Spent;
            bool ember = Dormant && !Spent;
            if (awakeOnly != null) foreach (var go in awakeOnly) if (go != null) go.SetActive(awake);
            if (dormantOnly != null) foreach (var go in dormantOnly) if (go != null) go.SetActive(ember);
            if (marble != null)
            {
                Material want = awake ? marbleAwake : marbleDark;
                if (want != null) marble.sharedMaterial = want;
            }
            if (_orb != null) _orb.SetSleeping(Sleeping);   // the orb breathes and hums only while it can be woken (D-0214)
        }

        /// <summary>Whether the player's feet are up where the core is (Stand Within). The reach of a kid's hand is
        /// 56 ahead and 60 up, so a core on the bed or the window sill was used from the floor and the climb was skipped
        /// (walk check 19 Nov, D-0083).</summary>
        private bool HighEnough(Interactor who) => standWithin <= 0f || transform.position.y - who.transform.position.y <= standWithin;

        /// <summary>D-0570 (the jam page: "at the orb on the bed I could shrink but not grow"): what using it does now: both ways, unless it
        /// is told to keep to its Mode, or growing here would be in a toy-sized place (D-0366).</summary>
        private Mode Works(Shifter shifter)
        {
            if (mode == Mode.Toggle || mode == Mode.ChargeOnly || oneWay) return mode;
            ShiftSettings rules = shifter != null && shifter.Settings != null ? shifter.Settings : Rules;
            if (rules == null || !rules.coresWorkBothWays) return mode;
            if (mode == Mode.ShrinkOnly && shifter != null && shifter.Size == ShiftSize.Toy)
            {
                var charge = shifter.GetComponent<ShiftCharge>();
                if (charge != null && charge.ToySizedHere()) return mode;
            }
            return Mode.Toggle;
        }

        /// <summary>Using it does something for a player of <paramref name="size"/> (CoreMarker: which core refills whom).</summary>
        public bool Serves(ShiftSize size)
        {
            Mode m = Works(null);
            return m == Mode.Toggle || m == Mode.ChargeOnly || (m == Mode.GrowOnly) == (size == ShiftSize.Toy);
        }

        private const string GrowWords = "Grow to life size", ShrinkWords = "Shrink to toy size";
        private static string Words(string own, string standard) => string.IsNullOrWhiteSpace(own) ? standard : own;

        public string PromptFor(Interactor who)
        {
            Shifter shifter = who.Shifter;
            if (shifter == null || shifter.Shifting) return "";
            if (Spent) return spentPrompt;
            if (Dormant) return dormantPrompt;
            if (mode == Mode.ChargeOnly)
            {
                var charge = shifter.GetComponent<ShiftCharge>();
                if (charge == null) return "";
                return charge.Charges >= charge.Max ? ChargeFullPrompt : ChargePrompt;
            }
            bool toy = shifter.Size == ShiftSize.Toy;
            Mode works = Works(shifter);
            string grow = Words(shifter.Settings != null ? shifter.Settings.growWords : null, GrowWords), shrink = Words(shifter.Settings != null ? shifter.Settings.shrinkWords : null, ShrinkWords);
            string shift = works == Mode.GrowOnly ? (toy ? grow : null) : works == Mode.ShrinkOnly ? (toy ? null : shrink) : toy ? grow : shrink;
            if (shift == null) return wrongSizePrompt;
            return HighEnough(who) ? shift : climbPrompt;
        }

        private float _thoughtAt = -100f;

        /// <summary>The dormant thought in the speech card of the player played on this PC (D-0253).</summary>
        private void Think(Interactor who)
        {
            if (string.IsNullOrWhiteSpace(dormantThought) || Time.unscaledTime - _thoughtAt < thoughtEvery) return;
            var charge = who != null ? who.GetComponent<ShiftCharge>() : null;
            if (charge == null || !charge.HasHud) return;
            _thoughtAt = Time.unscaledTime;
            SayStyle style = SayStyle.Default;
            style.wobbleWord = thoughtWobble ?? "";
            Toasts.Say(dormantThought, style);
        }

        public void Interact(Interactor who)
        {
            Shifter shifter = who.Shifter;
            if (shifter == null || shifter.Shifting) return;
            if (shifter.Settings != null && shifter.Settings.HeldOnline) { GameEvents.RaiseUseRefused(who, shifter.Settings.notOnlineWords); return; }   // D-0267
            if (!Usable)
            {
                GameEvents.RaiseUseRefused(who, Spent ? spentPrompt : dormantPrompt);
                if (!Spent && Dormant) Think(who);
                return;
            }
            if (standWithin > 0f)
            {
                // Up where the core is, and standing: a kid jumping beside the bed must not shrink in mid-air.
                if (!HighEnough(who)) { GameEvents.RaiseUseRefused(who, climbPrompt); return; }
                var motor = who.GetComponent<PlayerMotor>();   // plain form: Fast Script Reload breaks `TryGetComponent(out ...) &&`
                if (motor != null && motor.isActiveAndEnabled && !motor.Grounded) { GameEvents.RaiseUseRefused(who, climbPrompt); return; }
            }
            if (mode == Mode.ChargeOnly)
            {
                // A battery and nothing else: the charge fills, the size stays. Full already: nothing to take.
                var battery = shifter.GetComponent<ShiftCharge>();
                if (battery == null || battery.Charges >= battery.Max) { GameEvents.RaiseUseRefused(who, ChargeFullPrompt); return; }
                battery.Refill(RefillFrom.Core);
                UiAudio.Play(UiAudio.Kind.Toast);   // the charge filled: a charge-only core makes no shift sound of its own (D-0100)
                onUsed?.Invoke();
                Used?.Invoke();
                _used++;
                if (Spent) { ApplyLooks(); onSpent?.Invoke(); }
                return;
            }
            Mode does = Works(shifter);
            ShiftSize before = shifter.Size, to = does == Mode.GrowOnly ? ShiftSize.Kid : does == Mode.ShrinkOnly ? ShiftSize.Toy : before == ShiftSize.Toy ? ShiftSize.Kid : ShiftSize.Toy;
            Vector3 slide = Vector3.zero;
            if (to != before && to == ShiftSize.Kid)
            {
                // D-0570: beside a wall or a piece of furniture the kid came up inside it. Now it steps out to the nearest clear spot.
                var room = shifter.GetComponent<ShiftCharge>();
                if (room != null && !room.RoomNear(out slide, transform)) { room.SayNoRoom(); GameEvents.RaiseUseRefused(who, ShiftCharge.NoRoom); return; }
            }
            shifter.ShiftTo(to, false, slide);
            if (shifter.Size == before) { GameEvents.RaiseUseRefused(who, wrongSizePrompt); return; }
            // A core is a battery: using one also refills the shift the player carries (D-0045).
            if (shifter.TryGetComponent(out ShiftCharge charge)) charge.Refill(RefillFrom.Core);
            onUsed?.Invoke();
            Used?.Invoke();
            _used++;
            if (Spent)
            {
                ApplyLooks();
                onSpent?.Invoke();
            }
        }
    }
}
