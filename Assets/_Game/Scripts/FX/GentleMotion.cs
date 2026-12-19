using UnityEngine;

namespace ShiftJam
{
    /// <summary>Keeps a thing that only stands or hangs there a little alive: it bobs and leans slowly about its place (D-0547). Only
    /// for the eye: for things without a collider. Rests while nobody sees it.</summary>
    public sealed class GentleMotion : MonoBehaviour
    {
        [SerializeField, Tooltip("Up and down, in its parent's units.")] private float bob;
        [SerializeField, Tooltip("How far it leans about x, y and z, in degrees.")] private Vector3 lean;
        [SerializeField, Min(0.1f), Tooltip("Seconds for one bob; the leaning takes a little longer.")] private float seconds = 4f;

        private Vector3 _at;
        private Quaternion _turn;
        private Renderer[] _looks;
        private float _from;

        private void Awake() { _at = transform.localPosition; _turn = transform.localRotation; _looks = GetComponentsInChildren<Renderer>(); Vector3 p = transform.position; _from = Mathf.Repeat(p.x * 0.37f + p.z * 0.61f, 10f); }

        private void Update()
        {
            bool seen = false; foreach (Renderer r in _looks) if (r != null && r.isVisible) { seen = true; break; } if (!seen) return;
            float t = (Time.time + _from) * 2f * Mathf.PI / seconds; transform.localPosition = _at + Vector3.up * (Mathf.Sin(t) * bob);
            transform.localRotation = _turn * Quaternion.Euler(lean.x * Mathf.Sin(t * 0.83f), lean.y * Mathf.Sin(t * 0.47f), lean.z * Mathf.Sin(t * 0.71f + 1f));
        }
    }
}
