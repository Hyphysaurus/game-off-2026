using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0577: a fish that leaps over a toy's way (the koi at the sailors' pier). It shows itself first: the water bubbles where it will
    /// come out. Then it jumps in an arc through its trigger and slaps whoever stands in it off the other side. It goes along
    /// its own Z, there and back again. The object stands on the water, in the middle of the leap.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class LeapingFish : Danger
    {
        [Header("How it leaps, in the world's units")]
        [SerializeField, Tooltip("The fish, with its trigger on it; its nose along +Z.")] private Transform fish;
        [SerializeField, Min(1f), Tooltip("Half its way.")] private float half = 8f;
        [SerializeField, Min(0.5f), Tooltip("How high over the water its middle comes.")] private float high = 5f;
        [SerializeField, Min(0f), Tooltip("How deep it is when it is not seen.")] private float deep = 1.6f;
        [SerializeField, Min(0.2f)] private float seconds = 1.1f;
        [SerializeField, Min(0.2f), Tooltip("Seconds the water bubbles before it.")] private float warn = 1.1f;
        [SerializeField, Min(1f), Tooltip("Seconds from one leap to the next.")] private float every = 4f;
        [SerializeField, Range(0f, 1f), Tooltip("Where in that time it begins, so that several do not leap as one.")] private float phase;
        [SerializeField] private ParticleSystem splash;
        [SerializeField, Min(0f)] private float splashSize = 2.4f, bubbleSize = 0.7f;
        [SerializeField, Tooltip("As the water bubbles; as it comes out or goes in.")] private AudioClip[] bubbling = new AudioClip[0], plop = new AudioClip[0];

        private enum Step { Down, Bubbles, Leap }
        private Step _step; private float _since, _due, _bubble; private int _way = 1; private bool _seen;

        private void Awake() { Rigidbody rb = GetComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; }
        private void OnEnable() { _due = Time.time + every * (0.3f + phase); _step = Step.Down; Show(false); }

        private void Show(bool on) { if (fish != null && fish.gameObject.activeSelf != on) fish.gameObject.SetActive(on); }

        /// <summary>Its middle at <paramref name="k"/> of the leap, 0 to 1, the way it goes now.</summary>
        private Vector3 At(float k) => transform.TransformPoint(new Vector3(0f, -deep + (high + deep) * 4f * k * (1f - k), Mathf.Lerp(-half, half, k) * _way));

        /// <summary>Where it comes out of the water (0) or goes in again (1).</summary>
        private Vector3 Surface(int end)
        {
            float k = 0.5f - 0.5f * Mathf.Sqrt(1f - deep / (high + deep));   // the arc at the water's height
            Vector3 p = At(end == 0 ? k : 1f - k); p.y = transform.position.y; return p;
        }

        private void Update()
        {
            float t = Time.time - _since;
            switch (_step)
            {
                case Step.Down:
                    if (Time.time < _due) break;
                    if (Unseen(260f)) { _due = Time.time + every * 0.5f; break; }
                    _step = Step.Bubbles; _since = Time.time; _bubble = 0f; Sound(bubbling, 0.5f);
                    break;
                case Step.Bubbles:
                    if (t >= _bubble) { _bubble = t + 0.22f; Vector2 r = Random.insideUnitCircle * 0.7f; MiniGameBursts.Play(splash, Surface(0) + new Vector3(r.x, 0.05f, r.y), bubbleSize * (0.6f + 0.6f * t / warn)); }
                    if (t < warn) break;
                    _step = Step.Leap; _since = Time.time; _seen = false; Pose(0f); Show(true);
                    break;
                case Step.Leap:
                    float k = t / seconds;
                    if (!_seen && fish.position.y > transform.position.y - 0.2f) { _seen = true; Wet(0); }
                    if (k < 1f) { Pose(k); break; }
                    Wet(1); Show(false); _way = -_way; _step = Step.Down; _due = _since + every - warn;
                    break;
            }
        }

        private void Wet(int end) { MiniGameBursts.Play(splash, Surface(end), splashSize); Sound(plop, end == 0 ? 0.8f : 1f); }

        private void Pose(float k)
        {
            if (fish == null) return;
            Vector3 at = At(k), ahead = At(k + 0.02f) - at;
            fish.SetPositionAndRotation(at, Quaternion.LookRotation(ahead, Vector3.up) * Quaternion.Euler(0f, Mathf.Sin(Time.time * 26f) * 7f, 0f));   // it beats its tail
        }

        private void OnTriggerEnter(Collider other) => Hit(other);
        private void OnTriggerStay(Collider other) => Hit(other);
        private void Hit(Collider other) { if (_step != Step.Leap || !Ready) return; Shifter s = Victim(other); if (s != null) Strike(s, transform.forward * _way); }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0.2f); Vector3 was = At(0f);
            for (int i = 1; i <= 20; i++) { Vector3 p = At(i / 20f); Gizmos.DrawLine(was, p); was = p; }
        }
    }
}
