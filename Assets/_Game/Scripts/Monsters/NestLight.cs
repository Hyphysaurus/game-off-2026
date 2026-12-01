using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0373: a night-light under the bed: the cores' own orb look, small, dark until the flashlight fills its LightTarget
    /// (wired to <see cref="Fill"/>); then it bursts on (its light, its glow, a pop) and tells its nest. Lit, it stays lit.
    /// The nest shows them lit for a slot that has put it to sleep.
    /// </summary>
    public sealed class NestLight : MonoBehaviour
    {
        [SerializeField] private MonsterNest nest;
        [SerializeField] private Light glow;
        [SerializeField] private Transform orb;
        [SerializeField] private AudioClip litClip;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _block;
        private Vector3 _orbScale = Vector3.one;
        private float _litAt = -1f;
        private float _glowBase = 2f;

        public bool Lit { get; private set; }

        private void Awake()
        {
            _renderers = orb != null ? orb.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            _block = new MaterialPropertyBlock();
            if (orb != null) _orbScale = orb.localScale;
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
            if (nest != null) nest.LightLit();
        }

        /// <summary>Lit or dark, at once.</summary>
        public void Show(bool lit)
        {
            Lit = lit;
            if (glow != null) { glow.enabled = lit; glow.intensity = _glowBase; }
            if (_renderers == null) return;
            foreach (Renderer r in _renderers)
            {
                if (r == null) continue;
                if (lit) { r.SetPropertyBlock(null); continue; }
                r.GetPropertyBlock(_block);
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
                if (glow != null) glow.intensity = _glowBase * (0.85f + 0.15f * Mathf.Sin(t * 3f));
            }
            orb.Rotate(Vector3.up, (Lit ? 40f : 8f) * Time.deltaTime, Space.World);
        }

#if UNITY_EDITOR
        public void Setup(MonsterNest n, Light l, Transform o, AudioClip c) { nest = n; glow = l; orb = o; litClip = c; }
#endif
    }
}
