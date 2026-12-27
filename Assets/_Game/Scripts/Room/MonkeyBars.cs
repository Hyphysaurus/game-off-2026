using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A row of bars to swing along (BarSwinger, on the player, does the swinging). The row follows a smooth curve through its children, in their order: move,
    /// add or remove a child and the bars follow, in the editor too. Every: how far apart the bars are; at 0 each child is a bar itself, for gaps of your own.
    /// The bars are drawn here and never saved in the scene. They have no collider: only a toy with its hands near one takes hold.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class MonkeyBars : MonoBehaviour
    {
        private const int Round = 8, Steps = 12;
        private static readonly List<MonkeyBars> Live = new List<MonkeyBars>();
        /// <summary>Every row there is now.</summary>
        public static IReadOnlyList<MonkeyBars> All => Live;

        [SerializeField, Min(0f), Tooltip("From one bar to the next, world units. 0: each point is a bar.")] private float every = 1.5f;
        [SerializeField, Min(0.3f), Tooltip("How long a bar is, side to side.")] private float wide = 2f;
        [SerializeField, Min(0.01f), Tooltip("Half as thick as a bar.")] private float thick = 0.07f;
        [SerializeField, Tooltip("A pole along each side that the bars are fixed to.")] private bool poles = true;

        private Vector3[] _at = new Vector3[0], _ahead = new Vector3[0]; private Mesh _mesh; private Bounds _box; private int _mark;
        private readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>(); private readonly List<int> _tri = new List<int>();

        public int Count => _at.Length;
        public float Wide => wide;
        public float Thick => thick;
        public Bounds Box => _box;
        /// <summary>The middle of a bar.</summary>
        public Vector3 At(int bar) => _at[bar];
        /// <summary>The way the row goes there, flat.</summary>
        public Vector3 Ahead(int bar) => _ahead[bar];
        /// <summary>The way the bar lies.</summary>
        public Vector3 Across(int bar) => Vector3.Cross(Vector3.up, _ahead[bar]);

        /// <summary>For the maker of a scene.</summary>
        internal void Set(float apart, float across, float half, bool sidePoles) { every = apart; wide = across; thick = half; poles = sidePoles; Build(); }

        private void OnEnable() { if (!Live.Contains(this)) Live.Add(this); Build(); }
        private void OnDisable() { Live.Remove(this); if (_mesh != null) { if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh); _mesh = null; } }

#if UNITY_EDITOR
        private void Update() { if (!Application.isPlaying && Mark() != _mark) Build(); }
        private void OnValidate() { _mark = 0; }
#endif

        private int Mark()
        {
            unchecked { int m = 17 + (poles ? 1 : 0) + every.GetHashCode() * 31 + wide.GetHashCode() * 7 + thick.GetHashCode() * 3 + transform.localToWorldMatrix.GetHashCode(); foreach (Transform c in transform) m = m * 31 + c.localPosition.GetHashCode(); return m; }
        }

        /// <summary>Reads the children again, lays the bars and draws them.</summary>
        public void Build()
        {
            _mark = Mark(); int n = transform.childCount; if (n < 2) { _at = _ahead = new Vector3[0]; if (_mesh != null) _mesh.Clear(); return; }
            var bars = new List<Vector3>();
            if (every <= 0f) foreach (Transform c in transform) bars.Add(c.position);
            else
            {
                float left = 0f; Vector3 was = transform.GetChild(0).position; bars.Add(was);
                for (int i = 0; i < n - 1; i++) for (int k = 1; k <= Steps; k++)
                {
                    Vector3 p = GrindRail.Curve(Knot(i - 1, n), Knot(i, n), Knot(i + 1, n), Knot(i + 2, n), k / (float)Steps); float far = Vector3.Distance(was, p), done = 0f;
                    while (left + far - done >= every) { done += every - left; left = 0f; bars.Add(Vector3.Lerp(was, p, done / far)); }
                    left += far - done; was = p;
                }
            }
            _at = bars.ToArray(); _ahead = new Vector3[_at.Length]; _box = new Bounds(_at[0], Vector3.zero);
            for (int i = 0; i < _at.Length; i++)
            {
                Vector3 w = _at[Mathf.Min(i + 1, _at.Length - 1)] - _at[Mathf.Max(i - 1, 0)]; w.y = 0f; _ahead[i] = w.sqrMagnitude > 1e-8f ? w.normalized : i > 0 ? _ahead[i - 1] : transform.forward; _box.Encapsulate(_at[i]);
            }
            _box.Expand(wide); Draw();
        }

        private Vector3 Knot(int i, int n)
        {
            if (i < 0) return 2f * transform.GetChild(0).position - transform.GetChild(1).position;
            if (i >= n) return 2f * transform.GetChild(n - 1).position - transform.GetChild(n - 2).position;
            return transform.GetChild(i).position;
        }

        // ---------- what is seen ----------

        private void Draw()
        {
            if (!TryGetComponent(out MeshFilter shows)) return; if (_mesh == null) _mesh = new Mesh { name = "Bars", hideFlags = HideFlags.HideAndDontSave }; _mesh.Clear(); _v.Clear(); _n.Clear(); _tri.Clear();
            for (int i = 0; i < _at.Length; i++)
            {
                Vector3 half = Across(i) * (wide * 0.5f); Tube(_at[i] - half, _at[i] + half, thick);
                if (poles && i > 0) { Vector3 before = Across(i - 1) * (wide * 0.5f); Tube(_at[i - 1] - before, _at[i] - half, thick * 1.35f); Tube(_at[i - 1] + before, _at[i] + half, thick * 1.35f); }
            }
            _mesh.SetVertices(_v); _mesh.SetNormals(_n); _mesh.SetTriangles(_tri, 0); _mesh.RecalculateBounds(); shows.sharedMesh = _mesh;
        }

        private void Tube(Vector3 a, Vector3 b, float r)
        {
            Matrix4x4 own = transform.worldToLocalMatrix; Vector3 w = (b - a).normalized, side = Vector3.Cross(Mathf.Abs(w.y) > 0.9f ? Vector3.right : Vector3.up, w).normalized, up = Vector3.Cross(w, side); a -= w * (r * 0.5f); b += w * (r * 0.5f); int from = _v.Count;
            for (int end = 0; end < 2; end++) for (int k = 0; k < Round; k++) { float t = k * Mathf.PI * 2f / Round; Vector3 o = side * Mathf.Cos(t) + up * Mathf.Sin(t); _v.Add(own.MultiplyPoint3x4((end == 0 ? a : b) + o * r)); _n.Add(own.MultiplyVector(o).normalized); }
            for (int k = 0; k < Round; k++) { int p = from + k, q = from + (k + 1) % Round; _tri.Add(p); _tri.Add(q); _tri.Add(p + Round); _tri.Add(q); _tri.Add(q + Round); _tri.Add(p + Round); if (k > 1) { _tri.Add(from); _tri.Add(p); _tri.Add(p - 1); _tri.Add(from + Round); _tri.Add(p + Round - 1); _tri.Add(p + Round); } }
        }

        private void OnDrawGizmosSelected() { Gizmos.color = new Color(1f, 0.85f, 0.3f); foreach (Transform c in transform) Gizmos.DrawWireSphere(c.position, thick * 4f); }
    }
}
