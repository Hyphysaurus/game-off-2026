using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Paper made in code (D-0611): the little stack of loose sheets a paper plane lies on, and the crumpled ball a worn-out one ends as.
    /// Nothing solid: neither is ever in the way. The sheets' material: Resources/Glide > Sheet Look and Ball Look (none: not there).
    /// </summary>
    public static class PaperBits
    {
        private const float SheetThick = 0.09f, BallSeconds = 3.5f;
        private const int Sheets = 7;
        private static Mesh _ball;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _ball = null;

        /// <summary>Sheets under <paramref name="plane"/>, which is lifted onto them; they stay when it is taken.</summary>
        public static void Stack(Transform under, Transform plane, Material look)
        {
            if (look == null || plane == null) return;
            bool any = false; Bounds b = default;
            foreach (Renderer r in plane.GetComponentsInChildren<Renderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            if (!any) return;
            var dice = new System.Random(under.name.GetHashCode());
            float Any(float most) => (float)(dice.NextDouble() * 2.0 - 1.0) * most;
            float longest = Mathf.Max(b.size.x, b.size.z), thick = SheetThick * longest / 5.4f, turn = b.size.x > b.size.z ? 90f : 0f;
            var root = new GameObject("Paper stack").transform;
            root.SetParent(under, true);
            for (int i = 0; i < Sheets; i++)
            {
                var sheet = GameObject.CreatePrimitive(PrimitiveType.Cube); sheet.name = "Sheet";
                if (sheet.TryGetComponent(out Collider solid)) { solid.enabled = false; Object.Destroy(solid); }
                sheet.transform.SetParent(root, true);
                sheet.transform.SetPositionAndRotation(new Vector3(b.center.x + Any(longest * 0.03f), b.min.y + thick * (i + 0.5f), b.center.z + Any(longest * 0.03f)), Quaternion.Euler(0f, turn + Any(9f), 0f));
                sheet.transform.localScale = new Vector3(longest * 0.6f, thick * 0.8f, longest * 0.84f);
                sheet.GetComponent<MeshRenderer>().sharedMaterial = look;
            }
            plane.position += Vector3.up * (thick * Sheets);
        }

        /// <summary>A crumpled ball that drops away from <paramref name="at"/> and shrinks to nothing.</summary>
        public static void Crumple(Vector3 at, Vector3 velocity, float size, Material look)
        {
            if (look == null || size <= 0f) return;
            var go = new GameObject("Crumpled paper plane");
            go.transform.SetPositionAndRotation(at, Random.rotation); go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = _ball != null ? _ball : _ball = Ball();
            go.AddComponent<MeshRenderer>().sharedMaterial = look;
            go.AddComponent<CrumpledPaper>().Go(velocity, size, BallSeconds);
        }

        /// <summary>A ball of flat faces, each corner in or out a little.</summary>
        private static Mesh Ball()
        {
            const int around = 9, up = 6;
            var dice = new System.Random(7);
            var corner = new Vector3[around, up + 1];
            for (int y = 0; y <= up; y++) for (int x = 0; x < around; x++)
            {
                float a = x * Mathf.PI * 2f / around, h = Mathf.PI * y / up;
                float r = 0.5f * (y == 0 || y == up ? 0.85f : 0.72f + 0.42f * (float)dice.NextDouble());
                corner[x, y] = new Vector3(Mathf.Sin(h) * Mathf.Cos(a), Mathf.Cos(h), Mathf.Sin(h) * Mathf.Sin(a)) * r;
            }
            var points = new Vector3[around * up * 6]; var order = new int[points.Length]; int n = 0;
            for (int y = 0; y < up; y++) for (int x = 0; x < around; x++)
            {
                int next = (x + 1) % around;
                Vector3 a = corner[x, y], b = corner[next, y], c = corner[next, y + 1], d = corner[x, y + 1];
                foreach (Vector3 p in new[] { a, b, c, a, c, d }) { points[n] = p; order[n] = n; n++; }
            }
            var mesh = new Mesh { name = "Crumpled paper", hideFlags = HideFlags.DontSave, vertices = points, triangles = order };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>The ball's own fall: a hop, a bounce or two on what is under it, then smaller and gone.</summary>
    public sealed class CrumpledPaper : MonoBehaviour
    {
        private Vector3 _v, _spin; private float _size, _until;

        internal void Go(Vector3 velocity, float size, float seconds)
        {
            _size = size; _until = Time.time + seconds; _v = velocity * 0.5f + Vector3.up * (size * 5f); _spin = Random.insideUnitSphere * 540f;
        }

        private void Update()
        {
            float dt = Time.deltaTime, left = _until - Time.time;
            if (left <= 0f) { Destroy(gameObject); return; }
            _v += Vector3.down * (_size * 22f * dt);
            Vector3 step = _v * dt; float half = _size * 0.4f;
            if (_v.y < 0f && Physics.Raycast(transform.position, Vector3.down, out RaycastHit floor, half - step.y, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                step.y = 0f; transform.position = new Vector3(transform.position.x, floor.point.y + half, transform.position.z);
                _v = new Vector3(_v.x * 0.6f, -_v.y * 0.35f, _v.z * 0.6f); _spin *= 0.55f;
            }
            transform.position += step; transform.Rotate(_spin * dt, Space.World);
            transform.localScale = Vector3.one * (_size * Mathf.Clamp01(left / 0.5f));
        }
    }
}
