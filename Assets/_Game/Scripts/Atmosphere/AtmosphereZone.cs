using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftJam
{
    /// <summary>
    /// A place with an atmosphere (D-0278): a box in the scene (or the whole scene, Everywhere) with a profile and a
    /// priority. Where the camera on the screen stands inside several, the highest priority wins; the
    /// AtmosphereDirector fades from one to the next over the winner's Blend Seconds. The lights and volumes listed here
    /// belong to this place: each shines at its own brightness (as saved in the scene) times how much this place is the
    /// current one, so a sun that lights only the garden fades out as the view goes indoors.
    /// </summary>
    public sealed class AtmosphereZone : MonoBehaviour
    {
        internal static readonly List<AtmosphereZone> Live = new List<AtmosphereZone>();

        [Tooltip("How this place feels (Data/Atmosphere).")] public AtmosphereProfile profile;
        [Tooltip("Higher wins where places overlap (the garden over the house's Everywhere).")] public int priority;
        [Tooltip("The whole scene, wherever the camera is (the scene's base atmosphere). Off: only inside the box.")] public bool everywhere;
        [Tooltip("The box, centred on this object, in its own space.")] public Vector3 size = new Vector3(100f, 100f, 100f);
        [Tooltip("Seconds to fade into this place.")] [Min(0.01f)] public float blendSeconds = 1.2f;
        [Tooltip("Lights of this place: each at its saved brightness times this place's share.")] public Light[] lights = new Light[0];
        [Tooltip("Volumes of this place: each at its saved weight times this place's share.")] public Volume[] volumes = new Volume[0];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Live.Clear();

        /// <summary>The camera standing at <paramref name="point"/> is in this place.</summary>
        public bool Contains(Vector3 point)
        {
            if (everywhere) return true;
            Vector3 local = transform.InverseTransformPoint(point);
            Vector3 half = size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        private void OnEnable()
        {
            if (!Live.Contains(this)) Live.Add(this);
            if (Application.isPlaying) AtmosphereDirector.Ensure();
        }

        private void OnDisable() => Live.Remove(this);

        private void OnDrawGizmosSelected()
        {
            if (everywhere) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.6f);
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
