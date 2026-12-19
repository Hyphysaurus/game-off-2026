using System.Collections;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A door inside the house (D-0542). E at life size swings it open, and it stays open for this save slot. It can be shut from one
    /// side (Only From): then it opens only for someone standing on that side, and is a short way back afterwards. Nothing solid is
    /// left in the doorway once it opens. In a party every door stands open, since a save slot is one player's.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class HouseDoor : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("Its name in the save slot. Never reuse one.")] private string id = "";
        [SerializeField, Tooltip("Turns about its own place: the hinge.")] private Transform leaf;
        [SerializeField, Tooltip("What is solid while it is shut.")] private Collider shut;
        [SerializeField] private float openAngle = 100f;
        [SerializeField, Min(0.05f)] private float seconds = 0.7f;
        [SerializeField, Tooltip("Empty: opens from both sides. Else only for someone on the side this arrow points to.")] private Transform onlyFrom;
        [SerializeField, Tooltip("Placeholder words.")] private string prompt = "Open";
        [SerializeField] private string tooHeavy = "Too heavy for a toy", otherSide = "Opens from the other side";
        [SerializeField, Range(0f, 15f), Tooltip("It swings so many degrees too far and comes back.")] private float overswing = 7f;
        [SerializeField, Range(0f, 5f), Tooltip("A toy that pushes it only makes it rattle, by so many degrees.")] private float rattle = 1.6f;
        [SerializeField] private CourseSounds.Cue sound = new CourseSounds.Cue(null, 0.8f, 0.04f);

        private MiniGameVoice _voice;
        private bool _open, _rattles;
        private Quaternion _home;

        public bool IsOpen => _open;
        private string Key => "door:" + id;

        private void Awake() { GetComponent<BoxCollider>().isTrigger = true; _home = leaf.localRotation; _voice = new MiniGameVoice(gameObject, 0.6f, 60f, 400f); }
        private void Start() { if (NetSession.InParty || SaveGame.Seen(SaveGame.Slot, Key)) Open(true); }

        private bool RightSide(Interactor who) => onlyFrom == null || Vector3.Dot(who.transform.position - onlyFrom.position, onlyFrom.forward) > 0f;

        public string PromptFor(Interactor who)
        {
            if (_open || who == null || who.Shifter == null || who.Shifter.Shifting) return "";
            if (!RightSide(who)) return otherSide;
            return who.Shifter.Size == ShiftSize.Toy ? tooHeavy : prompt;
        }

        public void Interact(Interactor who)
        {
            if (_open || who == null || who.Shifter == null || who.Shifter.Shifting) return;
            if (who.Shifter.Size == ShiftSize.Toy || !RightSide(who)) { if (!_rattles) StartCoroutine(Rattle()); return; }
            if (!NetSession.InParty) SaveGame.MarkSeen(SaveGame.Slot, Key);
            _voice.Play(sound); Open(false); PlayLog.Tell("door opened: " + id);
        }

        private void Open(bool atOnce)
        {
            _open = true; shut.enabled = false; GetComponent<BoxCollider>().enabled = false; Quaternion to = _home * Quaternion.Euler(0f, openAngle, 0f);
            if (atOnce) leaf.localRotation = to; else StartCoroutine(Swing(to));
        }

        private IEnumerator Swing(Quaternion to)
        {
            // slow off the latch, then past its place and back, a little less each time
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { float k = t * t * (3f - 2f * t); leaf.localRotation = _home * Quaternion.Euler(0f, openAngle * k, 0f); yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / (seconds * 1.6f)) { leaf.localRotation = to * Quaternion.Euler(0f, Mathf.Sign(openAngle) * overswing * Mathf.Sin(t * Mathf.PI * 2f) * (1f - t) * (1f - t), 0f); yield return null; }
            leaf.localRotation = to;
        }

        /// <summary>Somebody who cannot open it pushes: it gives a little and stays shut.</summary>
        private IEnumerator Rattle()
        {
            _rattles = true; _voice.Play(sound, 0.35f, 1.5f);
            for (float t = 0f; t < 1f && !_open; t += Time.deltaTime / 0.35f) { leaf.localRotation = _home * Quaternion.Euler(0f, rattle * Mathf.Sin(t * Mathf.PI * 6f) * (1f - t), 0f); yield return null; }
            _rattles = false; if (!_open) leaf.localRotation = _home;
        }
    }
}
