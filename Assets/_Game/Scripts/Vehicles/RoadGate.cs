using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0637: what opens and shuts a road of the road loop. It is shut while one of its reasons holds: a room this save has not
    /// been to yet, a race with rivals on the raceway, the car lift not in use yet or not at the top. A part slides away
    /// (<see cref="slide"/>), a barrier lifts (<see cref="boom"/>), or both; what it blocks with is solid only while shut, and it
    /// never shuts on a car. Driving or walking up to it while shut says why. In a party the room's reason does not count.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class RoadGate : MonoBehaviour
    {
        public enum LiftNeed { None, InUse, AtTheTop }

        [Header("Shut while")]
        [SerializeField, Tooltip("This save has not been in this room yet (its name on the house map). Empty: no such reason.")] private string unseenRoom = "";
        [SerializeField, Tooltip("Rivals are racing on the raceway.")] private bool inRace;
        [SerializeField] private CarLift lift;
        [SerializeField] private LiftNeed liftNeed;
        [Header("What moves")]
        [SerializeField] private Transform slide;
        [SerializeField, Tooltip("Where it slides to, open (world directions).")] private Vector3 slideBy = Vector3.down * 3f;
        [SerializeField] private Transform boom;
        [SerializeField, Tooltip("How far it turns, open (its own axes).")] private Vector3 boomTurn = new Vector3(0f, 0f, 80f);
        [SerializeField, Min(0.05f)] private float seconds = 0.8f;
        [SerializeField, Tooltip("Solid only while shut.")] private Collider[] blocks = new Collider[0];
        [SerializeField, Tooltip("Shown only while it is open (a sign that says what lies beyond).")] private GameObject[] showsOpen = new GameObject[0];
        [Header("Words")]
        [SerializeField] private string unseenWords = "This road opens once you have been in the playroom.";
        [SerializeField] private string raceWords = "Shut while a race is on.";
        [SerializeField] private string lockedWords = "The car lift opens with the kitchen gate: 6 gold stars.";
        [SerializeField] private string awayWords = "The lift is on its way back up.";
        [SerializeField, Tooltip("Driving out through here ends a lap run alone on the raceway.")] private bool endsLapAlone;

        private static readonly Collider[] Hits = new Collider[16];
        private Vector3 _slideHome; private Quaternion _boomHome;
        private Renderer[] _slideLook;
        private float _open, _lookAt, _toldAt;
        private bool _want, _seen; private int _seenAt = -1;

        private void Start()
        {
            if (slide != null) { _slideHome = slide.position; _slideLook = slide.GetComponentsInChildren<Renderer>(); }
            if (boom != null) _boomHome = boom.localRotation;
            _want = Why() == null; _open = _want ? 1f : 0f;
            Solid(!_want); Pose();
        }

        /// <summary>Why it is shut, in words, or null when nothing keeps it shut.</summary>
        private string Why()
        {
            // asked again when the save changes: New Game over an old slot starts in the scene that is already open (D-0654)
            if (!_seen || _seenAt != SaveGame.SeenVersion) { _seenAt = SaveGame.SeenVersion; _seen = string.IsNullOrEmpty(unseenRoom) || NetSession.Online || MapRoom.Been(unseenRoom); }
            if (!(string.IsNullOrEmpty(unseenRoom) || (LockCode.Says ?? _seen))) return unseenWords;   // D-0643: a console code counts before the save
            if (inRace && RaceField.Line != null && (RaceField.Now == RaceField.Stage.Countdown || RaceField.Now == RaceField.Stage.Racing)) return raceWords;
            if (lift == null || liftNeed == LiftNeed.None) return null;
            if (!lift.Unlocked) return lockedWords;
            return liftNeed == LiftNeed.AtTheTop && !lift.Ready ? awayWords : null;
        }

        private void Update()
        {
            if (Time.time >= _lookAt)
            {
                _lookAt = Time.time + 0.1f;
                bool want = Why() == null;
                if (want != _want && (want || !CarInTheWay())) { _want = want; Solid(!want); }
            }
            float to = _want ? 1f : 0f;
            if (Mathf.Approximately(_open, to)) return;
            _open = Mathf.MoveTowards(_open, to, Time.deltaTime / seconds);
            Pose();
        }

        private void Solid(bool on) { foreach (Collider c in blocks) if (c != null) c.enabled = on; foreach (GameObject g in showsOpen) if (g != null) g.SetActive(!on); }

        private void Pose()
        {
            float k = _open * _open * (3f - 2f * _open);
            if (slide != null) { slide.position = _slideHome + slideBy * k; foreach (Renderer r in _slideLook) if (r != null) r.enabled = _open < 1f; }
            if (boom != null) boom.localRotation = _boomHome * Quaternion.Euler(boomTurn * k);
        }

        private bool CarInTheWay()
        {
            foreach (Collider c in blocks)
            {
                if (c == null) continue;
                c.enabled = true; Bounds b = c.bounds; c.enabled = false;   // a collider that is off has no bounds
                int n = Physics.OverlapBoxNonAlloc(b.center, b.extents + Vector3.one * 0.3f, Hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++) { Rigidbody body = Hits[i].attachedRigidbody; if (body != null && body.GetComponent<ArcadeCar>() != null && RaceField.Find(Hits[i]) == null) return true; }
            }
            return false;
        }

        private void OnTriggerEnter(Collider other)
        {
            bool driven = RaceTouch.IsDriven(other);
            if (driven && endsLapAlone && _want && RaceLoop.Active != null && RaceField.Now == RaceField.Stage.None) RaceState.Stop();
            if (_want || Time.unscaledTime < _toldAt) return;
            Shifter who = driven ? null : PlayerTouch.Find(other, out _);
            if (!driven && who == null) return;
            string why = Why(); if (why == null) return;
            _toldAt = Time.unscaledTime + 4f;
            if (driven) Toasts.Show(why, ToastKind.Refused); else Toasts.ShowFor(who, why, ToastKind.Refused);   // the driver sits inside the car, so ShowFor would not find a player above it
        }
    }
}
