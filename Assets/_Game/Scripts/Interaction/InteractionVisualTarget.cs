using UnityEngine;

namespace ShiftJam
{
    /// <summary>The visible control associated with a separate interaction trigger.</summary>
    public sealed class InteractionVisualTarget : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        public Transform Visual => visual;
    }
}
