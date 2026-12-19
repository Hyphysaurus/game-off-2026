using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lets one piece of a mini game answer a moment with its shape: a squash when it is touched, a pop when that was good, a
    /// shiver when it was not (D-0547). Sleeps in between. A game may go on setting the piece's size: what it sets becomes the size
    /// this springs back to.</summary>
    internal sealed class MiniGamePieceFeel : MonoBehaviour
    {
        internal enum Kind { Touch, Good, Bad }
        private Vector3 _rest, _wrote;
        private float _amount, _seconds, _at;
        private Kind _kind;
        private bool _moving;

        /// <summary>Solid pieces keep their shape: somebody may stand on them.</summary>
        internal static void Play(Transform piece, Kind kind, float amount, float seconds)
        {
            if (piece == null || amount <= 0f || !piece.gameObject.activeInHierarchy) return;
            if (!piece.TryGetComponent(out MiniGamePieceFeel feel))
            {
                foreach (Collider c in piece.GetComponentsInChildren<Collider>(true)) if (!c.isTrigger) return;
                feel = piece.gameObject.AddComponent<MiniGamePieceFeel>();
            }
            feel.Begin(kind, amount, seconds);
        }

        private void Begin(Kind kind, float amount, float seconds)
        {
            if (!_moving || transform.localScale != _wrote) _rest = transform.localScale;
            _wrote = transform.localScale; _kind = kind; _amount = amount; _seconds = Mathf.Max(0.05f, seconds); _at = 0f; _moving = true; enabled = true;
        }

        private void LateUpdate() => Step(Time.deltaTime);
        internal void Step(float dt)
        {
            if (!_moving) { enabled = false; return; }
            if (transform.localScale != _wrote) _rest = transform.localScale;
            _at += dt / _seconds; if (_at >= 1f) { enabled = false; return; }   // OnDisable puts the size back
            float left = (1f - _at) * (1f - _at), wave = Mathf.Cos(_at * Mathf.PI * 3f) * left * _amount; Vector3 k;
            if (_kind == Kind.Good) k = Vector3.one * (1f + wave);
            else if (_kind == Kind.Touch) k = new Vector3(1f + wave * 0.6f, 1f - wave, 1f + wave * 0.6f);
            else { float shiver = Mathf.Sin(_at * Mathf.PI * 8f) * left * _amount; k = new Vector3(1f + shiver, 1f, 1f - shiver); }
            _wrote = Vector3.Scale(_rest, k); transform.localScale = _wrote;
        }
        private void OnDisable() { if (_moving && transform.localScale == _wrote) transform.localScale = _rest; _moving = false; }
    }
}
