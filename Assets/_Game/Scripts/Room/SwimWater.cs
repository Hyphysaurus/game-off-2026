using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0587: water deep enough to swim in (the lake, the stream). Its shore is the mesh it is drawn with, its surface the height it lies at. It gives
    /// every player a <see cref="Swimmer"/>, so nothing on the player's prefab changes. The mesh has to be readable.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    public sealed class SwimWater : MonoBehaviour
    {
        private static readonly List<SwimWater> All = new List<SwimWater>();
        private static float _looks;
        private Vector2[] _corner = new Vector2[0]; private Rect _box;

        /// <summary>The height of the water's face, in the world.</summary>
        public float Surface { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Forget() { All.Clear(); _looks = 0f; }

        private void OnEnable() { Read(); if (!All.Contains(this)) All.Add(this); }
        private void OnDisable() => All.Remove(this);

        private void Read()
        {
            Mesh m = GetComponent<MeshFilter>().sharedMesh; if (m == null || !m.isReadable) { _corner = new Vector2[0]; return; }
            Vector3[] v = m.vertices; int[] t = m.triangles; _corner = new Vector2[t.Length]; float top = float.NegativeInfinity;
            for (int i = 0; i < t.Length; i++) { Vector3 p = transform.TransformPoint(v[t[i]]); _corner[i] = new Vector2(p.x, p.z); top = Mathf.Max(top, p.y); }
            Surface = top; if (_corner.Length == 0) return;
            Vector2 a = _corner[0], b = _corner[0]; foreach (Vector2 p in _corner) { a = Vector2.Min(a, p); b = Vector2.Max(b, p); }
            _box = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        /// <summary>Whether that place, seen from above, lies on this water.</summary>
        public bool Holds(Vector3 at)
        {
            var p = new Vector2(at.x, at.z); if (!_box.Contains(p)) return false;
            for (int i = 0; i + 2 < _corner.Length; i += 3)
            {
                Vector2 a = _corner[i], b = _corner[i + 1], c = _corner[i + 2];
                float u = Side(p, a, b), v = Side(p, b, c), w = Side(p, c, a);
                if (!((u < 0f || v < 0f || w < 0f) && (u > 0f || v > 0f || w > 0f))) return true;
            }
            return false;
        }

        private static float Side(Vector2 p, Vector2 a, Vector2 b) => (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);

        /// <summary>The water at that place; null over land. With several (the stream runs into the lake) the higher one.</summary>
        public static SwimWater At(Vector3 at)
        {
            SwimWater best = null;
            foreach (SwimWater w in All) if (w != null && (best == null || w.Surface > best.Surface) && Mathf.Abs(at.y - w.Surface) < 60f && w.Holds(at)) best = w;
            return best;
        }

        /// <summary>How deep it is there, down to whatever stands on its floor (0 = no water, or land).</summary>
        public static float Depth(Vector3 at)
        {
            SwimWater w = At(at); if (w == null) return 0f;
            int n = Physics.RaycastNonAlloc(new Vector3(at.x, w.Surface + 0.6f, at.z), Vector3.down, Down, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore); float top = w.Surface - 40f;
            for (int i = 0; i < n; i++) if (!(Down[i].collider is CharacterController)) top = Mathf.Max(top, Down[i].point.y);   // whoever swims there is no floor
            return Mathf.Max(0f, w.Surface - top);
        }
        private static readonly RaycastHit[] Down = new RaycastHit[8];

        private void Update()
        {
            if (Time.unscaledTime < _looks || All.Count == 0 || All[0] != this) return;
            _looks = Time.unscaledTime + 1f;
            foreach (PlayerMotor m in FindObjectsByType<PlayerMotor>(FindObjectsSortMode.None)) if (!m.TryGetComponent(out Swimmer _)) m.gameObject.AddComponent<Swimmer>();
        }
    }
}
