using UnityEngine;

namespace ShiftJam
{
    /// <summary>A rope, a thread or a chain drawn from one thing to another (D-0575): a stretched rod that follows both ends. One that never
    /// moves rests after it has been fitted.</summary>
    [DefaultExecutionOrder(60)]
    public sealed class HookCord : MonoBehaviour
    {
        [SerializeField] private Transform from, to;
        [SerializeField, Min(0.01f)] private float thick = 0.35f;
        private Vector3 _a, _b;

        private void LateUpdate() { if (from != null && to != null && (from.position != _a || to.position != _b)) Fit(); }

        /// <summary>The rod is two units tall along its Y (Unity's cylinder).</summary>
        public void Fit()
        {
            if (from == null || to == null) return;
            _a = from.position; _b = to.position;
            Vector3 way = _b - _a; float far = way.magnitude;
            transform.position = (_a + _b) * 0.5f;
            if (far > 1e-3f) transform.rotation = Quaternion.FromToRotation(Vector3.up, way / far);
            Vector3 up = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(thick / Mathf.Max(1e-3f, up.x), far * 0.5f / Mathf.Max(1e-3f, up.y), thick / Mathf.Max(1e-3f, up.z));
        }
    }
}
