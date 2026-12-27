using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A rail to grind on (RailGrinder, on the player, rides it). Its way is a smooth curve through its children, in their order: move, add or remove
    /// a child and the rail follows, in the editor too. Closed: the last one joins the first. The bar is drawn along it and is never saved in the
    /// scene. It has no collider: only somebody coming down on it from above is held.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class GrindRail : MonoBehaviour
    {
        private const float Every = 0.4f; private const int Sides = 8;
        private static readonly List<GrindRail> Live = new List<GrindRail>();
        /// <summary>Every rail there is now.</summary>
        public static IReadOnlyList<GrindRail> All => Live;

        [SerializeField, Tooltip("The last point joins the first.")] private bool closed;
        [SerializeField, Min(0.02f), Tooltip("Half as thick as the bar, world units.")] private float thick = 0.12f;
        [SerializeField, Tooltip("It only goes from the first point to the last.")] private bool oneWay;

        private Vector3[] _at = new Vector3[0]; private float[] _far = new float[0]; private Mesh _mesh; private Bounds _box; private int _mark;

        public bool Closed => closed;
        public bool OneWay => oneWay;
        public float Thick => thick;
        public float Length => _far.Length > 0 ? _far[_far.Length - 1] : 0f;
        public Bounds Box => _box;

        /// <summary>For the maker of a scene.</summary>
        internal void Set(bool loops, bool one, float half) { closed = loops; oneWay = one; thick = half; Build(); }

        private void OnEnable() { if (!Live.Contains(this)) Live.Add(this); Build(); }
        private void OnDisable() { Live.Remove(this); if (_mesh != null) { if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh); _mesh = null; } }

#if UNITY_EDITOR
        private void Update() { if (!Application.isPlaying && Mark() != _mark) Build(); }
        private void OnValidate() { _mark = 0; }
