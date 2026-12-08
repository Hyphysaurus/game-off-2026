using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A marked ledge the player can catch and hang from (D-0416). His call: "not every ledge, find the most suitable
    /// ones", so only edges with one of these are grippable; LedgeGrip on the player does the catching.
    /// Put this object ON the edge: its position is the middle of the edge at the top surface, its forward (+Z) points
    /// out from the wall, toward where the body hangs, and Length is the edge's length along its right (+X). Size says
    /// who can use it: the toy, the life-size adult, or both. Outside Play a gizmo shows the line and the hang side.
    /// Shift Jam > Traversal > Land Grip Edges places the measured ones (LedgeSurvey's picks).
    /// </summary>
    public sealed class GripEdge : MonoBehaviour, ISizeGated
    {
        public enum Sizes { Toy, LifeSize, Both }

        [SerializeField, Min(0.1f), Tooltip("The edge's length along this object's right (X), world units.")]
        private float length = 4f;
        [SerializeField, Tooltip("Who can catch it.")]
        private Sizes sizes = Sizes.Toy;

        private static readonly List<GripEdge> all = new List<GripEdge>();
        /// <summary>The size played on this PC (LedgeGrip on the local player writes it): the paint lights for it.</summary>
        public static ShiftSize ViewerSize { get; set; } = ShiftSize.Toy;

        private const string GlowMaterialPath = "Ledge/GripGlow";   // Resources (Land Grip Edges makes it)
        private const string GlowShader = "Universal Render Pipeline/Particles/Unlit";
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static Material _glowMaterial;
        private MeshRenderer _glow;
        private Mesh _glowMesh;
        private MaterialPropertyBlock _block;
        private float _lit = 1f;   // 0 = faint (the size in play cannot catch it), 1 = lit; eased
        /// <summary>Every grip edge switched on in the loaded scenes.</summary>
        public static IReadOnlyList<GripEdge> All => all;

        public float Length => length;
        public Sizes UsedBy => sizes;
        public bool AnySize => sizes == Sizes.Both;
        public ShiftSize RequiredSize => sizes == Sizes.LifeSize ? ShiftSize.Kid : ShiftSize.Toy;

        /// <summary>One end of the edge, world.</summary>
        public Vector3 Start => transform.position - Along * (length * 0.5f);
        /// <summary>The way along the edge, flat, unit.</summary>
        public Vector3 Along { get { Vector3 a = transform.right; a.y = 0f; return a.sqrMagnitude > 1e-6f ? a.normalized : Vector3.right; } }
        /// <summary>Out from the wall, toward where the body hangs, flat, unit.</summary>
        public Vector3 Out { get { Vector3 o = transform.forward; o.y = 0f; return o.sqrMagnitude > 1e-6f ? o.normalized : Vector3.forward; } }
        /// <summary>The top surface's height, world.</summary>
        public float Top => transform.position.y;

        public bool Takes(ShiftSize size) => sizes == Sizes.Both || (sizes == Sizes.Toy ? size == ShiftSize.Toy : size != ShiftSize.Toy);

        /// <summary>The point on the edge at <paramref name="along"/> world units from its start.</summary>
        public Vector3 At(float along) => Start + Along * Mathf.Clamp(along, 0f, length);

        /// <summary>How far along the edge <paramref name="point"/> lies (unclamped: below 0 or past Length is off the ends).</summary>
        public float AlongOf(Vector3 point) => Vector3.Dot(point - Start, Along);

        /// <summary>Set by the lander: the edge from <paramref name="a"/> to <paramref name="b"/> (at the top), hanging side <paramref name="outward"/>.</summary>
        public void Shape(Vector3 a, Vector3 b, Vector3 outward, Sizes who)
        {
            Vector3 along = b - a; along.y = 0f;
            length = Mathf.Max(0.1f, along.magnitude);
            outward.y = 0f;
            Vector3 middle = (a + b) * 0.5f;
            transform.SetPositionAndRotation(middle, Quaternion.LookRotation(outward.normalized, Vector3.up));
            // Right must run from a to b: if it runs the other way, the line is the same, so nothing to flip.
            sizes = who;
        }

        private void OnEnable()
        {
            if (!all.Contains(this)) all.Add(this);
            if (Application.isPlaying) Paint();
        }

        private void OnDisable()
        {
            all.Remove(this);
            if (_glow != null) _glow.gameObject.SetActive(false);
        }

        private void OnDestroy() { if (_glowMesh != null) Destroy(_glowMesh); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { all.Clear(); ViewerSize = ShiftSize.Toy; _glowMaterial = null; }

        // ---------- the glow paint ----------

        /// <summary>The shared paint material: Resources/Ledge/GripGlow (so a build carries its shader), else one made
        /// from the URP particle shader (in the editor before the lander has run). Null if neither is there.</summary>
        private static Material GlowMaterial()
        {
            if (_glowMaterial != null) return _glowMaterial;
            _glowMaterial = Resources.Load<Material>(GlowMaterialPath);
            if (_glowMaterial == null)
            {
                Shader shader = Shader.Find(GlowShader);
                if (shader == null) return null;
                _glowMaterial = new Material(shader) { name = "GripGlow (made at run time)", hideFlags = HideFlags.DontSave };
                SetUpGlow(_glowMaterial);
            }
            return _glowMaterial;
        }

        /// <summary>Sets a URP Particles/Unlit material up as soft additive paint: see-through, no depth write, both
        /// sides, the vertex alpha fading its edges. The lander calls it for the saved material too.</summary>
        public static void SetUpGlow(Material m)
        {
            m.SetFloat("_Surface", 1f);       // transparent
            m.SetFloat("_Blend", 2f);         // additive
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);          // both sides
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.DisableKeyword("_ALPHAMODULATE_ON");
            m.SetColor(BaseColorId, Color.white);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        /// <summary>Makes the paint: a child with a strip mesh along the lip (on the top, fading inward) and a drip down
        /// the face (fading downward), in this object's own space, so it moves with the edge.</summary>
        private void Paint()
        {
            LedgeSettings s = LedgeSettings.Load();
            if (s == null || !s.glowOn) return;
            Material material = GlowMaterial();
            if (material == null) return;
            if (_glow == null)
            {
                var go = new GameObject("Glow (D-0416)");
                go.transform.SetParent(transform, false);
                go.AddComponent<MapPiece>().Show = MapPiece.Showing.Hide;   // never drawn on the dollhouse map
                go.AddComponent<MeshFilter>();
                _glow = go.AddComponent<MeshRenderer>();
                _glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _glow.receiveShadows = false;
                _glow.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                _glow.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                _glow.sharedMaterial = material;
            }
            _glow.gameObject.SetActive(true);
            float width = sizes == Sizes.LifeSize ? s.glowWidthLife : s.glowWidthToy;
            if (_glowMesh == null) _glowMesh = new Mesh { name = "GripGlow" };
            BuildStrip(_glowMesh, length, width, width * Mathf.Max(0f, s.dripShare), transform.lossyScale);
            _glow.GetComponent<MeshFilter>().sharedMesh = _glowMesh;
            _lit = Takes(ViewerSize) ? 1f : 0f;
            Tint(s);
        }

        /// <summary>The strip, in this object's own space (x along, z out, y up; the scale undone so the paint keeps
        /// its world size): the top band from the lip inward, the drip from the lip down, a hair off the surfaces.</summary>
        private static void BuildStrip(Mesh mesh, float length, float width, float drip, Vector3 scale)
        {
            float sx = Mathf.Max(1e-4f, Mathf.Abs(scale.x)), sy = Mathf.Max(1e-4f, Mathf.Abs(scale.y)), sz = Mathf.Max(1e-4f, Mathf.Abs(scale.z));
            float half = length * 0.5f / sx, w = width / sz, d = drip / sy, lift = width * 0.08f;
            float up = lift / sy, outward = lift / sz;
            // Each row: inner end of the band (alpha 0), the lip on top (1), the lip on the face (1), the drip's foot (0).
            var v = new[]
            {
                new Vector3(-half, up, -w), new Vector3(half, up, -w),
                new Vector3(-half, up, outward), new Vector3(half, up, outward),
                new Vector3(-half, -d, outward), new Vector3(half, -d, outward),
            };
            var c = new[]
            {
                new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0f),
                Color.white, Color.white,
                new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0f),
            };
            mesh.Clear();
            mesh.vertices = v;
            mesh.colors = c;
            mesh.triangles = new[] { 0, 2, 1, 1, 2, 3, 2, 4, 3, 3, 4, 5 };
            mesh.RecalculateBounds();
        }

        private void Update()
        {
            if (_glow == null || !_glow.gameObject.activeSelf) return;
            LedgeSettings s = LedgeSettings.Load();
            float target = Takes(ViewerSize) ? 1f : 0f;
            _lit = Mathf.MoveTowards(_lit, target, Time.deltaTime / Mathf.Max(0.01f, s.faintSeconds));
            Tint(s);
        }

        /// <summary>The paint's colour now: the strength, the breath (every edge breathes together), faint for a size
        /// that cannot catch it.</summary>
        private void Tint(LedgeSettings s)
        {
            if (_block == null) _block = new MaterialPropertyBlock();
            float breath = 1f - s.pulseAmount * 0.5f * (1f + Mathf.Sin(Time.time * s.pulseSpeed * 2f * Mathf.PI));
            float strength = s.glowStrength * breath * Mathf.Lerp(s.faintShare, 1f, _lit);
            Color colour = s.glowColour * strength;
            colour.a = 1f;
            _block.SetColor(BaseColorId, colour);
            _glow.SetPropertyBlock(_block);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = sizes == Sizes.Toy ? new Color(1f, 0.55f, 0.1f) : sizes == Sizes.LifeSize ? new Color(0.25f, 0.6f, 1f) : new Color(0.7f, 0.4f, 1f);
            Vector3 a = Start, b = a + Along * length;
            Gizmos.DrawLine(a, b);
            float tick = Mathf.Max(0.2f, length * 0.05f);
            Gizmos.DrawLine(transform.position, transform.position + Out * tick);
            Gizmos.DrawLine(a, a + Vector3.down * tick); Gizmos.DrawLine(b, b + Vector3.down * tick);
        }
    }
}
