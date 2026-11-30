using UnityEngine;

namespace ShiftJam
{
    /// <summary>The one-way commitment plane below the hallway's sprint gap, not a general fall modifier.</summary>
    public sealed class StairwayDrop : MonoBehaviour
    {
        [SerializeField, Tooltip("Width and depth of the entry plane in this object's local X and Z axes.")]
        private Vector2 entrySize = new Vector2(5.5f, 20f);
        [SerializeField, Min(0f), Tooltip("Minimum downward speed in toy units on entry. Does not affect an open glider or change gravity.")]
        private float minDownSpeed = 13f;
        [SerializeField, Min(0f), Tooltip("Minimum open-glider sink through the initial shaft (toy units/second). Zero leaves the glide alone.")]
        private float minGlideSink = 8f;
        [SerializeField, Min(0f), Tooltip("Distance below the entry plane where normal gliding resumes.")]
        private float glideAssistDepth = 27f;
        [SerializeField, Tooltip("The established checkpoint before the sprint gap, used for a failed first descent.")]
        private Checkpoint retry;
        [SerializeField, Tooltip("The upper checkpoint that would skip the Stairway if used on a failed first descent.")]
        private Checkpoint tallEnd;

        // The existing route binding supplies the safe approach in both the saved scene and rebuilt hallways.
        private void Start() => GliderPickup.PlaceOnApproach(retry, transform.position);

        internal float MinDownSpeed => minDownSpeed;

        internal float DepthAt(Vector3 position) => -transform.InverseTransformPoint(position).y;

        /// <summary>The initial shaft's faster sink vanishes as the toy clears the Flat Zone.</summary>
        internal float GlideSinkAt(float depth) => depth >= 0f && depth < glideAssistDepth ? minGlideSink : 0f;

        /// <summary>Tests the point at which an actual movement segment crosses this plane from above.</summary>
        public bool CrossedEntry(Vector3 from, Vector3 to)
        {
            from = transform.InverseTransformPoint(from);
            to = transform.InverseTransformPoint(to);
            return CrossedEntry(from, to, entrySize);
        }

        /// <summary>Tests a downward crossing in entry-local space, including the plane's side edges.</summary>
        public static bool CrossedEntry(Vector3 from, Vector3 to, Vector2 size)
        {
            if (from.y < 0f || to.y >= 0f) return false;
            Vector3 crossing = Vector3.LerpUnclamped(from, to, from.y / (from.y - to.y));
            Vector2 half = size * 0.5f;
            return Mathf.Abs(crossing.x) <= half.x && Mathf.Abs(crossing.z) <= half.y;
        }

        /// <summary>Only the known tall-end skip needs a temporary retry; do not replace the stored checkpoint.</summary>
        internal Transform RetryFor(Checkpoint checkpoint)
        {
            if (retry == null || tallEnd == null || checkpoint != tallEnd || NetSession.Online) return null;
            return SaveGame.Seen(SaveGame.Slot, StairwaySettings.Load().climbedKey) ? null : retry.Point;
        }
    }
}