#endif

        private int Mark()
        {
            unchecked { int m = 17 + (closed ? 1 : 0) + thick.GetHashCode() * 31 + transform.localToWorldMatrix.GetHashCode(); foreach (Transform c in transform) m = m * 31 + c.localPosition.GetHashCode(); return m; }
        }

        // ---------- the way ----------

        /// <summary>Reads the children again and draws the bar.</summary>
        public void Build()
        {
            _mark = Mark(); int n = transform.childCount; if (n < 2) { _at = new Vector3[0]; _far = new float[0]; return; }
            var way = new List<Vector3>(); int spans = closed ? n : n - 1;
            for (int i = 0; i < spans; i++)
            {
                Vector3 a = Knot(i - 1, n), b = Knot(i, n), c = Knot(i + 1, n), d = Knot(i + 2, n); int steps = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(b, c) / Every));
                for (int k = 0; k < steps; k++) way.Add(Curve(a, b, c, d, k / (float)steps));
            }
            way.Add(Knot(spans, n)); _at = way.ToArray(); _far = new float[_at.Length]; _box = new Bounds(_at[0], Vector3.zero);
            for (int i = 1; i < _at.Length; i++) { _far[i] = _far[i - 1] + Vector3.Distance(_at[i - 1], _at[i]); _box.Encapsulate(_at[i]); }
            Draw();
        }

        private Vector3 Knot(int i, int n)
        {
            if (closed) return transform.GetChild((i % n + n) % n).position;
            if (i < 0) return 2f * transform.GetChild(0).position - transform.GetChild(1).position;
            if (i >= n) return 2f * transform.GetChild(n - 1).position - transform.GetChild(n - 2).position;
            return transform.GetChild(i).position;
        }

        internal static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) => 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));

        /// <summary>The place so far along it, and the way it goes there. On a closed one any distance is somewhere.</summary>
        public Vector3 Point(float along, out Vector3 ahead)
        {
            ahead = Vector3.forward; if (_at.Length < 2) return transform.position;
            along = closed ? Mathf.Repeat(along, Length) : Mathf.Clamp(along, 0f, Length); int lo = 0, hi = _far.Length - 1;
            while (hi - lo > 1) { int mid = (lo + hi) / 2; if (_far[mid] <= along) lo = mid; else hi = mid; }
            float t = Mathf.InverseLerp(_far[lo], _far[hi], along); ahead = Vector3.Slerp(Way(lo), Way(hi), t).normalized; return Vector3.Lerp(_at[lo], _at[hi], t);
        }

        private Vector3 Way(int i)
        {
            int last = _at.Length - 1; Vector3 a = i > 0 ? _at[i - 1] : closed ? _at[last - 1] : _at[0], b = i < last ? _at[i + 1] : closed ? _at[1] : _at[last]; Vector3 w = b - a; return w.sqrMagnitude > 1e-10f ? w.normalized : Vector3.forward;
        }

        /// <summary>The nearest place on it to <paramref name="to"/>: how far along, and where.</summary>
        public float Nearest(Vector3 to, out Vector3 at)
        {
            float best = float.MaxValue, along = 0f; at = transform.position;
            for (int i = 1; i < _at.Length; i++)
            {
                Vector3 a = _at[i - 1], w = _at[i] - a; float t = Mathf.Clamp01(Vector3.Dot(to - a, w) / Mathf.Max(1e-8f, w.sqrMagnitude)); Vector3 p = a + w * t; float d = (to - p).sqrMagnitude;
                if (d < best) { best = d; at = p; along = Mathf.Lerp(_far[i - 1], _far[i], t); }
            }
            return along;
        }

        // ---------- the bar ----------

        private void Draw()
        {
            if (!TryGetComponent(out MeshFilter shows)) return; if (_mesh == null) _mesh = new Mesh { name = "Rail", hideFlags = HideFlags.HideAndDontSave }; _mesh.Clear();
            int rings = _at.Length; var v = new Vector3[rings * Sides + 2]; var normals = new Vector3[v.Length]; var tri = new List<int>(rings * Sides * 6); Matrix4x4 own = transform.worldToLocalMatrix;
            for (int i = 0; i < rings; i++)
            {
                Vector3 w = Way(i), side = Vector3.Cross(Vector3.up, w); side = side.sqrMagnitude > 1e-6f ? side.normalized : Vector3.right; Vector3 up = Vector3.Cross(w, side);
                for (int k = 0; k < Sides; k++) { float a = k * Mathf.PI * 2f / Sides; Vector3 o = side * Mathf.Cos(a) + up * Mathf.Sin(a); v[i * Sides + k] = own.MultiplyPoint3x4(_at[i] + o * thick); normals[i * Sides + k] = own.MultiplyVector(o).normalized; }
                if (i == rings - 1) break;
                for (int k = 0; k < Sides; k++) { int p = i * Sides + k, q = i * Sides + (k + 1) % Sides; tri.Add(p); tri.Add(q); tri.Add(p + Sides); tri.Add(q); tri.Add(q + Sides); tri.Add(p + Sides); }
            }
            int head = rings * Sides, end = head + 1; v[head] = own.MultiplyPoint3x4(_at[0]); v[end] = own.MultiplyPoint3x4(_at[rings - 1]); normals[head] = own.MultiplyVector(-Way(0)).normalized; normals[end] = own.MultiplyVector(Way(rings - 1)).normalized;
            if (!closed) for (int k = 0; k < Sides; k++) { int q = (k + 1) % Sides, from = (rings - 1) * Sides; tri.Add(head); tri.Add(q); tri.Add(k); tri.Add(end); tri.Add(from + k); tri.Add(from + q); }
            _mesh.vertices = v; _mesh.normals = normals; _mesh.SetTriangles(tri, 0); _mesh.RecalculateBounds(); shows.sharedMesh = _mesh;
        }

        private void OnDrawGizmosSelected() { Gizmos.color = new Color(1f, 0.85f, 0.3f); foreach (Transform c in transform) Gizmos.DrawWireSphere(c.position, thick * 2.5f); }
    }
}
