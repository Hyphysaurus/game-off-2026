using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A lattice to climb on, up a wall and on under a roof without letting go (TrellisClimber, on the player, does the climbing). It is bent along a smooth
    /// curve through its children, in their order: move, add or remove a child and it follows, in the editor too. Whoever climbs it faces along this object's
    /// forward at its foot; to go on under a roof the curve bends back over his head. Drawn and made solid here, never saved in the scene.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public sealed class Trellis : MonoBehaviour
    {
        private const int Round = 6;
        private static readonly List<Trellis> Live = new List<Trellis>();
        /// <summary>Every one there is now.</summary>
        public static IReadOnlyList<Trellis> All => Live;

        [SerializeField, Min(1f), Tooltip("Side to side, world units.")] private float wide = 7f;
        [SerializeField, Min(0.2f), Tooltip("From lath to lath.")] private float cell = 0.6f;
        [SerializeField, Min(0.01f), Tooltip("Half as thick as a lath.")] private float thick = 0.06f;
        [SerializeField, Tooltip("Where there is no lattice: x along it from the foot, y to the right of its middle.")] private TrellisShape.Hole[] holes = new TrellisShape.Hole[0];

        private TrellisShape _shape; private Mesh _drawn, _solid; private Bounds _box; private int _mark; private readonly List<Vector3> _v = new List<Vector3>(), _n = new List<Vector3>(); private readonly List<int> _tri = new List<int>();

        /// <summary>Null with fewer than two children.</summary>
        public TrellisShape Shape => _shape;
        public Bounds Box => _box;
        public float Thick => thick;

        /// <summary>For the maker of a scene.</summary>
        internal void Set(float across, float each, float half, params TrellisShape.Hole[] gaps) { wide = across; cell = each; thick = half; holes = gaps; Build(); }

        private void OnEnable() { if (!Live.Contains(this)) Live.Add(this); Build(); }
        private void OnDisable() { Live.Remove(this); if (TryGetComponent(out MeshCollider hit)) hit.sharedMesh = null; Drop(ref _drawn); Drop(ref _solid); }
        private static void Drop(ref Mesh m) { if (m == null) return; if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); m = null; }

#if UNITY_EDITOR
        private void Update() { if (!Application.isPlaying && Mark() != _mark) Build(); }
        private void OnValidate() { _mark = 0; }
