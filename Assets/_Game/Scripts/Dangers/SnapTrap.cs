using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0569: a trap with one part that strikes: a mouse trap's bar, a stapler, a maths book that shuts, a tower of blocks that
    /// topples, a mole that comes up under your feet. It quivers first (Warn), then strikes whoever is still in its trigger, holds,
    /// and sets itself again. A hit on it (a dart, a kick) or a loose thing dropped in it sets it off too: harmless until it is set.
    /// </summary>
    public sealed class SnapTrap : Danger
    {
        [Header("The part that strikes: its place and turn when set, and struck")]
        [SerializeField] private Transform arm;
        [SerializeField] private Vector3 setTurn, struckTurn, setAt, struckAt;
        [Header("Its time")]
        [SerializeField, Min(0f), Tooltip("Seconds it quivers before it strikes: the time to get out.")] private float warn = 0.35f;
        [SerializeField, Min(0f), Tooltip("How much it quivers, in degrees.")] private float quiver = 4f;
        [SerializeField, Min(0.02f)] private float strikeSeconds = 0.08f;
        [SerializeField, Min(0f)] private float hold = 1.2f;
        [SerializeField, Min(0.05f), Tooltip("Seconds it takes to set itself again.")] private float back = 1.4f;
        [SerializeField, Min(0f), Tooltip("It goes off by itself every so many seconds. 0 = only when something is in it.")] private float byItself;
        [SerializeField, Range(0f, 1f), Tooltip("Where in that time it begins, so that several do not strike as one.")] private float phase;
        [SerializeField, Tooltip("Where it throws them, in its own directions. None: away from its middle.")] private Vector3 throws = Vector3.zero;
        [SerializeField, Tooltip("As it quivers.")] private AudioClip[] warning = new AudioClip[0];
        [SerializeField, Tooltip("As it strikes, with nobody in it too.")] private AudioClip[] clap = new AudioClip[0];
        [SerializeField, Tooltip("A puff as it strikes.")] private ParticleSystem dust;
        [SerializeField, Tooltip("This shakes too as it warns: the heap over a mole.")] private Transform heap;

        private enum Step { Set, Warn, Strike, Hold, Back }
        private Step _step; private float _since, _due, _seen; private Shifter _in; private Damageable _struckBy; private Quaternion _heap = Quaternion.identity;

        private void OnEnable() { if (heap != null) _heap = heap.localRotation; Pose(0f); Go(Step.Set); _due = Time.time + byItself * (0.25f + phase); if (TryGetComponent(out _struckBy)) _struckBy.Damaged += Struck; }
        private void OnDisable() { if (_struckBy != null) _struckBy.Damaged -= Struck; }
        private void Struck(DamageInfo by) { if (_step == Step.Set) Go(Step.Warn); }

        private void OnTriggerStay(Collider other)
        {
            Shifter s = Victim(other);
            if (s != null) { _in = s; _seen = Time.time; }
            else if (other.isTrigger || other.attachedRigidbody == null || other.attachedRigidbody.isKinematic) return;
            if (_step == Step.Set && byItself <= 0f) Go(Step.Warn);
        }

        private void Go(Step next)
        {
            _step = next; _since = Time.time;
            if (next == Step.Warn) Sound(warning); else if (next == Step.Strike) { Sound(clap); if (dust != null) dust.Play(); } else if (next == Step.Set) _due = Time.time + byItself;
        }

        private void Pose(float struck) { if (arm != null) arm.SetLocalPositionAndRotation(Vector3.LerpUnclamped(setAt, struckAt, struck), Quaternion.Euler(Vector3.LerpUnclamped(setTurn, struckTurn, struck))); }

        private void Update()
        {
            float t = Time.time - _since;
            switch (_step)
            {
                case Step.Set: if (byItself > 0f && Time.time >= _due) { if (Unseen()) _due = Time.time + byItself; else Go(Step.Warn); } break;
                case Step.Warn: Pose(0.04f * Mathf.Sin(Time.time * 60f)); if (arm != null) arm.localRotation *= Quaternion.Euler(Mathf.Sin(Time.time * 83f) * quiver, 0f, Mathf.Sin(Time.time * 71f) * quiver); if (heap != null) heap.localRotation = _heap * Quaternion.Euler(Mathf.Sin(Time.time * 47f) * 5f, 0f, Mathf.Sin(Time.time * 39f) * 5f); if (t >= warn) { if (heap != null) heap.localRotation = _heap; Go(Step.Strike); } break;
                case Step.Strike:
                    Pose(Mathf.Clamp01(t / strikeSeconds)); if (t < strikeSeconds) break;
                    if (_in != null && Time.time - _seen < 0.12f) Strike(_in, throws == Vector3.zero ? FeetOf(_in) - transform.position : transform.TransformDirection(throws));
                    Go(Step.Hold); break;
                case Step.Hold: if (t >= hold) Go(Step.Back); break;
                case Step.Back: Pose(1f - Mathf.SmoothStep(0f, 1f, t / back)); if (t >= back) { Pose(0f); Go(Step.Set); } break;
            }
        }
    }
}
