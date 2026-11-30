using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>Builds a small, non-solid pennant on the Greybox blanket fort. The roof itself is not dressed.</summary>
    [DisallowMultipleComponent]
    public sealed class FortPennant : MonoBehaviour
    {
        private const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        private const string RoomRoot = "Room";
        private const string FortPath = "Course/Downstairs/BlanketFort";
        private const string CrownName = "Blanket crown";
        private const string Place = "Downstairs";
        private const string LitShaderName = "Universal Render Pipeline/Lit";
        private const string PennantName = "Blanket fort pennant";
        private const float CrownProbeHeight = 18f;
        private const float FrontMountZ = -25f;
        private const float MastInset = 1.2f;
        private const float MastHeight = 10.8f;
        private const float MastRadius = 0.22f;
        private const float ClothHeight = 5.5f;
        private const float ClothWidth = 11f;
        private const float ClothTop = 10.3f;
        private const float TipHeight = 0.62f;
        private const float RestRipple = 0.33f;
        private const int FlagColumns = 5;
        private const int FlagRows = 5;

        private static readonly Color ClothColor = new(0.88f, 0.31f, 0.15f);
        private static readonly Color MastColor = new(0.38f, 0.24f, 0.13f);
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Cull = Shader.PropertyToID("_Cull");
        private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");

        private Mesh _clothMesh;
        private Mesh _mastMesh;
        private Material _clothMaterial;
        private Material _mastMaterial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetBinding() => SceneManager.sceneLoaded -= OnSceneLoaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            for (int i = 0; i < SceneManager.sceneCount; i++) BindScene(SceneManager.GetSceneAt(i));
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => BindScene(scene);

        private static void BindScene(Scene scene)
        {
            if (!scene.isLoaded || scene.path != ScenePath) return;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name != RoomRoot) continue;
                Transform fort = root.transform.Find(FortPath);
                if (fort == null || fort.Find(PennantName) != null) continue;
                Transform crown = fort.Find(CrownName);
                if (crown == null || !crown.TryGetComponent(out MeshCollider roof) || roof.isTrigger) continue;
                Shader shader = Shader.Find(LitShaderName);
                if (shader == null) continue;

                var pennant = new GameObject(PennantName);
                pennant.SetActive(false);
                pennant.transform.SetParent(fort, false);
                pennant.transform.localPosition = FindMount(fort, crown, roof);
                pennant.AddComponent<FortPennant>().Build(shader);
                pennant.SetActive(true);
            }
        }

        private static Vector3 FindMount(Transform fort, Transform crown, MeshCollider roof)
        {
            // Crown pivot is (0, 56, 0); the roof footprint is approximately x +/-34, z +/-38.
            // Stay inside the front half, and read the existing crown surface so the stick meets the blanket.
            Vector3 mount = fort.InverseTransformPoint(crown.position);
            mount.z += FrontMountZ;
            Vector3 above = mount + Vector3.up * CrownProbeHeight;
            Vector3 below = mount - Vector3.up * CrownProbeHeight;
            Vector3 from = fort.TransformPoint(above);
            Vector3 down = fort.TransformPoint(below) - from;
            if (roof.Raycast(new Ray(from, down.normalized), out RaycastHit hit, down.magnitude))
                return fort.InverseTransformPoint(hit.point);
            return mount;   // Authored y=56 if the collider is inactive or not queryable during scene startup.
        }

        private void Build(Shader shader)
        {
            _mastMesh = MakeMast();
            _mastMaterial = MakeMaterial(shader, "Pennant stick", MastColor, false);
            MakeVisual("Stick", _mastMesh, _mastMaterial);

            _clothMesh = MakeCloth();
            _clothMaterial = MakeMaterial(shader, "Pennant fabric", ClothColor, true);
            GameObject cloth = MakeVisual("Hand-cut pennant", _clothMesh, _clothMaterial);
            cloth.transform.localPosition = Vector3.right * MastRadius;
            // Configure while inactive: the existing dresser owns enable switches, wind, culling and Magica cleanup.
            cloth.AddComponent<ClothDresser>().Setup(ClothSettings.ClothKind.Flag, Place);
        }

        private GameObject MakeVisual(string visualName, Mesh mesh, Material material)
        {
            var visual = new GameObject(visualName, typeof(MeshFilter), typeof(MeshRenderer));
            visual.transform.SetParent(transform, false);
            visual.GetComponent<MeshFilter>().sharedMesh = mesh;
            visual.GetComponent<MeshRenderer>().sharedMaterial = material;
            return visual;
        }

        private static Material MakeMaterial(Shader shader, string materialName, Color color, bool twoSided)
        {
            var material = new Material(shader) { name = materialName };
            material.SetColor(BaseColor, color);
            material.SetFloat(Smoothness, 0f);
            if (twoSided)
            {
                material.SetFloat(Cull, (float)CullMode.Off);
                material.doubleSidedGI = true;
            }
            return material;
        }

        private static Mesh MakeCloth()
        {
            // Flag/Pole holds by radius sqrt(x*x + z*z), not height. One joined piece, with the first column at
            // x=z=0 and the next at x=2.2, so the authored 0.6 radius pins exactly the five sewn-edge vertices.
            int tip = FlagColumns * FlagRows;
            var vertices = new Vector3[tip + 1];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[((FlagColumns - 1) * 2 + 1) * (FlagRows - 1) * 3];
            float baseY = ClothTop - ClothHeight;
            for (int row = 0; row < FlagRows; row++)
            {
                float v = (float)row / (FlagRows - 1);
                for (int column = 0; column < FlagColumns; column++)
                {
                    float u = (float)column / FlagColumns;
                    int at = row * FlagColumns + column;
                    float y = Mathf.Lerp(v, TipHeight, u) * ClothHeight + baseY;
                    float z = Mathf.Sin(u * Mathf.PI) * RestRipple;
                    vertices[at] = new Vector3(u * ClothWidth, y, z);
                    uv[at] = new Vector2(u, (y - baseY) / ClothHeight);
                }
            }
            vertices[tip] = new Vector3(ClothWidth, baseY + TipHeight * ClothHeight, 0f);
            uv[tip] = new Vector2(1f, TipHeight);

            int index = 0;
            for (int row = 0; row < FlagRows - 1; row++)
            {
                for (int column = 0; column < FlagColumns - 1; column++)
                {
                    int lower = row * FlagColumns + column;
                    int upper = lower + FlagColumns;
                    triangles[index++] = lower;
                    triangles[index++] = lower + 1;
                    triangles[index++] = upper;
                    triangles[index++] = lower + 1;
                    triangles[index++] = upper + 1;
                    triangles[index++] = upper;
                }
                int edge = (row + 1) * FlagColumns - 1;
                triangles[index++] = edge;
                triangles[index++] = tip;
                triangles[index++] = edge + FlagColumns;
            }
            var mesh = new Mesh { name = "Readable sewn pennant", vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh MakeMast()
        {
            // A simple wooden stick, not a primitive GameObject (which would create a collider).
            float r = MastRadius;
            float bottom = -MastInset;
            float top = MastHeight;
            var mesh = new Mesh
            {
                name = "Pennant stick",
                vertices = new[]
                {
                    new Vector3(-r, bottom, -r), new Vector3(r, bottom, -r), new Vector3(r, bottom, r), new Vector3(-r, bottom, r),
                    new Vector3(-r, top, -r), new Vector3(r, top, -r), new Vector3(r, top, r), new Vector3(-r, top, r),
                },
                triangles = new[]
                {
                    0, 1, 2, 0, 2, 3, 4, 7, 6, 4, 6, 5,
                    0, 4, 5, 0, 5, 1, 1, 5, 6, 1, 6, 2,
                    2, 6, 7, 2, 7, 3, 3, 7, 4, 3, 4, 0,
                },
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            // The child dresser tears down the simulation and its wind on destruction; release only our source assets.
            Destroy(_clothMesh);
            Destroy(_mastMesh);
            Destroy(_clothMaterial);
            Destroy(_mastMaterial);
        }
    }
}
