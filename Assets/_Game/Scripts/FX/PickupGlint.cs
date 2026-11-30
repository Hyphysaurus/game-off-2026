using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The slow breath of light over a weapon stand on the route (D-0307), so a stand can be seen from across a room and
    /// reads as "take me": its light (and its pedestal's glow) swell and settle every few seconds, and go out while the
    /// stand has nothing to give (taken, waiting to offer another). Numbers from Resources/WorldPassSettings (Glint), read
    /// at start; without the asset the defaults. Costs one light with no shadows.
    /// </summary>
    public sealed class PickupGlint : MonoBehaviour
    {
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField, Tooltip("The stand it shines for. Its parent's if empty.")] private WeaponPickup pickup;
        [SerializeField, Tooltip("The light that breathes.")] private Light glint;
        [SerializeField, Tooltip("The pedestal whose glow breathes with it. Optional.")] private Renderer pedestal;

        private float _peak, _seconds, _depth, _phase;
        private Color _pedestalGlow;
        private MaterialPropertyBlock _block;

        private void Awake()
        {
            if (pickup == null) pickup = GetComponentInParent<WeaponPickup>();
            WorldPassSettings s = WorldPassSettings.Load();
            _peak = glint != null ? glint.intensity : s.glintIntensity;
            _seconds = Mathf.Max(0.1f, s.glintSeconds);
            _depth = s.glintDepth;
            _phase = Random.value * _seconds;   // stands near each other do not breathe in step
            _pedestalGlow = s.pedestalColour * 1.6f;
            _block = new MaterialPropertyBlock();
        }

        private void Update()
        {
            bool offering = pickup != null && pickup.Available;
            float wave = 0.5f + 0.5f * Mathf.Sin((Time.time + _phase) / _seconds * Mathf.PI * 2f);
            float k = offering ? 1f - _depth * (1f - wave) : 0f;
            if (glint != null)
            {
                glint.enabled = k > 0.001f;
                glint.intensity = _peak * k;
            }
            if (pedestal != null)
            {
                pedestal.GetPropertyBlock(_block);
                _block.SetColor(EmissionId, _pedestalGlow * (0.25f + 0.75f * k));
                pedestal.SetPropertyBlock(_block);
            }
        }
    }
}
