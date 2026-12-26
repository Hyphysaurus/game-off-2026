using UnityEngine;

namespace ShiftJam
{
    /// <summary>On a loose thing: tells Knocks when it has knocked into something (D-0597). Put on by Knocks when a scene has loaded.</summary>
    [DisallowMultipleComponent]
    public sealed class Knock : MonoBehaviour
    {
        private int _kind = -1; private float _next, _tired, _at, _size;
        internal void Be(int kind) { _kind = kind; Collider c = GetComponentInChildren<Collider>(true); _size = c != null ? c.bounds.size.magnitude : 1f; }

        private void OnCollisionEnter(Collision hit)
        {
            if (Time.time < _next || _kind < 0) return;
            if (hit.rigidbody != null && hit.rigidbody.TryGetComponent(out Knock other) && other._size > _size) return;   // of two loose things the bigger one speaks
            _tired = Mathf.Max(0f, _tired - (Time.time - _at) * 0.8f); _at = Time.time; _next = Time.time + Knocks.Wait; if (_tired > 3f) return; _tired += 1f;
            Knocks.Heard(this, _kind, hit.contactCount > 0 ? hit.GetContact(0).point : transform.position, hit.relativeVelocity.magnitude, _size, 1f / (1f + _tired * 0.25f));
        }
    }
}
