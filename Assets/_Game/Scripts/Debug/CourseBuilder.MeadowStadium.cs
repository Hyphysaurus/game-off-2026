#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>D-0642, the battle stadium in the garden. It is the online arena itself: its bowl, field, pieces, pickups and practice soldiers are taken from the
    /// Stadium scene as they stand there (that scene is only read) into one prefab, with two gates cut through the bowl's foot; the house's scene holds that one
    /// prefab. Left out: the arena's spawn points and its bots' floor, which belong to team matches. Those stay in the Stadium scene. Changed something there?
    /// Run this again. The cut bowl's meshes come from a bought pack, so they are kept out of git (_Imports/Generated).</summary>
    public static partial class CourseBuilder
    {
        internal const string MeadowStadiumRoot = "Battle Stadium in the Meadow";
        private const string MeadowStadiumPrefab = "Assets/_Game/Prefabs/Pieces/Stadium/MeadowStadium.prefab", MeadowStadiumMeshes = "Assets/_Imports/Generated/Stadium", ArenaPack = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/";

        [MenuItem("Shift Jam/House/Battle Stadium in the Meadow: Land (D-0642)")] public static void LandMeadowStadiumMenu() => Debug.Log(LandMeadowStadium());

        public static string LandMeadowStadium()
        {
            var l = new MiniGameLanding("MeadowStadium"); if (!l.Open(MeadowStadiumRoot)) return l.Log.ToString();
            var s = AssetDatabase.LoadAssetAtPath<MeadowStadiumLayout>(MeadowStadiumLayout.Path); if (s == null) { s = ScriptableObject.CreateInstance<MeadowStadiumLayout>(); AssetDatabase.CreateAsset(s, MeadowStadiumLayout.Path); }
            Log.Clear(); DownMats.Load(); GameObject made = ArenaPrefab(l, s); if (l.Ok) StandInMeadow(l, s, made);
            foreach (string line in Log.ToString().Split('\n').Where(x => x.Contains("MISSING"))) l.Fail(line.Trim());
            if (l.Ok) { EditorSceneManager.MarkSceneDirty(l.Scene); EditorSceneManager.SaveScene(l.Scene); AssetDatabase.SaveAssets(); }
            return l.Log + (l.Ok ? "[MeadowStadium] LANDED and saved." : "[MeadowStadium] FAILED, the scene was not saved.");
        }

        /// <summary>The arena as one prefab, its middle at the prefab's own. The Stadium scene is opened beside the house's and closed again unsaved.</summary>
        private static GameObject ArenaPrefab(MiniGameLanding l, MeadowStadiumLayout s)
        {
            Scene arena = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Stadium.unity", OpenSceneMode.Additive);
            try
            {
                Transform root = arena.GetRootGameObjects().Select(g => g.transform).FirstOrDefault(t => t.name == "Stadium"); if (root == null) { l.Fail("the Stadium scene has no Stadium"); return null; }
                foreach (string part in new[] { "Backdrop", "Field", "Play", "Pickups", "Practice" }) if (root.Find(part) == null) { l.Fail("the arena has no " + part); return null; }
                foreach (string part in new[] { "Spawns", "BotGround" }) if (root.Find(part) != null) Object.DestroyImmediate(root.Find(part).gameObject);
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);   // batched, every mesh would be written into the house's scene once more
                Transform edge = root.Find("Field/Boundary"); foreach (Transform wall in edge.Cast<Transform>().Where(w => Mathf.Abs(w.localPosition.x) < 0.5f).ToList()) Object.DestroyImmediate(wall.gameObject); l.Check(edge.childCount == 30, $"the field's edge is open at the two gates: {edge.childCount} of 32 sides left");

                Directory.CreateDirectory(MeadowStadiumMeshes); Transform back = root.Find("Backdrop"); int cut = 0;
                foreach (MeshFilter f in back.GetComponentsInChildren<MeshFilter>())
                {
                    if (!f.name.StartsWith("stadium_")) continue; Bounds b = f.GetComponent<Renderer>().bounds; if (b.max.x < s.gateHalf + 5f || b.min.x > -s.gateHalf - 5f) continue; cut++;   // the two pieces the gates go through
                    var on = new GameObject("Gate cut in " + f.name).transform; on.SetParent(back, false); float side = Mathf.Sign(b.center.z), w = s.gateHalf + 0.4f, far = 400f; var none = new Bounds(Vector3.one * 9999f, Vector3.zero); int n = 0;
                    foreach (var (min, max) in new[] { (new Vector3(-far, -far, -far), new Vector3(-w, far, far)), (new Vector3(w, -far, -far), new Vector3(far, far, far)), (new Vector3(-w, s.gateHigh + 0.4f, -far), new Vector3(w, far, far)), (new Vector3(-w, -far, -far), new Vector3(w, -0.45f, far)) })
                    {
                        var keep = new Bounds(); keep.SetMinMax(min, max); Mesh m = Clipped(f.sharedMesh, f.transform.localToWorldMatrix, keep, none, $"{f.name}_{++n}"); if (m == null) continue; string at = $"{MeadowStadiumMeshes}/{f.name}_{(side > 0f ? "N" : "S")}_{n}.asset"; m = KeptMesh(m, at);
                        var g = new GameObject("Part " + n); g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterials = f.GetComponent<MeshRenderer>().sharedMaterials; g.AddComponent<MeshCollider>().sharedMesh = m;
                    }
                    Object.DestroyImmediate(PrefabUtility.GetOutermostPrefabInstanceRoot(f.gameObject) ?? f.gameObject);
                }
                l.Check(cut == 2, $"{cut} pieces of the bowl cut for the gates"); Name(l, back); Gates(l, s, root);
                // the pieces on the field are not drawn from the house's far rooms; the bowl is
                foreach (string part in new[] { "Play", "Pickups" }) { Transform t = root.Find(part); var held = new HashSet<Renderer>(t.GetComponentsInChildren<LODGroup>(true).SelectMany(g => g.GetLODs()).SelectMany(d => d.renderers)); var far = t.gameObject.AddComponent<LODGroup>(); far.SetLODs(new[] { new LOD(s.piecesFrom, t.GetComponentsInChildren<MeshRenderer>(true).Where(r => !held.Contains(r)).Cast<Renderer>().ToArray()) }); far.RecalculateBounds(); }
                if (!l.Ok) return null; Directory.CreateDirectory(Path.GetDirectoryName(MeadowStadiumPrefab)); GameObject saved = PrefabUtility.SaveAsPrefabAsset(root.gameObject, MeadowStadiumPrefab, out bool good); l.Check(good && saved != null, "the arena as one prefab"); return saved;
            }
            finally { EditorSceneManager.CloseScene(arena, true); SceneManager.SetActiveScene(l.Scene); }
        }

        /// <summary>Keeps a mesh made from the pack out of git. The cutter puts its own copy among the house's cuts: that one goes again.</summary>
        private static Mesh KeptMesh(Mesh made, string at)
        {
            string first = AssetDatabase.GetAssetPath(made); if (first != "") { made = Object.Instantiate(made); AssetDatabase.DeleteAsset(first); } string name = Path.GetFileNameWithoutExtension(at);
            var have = AssetDatabase.LoadAssetAtPath<Mesh>(at); if (have == null) { made.name = name; AssetDatabase.CreateAsset(made, at); return made; }
            have.Clear(); EditorUtility.CopySerialized(made, have); have.name = name; Object.DestroyImmediate(made); EditorUtility.SetDirty(have); return have;
        }

        /// <summary>The name that runs round the bowl inside, once more round it outside: the same band mirrored, so that it reads the right way from the meadow.</summary>
        private static void Name(MiniGameLanding l, Transform back)
        {
            Transform band = back.Find("battle_stadium_003"); if (band == null) { l.Fail("no name band"); return; } MeshFilter f = band.GetComponentInChildren<MeshFilter>(); Vector3[] v = f.sharedMesh.vertices; for (int i = 0; i < v.Length; i++) { v[i] = f.transform.TransformPoint(v[i]); v[i] = new Vector3(-v[i].x * 1.056f, v[i].y - 1.2f, v[i].z * 1.056f); }
            var m = new Mesh { vertices = v, uv = f.sharedMesh.uv, subMeshCount = f.sharedMesh.subMeshCount }; for (int i = 0; i < m.subMeshCount; i++) m.SetTriangles(f.sharedMesh.GetTriangles(i), i); m.RecalculateNormals(); m.RecalculateBounds();
            var g = new GameObject("Name outside"); g.transform.SetParent(back, false); g.AddComponent<MeshFilter>().sharedMesh = KeptMesh(m, MeadowStadiumMeshes + "/Name_Outside.asset"); g.AddComponent<MeshRenderer>().sharedMaterials = f.GetComponent<MeshRenderer>().sharedMaterials;
        }

        private static void Gates(MiniGameLanding l, MeadowStadiumLayout s, Transform root)
        {
            Material blue = l.Paint("StadiumGateBlue", new Color(0.13f, 0.3f, 0.72f), 0.35f), red = l.Paint("StadiumGateRed", new Color(0.86f, 0.2f, 0.24f), 0.35f), sand = l.Paint("StadiumGateFloor", new Color(0.93f, 0.78f, 0.56f), 0.1f), white = l.Paint("StadiumGateWhite", new Color(0.95f, 0.94f, 0.9f), 0.35f), gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/House/Road_Tape.mat");
            // the arena's floor ends at the field's edge; between it and the bowl's wall there was only the grass here
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.name = "Floor to the wall"; Object.DestroyImmediate(ring.GetComponent<Collider>()); ring.transform.SetParent(root.Find("Field"), false); ring.transform.localScale = new Vector3(95.5f, 0.2f, 95.5f); ring.transform.localPosition = new Vector3(0f, -0.3f, 0f); ring.GetComponent<Renderer>().sharedMaterial = sand;
            foreach (float side in new[] { 1f, -1f })
            {
                var on = new GameObject(side > 0f ? "North gate" : "South gate").transform; on.SetParent(root, false); float w = s.gateHalf, h = s.gateHigh, a = s.gateFrom, b = s.gateTo; Material wall = side > 0f ? blue : red;
                GameObject Block(string name, float x0, float x1, float y0, float y1, float z0, float z1, Material m) => Cube(name, on, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, side * (z0 + z1) * 0.5f), new Vector3(x1 - x0, y1 - y0, z1 - z0), m);
                Block("Wall", -w - 0.8f, -w, -0.9f, h, a, b, wall); Block("Wall", w, w + 0.8f, -0.9f, h, a, b, wall); Block("Roof", -w - 0.8f, w + 0.8f, h, h + 0.8f, 46f, b, wall); Block("Floor", -w, w, -0.9f, 0.02f, a - 0.6f, b, sand);
                foreach (float x in new[] { -1f, 1f }) Object.DestroyImmediate(Block("Stripe", x > 0f ? w - 0.06f : -w, x > 0f ? w : -w + 0.06f, 1.5f, 1.8f, a, b, gold).GetComponent<Collider>());
                GameObject ramp = Block("Ramp", -w, w, -0.5f, 0f, b, b + s.ramp, sand); float down = 0.7f; ramp.transform.SetPositionAndRotation(new Vector3(0f, -down * 0.5f - 0.23f, side * (b + s.ramp * 0.5f)), Quaternion.Euler(side * Mathf.Atan2(down, s.ramp) * Mathf.Rad2Deg, 0f, 0f));
                // a frame before each end, and two of the pack's flags outside
                foreach (var (z, out_) in new[] { (a - 0.3f, 0.7f), (b - 0.4f, 1.6f) }) { Block("Post", -w - 0.8f - out_, -w + 0.02f, -0.9f, h + 0.8f, z, z + 1.2f, white); Block("Post", w - 0.02f, w + 0.8f + out_, -0.9f, h + 0.8f, z, z + 1.2f, white); Block("Lintel", -w - 1.2f - out_, w + 1.2f + out_, h - 0.02f, h + 1f + out_, z - 0.2f, z + 1.4f, gold); }
                foreach (float x in new[] { -1f, 1f }) { GameObject flag = l.Place(ArenaPack + "Inflatable/flag_002.prefab", on, "Flag"); if (flag == null) return; flag.transform.localScale *= 0.42f; Bounds size = B(flag); flag.transform.position += new Vector3(x * (w + 5.5f) - size.center.x, -0.6f - size.min.y, side * (b + 1f) - size.center.z); }
                PointLight("Lamp", on, new Vector3(0f, 5.8f, side * 52f), 20f, 45f, new Color(1f, 0.86f, 0.64f)); PointLight("Lamp", on, new Vector3(0f, 5.8f, side * 67f), 26f, 60f, new Color(1f, 0.86f, 0.64f));
            }
        }

        private static void StandInMeadow(MiniGameLanding l, MeadowStadiumLayout s, GameObject prefab)
        {
            var arena = (GameObject)PrefabUtility.InstantiatePrefab(prefab, l.Root); arena.name = "Arena"; arena.transform.position = s.middle; int away = 0;
            foreach (Transform t in l.All.Where(t => t != null && t.parent != null && t.parent.name == "Greenery")) { Vector3 to = t.position - s.middle; to.y = 0f; if (to.magnitude < s.clear || Mathf.Abs(to.x) < 14f && Mathf.Abs(to.z) < 120f) { if (t.gameObject.activeSelf) away++; t.gameObject.SetActive(false); } } l.Say($"{away} grass clumps switched off under it");
            foreach (float side in new[] { 1f, -1f })
            {
                Transform t = l.Child(side > 0f ? "Checkpoint north" : "Checkpoint south", l.Root, s.middle + new Vector3(0f, 0.1f, side * 60f), Quaternion.Euler(0f, side > 0f ? 180f : 0f, 0f)); t.gameObject.layer = 2; var box = t.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * 2f; box.size = new Vector3(s.gateHalf * 2f, 4f, 4f); l.Set(t.gameObject.AddComponent<Checkpoint>(), ("anySize", false), ("requiredSize", ShiftSize.Toy), ("repeat", true));
            }
            Transform coins = Child(l.Root, "Coins"); for (int i = 0; i < s.coins.Length; i++) { var g = new GameObject($"Coin stadium {i:00}") { layer = 2 }; g.transform.SetParent(coins, false); g.transform.position = s.middle + new Vector3(s.coins[i].x, s.coinHigh, s.coins[i].y); g.AddComponent<Collectible>().Setup("stadium", i, s.coin); }

            // ---- is it all as it should be
            Physics.SyncTransforms(); bool Mine(Collider c) => c.transform.IsChildOf(l.Root) || c is TerrainCollider; bool Free(Vector3 feet) => !Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.5f, 0.32f, ~0, QueryTriggerInteraction.Ignore);
            float Ground(Vector3 p) => Physics.Raycast(p + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 30f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : -999f;
            var other = Physics.OverlapCapsule(s.middle, s.middle + Vector3.up * 34f, 100f, ~0, QueryTriggerInteraction.Ignore).Where(c => !Mine(c) && new Vector2(c.bounds.ClosestPoint(s.middle).x - s.middle.x, c.bounds.ClosestPoint(s.middle).z - s.middle.z).magnitude < 106f).Select(c => c.name).Distinct().ToList(); l.Check(other.Count == 0, "nothing of the garden stands in the bowl " + string.Join(", ", other));
            foreach (float side in new[] { 1f, -1f })
            {
                string stuck = ""; float last = Ground(s.middle + Vector3.forward * (side * 95f)), step = 0f; for (float z = 95f; z >= 37f; z -= 0.25f) foreach (float x in new[] { 0f, -2.6f, 2.6f }) { Vector3 p = s.middle + new Vector3(x, 0f, side * z); float y = Ground(p); if (x == 0f) { step = Mathf.Max(step, Mathf.Abs(y - last)); last = y; } p.y = y + 0.2f; if (!Free(p)) stuck = $"{z:F0}, {x:F0}: {string.Join(", ", Physics.OverlapSphere(p + Vector3.up, 0.7f, ~0, QueryTriggerInteraction.Ignore).Select(c => c.name).Distinct())}"; }
                l.Check(stuck == "" && step < 0.3f, $"on foot from the {(side > 0f ? "house" : "lantern")}'s side through the gate to the field, no step over {step:F2} {stuck}");
                string round = ""; for (float k = 0f; k <= 1f; k += 0.01f) { Vector3 p = s.middle + (k < 0.5f ? new Vector3(k * 2f * 14f, 0.06f, side * 37f) : new Vector3(14f + (k - 0.5f) * 4f, 0.06f, side * Mathf.Lerp(37f, 20f, k * 2f - 1f))); if (!Free(p)) round = $"{p - s.middle:F0}: {string.Join(", ", Physics.OverlapSphere(p + Vector3.up, 0.7f, ~0, QueryTriggerInteraction.Ignore).Select(c => c.name).Distinct())}"; } l.Check(round == "", "and on round the base " + round);
            }
            foreach (ToySoldier t in arena.GetComponentsInChildren<ToySoldier>()) l.Check(Physics.RaycastAll(t.transform.position + Vector3.up * 5f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore).Any(h => !h.collider.transform.IsChildOf(t.transform) && Mathf.Abs(h.point.y - t.transform.position.y) < 0.3f), $"a practice soldier stands on the field at {t.transform.localPosition:F0}, {Mathf.Min((t.transform.localPosition - Vector3.forward * 41f).magnitude, (t.transform.localPosition + Vector3.forward * 41f).magnitude):F0} from the nearest gate");
            foreach (Collectible c in coins.GetComponentsInChildren<Collectible>()) l.Check(!Physics.CheckSphere(c.transform.position, 0.6f, ~0, QueryTriggerInteraction.Ignore), c.name + " hangs free");
            var looks = arena.GetComponentsInChildren<Renderer>(); l.Check(looks.All(r => r.sharedMaterials.All(m => m != null)) && arena.GetComponentsInChildren<MeshFilter>().All(f => f.sharedMesh != null), "every part has its mesh and its material"); l.Check(arena.GetComponentsInChildren<NetSpawnPoint>(true).Length == 0 && arena.GetComponentsInChildren<BotGround>(true).Length == 0, "nothing of the team matches came along"); l.Say($"{looks.Length} parts, {arena.GetComponentsInChildren<MeshFilter>().Sum(f => (int)(f.sharedMesh.triangles.Length / 3)):N0} triangles");
        }
    }
}
#endif