#endif

        private int Mark()
        {
            unchecked { int m = 17 + wide.GetHashCode() * 31 + cell.GetHashCode() * 7 + thick.GetHashCode() * 3 + transform.localToWorldMatrix.GetHashCode(); foreach (TrellisShape.Hole h in holes) m = m * 31 + h.at.GetHashCode() * 5 + h.size.GetHashCode(); foreach (Transform c in transform) m = m * 31 + c.localPosition.GetHashCode(); return m; }
        }

        /// <summary>Reads the children again, bends the lattice and draws it.</summary>
        public void Build()
        {
            _mark = Mark(); if (transform.childCount < 2) { _shape = null; return; }
            var way = new List<Vector3>(); foreach (Transform c in transform) way.Add(c.position); _shape = new TrellisShape(way, transform.right, wide, cell, holes);
            _box = new Bounds(_shape.At(0f, 0f), Vector3.zero); for (int i = 0; i <= _shape.Along; i++) for (int side = -1; side <= 1; side += 2) _box.Encapsulate(_shape.At(i * _shape.CellAlong, side * wide * 0.5f));
            Draw(); Solid();
        }

        // ---------- what is seen ----------

        private void Draw()
        {
            if (!TryGetComponent(out MeshFilter shows)) return; Clear(ref _drawn, "Trellis"); TrellisShape s = _shape;
            for (int i = 0; i <= s.Along; i++) for (int j = 0; j <= s.Aside; j++)
            {
                if (s.Cell(i, j) || s.Cell(i - 1, j)) { bool rim = i == 0 || i == s.Along; Tube(s.CrossingAt(i, j), s.CrossingAt(i, j + 1), rim ? thick * 1.6f : thick); }
                if (s.Cell(i, j) || s.Cell(i, j - 1)) { bool rim = j == 0 || j == s.Aside; Tube(s.CrossingAt(i, j), s.CrossingAt(i + 1, j), rim ? thick * 1.6f : thick); }
            }
            Fill(_drawn, normals: true); shows.sharedMesh = _drawn;
        }

        private void Clear(ref Mesh m, string called) { if (m == null) m = new Mesh { name = called, hideFlags = HideFlags.HideAndDontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.Clear(); _v.Clear(); _n.Clear(); _tri.Clear(); }
        private void Fill(Mesh m, bool normals) { m.SetVertices(_v); if (normals) m.SetNormals(_n); m.SetTriangles(_tri, 0); m.RecalculateBounds(); }

        private void Tube(Vector3 a, Vector3 b, float r)
        {
            Matrix4x4 own = transform.worldToLocalMatrix; Vector3 w = (b - a).normalized, side = Vector3.Cross(Mathf.Abs(w.y) > 0.9f ? Vector3.right : Vector3.up, w).normalized, up = Vector3.Cross(w, side); a -= w * (r * 0.5f); b += w * (r * 0.5f); int from = _v.Count;
            for (int end = 0; end < 2; end++) for (int k = 0; k < Round; k++) { float t = k * Mathf.PI * 2f / Round; Vector3 o = side * Mathf.Cos(t) + up * Mathf.Sin(t); _v.Add(own.MultiplyPoint3x4((end == 0 ? a : b) + o * r)); _n.Add(own.MultiplyVector(o).normalized); }
            for (int k = 0; k < Round; k++) { int p = from + k, q = from + (k + 1) % Round; _tri.Add(p); _tri.Add(q); _tri.Add(p + Round); _tri.Add(q); _tri.Add(q + Round); _tri.Add(p + Round); if (k > 1) { _tri.Add(from); _tri.Add(p); _tri.Add(p - 1); _tri.Add(from + Round); _tri.Add(p + Round - 1); _tri.Add(p + Round); } }
        }

        // ---------- what is bumped into ----------

        /// <summary>A thin sheet with the holes left open, so that nobody runs through the lattice but a hole can be jumped through.</summary>
        private void Solid()
        {
            if (!TryGetComponent(out MeshCollider hit)) return; Clear(ref _solid, "Trellis solid"); TrellisShape s = _shape; Matrix4x4 own = transform.worldToLocalMatrix;
            Vector3 P(int i, int j, float side) => own.MultiplyPoint3x4(s.CrossingAt(i, j) + s.Out(i * s.CellAlong) * (side * thick));
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int f = _v.Count; _v.Add(a); _v.Add(b); _v.Add(c); _v.Add(d); _tri.Add(f); _tri.Add(f + 1); _tri.Add(f + 2); _tri.Add(f); _tri.Add(f + 2); _tri.Add(f + 3); }
            for (int i = 0; i < s.Along; i++) for (int j = 0; j < s.Aside; j++)
            {
                if (!s.Cell(i, j)) continue;
                Quad(P(i, j, 1f), P(i + 1, j, 1f), P(i + 1, j + 1, 1f), P(i, j + 1, 1f)); Quad(P(i, j, -1f), P(i, j + 1, -1f), P(i + 1, j + 1, -1f), P(i + 1, j, -1f));   // the climbed face, the back
                if (!s.Cell(i - 1, j)) Quad(P(i, j, -1f), P(i, j, 1f), P(i, j + 1, 1f), P(i, j + 1, -1f));
                if (!s.Cell(i + 1, j)) Quad(P(i + 1, j, 1f), P(i + 1, j, -1f), P(i + 1, j + 1, -1f), P(i + 1, j + 1, 1f));
                if (!s.Cell(i, j - 1)) Quad(P(i, j, 1f), P(i, j, -1f), P(i + 1, j, -1f), P(i + 1, j, 1f));
                if (!s.Cell(i, j + 1)) Quad(P(i, j + 1, -1f), P(i, j + 1, 1f), P(i + 1, j + 1, 1f), P(i + 1, j + 1, -1f));
            }
            Fill(_solid, normals: false); hit.sharedMesh = null; hit.convex = false; if (_tri.Count > 0) hit.sharedMesh = _solid;
        }

        private void OnDrawGizmosSelected() { Gizmos.color = new Color(1f, 0.85f, 0.3f); foreach (Transform c in transform) Gizmos.DrawWireSphere(c.position, thick * 4f); }
    }
}
