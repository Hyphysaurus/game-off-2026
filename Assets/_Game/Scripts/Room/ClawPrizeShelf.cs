using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Displays the original won toys when set down on a numbered pad. Normal grab takes them back.</summary>
    [DisallowMultipleComponent]
    public sealed class ClawPrizeShelf : MonoBehaviour
    {
        internal const int Capacity = 3;
        private const float SeatTolerance = 0.35f;
        private const float RestGap = 0.025f;
        private const string IdleTitle = "CLAW PRIZE SHELF";
        private const string Instructions = IdleTitle + "\n<size=60%>SET A WON TOY ON A PAD  /  GRAB TO TAKE IT BACK</size>";
        private static readonly string[] Numbers = { "1", "2", "3" };
        private static readonly string[] EmptyLabels = { "1  /  EMPTY", "2  /  EMPTY", "3  /  EMPTY" };
        private static readonly string[] FilledLabels = { "1  /  ON SHOW", "2  /  ON SHOW", "3  /  ON SHOW" };

        [Serializable]
        private sealed class Slot
        {
            public BoxCollider pad;
            public TMP_Text label;
            [NonSerialized] public Rigidbody body;
            [NonSerialized] public RigidbodyConstraints previousConstraints;
            [NonSerialized] public ClawPrizeShelfReveal reveal;
            [NonSerialized] public Vector3 labelScale;   // the label's own size, read the first time it pulses
            [NonSerialized] public bool labelScaleKnown;
        }

        [SerializeField] private ClawGame claw;
        [SerializeField] private Transform prizePool;
        [SerializeField] private TMP_Text sign;
        [SerializeField] private Slot[] slots;

        private readonly Dictionary<Transform, string> _keys = new Dictionary<Transform, string>();
        private readonly HashSet<Rigidbody> _releasedPrizes = new HashSet<Rigidbody>();
        private readonly Collider[] _placementHits = new Collider[16];
        private ClawPrizeShelfSettings _settings;
        private Transform _setDown;
        private int _setDownSlot;
        private int _activeSlot;
        private bool _checkSaves;
        private bool _wired;

        private bool Available => _wired && _settings.on && !NetSession.InParty;

        private void Awake()
        {
            _settings = ClawPrizeShelfSettings.Load();
            if (claw == null || prizePool == null || slots == null || slots.Length != Capacity) return;
            foreach (Slot slot in slots)
                if (slot == null || slot.pad == null) return;

            // Same key as the claw, but only for its actual scene instances. No name-based scan of loose props.
            string prefix = ClawGameSettings.Load().saveKey;
            if (string.IsNullOrEmpty(prefix)) return;
            var names = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (Transform child in prizePool)
            {
                if (child.GetComponent<DarkMonster>() == null) continue;
                names.TryGetValue(child.name, out int count);
                names[child.name] = count + 1;
            }
            foreach (Transform child in prizePool)
                if (child.GetComponent<DarkMonster>() != null && names[child.name] == 1)
                    _keys.Add(child, prefix + child.name);
            _wired = _keys.Count > 0;
        }

        private void OnEnable()
        {
            if (!_wired) return;
            _activeSlot = SaveGame.Slot;
            _checkSaves = true;
            GameEvents.SetDown += RememberSetDown;
            GameEvents.PickedUp += PickedUp;
            SaveGame.Changed += CheckSaves;
        }

        private void OnDisable()
        {
            if (!_wired) return;
            SaveGame.Changed -= CheckSaves;
            GameEvents.PickedUp -= PickedUp;
            GameEvents.SetDown -= RememberSetDown;
            _setDown = null;
            _releasedPrizes.Clear();
            ClearDisplay();
            RefreshLabels(false);
        }

        private void CheckSaves() => _checkSaves = true;

        private void RememberSetDown(Transform item)
        {
            if (!Available || GameMode.Current != GameMode.Mode.Play ||
                !TryWonToy(item, out Rigidbody body, out string key) || !_releasedPrizes.Contains(body)) return;
            int saveSlot = SaveGame.Slot;
            if (!SaveGame.Seen(saveSlot, key)) return;
            // ThirdPersonGrab raises SetDown before it aligns the toy to its support and restores its body.
            _setDown = item;
            _setDownSlot = saveSlot;
        }

        private void PickedUp(Transform item)
        {
            if (!_keys.ContainsKey(item)) return;
            foreach (Slot slot in slots)
            {
                if (slot.body == null || slot.body.transform != item) continue;
                Unseat(slot);
                if (Available && _settings.sounds) UiAudio.Play(UiAudio.Kind.Select);
                break;
            }

            // The spring disables gravity, then Carryable makes the held body kinematic. These specific toys need a
            // dynamic body for the spring to move them. The separate Carrier keeps gravity on and is untouched.
            if (Available && TryWonToy(item, out Rigidbody body, out string key) && _releasedPrizes.Contains(body) &&
                !body.useGravity && item.GetComponent<Carryable>().IsCarried && SaveGame.Seen(SaveGame.Slot, key))
                body.isKinematic = false;
        }

        private void LateUpdate()
        {
            if (!_wired) return;
            bool available = Available;
            if (!available)
            {
                _setDown = null;
                _releasedPrizes.Clear();
                ClearDisplay();
                RefreshLabels(false);
                return;
            }

            int saveSlot = SaveGame.Slot;
            if (saveSlot != _activeSlot)
            {
                ClearDisplay();
                _activeSlot = saveSlot;
            }
            if (_checkSaves)
                _releasedPrizes.RemoveWhere(body => body == null || !TryWonToy(body.transform, out Rigidbody current, out string key) ||
                    current != body || !SaveGame.Seen(saveSlot, key));
            // A win is saved before the exit animation ends. Recognize that same body only once the machine has
            // physically released it (dynamic, gravity on, not held); a toy in the chute is never recognized here.
            foreach (Transform root in _keys.Keys)
            {
                if (TryWonToy(root, out Rigidbody body, out string key) && !body.isKinematic && body.useGravity &&
                    !_releasedPrizes.Contains(body) && !root.GetComponent<Carryable>().IsCarried && SaveGame.Seen(saveSlot, key))
                    _releasedPrizes.Add(body);
            }
            foreach (Slot slot in slots)
            {
                Rigidbody body = slot.body;
                if (body == null)
                {
                    // The prize can be destroyed while the visual copy still exists.
                    StopReveal(slot);
                    continue;
                }
                // First-person pickup does not raise PickedUp; that spring still turns gravity off.
                if (!body.useGravity || !TryWonToy(body.transform, out Rigidbody current, out string key) ||
                    body != current || (_checkSaves && !SaveGame.Seen(saveSlot, key)))
                    Unseat(slot);
                else if (slot.reveal != null && (!_settings.placementReveal || slot.reveal.Finished))
                    StopReveal(slot);
            }
            _checkSaves = false;

            Transform item = _setDown;
            _setDown = null;
            if (item != null && saveSlot == _setDownSlot && GameMode.Current == GameMode.Mode.Play &&
                TryWonToy(item, out Rigidbody loose, out string seenKey) && !loose.isKinematic && loose.useGravity &&
                !item.GetComponent<Carryable>().IsCarried && SaveGame.Seen(saveSlot, seenKey))
                TrySeat(loose);
            if (_settings.snapAssist && GameMode.Current == GameMode.Mode.Play) SeatResting();
            RefreshLabels(true);
            PulseNearest();
        }

        private bool TryWonToy(Transform item, out Rigidbody body, out string key)
        {
            body = null;
            key = null;
            // Carryable/rigidbody are added by ClawGame only on conversion to the toy. A reset re-enables the monster
            // and its walking controller immediately; do not mistake components awaiting deferred Destroy for a toy.
            return item != null && item.parent == prizePool && item.gameObject.activeInHierarchy &&
                _keys.TryGetValue(item, out key) && item.TryGetComponent(out DarkMonster monster) && !monster.enabled &&
                (!item.TryGetComponent(out CharacterController walker) || !walker.enabled) &&
                item.GetComponent<Carryable>() != null && item.TryGetComponent(out body) && body.detectCollisions &&
                item.TryGetComponent(out CapsuleCollider capsule) && capsule.enabled && !capsule.isTrigger && capsule.direction == 1;
        }

        /// <summary>D-0313, his "placing Treasure Chest monsters on shelf feels very awkward ... manipulating tiny objects as
        /// large human": every released won toy that has come to rest (not carried, slow) near a free pad is set on the
        /// nearest one. This also covers first person, whose pickup never raises SetDown, so a toy let go there was never
        /// seated at all.</summary>
        private void SeatResting()
        {
            float slow = _settings.restSpeed * _settings.restSpeed;
            foreach (Rigidbody body in _releasedPrizes)
            {
                if (body == null || body.isKinematic || !body.useGravity || body.linearVelocity.sqrMagnitude > slow) continue;
                bool seated = false;
                foreach (Slot slot in slots) if (slot.body == body) { seated = true; break; }
                if (seated) continue;
                Carryable carry = body.GetComponent<Carryable>();
                if (carry == null || carry.IsCarried) continue;
                if (NearestFreePad(body, _settings.snapReachPads, true) == null) continue;
                TrySeat(body);
            }
        }

        /// <summary>The free pad nearest across to <paramref name="body"/>'s middle within <paramref name="reachPads"/> pad
        /// widths (and, when <paramref name="checkHeight"/>, within the snap heights of its top), or null.</summary>
        private Slot NearestFreePad(Rigidbody body, float reachPads, bool checkHeight)
        {
            var capsule = body.GetComponent<CapsuleCollider>();
            if (capsule == null) return null;
            Bounds toy = capsule.bounds;
            float tall = Mathf.Max(0.01f, toy.size.y);
            Slot best = null;
            float bestGap = float.MaxValue;
            foreach (Slot slot in slots)
            {
                if (slot.body != null || !slot.pad.enabled || !slot.pad.gameObject.activeInHierarchy) continue;
                Bounds pad = slot.pad.bounds;
                if (checkHeight)
                {
                    float above = toy.min.y - pad.max.y;
                    if (above > _settings.snapAbove * tall || above < -_settings.snapBelow * tall) continue;
                }
                float width = Mathf.Max(pad.size.x, pad.size.z);
                Vector2 gap = new Vector2(toy.center.x - pad.center.x, toy.center.z - pad.center.z);
                float across = gap.magnitude;
                if (across > reachPads * width || across >= bestGap) continue;
                best = slot;
                bestGap = across;
            }
            return best;
        }

        /// <summary>While a won toy is carried near the shelf, the nearest free pad's label grows and shrinks a little:
        /// where to put it, without a word on screen (D-0313).</summary>
        private void PulseNearest()
        {
            Slot target = null;
            if (_settings.pulseNearestPad)
                foreach (Rigidbody body in _releasedPrizes)
                {
                    if (body == null) continue;
                    Carryable carry = body.GetComponent<Carryable>();
                    if (carry == null || !carry.IsCarried) continue;
                    target = NearestFreePad(body, _settings.pulseReachPads, false);
                    if (target != null) break;
                }
            foreach (Slot slot in slots)
            {
                if (slot.label == null) continue;
                Transform t = slot.label.transform;
                if (!slot.labelScaleKnown) { slot.labelScale = t.localScale; slot.labelScaleKnown = true; }
                float s = slot == target ? 1f + 0.12f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f)) : 1f;
                t.localScale = slot.labelScale * s;
            }
        }

        private void TrySeat(Rigidbody body)
        {
            foreach (Slot slot in slots)
                if (slot.body == body) return;

            var capsule = body.GetComponent<CapsuleCollider>();
            Bounds toy = capsule.bounds;
            Slot assisted = _settings.snapAssist ? NearestFreePad(body, _settings.snapReachPads, true) : null;
            foreach (Slot slot in slots)
            {
                if (slot.body != null || !slot.pad.enabled || !slot.pad.gameObject.activeInHierarchy) continue;
                Bounds pad = slot.pad.bounds;
                if (slot != assisted)   // the snap help's pad is taken as it is; any other must be met squarely
                {
                    if (Mathf.Abs(toy.min.y - pad.max.y) > SeatTolerance) continue;
                    Vector3 local = slot.pad.transform.InverseTransformPoint(toy.center) - slot.pad.center;
                    if (Mathf.Abs(local.x) > slot.pad.size.x * 0.5f || Mathf.Abs(local.z) > slot.pad.size.z * 0.5f) continue;
                }

                // Leave the original prize's parenting, scale, ownership and collision alone. FreezeAll keeps the
                // dynamic Rigidbody grabbable; only this shelf's constraints are undone on pickup.
                Transform root = body.transform;
                Quaternion facing = transform.rotation;
                Vector3 centerOffset = facing * (Quaternion.Inverse(root.rotation) * (root.TransformPoint(capsule.center) - root.position));
                Vector3 scale = root.lossyScale;
                float radius = capsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
                float halfHeight = Mathf.Max(capsule.height * Mathf.Abs(scale.y) * 0.5f, radius);
                Vector3 center = new Vector3(pad.center.x, pad.max.y + halfHeight + RestGap, pad.center.z);
                Vector3 segment = Vector3.up * (halfHeight - radius);
                int hitCount = Physics.OverlapCapsuleNonAlloc(center - segment, center + segment, radius,
                    _placementHits, ~0, QueryTriggerInteraction.Ignore);
                if (hitCount == _placementHits.Length) continue;
                bool blocked = false;
                for (int i = 0; i < hitCount; i++)
                {
                    if (_placementHits[i].transform.IsChildOf(root)) continue;
                    blocked = true;
                    break;
                }
                if (blocked) continue;
                Vector3 at = center - centerOffset;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                slot.previousConstraints = body.constraints;
                body.constraints = RigidbodyConstraints.FreezeAll;
                body.position = at;
                body.rotation = facing;
                root.SetPositionAndRotation(at, facing);
                body.Sleep();
                slot.body = body;
                Physics.SyncTransforms();
                if (_settings.sounds) UiAudio.Play(UiAudio.Kind.Confirm);
                if (_settings.placementReveal) slot.reveal = ClawPrizeShelfReveal.TryStart(root, 2f * halfHeight);
                return;
            }
        }

        private static void Unseat(Slot slot)
        {
            Rigidbody body = slot.body;
            slot.body = null;
            if (body != null)
            {
                body.constraints = slot.previousConstraints;
                if (!body.isKinematic) body.WakeUp();
            }
            StopReveal(slot);
        }

        private static void StopReveal(Slot slot)
        {
            slot.reveal?.Stop();
            slot.reveal = null;
        }

        private void ClearDisplay()
        {
            foreach (Slot slot in slots) Unseat(slot);
        }

        /// <summary>D-0320: the names of the prizes on show now (their root objects), for PrizePerks.</summary>
        public static readonly System.Collections.Generic.List<string> OnShow = new System.Collections.Generic.List<string>();

        private void RefreshLabels(bool available)
        {
            OnShow.Clear();
            if (available) foreach (Slot sl in slots) if (sl.body != null) OnShow.Add(sl.body.name);
            if (sign != null)
            {
                string text = available ? Instructions : IdleTitle;
                if (sign.text != text) sign.text = text;
            }
            for (int index = 0; index < slots.Length; index++)
            {
                Slot slot = slots[index];
                if (slot.label == null) continue;
                string perk = slot.body != null ? PrizePerks.PerkOf(slot.body.name) : null;   // D-0320
                string text = !available ? Numbers[index] : slot.body != null ? (perk != null ? Numbers[index] + "  /  " + perk : FilledLabels[index]) : EmptyLabels[index];
                if (slot.label.text != text) slot.label.text = text;
            }
        }
    }
}
