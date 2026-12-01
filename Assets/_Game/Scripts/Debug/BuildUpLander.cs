#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0317..D-0321, his "build up what exists" (the scene and data side; re-run safe: it replaces its own root).
    /// - D-0317: the coin counter shows the purse (CollectibleSettings > Counter Format "{2}").
    /// - D-0319: the Stairway Run's start and finish lines (StairwayTimer) round its first and last track pieces, and the
    ///   gold star 'stairway-sprint' on ObjectiveSet (awarded in code).
    /// - D-0321: a garden updraft fan (the D-0104 UpdraftFan piece, its column made taller): north of the balcony (a
    ///   toy's way up to the window). (A second one under the playroom sill was dropped: the lawn there is past the veranda.)
    /// Run headless: -executeMethod ShiftJam.BuildUpLander.Land
    /// </summary>
    public static class BuildUpLander
    {
        private const string Tag = "[BuildUp]";
        private const string RootName = "Build Up (D-0317)";
        private const string FanPiece = "Assets/_Game/Prefabs/Pieces/Traversal/UpdraftFan.prefab";
        private const string StarId = "stairway-sprint";
        private const float LawnY = -160f;   // the garden lawn

        [MenuItem("Shift Jam/Build Up/Land (D-0317..D-0321)")]
        public static void Land()
        {
            var log = new StringBuilder();
            bool ok = true;

            var coins = AssetDatabase.LoadAssetAtPath<CollectibleSettings>(CollectibleSettings.AssetPath);
            if (coins != null) { coins.counterFormat = "{2}"; EditorUtility.SetDirty(coins); log.AppendLine($"{Tag} coin counter: the purse"); }

            // the star
            var set = Resources.Load<ObjectiveSet>("ObjectiveSet");
            if (set != null)
            {
                var so = new SerializedObject(set);
                SerializedProperty stars = so.FindProperty("stars");
                bool has = false;
                for (int i = 0; i < stars.arraySize; i++) if (stars.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == StarId) has = true;
                if (!has)
                {
                    stars.arraySize++;
                    SerializedProperty e = stars.GetArrayElementAtIndex(stars.arraySize - 1);
                    e.FindPropertyRelative("id").stringValue = StarId;
                    e.FindPropertyRelative("title").stringValue = "Stairway sprint";
                    e.FindPropertyRelative("room").stringValue = "Downstairs";
                    e.FindPropertyRelative("doneWhen").arraySize = 0;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    log.AppendLine($"{Tag} OBJECTIVESET: added star '{StarId}' (Stairway sprint, Downstairs; awarded by StairwayTimer). Stars now {stars.arraySize}.");
                }
                else log.AppendLine($"{Tag} OBJECTIVESET: star '{StarId}' already there");
            }
            else { log.AppendLine($"{Tag} NOT: no Resources/ObjectiveSet"); ok = false; }

            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;

            // the Stairway Run's lines
            Transform run = Objectives.Resolve(scene, "Environment/Zones/Downstairs/StairwayRun (D-0265)");
            Transform track = run != null ? run.Find("Track") : null;
            if (track != null)
            {
                var pieces = track.Cast<Transform>().Where(t => t.gameObject.activeInHierarchy && t.GetComponentInChildren<Renderer>() != null)
                    .OrderBy(t => int.TryParse(t.name.Substring(t.name.LastIndexOf('_') + 1), out int n) ? n : int.MaxValue).ToList();
                if (pieces.Count >= 2)
                {
                    var timer = new GameObject("Stairway Timer (D-0319)").AddComponent<StairwayTimer>();
                    timer.transform.SetParent(root, false);
                    BoxCollider Line(string name, Transform piece)
                    {
                        Bounds b = Box(piece);
                        var go = new GameObject(name) { layer = LayerMask.NameToLayer("Ignore Raycast") };
                        go.transform.SetParent(timer.transform, false);
                        go.transform.position = b.center + Vector3.up * 3f;
                        var bc = go.AddComponent<BoxCollider>();
                        bc.isTrigger = true;
                        bc.size = b.size + new Vector3(2f, 8f, 2f);
                        log.AppendLine($"{Tag} D-0319 {name}: round {piece.name} at {b.center} size {bc.size}");
                        return bc;
                    }
                    timer.Setup(Line("Start", pieces[0]), Line("Finish", pieces[pieces.Count - 1]), 36f, StarId);
                }
                else { log.AppendLine($"{Tag} NOT: the Stairway Run track has {pieces.Count} pieces"); ok = false; }
            }
            else { log.AppendLine($"{Tag} NOT: no StairwayRun (D-0265)/Track"); ok = false; }

            // the garden fans
            var fan = AssetDatabase.LoadAssetAtPath<GameObject>(FanPiece);
            if (fan != null)
            {
                Fan(root, fan, "Fan to the balcony (D-0321)", new Vector2(-90f, 222f), 30f, log, ref ok);
                // No fan under the playroom sill: the lawn below it is past the veranda, too far to glide back to the sill.
            }
            else { log.AppendLine($"{Tag} NOT: no {FanPiece}"); ok = false; }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            log.AppendLine($"{Tag} {(ok ? "LANDED" : "LANDED WITH GAPS")} and saved.");
            Debug.Log(log.ToString());
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>An updraft fan on the ground under <paramref name="at"/> (x, z), its wind column reaching up to
        /// <paramref name="topY"/> (world).</summary>
        private static void Fan(Transform root, GameObject piece, string name, Vector2 at, float topY, StringBuilder log, ref bool ok)
        {
            // the lawn, not a roof, a well lid or a porch: the first spot round (x, z) whose top hit is at lawn height
            RaycastHit hit = default;
            bool found = false;
            for (int ring = 0; ring <= 6 && !found; ring++)
                for (int k = 0; k < (ring == 0 ? 1 : 12) && !found; k++)
                {
                    float a = k * Mathf.PI / 6f, r = ring * 10f;
                    var p = new Vector3(at.x + Mathf.Cos(a) * r, 300f, at.y + Mathf.Sin(a) * r);
                    if (Physics.Raycast(p, Vector3.down, out hit, 600f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.point.y - LawnY) < 6f)
                        found = true;
                }
            if (!found) { log.AppendLine($"{Tag} NOT: {name}: no lawn within 60 of ({at.x}, {at.y})"); ok = false; return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(piece, root);
            go.name = name;
            go.transform.position = hit.point;
            Updraft up = go.GetComponentInChildren<Updraft>();
            BoxCollider column = up != null ? up.GetComponent<BoxCollider>() : null;
            if (column != null)
            {
                Transform ct = column.transform;
                float scaleY = Mathf.Max(1e-4f, Mathf.Abs(ct.lossyScale.y));
                float bottom = ct.TransformPoint(column.center - Vector3.up * column.size.y * 0.5f).y;
                float want = Mathf.Max(column.size.y * scaleY, topY - bottom);
                Vector3 size = column.size; size.y = want / scaleY;
                Vector3 centre = column.center; centre.y += (size.y - column.size.y) * 0.5f;
                column.size = size; column.center = centre;
            }
            log.AppendLine($"{Tag} D-0321 {name}: on '{hit.collider.name}' at {hit.point}, the column up to y {topY} ({(column != null ? "made taller" : "NO column found")})");
            if (column == null) ok = false;
        }

        private static Bounds Box(Transform t)
        {
            Renderer[] rs = t.GetComponentsInChildren<Renderer>();
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }
    }
}
#endif
