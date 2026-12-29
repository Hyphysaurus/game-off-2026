using System.Collections;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A door inside the house (D-0542). E at life size swings it open, and it stays open for this save slot. It can be shut from one
    /// side (Only From): then it opens only for someone standing on that side, and is a short way back afterwards. Nothing solid is
    /// left in the doorway once it opens; the leaf (Board) is solid again where it comes to rest, as soon as nobody stands there.
    /// Whoever it swings towards takes a step back out of its way (D-0566). In a party every door stands open, since a save slot is
    /// one player's.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class HouseDoor : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("Its name in the save slot. Never reuse one.")] private string id = "";
        [SerializeField, Tooltip("Turns about its own place: the hinge.")] private Transform leaf;
        [SerializeField, Tooltip("What is solid while it is shut.")] private Collider shut;
        [SerializeField, Tooltip("The leaf's own board, solid again once it stands open. Empty: an open door is never solid.")] private BoxCollider board;
        [SerializeField] private float openAngle = 100f;
        [SerializeField, Min(0.05f)] private float seconds = 0.9f;
        [SerializeField, Tooltip("Empty: opens from both sides. Else only for someone on the side this arrow points to.")] private Transform onlyFrom;
        [SerializeField, Tooltip("Placeholder words.")] private string prompt = "Open";
        [SerializeField] private string tooHeavy = "Too heavy for a toy", otherSide = "Opens from the other side";
        [SerializeField, Range(0f, 15f), Tooltip("It swings so many degrees too far and comes back.")] private float overswing = 7f;
        [SerializeField, Range(0f, 5f), Tooltip("A toy that pushes it only makes it rattle, by so many degrees.")] private float rattle = 1.6f;
        [SerializeField] private CourseSounds.Cue sound = new CourseSounds.Cue(null, 0.8f, 0.04f);

        private static readonly Collider[] Near = new Collider[64];
        private MiniGameVoice _voice;
        private bool _open, _rattles;
        private Quaternion _home;
        private PlayerMotor _stepping;

        public bool IsOpen => _open;
        private string Key => "door:" + id;

        private void Awake() { GetComponent<BoxCollider>().isTrigger = true; _home = leaf.localRotation; _voice = new MiniGameVoice(gameObject, 0.6f, 60f, 400f); }
        private void Start() { if (StandsOpen) Open(null); }
        private void OnEnable() => LockCode.Changed += OnCode;
        private void OnDisable() { LockCode.Changed -= OnCode; LetGo(); }
        private void LetGo() { if (_stepping != null) _stepping.HoldAt = null; _stepping = null; }

        private bool StandsOpen => LockCode.Says ?? (NetSession.InParty || SaveGame.Seen(SaveGame.Slot, Key));

        /// <summary>D-0643: a console code opens or shuts it at once. Shut by a code it can be opened by hand again.</summary>
        private void OnCode()
        {
            if (StandsOpen == _open) return;
            StopAllCoroutines(); LetGo(); _rattles = false;
            if (!_open) { Open(null); return; }
            _open = false; leaf.localRotation = _home; shut.enabled = true; GetComponent<BoxCollider>().enabled = true; if (board != null) board.enabled = false;
        }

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
            _voice.Play(sound); Open(who); PlayLog.Tell("door opened: " + id);
        }

        private Quaternion Turned(float share) => _home * Quaternion.Euler(0f, openAngle * share, 0f);

        /// <summary>Swung open by someone, or (nobody) open from the start.</summary>
        private void Open(Interactor who)
        {
            _open = true; shut.enabled = false; GetComponent<BoxCollider>().enabled = false;
            if (who == null) { leaf.localRotation = Turned(1f); StartCoroutine(Stand()); return; }
            StartCoroutine(Swing()); StartCoroutine(StepBack(who));
        }

        private IEnumerator Swing()
        {
            // slow off the latch, then past its place and back, a little less each time
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds) { leaf.localRotation = Turned(t * t * (3f - 2f * t)); yield return null; }
            for (float t = 0f; t < 1f; t += Time.deltaTime / (seconds * 1.6f)) { leaf.localRotation = Turned(1f) * Quaternion.Euler(0f, Mathf.Sign(openAngle) * overswing * Mathf.Sin(t * Mathf.PI * 2f) * (1f - t) * (1f - t), 0f); yield return null; }
            leaf.localRotation = Turned(1f); yield return Stand();
        }

        /// <summary>Open and at rest: solid again, once nobody stands in its place.</summary>
        private IEnumerator Stand()
        {
            if (board == null) yield break;
            var wait = new WaitForSeconds(0.15f); do yield return wait; while (Taken());
            board.enabled = true;
        }

        private bool Taken()
        {
            Transform t = board.transform; int n = Physics.OverlapBoxNonAlloc(t.TransformPoint(board.center), Vector3.Scale(board.size, t.lossyScale) * 0.5f, Near, t.rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Near[i] is CharacterController) return true;
            return false;
        }

        /// <summary>Someone who pulls it towards themselves steps back out of its way, straight away from the hinge, before it gets to them.</summary>
        private IEnumerator StepBack(Interactor who)
        {
            var motor = who.GetComponent<PlayerMotor>(); var body = who.GetComponent<CharacterController>(); if (motor == null || body == null || board == null || motor.HoldAt.HasValue) yield break;
            Vector3 hinge = leaf.position, along = (leaf.parent != null ? leaf.parent.rotation : Quaternion.identity) * _home * Vector3.right, at = motor.transform.position, off = Vector3.ProjectOnPlane(at - hinge, Vector3.up);
            float round = body.radius * motor.transform.lossyScale.x, near = off.magnitude, far = (board.center.x + board.size.x * 0.5f) * leaf.lossyScale.x + round * 1.2f;
            float angle = Vector3.SignedAngle(along, off, Vector3.up) * Mathf.Sign(openAngle);   // 0: along the shut leaf; more: on the side it swings to
            if (near >= far || near < 0.01f || angle <= 0f || angle - Mathf.Asin(Mathf.Clamp01(round / near)) * Mathf.Rad2Deg > Mathf.Abs(openAngle) + overswing) yield break;
            Vector3 by = off / near * (far - near), last = at; float yaw = motor.transform.eulerAngles.y; _stepping = motor;
            for (float t = 0f; t < 1f && (motor.transform.position - last).sqrMagnitude < far * far; t += Time.deltaTime / (seconds * 0.4f))   // moved away meanwhile (a respawn): let go
            {
                last = motor.transform.position; motor.HoldAt = at + by * (t * (2f - t)); motor.HoldYaw = motor.ViewYaw ?? yaw; yield return null;
            }
            motor.HoldAt = null; _stepping = null;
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
