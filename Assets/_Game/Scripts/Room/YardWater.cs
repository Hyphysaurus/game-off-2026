using UnityEngine;

namespace ShiftJam
{
    /// <summary>The water under the stepping stones (D-0550): a toy that falls in is stood back at the start bank.</summary>
    public sealed class YardWater : MonoBehaviour
    {
        [SerializeField] private Transform start;

        private void OnTriggerEnter(Collider other)
        {
            Shifter who = PlayerTouch.Find(other, out _);
            if (who == null || start == null || who.Size != ShiftSize.Toy) return;
            var body = who.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;
            who.transform.position = start.position;
            if (body != null) body.enabled = true;
            Physics.SyncTransforms();
        }
    }
}
