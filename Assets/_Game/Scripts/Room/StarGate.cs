using TMPro;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A star door (D-0322, his "stars unlock the house" from the build-up brainstorm, Mario 64's star doors): a baby gate
    /// that sinks into the floor once this save slot holds Stars Needed gold stars. Until then a plaque on it says how many
    /// it wants, and walking into it says how many you have. Opening plays once, with a sound and a toast; a slot that
    /// already holds enough finds it open. Everything under this object (posts, rails, bars, its clear wall) sinks and stops
    /// blocking. Placed on the living room's baby gates by Shift Jam > Build Up > Land Star Gates (D-0322). Offline the
    /// count is this PC's; online it opens with the shared stars the objectives report.
    /// </summary>
    public sealed class StarGate : MonoBehaviour
    {
        [SerializeField, Min(1)] private int starsNeeded = 6;
        [SerializeField] private string gateName = "kitchen";
        [SerializeField, Min(0.1f)] private float sinkSeconds = 1.2f;
        [SerializeField, Min(0f), Tooltip("How far it sinks, world units (the gate's height).")] private float sinkDepth = 42f;
        [SerializeField] private string plaqueWords = "{0} STARS";
        [SerializeField] private string shortWords = "{0} gold stars open the {1} gate. You have {2}.";
        [SerializeField] private string openWords = "The {0} gate is open!";

        private Vector3 _home;
        private float _sink = -1f;   // below 0: shut; 0..1 sinking; 1 open
        private float _lookAt, _toldAt;
        private Collider[] _blocks;
        private Renderer[] _looks;
        private TextMeshPro _plaque;

#if UNITY_EDITOR
        public void Setup(int needed, string name, TextMeshPro plaque) { starsNeeded = needed; gateName = name; _plaque = plaque; }
#endif

        private void Awake()
        {
            _home = transform.localPosition;
            _blocks = System.Array.FindAll(GetComponentsInChildren<Collider>(true), c => c.enabled && !c.isTrigger);
            _looks = System.Array.FindAll(GetComponentsInChildren<Renderer>(true), r => r.enabled);
            _plaque = GetComponentInChildren<TextMeshPro>(true);
            if (_plaque != null) _plaque.text = string.Format(plaqueWords, starsNeeded);
        }

        private void Start()
        {
            if (Enough()) Open(false);
        }

        private void OnEnable() => LockCode.Changed += OnCode;
        private void OnDisable() => LockCode.Changed -= OnCode;

        /// <summary>D-0643: a console code opens or shuts it at once, without its show.</summary>
        private void OnCode()
        {
            if (Enough()) { if (_sink < 1f) Open(false); return; }
            if (_sink < 0f) return;
            _sink = -1f; transform.localPosition = _home;
            foreach (Collider c in _blocks) if (c != null) c.enabled = true;
            foreach (Renderer r in _looks) if (r != null) r.enabled = true;
        }

        /// <summary>The gate has opened (or is sinking): what waits for it may open too (the car lift, D-0637).</summary>
        public bool IsOpen => _sink >= 0f;

        private bool Enough() => LockCode.Says ?? Objectives.StarCount >= starsNeeded;

        private void Update()
        {
            if (_sink >= 0f && _sink < 1f)
            {
                _sink = Mathf.Min(1f, _sink + Time.deltaTime / sinkSeconds);
                float k = 1f - (1f - _sink) * (1f - _sink) * (1f - _sink);   // eased in, settling
                transform.localPosition = _home + Vector3.down * sinkDepth * k;
                if (_sink >= 1f) Hide();
                return;
            }
            if (_sink >= 0f || Time.unscaledTime < _lookAt) return;
            _lookAt = Time.unscaledTime + 0.5f;
            if (Enough()) Open(true);
        }

        private void Open(bool show)
        {
            foreach (Collider c in _blocks) if (c != null) c.enabled = false;
            if (!show)
            {
                _sink = 1f;
                transform.localPosition = _home + Vector3.down * sinkDepth;
                Hide();
                return;
            }
            _sink = 0f;
            UiAudio.Play(UiAudio.Kind.Win);
            Toasts.Show(string.Format(openWords, gateName), ToastKind.Got);
        }

        private void Hide() { foreach (Renderer r in _looks) if (r != null) r.enabled = false; }

        /// <summary>Walked into while shut (its own touch box, a trigger a little bigger than the gate): how many it wants,
        /// now and then, not every frame.</summary>
        private void OnTriggerEnter(Collider c) => Tell(c);

        private void Tell(Collider c)
        {
            if (_sink >= 0f || Time.unscaledTime < _toldAt) return;
            Shifter who = PlayerTouch.Find(c, out _);
            if (who == null) return;
            _toldAt = Time.unscaledTime + 4f;
            Toasts.Show(string.Format(shortWords, starsNeeded, gateName, Objectives.StarCount), ToastKind.Refused);
            UiAudio.Play(UiAudio.Kind.Denied);
        }
    }
}
