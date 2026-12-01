using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0373: a night-light under the bed (D-0379: ithappy's chick-in-an-egg night lamp, not the cores' orb), small, dark until the flashlight fills its LightTarget
    /// (wired to <see cref="Fill"/>); then it bursts on (its light, its glow, a pop) and tells its nest. Lit, it stays lit.
    /// The nest shows them lit for a slot that has put it to sleep.
    /// </summary>
    public sealed class NestLight : MonoBehaviour
    {
        [SerializeField] private MonsterNest nest;
        [SerializeField] private Light glow;
        [SerializeField] private Transform orb;
        [SerializeField] private AudioClip litClip;
        [SerializeField, Tooltip("D-0379: the orb look turned; the chick night-light sways instead.")] private bool spins = true;
        [SerializeField, Tooltip("Lit, its colours are brightened this much (a lamp glowing from inside).")] private Color litTint = new Color(1.5f, 1.3f, 1f, 1f);
        [SerializeField, Tooltip("D-0382: lit, it glows its own colours this strongly (emission over its own picture), so it reads as ON in the dark under the bed.")] private float litGlow = 1.6f;
        [SerializeField, Tooltip("D-0382: lit, its light is this many times as bright as placed.")] private float litLight = 4f;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _block;
        private Vector3 _orbScale = Vector3.one;
        private Quaternion _orbTurn = Quaternion.identity;
        private float _litAt = -1f;
        private float _glowBase = 2f;

        public bool Lit { get; private set; }

        private void Awake()
        {
            _renderers = orb != null ? orb.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            _block = new MaterialPropertyBlock();
            if (orb != null) { _orbScale = orb.localScale; _orbTurn = orb.localRotation; }
            if (glow != null) _glowBase = glow.intensity;
            Show(Lit);   // the nest may have shown it lit already (a slot that put it to sleep)
        }

        /// <summary>The flashlight filled it (its LightTarget's On Filled).</summary>
        public void Fill()
        {
            if (Lit) return;
            Show(true);
            _litAt = Time.time;
            PaintSplats splats = PaintSplats.InScene();
            if (splats != null)
            {
                splats.Puff(transform.position, Vector3.up, new Color(1f, 0.85f, 0.45f), 18, 5f, 0.15f, 2f, 0.6f);
                if (litClip != null) splats.Play(litClip, transform.position, 0.8f);
            }
            Playtest.PlayLog.Tell("night-light lit: " + name);
            if (nest != null) nest.LightLit();
        }

        private bool _glowing;

        /// <summary>D-0382: its own materials (copies) set to glow their own colours, once.</summary>
        private void Glow()
        {
            if (_glowing || _renderers == null) return;
            _glowing = true;
            foreach (Renderer r in _renderers)
            {
                if (r == null) continue;
                foreach (Material m in r.materials)
                {
                    if (m == null || !m.HasProperty("_EmissionColor")) continue;
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                    if (m.HasProperty("_BaseMap") && m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap"));
                    Color baseCol = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
                    m.SetColor("_EmissionColor", new Color(baseCol.r * 1f, baseCol.g * 0.85f, baseCol.b * 0.6f) * litGlow);
                }
            }
        }

        /// <summary>Lit or dark, at once.</summary>
        public void Show(bool lit)
        {
            Lit = lit;
            if (glow != null) { glow.enabled = lit; glow.intensity = _glowBase * (lit ? litLight : 1f); }
            if (lit && Application.isPlaying) Glow();
            if (_renderers == null) return;
            foreach (Renderer r in _renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                if (lit)
                {
                    _block.SetColor("_BaseColor", litTint);
                    _block.SetColor("_Color", litTint);
                    r.SetPropertyBlock(_block);
                    continue;
                }
                _block.SetColor("_BaseColor", new Color(0.22f, 0.2f, 0.28f, 1f));
                _block.SetColor("_Color", new Color(0.22f, 0.2f, 0.28f, 1f));
                _block.SetColor("_EmissionColor", Color.black);
                r.SetPropertyBlock(_block);
            }
        }

        private void Update()
        {
            if (orb == null) return;
            float t = Time.time;
            if (Lit)
            {
                float pop = _litAt >= 0f ? Mathf.Max(0f, 1f - (t - _litAt) / 0.35f) : 0f;
                orb.localScale = _orbScale * (1f + 0.06f * Mathf.Sin(t * 3f) + 0.5f * pop);
                if (glow != null) glow.intensity = _glowBase * litLight * (0.85f + 0.15f * Mathf.Sin(t * 3f));
            }
            if (spins) orb.Rotate(Vector3.up, (Lit ? 40f : 8f) * Time.deltaTime, Space.World);
            else if (Lit) orb.localRotation = _orbTurn * Quaternion.Euler(0f, 0f, 4f * Mathf.Sin(t * 2.2f));   // a happy little sway
        }

#if UNITY_EDITOR
        public void Setup(MonsterNest n, Light l, Transform o, AudioClip c, bool spin = true) { nest = n; glow = l; orb = o; litClip = c; spins = spin; }
#endif
    }
}
