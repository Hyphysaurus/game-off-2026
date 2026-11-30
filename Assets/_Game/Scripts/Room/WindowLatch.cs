using System;
using UnityEngine;
using UnityEngine.Events;

namespace ShiftJam
{
    /// <summary>
    /// A window that stays shut until it is reached from outside (D-0281, his "we could keep it shut until we reach it
    /// there, it could be a main objective"). A player standing in this object's trigger box (outside it, on the balcony)
    /// swings it open on its hinge, and the colliders that kept it shut are switched off. Nothing inside opens it, so the
    /// bedroom is never a way out before the end. Once open it stays open for the play; a new play (a Continue, a reload)
    /// starts it shut, and standing outside opens it again. The window is turned round the hinge from the pose it had when
    /// the scene started, so it needs no hinge object of its own. Real time is not used: a held game holds the swing.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class WindowLatch : MonoBehaviour
    {
        [SerializeField, Tooltip("What swings: the window, its frame and glass in one.")] private Transform window;
        [SerializeField, Tooltip("Switched off as it starts to open: what kept the window shut (its own colliders).")] private Collider[] blocks = new Collider[0];
        [SerializeField, Tooltip("The hinge: a world point on the window's outer face, at one side.")] private Vector3 hinge;
        [SerializeField, Tooltip("The hinge's axis (world).")] private Vector3 axis = Vector3.up;
        [SerializeField, Tooltip("Degrees it swings open; the sign picks the way (outward).")] private float openAngle = 100f;
        [SerializeField, Min(0.01f), Tooltip("Seconds the swing takes.")] private float seconds = 0.8f;
        [SerializeField, Tooltip("Raised as it starts to open.")] private UnityEvent onOpened;

        /// <summary>Raised as any latch starts to open (the play log).</summary>
        public static event Action<WindowLatch> Opened;

        /// <summary>What swings (the window, its frame and glass); null when not set.</summary>
        public Transform Window => window;

        /// <summary>True once it has started to open.</summary>
        public bool IsOpen { get; private set; }

        private Vector3 _closedPosition;
        private Quaternion _closedRotation;
        private bool _posed;
        private float _swing;   // 0 shut, 1 open

#if UNITY_EDITOR
        /// <summary>The garden maker's way in (GroundsPorch, D-0281).</summary>
        public void Configure(Transform newWindow, Collider[] newBlocks, Vector3 newHinge, Vector3 newAxis, float newAngle)
        {
            window = newWindow; blocks = newBlocks; hinge = newHinge; axis = newAxis; openAngle = newAngle;
        }
#endif

        private void Awake()
        {
            GetComponent<BoxCollider>().isTrigger = true;
            if (window != null) { _closedPosition = window.position; _closedRotation = window.rotation; _posed = true; }
        }

        private void OnTriggerEnter(Collider other) => Reach(other);
        private void OnTriggerStay(Collider other) => Reach(other);

        private void Reach(Collider other)
        {
            if (IsOpen || other.isTrigger) return;
            if (other.GetComponentInParent<Shifter>() == null) return;   // a player's body, at either size
            Open();
        }

        /// <summary>Opens it, once.</summary>
        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            foreach (Collider c in blocks) if (c != null) c.enabled = false;
            onOpened?.Invoke();
            Opened?.Invoke(this);
        }

        private void Update()
        {
            if (!IsOpen || !_posed || _swing >= 1f || window == null) return;
            _swing = Mathf.Min(1f, _swing + Time.deltaTime / seconds);
            float eased = 1f - (1f - _swing) * (1f - _swing);   // fast at first, settling at the end
            Quaternion turn = Quaternion.AngleAxis(openAngle * eased, axis);
            window.SetPositionAndRotation(hinge + turn * (_closedPosition - hinge), turn * _closedRotation);
        }
    }
}
