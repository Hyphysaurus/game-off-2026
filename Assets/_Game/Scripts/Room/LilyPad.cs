using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0587: a lily pad that holds a toy for a moment. It dips as the toy lands, tips to the side it stands on, then goes under; it comes up again
    /// when nobody is on it. The trigger lies over the leaf; the leaf has the solid.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class LilyPad : MonoBehaviour
    {
        [SerializeField] private Transform leaf;
        [SerializeField, Min(0f), Tooltip("It gives way this much at once.")] private float dips = 0.16f;
        [SerializeField, Min(0f), Tooltip("Seconds it holds a toy...")] private float holds = 0.9f;
        [SerializeField, Min(0.1f), Tooltip("...and seconds until it is under.")] private float sinks = 1.5f;
        [SerializeField, Min(0.1f)] private float deep = 1.9f, back = 1.3f;
        [SerializeField, Range(0f, 30f)] private float tips = 9f;
        [SerializeField] private AudioClip[] steps = new AudioClip[0], gone = new AudioClip[0];
        [SerializeField, Range(0f, 1f)] private float loud = 0.45f;

        private float _stood = -9f, _since, _down, _dip; private bool _on, _said; private Vector3 _at, _tip, _lean; private Quaternion _turn;

        private void Reset() => GetComponent<Collider>().isTrigger = true;
        private void Awake() { if (leaf == null) { enabled = false; return; } _at = leaf.localPosition; _turn = leaf.localRotation; }

        private void OnTriggerStay(Collider other)
        {
            Shifter s = PlayerTouch.Find(other, out FirstPersonBody _); if (s == null || s.Size != ShiftSize.Toy || !s.TryGetComponent(out PlayerMotor m) || !m.Grounded) return;
            _stood = Time.time; Vector3 off = transform.InverseTransformPoint(s.transform.position); off.y = 0f; _lean = Vector3.ClampMagnitude(off / 2.4f, 1f);
        }

        private void Update()
        {
            float dt = Time.deltaTime; bool on = Time.time - _stood < 0.12f;
            if (on != _on) { _on = on; if (on) { _since = Time.time; _said = false; Say(steps, 0.7f); } }
            float t = Time.time - _since; _dip = Mathf.Lerp(_dip, on ? dips : 0f, 1f - Mathf.Exp(-14f * dt));
            float want = on && t > holds ? Mathf.Pow(Mathf.Clamp01((t - holds) / sinks), 1.8f) : 0f;
            if (on || want > _down) { _down = Mathf.Max(_down, want); if (_down > 0.45f && !_said) { _said = true; Say(gone, 1f); } } else if (Time.time - _stood > 0.5f) _down = Mathf.MoveTowards(_down, 0f, dt / back);
            _tip = Vector3.Lerp(_tip, on ? _lean : Vector3.zero, 1f - Mathf.Exp(-6f * dt));
            leaf.localPosition = _at + Vector3.down * (_dip + deep * _down) + Vector3.up * (Mathf.Sin(Time.time * 1.4f + _at.x + transform.position.x) * 0.03f);
            leaf.localRotation = Quaternion.Euler(_tip.z * tips, 0f, -_tip.x * tips) * _turn;
        }

        private void Say(AudioClip[] any, float share) { if (any == null || any.Length == 0) return; AudioClip c = any[Random.Range(0, any.Length)]; if (c != null) AudioSource.PlayClipAtPoint(c, transform.position, loud * share); }
    }
}
