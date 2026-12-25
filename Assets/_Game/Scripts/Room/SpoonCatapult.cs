using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0584: a wooden spoon over a cork. A toy sits down in the bowl (E), the spoon dips, and it flings the toy in an arc that comes down where it
    /// is meant to. The arc is worked out from the toy's own gravity (a fling falls no faster than it rises), so it lands there whatever that is set to;
    /// the landing is soft.
    /// </summary>
    public sealed class SpoonCatapult : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("Turns over the cork about its own X: up goes the bowl.")] private Transform spoon;
        [SerializeField, Tooltip("Where the feet stand in the bowl.")] private Transform seat;
        [SerializeField, Tooltip("Where the feet should come down.")] private Transform lands;
        [SerializeField, Min(1f), Tooltip("The top of the arc over the seat.")] private float high = 24f;
        [SerializeField, Min(0.1f), Tooltip("Seconds it dips first.")] private float dips = 0.55f;
        [SerializeField, Tooltip("Degrees: how far it dips, how far it flies up.")] private float down = 7f, up = 58f;
        [SerializeField, Min(0.1f)] private float backAfter = 1.3f;
        [SerializeField] private string prompt = "Sit on the spoon", tooBig = "It is only a spoon to me";
        [SerializeField] private AudioClip creak, twang;
        [SerializeField, Range(0f, 1f)] private float loud = 0.7f;

        private enum Step { Rests, Dips, Up, Back }
        private Step _step; private float _since; private Quaternion _rest; private PlayerMotor _who; private Collider[] _solid = new Collider[0];

        private void Awake() { if (spoon == null) return; _rest = spoon.localRotation; _solid = spoon.GetComponentsInChildren<Collider>(); }

        public string PromptFor(Interactor who) => who == null || _step != Step.Rests ? null : who.Shifter != null && who.Shifter.Size == ShiftSize.Kid ? tooBig : prompt;

        public void Interact(Interactor who)
        {
            if (_step != Step.Rests || who == null || who.Shifter == null || who.Shifter.Size != ShiftSize.Toy || !who.TryGetComponent(out _who)) return;
            _who.Warp(seat.position, Quaternion.LookRotation(Vector3.ProjectOnPlane(lands.position - seat.position, Vector3.up))); Go(Step.Dips); Say(creak, 0.8f);
        }

        /// <summary>While it flies up it is not solid: the bowl is quicker than the toy and would knock it on the head.</summary>
        private void Go(Step s) { _step = s; _since = Time.time; foreach (Collider c in _solid) if (c != null) c.enabled = s == Step.Rests || s == Step.Dips; }
        private void Say(AudioClip c, float share) { if (c != null) AudioSource.PlayClipAtPoint(c, transform.position, loud * share); }

        private void Update()
        {
            float t = Time.time - _since; if (spoon == null) return;
            switch (_step)
            {
                case Step.Dips:
                    float k = Mathf.Clamp01(t / dips); spoon.localRotation = _rest * Quaternion.Euler(down * k * k + Mathf.Sin(t * 55f) * 0.5f * k, 0f, 0f);
                    // whoever gets off in time stays here
                    if (_who != null && (_who.transform.position - seat.position).sqrMagnitude > 9f) _who = null;
                    if (k >= 1f) { if (_who != null) { _who.Fling(Throw(_who.transform.position, _who.OwnGravity), 5f, 0f); if (_who.TryGetComponent(out Respawn r)) r.SoftLandingOnce(); Playtest.PlayLog.Tell("the spoon flings the toy"); } Say(twang, 1f); Go(Step.Up); }
                    break;
                case Step.Up: spoon.localRotation = _rest * Quaternion.Euler(Mathf.Lerp(down, -up, 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.12f), 3f)), 0f, 0f); if (t > backAfter) Go(Step.Back); break;
                case Step.Back: float b = Mathf.Clamp01(t / 0.5f); spoon.localRotation = _rest * Quaternion.Euler(Mathf.Lerp(-up, 0f, b * b), 0f, 0f); if (b >= 1f) { _who = null; Go(Step.Rests); } break;
            }
        }

        /// <summary>The speed that goes up as high as said and comes down there.</summary>
        internal Vector3 Throw(Vector3 from, float gravity)
        {
            Vector3 to = lands.position - from, flat = Vector3.ProjectOnPlane(to, Vector3.up); float peak = Mathf.Max(high, to.y + 2f), rise = Mathf.Sqrt(2f * gravity * peak), time = rise / gravity + Mathf.Sqrt(2f * (peak - to.y) / gravity);
            return flat / Mathf.Max(0.05f, time) + Vector3.up * rise;
        }

        private void OnDrawGizmosSelected()
        {
            if (seat == null || lands == null) return; Gizmos.color = Color.yellow; Vector3 p = seat.position, v = Throw(p, 25f); for (int i = 0; i < 60; i++) { Vector3 q = p + v * 0.05f; v += Vector3.down * 1.25f; Gizmos.DrawLine(p, q); p = q; }
        }
    }
}
