using UnityEngine;

namespace ShiftJam
{
    /// <summary>Put on each gem by <see cref="YardHunt"/>: tells it who walked in.</summary>
    public sealed class YardGem : MonoBehaviour
    {
        public YardHunt Owner;
        private void OnTriggerEnter(Collider other) { if (Owner != null) Owner.Touched(transform, other); }
    }
}
