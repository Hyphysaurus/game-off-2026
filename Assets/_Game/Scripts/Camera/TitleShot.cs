using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Where the title's camera stands in this scene, and its lens (D-0276). Optional: without one the title shows the
    /// game's view as it stood when the title rose. Place it like a camera (its blue arrow looks where the title looks);
    /// the last one switched on counts.
    /// </summary>
    public sealed class TitleShot : MonoBehaviour
    {
        private static readonly List<TitleShot> Live = new List<TitleShot>();

        [SerializeField, Range(10f, 100f), Tooltip("The title camera's vertical field of view, in degrees.")]
        private float fieldOfView = 50f;

        public float FieldOfView => fieldOfView;

        /// <summary>The scene's title shot; null when it has none.</summary>
        public static TitleShot Current => Live.Count > 0 ? Live[Live.Count - 1] : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Live.Clear();

        private void OnEnable() { Live.Remove(this); Live.Add(this); }
        private void OnDisable() => Live.Remove(this);

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.9f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawFrustum(Vector3.zero, fieldOfView, 30f, 0.5f, 16f / 9f);
        }
    }
}
