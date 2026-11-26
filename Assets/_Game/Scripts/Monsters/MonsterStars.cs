using UnityEngine;
using UnityEngine.Rendering;

namespace ShiftJam
{
    /// <summary>
    /// D-0246: the little stars that circle over a dizzy monster's head, as a cartoon's do. Three to five flat chubby stars,
    /// always turned to the camera, go round in a ring over its head, each bobbing, twinkling and turning a little as it
    /// goes. They wear an unlit material that glows under bloom (MonsterSettings > Juice > Star Material, else the calm
    /// eye glint's gold, Eye Calm), so they read in the dark. One flat star mesh is made in code the first time and shared
    /// by every monster. The monster's MonsterJuice makes them the first time it goes dizzy and shows or hides them;
    /// sizes are shares of the monster's height (MonsterSettings > Juice > Dizzy in the beam). Made at run time: nothing in
    /// a scene or a prefab, nothing allocated per frame.
    /// </summary>
    public sealed class MonsterStars : MonoBehaviour
    {
        private const int Most = 5;
        private const float Inner = 0.24f;                         // the star's inner points, its outer ones at 0.5: chubby
        private const float BobSpeed = 5f, BobShare = 0.1f;        // each star bobs up and down a little (a share of the ring)
        private const float TwinkleSpeed = 9f, TwinkleShare = 0.18f;   // and swells a little
        private const float TurnShare = 0.5f;                      // and turns on its face, half as fast as the ring

        private static Mesh _starMesh;

        private readonly Transform[] _stars = new Transform[Most];
        private readonly MeshRenderer[] _drawn = new MeshRenderer[Most];
        private DarkMonster _monster;
        private MonsterSettings _s;
        private Material _material;
        private int _shown = -1;
        private float _startedAt;

        /// <summary>True while the stars show.</summary>
        public bool Showing => gameObject.activeSelf;

        /// <summary>The stars over <paramref name="monster"/>, hidden until <see cref="Show"/>.</summary>
        public static MonsterStars Make(DarkMonster monster, MonsterSettings settings)
        {
            var go = new GameObject("DizzyStars (D-0246)");
            go.transform.SetParent(monster.transform, false);
            var ring = go.AddComponent<MonsterStars>();
            ring._monster = monster;
            ring._s = settings;
            Mesh mesh = StarMesh();
            for (int i = 0; i < Most; i++)
            {
                var star = new GameObject("Star " + (i + 1));
                star.transform.SetParent(go.transform, false);
                star.AddComponent<MeshFilter>().sharedMesh = mesh;
                var drawn = star.AddComponent<MeshRenderer>();
                drawn.shadowCastingMode = ShadowCastingMode.Off;
                drawn.receiveShadows = false;
                drawn.lightProbeUsage = LightProbeUsage.Off;
                drawn.reflectionProbeUsage = ReflectionProbeUsage.Off;
                ring._stars[i] = star.transform;
                ring._drawn[i] = drawn;
            }
            go.SetActive(false);
            return ring;
        }

        /// <summary>Shows them (from the start of their turn) or hides them. They stay hidden when there is no material to
        /// draw them with (no Star Material and no Eye Calm).</summary>
        public void Show(bool on)
        {
            if (!on)
            {
                if (gameObject.activeSelf) gameObject.SetActive(false);
                return;
            }
            Material look = _s.juice.starMaterial != null ? _s.juice.starMaterial : _s.eyeCalm;
            if (look == null) return;
            if (look != _material)
            {
                _material = look;
                for (int i = 0; i < Most; i++) _drawn[i].sharedMaterial = look;
            }
            _startedAt = Time.time;
            _shown = -1;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            Place();
        }

        private void LateUpdate() => Place();

        /// <summary>Each star round the ring over the head, turned to the camera.</summary>
        private void Place()
        {
            if (_monster == null || _s == null) return;
            MonsterSettings.Juice j = _s.juice;
            int count = Mathf.Clamp(j.stars, 3, Most);
            if (count != _shown)
            {
                for (int i = 0; i < Most; i++)
                {
                    bool show = i < count;
                    if (_stars[i].gameObject.activeSelf != show) _stars[i].gameObject.SetActive(show);
                }
                _shown = count;
            }
            float tall = Mathf.Max(0.05f, _monster.BodyTall);
            Vector3 middle = _monster.BodyMiddle;
            Vector3 centre = new Vector3(middle.x, middle.y + tall * (0.5f + j.starGap), middle.z);
            float ring = j.starRing * tall, size = j.starSize * tall;
            float age = Time.time - _startedAt;
            float turn = age * j.starSpin * 2f * Mathf.PI;
            Camera cam = Camera.main;
            Quaternion face = cam != null ? Quaternion.LookRotation(cam.transform.forward, cam.transform.up) : transform.rotation;
            float parent = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.y));   // the monster is drawn bigger than its pack size
            for (int i = 0; i < count; i++)
            {
                float a = turn + i * 2f * Mathf.PI / count;
                float bob = Mathf.Sin(age * BobSpeed + i * 1.7f) * BobShare * ring;
                Vector3 at = centre + new Vector3(Mathf.Cos(a) * ring, bob, Mathf.Sin(a) * ring);
                float k = size * (1f + TwinkleShare * Mathf.Sin(age * TwinkleSpeed + i * 2.3f)) / parent;
                _stars[i].SetPositionAndRotation(at, face * Quaternion.AngleAxis(a * Mathf.Rad2Deg * TurnShare, Vector3.forward));
                _stars[i].localScale = new Vector3(k, k, k);
            }
        }

        /// <summary>One flat five-point star a unit across in its own XY plane (drawn from both sides), made once.</summary>
        private static Mesh StarMesh()
        {
            if (_starMesh != null) return _starMesh;
            const int points = 5, rim = points * 2;
            var corners = new Vector3[rim + 1];
            corners[0] = Vector3.zero;
            for (int i = 0; i < rim; i++)
            {
                float a = 0.5f * Mathf.PI + i * Mathf.PI / points;   // the first point straight up, then round
                float r = i % 2 == 0 ? 0.5f : Inner;
                corners[i + 1] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            }
            var triangles = new int[rim * 6];
            for (int i = 0, k = 0; i < rim; i++)
            {
                int a = i + 1, b = (i + 1) % rim + 1;
                triangles[k++] = 0; triangles[k++] = a; triangles[k++] = b;   // one face
                triangles[k++] = 0; triangles[k++] = b; triangles[k++] = a;   // and the other: no culling worries
            }
            // Normals and UVs too, so no pass of the material (its depth-normals for the ambient occlusion) finds them missing.
            var normals = new Vector3[rim + 1];
            var uvs = new Vector2[rim + 1];
            for (int i = 0; i <= rim; i++)
            {
                normals[i] = Vector3.back;   // toward the camera: the star is turned to face it
                uvs[i] = new Vector2(corners[i].x + 0.5f, corners[i].y + 0.5f);
            }
            _starMesh = new Mesh { name = "MonsterStar (D-0246)", hideFlags = HideFlags.DontSave };
            _starMesh.vertices = corners;
            _starMesh.normals = normals;
            _starMesh.uv = uvs;
            _starMesh.triangles = triangles;
            _starMesh.RecalculateBounds();
            return _starMesh;
        }
    }
}
