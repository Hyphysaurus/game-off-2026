using UnityEngine;

namespace ShiftJam
{
    /// <summary>A board that hangs on by one nail (D-0581, the way up the treehouse's oak): under a toy it creaks and shakes, then it swings
    /// down round its nail. A little later it is back up. Life size does not notice it.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class LooseBoard : MonoBehaviour
    {
        [SerializeField, Tooltip("What swings; its own middle is the nail.")] private Transform board;
        [SerializeField, Tooltip("Round which of its own directions, and how far.")] private Vector3 axle = Vector3.forward;
        [SerializeField, Range(20f, 170f)] private float swingsTo = 84f;
        [SerializeField, Min(0.1f), Tooltip("Seconds it holds a toy.")] private float holds = 0.8f;
        [SerializeField, Min(0.3f), Tooltip("Seconds until it is back up.")] private float backAfter = 2.6f;
        [SerializeField, Tooltip("It creaks; it gives way.")] private AudioClip creak, gives;
        [SerializeField, Range(0f, 1f)] private float loud = 0.6f;

        private enum Step { Rests, Shakes, Hangs, Back }
        private Step _step; private float _stood = -1f, _since, _turn, _speed; private Quaternion _rest; private Collider[] _solid = new Collider[0];

        private void Reset() => GetComponent<Collider>().isTrigger = true;
        private void Awake() { if (board == null) { enabled = false; return; } _rest = board.localRotation; _solid = board.GetComponentsInChildren<Collider>(); }

        private void OnTriggerStay(Collider other)
        {
            Shifter s = PlayerTouch.Find(other, out FirstPersonBody _); if (s == null || s.Size != ShiftSize.Toy || !s.TryGetComponent(out PlayerMotor m) || !m.Grounded) return;
            _stood = Time.time;
        }

        private void Solid(bool on) { foreach (Collider c in _solid) if (c != null) c.enabled = on; }
        private void Say(AudioClip c, float share) { if (c != null) AudioSource.PlayClipAtPoint(c, transform.position, loud * share); }

        private void Update()
        {
            float t = Time.time - _since, dt = Time.deltaTime; bool on = Time.time - _stood < 0.12f;
            switch (_step)
            {
                case Step.Rests: if (on) { _step = Step.Shakes; _since = Time.time; Say(creak, 0.7f); } break;
                case Step.Shakes:
                    // stepped off in time: it stays up, but the next step finds it already giving
                    if (!on && t > 0.5f && Time.time - _stood > 1.4f) { _step = Step.Rests; board.localRotation = _rest; break; }
                    float hard = Mathf.Clamp01(t / holds); board.localRotation = _rest * Quaternion.AngleAxis(hard * 5f + Mathf.Sin(Time.time * 58f) * 1.6f * hard, axle);
                    if (t >= holds) { _step = Step.Hangs; _since = Time.time; _turn = 5f; _speed = 0f; Solid(false); Say(gives, 1f); }
                    break;
                case Step.Hangs:
                    // a plank on a nail: it falls, swings past and settles
                    _speed += (Mathf.Sin((swingsTo - _turn) * Mathf.Deg2Rad) * 900f - _speed * 2.4f) * dt; _turn += _speed * dt; board.localRotation = _rest * Quaternion.AngleAxis(_turn, axle);
                    if (t >= backAfter) { _step = Step.Back; _since = Time.time; }
                    break;
                case Step.Back:
                    float k = Mathf.Clamp01(t / 0.45f); board.localRotation = _rest * Quaternion.AngleAxis(Mathf.LerpUnclamped(_turn, 0f, k * k * (3f - 2f * k) * (1f + 0.25f * (1f - k))), axle);
                    if (k < 1f || on) break;
                    board.localRotation = _rest; Solid(true); _step = Step.Rests;
                    break;
            }
        }
    }
}
