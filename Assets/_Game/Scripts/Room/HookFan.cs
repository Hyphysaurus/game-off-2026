using UnityEngine;

namespace ShiftJam
{
    /// <summary>The ceiling fan with the hook on one of its blades (D-0575): it turns slower under the toy's weight, a merry-go-round,
    /// and picks up again when it is let go.</summary>
    public sealed class HookFan : MonoBehaviour
    {
        [SerializeField] private Reactor fan;
        [SerializeField] private HookSpot[] blades = new HookSpot[0];
        [SerializeField, Range(0.02f, 1f), Tooltip("Its share of the speed with a toy on it.")] private float loaded = 0.1f;

        private void Update()
        {
            if (fan == null) return;
            bool on = false;
            foreach (HookSpot b in blades) if (b != null && b.Held) { on = true; break; }
            fan.Share = Mathf.MoveTowards(fan.Share, on ? loaded : 1f, Time.deltaTime * (on ? 1.4f : 0.5f));
        }
    }
}
