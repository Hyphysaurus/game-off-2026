using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Readability for loose flashlights and paper planes. Material copies are runtime-only and restored in hand.
    /// A loose flashlight glows faintly in its own colours (its texture as the glow, Own Colour Glow strong); a part that
    /// already glows (the lens) keeps its own. His 30 Nov "why is our flashlight gold?": one flat gold glow over every part
    /// was all that showed on the metal body in the dark bedroom. The paper plane keeps its paper floor.</summary>
    [DisallowMultipleComponent]
    public sealed class PickupCue : MonoBehaviour
    {
        internal static readonly List<PickupCue> All = new List<PickupCue>();
        private struct Surface { public Renderer renderer; public Material[] original, lit; }
        private readonly List<Surface> _surfaces = new List<Surface>();
        private Flashlight _light;
        private Carryable _carry;
        private GliderPickup _plane;
        private bool _lit;
        private LightGlow[] _glows;
        private static readonly Color PaperEmission = new Color(0.5f, 0.47f, 0.36f);
        /// <summary>How strongly a loose flashlight shows its own colours in the dark (its texture times this, as glow).</summary>
        private const float OwnColourGlow = 0.28f;
        /// <summary>A part brighter than this glows already (the lens): it is left as it is.</summary>
        private const float AlreadyGlows = 0.05f;
        public Transform Visual { get; private set; }
        public bool IsPlane => _plane != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll() => All.Clear();

        public static void Attach(Component source, Transform visual)
        {
            if (!Application.isPlaying || source.GetComponent<PickupCue>() != null) return;
            var cue = source.gameObject.AddComponent<PickupCue>();
            cue.Visual = visual;
            cue._light = source as Flashlight;
            cue._plane = source as GliderPickup;
            cue._carry = source.GetComponent<Carryable>();
            cue._glows = source.GetComponentsInChildren<LightGlow>(true);
            cue.Prepare();
        }

        private void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() { All.Remove(this); SetLit(false); }
        private void Update() => SetLit(Loose);
        private bool Loose => Visual != null && Visual.gameObject.activeInHierarchy && (_carry == null || !_carry.IsCarried);

        public bool Available(Interactor viewer, Glider glider)
        {
            if (!isActiveAndEnabled || !Loose || viewer == null) return false;
            return _plane != null ? glider != null && glider.WantsPaper : _light != null && _light.isActiveAndEnabled;
        }

        public string Caption(Interactor viewer) => IsPlane
            ? (_plane.CollectOnContact ? "PAPER PLANE\nWalk over to collect" : "PAPER PLANE\nPick up to glide")
            : (_light.CanTake(viewer) ? "FLASHLIGHT\nPick up" : "FLASHLIGHT\nPush its switch");

        public Bounds Bounds
        {
            get
            {
                var bounds = new Bounds(Visual != null ? Visual.position : transform.position, Vector3.zero);
                bool first = true;
                foreach (var surface in _surfaces)
                {
                    if (surface.renderer == null || !surface.renderer.enabled || !surface.renderer.gameObject.activeInHierarchy) continue;
                    if (first) { bounds = surface.renderer.bounds; first = false; }
                    else bounds.Encapsulate(surface.renderer.bounds);
                }
                return bounds;
            }
        }

        private void Prepare()
        {
            foreach (var renderer in Visual.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.GetComponent<TMPro.TMP_Text>() != null) continue;
                Material[] original = renderer.sharedMaterials;
                var lit = new Material[original.Length];
                for (int i = 0; i < original.Length; i++)
                {
                    var material = original[i];
                    if (material == null || material.renderQueue > 2500 || !material.HasProperty("_EmissionColor")) { lit[i] = material; continue; }
                    var copy = new Material(material) { name = material.name + " (pickup cue)", hideFlags = HideFlags.DontSave };
                    copy.EnableKeyword("_EMISSION");
                    Color emission = material.GetColor("_EmissionColor");
                    if (IsPlane)
                        copy.SetColor("_EmissionColor", new Color(Mathf.Max(emission.r, PaperEmission.r), Mathf.Max(emission.g, PaperEmission.g), Mathf.Max(emission.b, PaperEmission.b)));
                    else if (emission.maxColorComponent < AlreadyGlows)
                    {
                        Texture own = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : null;
                        if (copy.HasProperty("_EmissionMap")) copy.SetTexture("_EmissionMap", own);
                        Color tint = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
                        copy.SetColor("_EmissionColor", new Color(tint.r * OwnColourGlow, tint.g * OwnColourGlow, tint.b * OwnColourGlow, 1f));
                    }
                    lit[i] = copy;
                }
                _surfaces.Add(new Surface { renderer = renderer, original = original, lit = lit });
            }
            SetLit(Loose);
        }

        private void SetLit(bool value)
        {
            if (_lit == value) return;
            _lit = value;
            foreach (var surface in _surfaces) if (surface.renderer != null) surface.renderer.sharedMaterials = value ? surface.lit : surface.original;
            // LightGlow writes a renderer property block, which takes precedence over a material's emission.
            // Keep the paper legible during the quiet part of that pulse instead of fighting it every frame.
            if (IsPlane && _glows != null)
                foreach (var glow in _glows) if (glow != null) glow.SetReadabilityFloor(value ? PaperEmission : Color.black);
        }

        private void OnDestroy()
        {
            SetLit(false);
            foreach (var surface in _surfaces)
                for (int i = 0; i < surface.lit.Length; i++)
                    if (surface.lit[i] != null && surface.lit[i] != surface.original[i]) Destroy(surface.lit[i]);
        }
    }
}
