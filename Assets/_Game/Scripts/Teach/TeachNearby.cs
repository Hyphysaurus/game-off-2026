using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0368: on a thing to learn about (the flashlight, a core, a switch, a rope): its beat when this PC's player
    /// first comes within Radius of it and can see it (nothing solid in between). Radius in the player's own units, so a toy
    /// and a kid are both "near" at a fitting distance.</summary>
    public sealed class TeachNearby : TeachTrigger
    {
        [SerializeField, Min(0.1f), Tooltip("The player's own units (a toy is 1.8 tall).")] private float radius = 5f;
        [SerializeField, Tooltip("Needs a clear line from the player's eyes to this.")] private bool needsSight = true;
        private float _lookNext;

        protected override void Update()
        {
            if (beat != null && !beat.Done && Time.time >= _lookNext)
            {
                _lookNext = Time.time + 0.2f;
                Transform p = Player;
                if (p != null)
                {
                    float scale = Mathf.Max(0.01f, p.lossyScale.y);
                    Vector3 eye = p.position + Vector3.up * 1.4f * scale;
                    if ((eye - transform.position).sqrMagnitude <= radius * radius * scale * scale
                        && (!needsSight || !Physics.Linecast(eye, transform.position + Vector3.up * 0.2f * scale, out RaycastHit h, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                            || h.transform.IsChildOf(transform) || transform.IsChildOf(h.transform)))
                        Due();
                }
            }
            base.Update();
        }
    }
}
