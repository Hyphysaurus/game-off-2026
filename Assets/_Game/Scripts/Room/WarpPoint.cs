using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A warp point (D-0393, his "claimed rooms and warp points will be essential, once discovered"): a flag in a room.
    /// Walking into it RAISES it, once for the save slot (the slot's seen list, "warp:" + Id), and every time it is walked
    /// into it is where a fall puts the toy back and where Continue starts. A raised flag can be travelled to from the
    /// house map (WarpTravel; the map's travel bar).
    /// THE HOUSE CAN GROW: nothing lists the flags. Each one in the open scene registers itself, so a new room gets one by
    /// dragging in Prefabs/Pieces/Traversal/WarpPoint.prefab and typing an Id (never change it afterwards: saves hold it)
    /// and a Title. Online and in a party it is only a checkpoint: nothing is raised or saved.
    /// The bedroom's stands at the corner of the box the player wakes in and goes up by itself when they grow out of it
    /// (D-0580): a new game is saved from its first minutes on, whichever way they walk.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class WarpPoint : MonoBehaviour
    {
        private const string SeenPrefix = "warp:";

        [SerializeField, Tooltip("Its name in the save. Unique in the house; never change it once people have saves.")] private string id = "";
        [SerializeField, Tooltip("The name the map and the toast show.")] private string title = "";
        [SerializeField, Tooltip("Its place in the map's travel list, lowest first.")] private int order;
        [SerializeField, Tooltip("Where a traveller stands and which way they face: this object if empty.")] private Transform arrive;
        [SerializeField, Tooltip("On: only a toy fits here. A kid walking over it claims nothing, and a kid travelling here arrives as the toy.")] private bool toyOnly;
        [Header("The box beside it (D-0580)")]
        [SerializeField, Tooltip("The box the player wakes in. Whoever grows out of it raises this flag there and then, without walking to it. Empty: only walking into the flag counts.")] private BoxBurst box;
        [SerializeField, Min(0f), Tooltip("How far from the flag they may stand then, across the floor.")] private float boxReach = 45f;
        [Header("Look")]
        [SerializeField, Tooltip("The flag: short while asleep, it springs to its full height when raised.")] private Transform visual;
        [SerializeField, Range(0.1f, 1f), Tooltip("The flag's height while asleep, as a share of its full height.")] private float asleepHeight = 0.4f;
        [SerializeField, Min(0.05f), Tooltip("Seconds the flag takes to spring up.")] private float popSeconds = 0.45f;
        [SerializeField, Tooltip("Shown only once raised (a glow).")] private GameObject litWhenRaised;
        [Header("Words (placeholder)")]
        [SerializeField, Tooltip("The toast when it is raised and the house map is owned. {0} = Title.")] private string raisedToast = "{0} flag raised. Open the map (M) to travel between flags.";
        [SerializeField, Tooltip("The toast when it is raised before the house map is found. {0} = Title.")] private string raisedNoMapToast = "{0} flag raised. Find the house map to travel between flags.";
        [SerializeField] private string toastTitle = "Saved";

        private static readonly List<WarpPoint> all = new List<WarpPoint>();
        /// <summary>Every warp point switched on in the loaded scenes, in no order.</summary>
        public static IReadOnlyList<WarpPoint> All => all;

        private Vector3 _fullScale = Vector3.one;
        private bool _raised;
        private float _popStart = -1f;

        public string Id => id;
        public string Title => string.IsNullOrEmpty(title) ? name : title;
        public int Order => order;
        public bool ToyOnly => toyOnly;
        /// <summary>True once this save slot has raised it.</summary>
        public bool Raised => _raised;
        public Vector3 ArrivePosition => arrive != null ? arrive.position : transform.position;
        public Quaternion ArriveFacing => Quaternion.Euler(0f, (arrive != null ? arrive : transform).eulerAngles.y, 0f);

        private void Reset() { GetComponent<Collider>().isTrigger = true; }

        private void Awake() { if (visual != null) _fullScale = visual.localScale; }

        private void Start()
        {
            // D-0580: a game begun before this flag went up by itself may have no save at all, and the title called its slot
            // empty (New Game would have wiped it). It gets this one.
            if (box == null || id.Length == 0) return;
            for (int slot = 0; slot < SaveGame.Slots; slot++)
            {
                if (SaveGame.Has(slot) || !box.OpenedIn(slot)) continue;
                SaveGame.Save(slot, ArrivePosition, ArriveFacing.eulerAngles.y, ShiftSize.Kid, Title);
                SaveGame.MarkSeen(slot, SeenPrefix + id);
                Debug.Log($"[Warp] slot {slot + 1} had a game but no save: it goes on at '{id}'");
            }
        }

        private void OnEnable()
        {
            foreach (WarpPoint other in all)
                if (other.id == id) Debug.LogWarning($"[Warp] two warp points share the Id '{id}': {other.name} and {name}. Give each its own.", this);
            all.Add(this);
            SaveGame.Changed += ReadSlot;
            GameEvents.Shifted += OnShifted;
            ReadSlot();
        }

        private void OnDisable()
        {
            all.Remove(this);
            SaveGame.Changed -= ReadSlot;
            GameEvents.Shifted -= OnShifted;
        }

        // Another slot, a New Game, or this flag's own mark: what the slot says is what shows.
        private void ReadSlot()
        {
            bool raised = id.Length > 0 && SaveGame.Seen(SaveGame.Slot, SeenPrefix + id);
            if (raised == _raised && _popStart >= 0f) return;   // its own mark, mid-spring
            _raised = raised;
            _popStart = -1f;
            Show(_raised ? 1f : 0f);
        }

        private void OnTriggerEnter(Collider other)
        {
            Shifter shifter = PlayerTouch.Find(other, out _);   // on foot or the first-person body
            if (shifter == null || shifter.Shifting) return;
            Claim(shifter);
        }

        /// <summary>D-0580: grown out of the box beside this flag (its walls fell as that shift began).</summary>
        private void OnShifted(Shifter who, ShiftSize size)
        {
            if (_raised || box == null || !box.Burst || size != ShiftSize.Kid) return;
            Vector3 off = who.transform.position - transform.position;
            off.y = 0f;
            if (off.magnitude <= boxReach) Claim(who);
        }

        private void Claim(Shifter shifter)
        {
            if (id.Length == 0 || (toyOnly && shifter.Size != ShiftSize.Toy)) return;
            if (!shifter.TryGetComponent(out Respawn respawn)) return;
            Vector3 at = ArrivePosition;
            Quaternion facing = ArriveFacing;
            respawn.SetPoint(at, facing);
            if (!HouseAtlasDiscovery.SoloSession) return;   // online: a checkpoint and no more
            SaveGame.Save(at, facing.eulerAngles.y, shifter.Size, Title);
            if (_raised) { _popStart = Time.time; return; }   // saved again: it ducks and springs up, no words
            Raise(true);
            string words = HouseMapState.Owned ? raisedToast : raisedNoMapToast;
            if (!string.IsNullOrEmpty(words)) Toasts.Show(string.Format(words, Title), ToastKind.Got, toastTitle);
            UiAudio.Play(UiAudio.Kind.Confirm);
            Debug.Log($"[Warp] raised '{id}' ({Title}) in slot {SaveGame.Slot + 1}");
        }

        private void Raise(bool spring)
        {
            _raised = true;
            _popStart = spring ? Time.time : -1f;
            if (!spring) Show(1f);
            if (litWhenRaised != null) litWhenRaised.SetActive(true);
            SaveGame.MarkSeen(SaveGame.Slot, SeenPrefix + id);
        }

        /// <summary>The debug console's "warps": raises every flag in the loaded scenes for this slot. How many it raised.</summary>
        public static int RaiseAll()
        {
            int raised = 0;
            foreach (WarpPoint point in all.ToArray())
            {
                if (point._raised || point.id.Length == 0) continue;
                point.Raise(false);
                raised++;
            }
            return raised;
        }

        private void Update()
        {
            if (_popStart < 0f) return;
            float t = Mathf.Clamp01((Time.time - _popStart) / popSeconds);
            // Past its height and back: a spring, not a slide.
            float eased = 1f + 2.70158f * Mathf.Pow(t - 1f, 3f) + 1.70158f * Mathf.Pow(t - 1f, 2f);
            Show(eased);
            if (t >= 1f) _popStart = -1f;
        }

        /// <summary>0 = asleep (short), 1 = raised (its full height); past 1 on the spring's way.</summary>
        private void Show(float raisedShare)
        {
            if (visual != null)
            {
                float height = Mathf.LerpUnclamped(asleepHeight, 1f, raisedShare);
                visual.localScale = new Vector3(_fullScale.x, _fullScale.y * height, _fullScale.z);
            }
            if (litWhenRaised != null && _popStart < 0f) litWhenRaised.SetActive(_raised);
        }
    }
}
