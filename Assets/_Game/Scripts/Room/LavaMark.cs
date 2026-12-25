using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0584: a ring that comes down on what still has to be stood on, and goes up again: the eye finds the place.</summary>
    public sealed class LavaMark : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float sinks = 2f;
        [SerializeField, Min(0.1f), Tooltip("Seconds for once down and up.")] private float every = 1.1f;
        private Vector3 _home;

        private void Awake() => _home = transform.localPosition;
        private void Update() => transform.localPosition = _home + Vector3.up * (Mathf.Sin(Time.time * Mathf.PI * 2f / every) * sinks);
    }
}
