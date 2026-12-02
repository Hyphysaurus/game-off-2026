#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0392 (after the jam, branch post-jam). His play of 2 Dec: "i have no seeming way of getting on top of the fan".
    /// A standing fan's wind starts over its head (23.5 up) and the toy jumps 2, so no fan on a floor could be entered:
    /// the claw machine's summit star, the balcony fan and the playroom's desk fan. His pick: trampolines.
    ///
    /// Two jobs:
    /// - Make Toy Trampoline Piece: `Prefabs/Pieces/Traversal/ToyTrampoline.prefab`, the Battle Stadium's big round
    ///   trampoline at toy size, with our own colliders (so the squash never moves them), a toy-size LaunchPad over its
    ///   bed and Soft Landing on. ONE piece for every trampoline in the house: drag it in, set Height on its Bounce child
    ///   (small 8, medium 14, big 27 and up).
    /// - Land Fan Trampolines: one beside every fan whose wind a jump cannot reach, on the side with the most open floor,
    ///   clear of the fan's blades, thrown high enough to come down into the wind. Each is MEASURED before anything is
    ///   saved: the toy can hop onto it, the air over it is clear to the top of the throw, the way over to the wind is
    ///   clear, and a walk's drift in the air covers the gap with half as much again to spare. A measure that fails
    ///   saves nothing. Re-run safe (root "Trampolines (D-0392)").
    /// </summary>
    public static class TrampolineLander
    {
        private const string Tag = "[Trampolines]";
        private const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        private const string PiecePath = "Assets/_Game/Prefabs/Pieces/Traversal/ToyTrampoline.prefab";
        private const string ModelPath = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Obstacles/trampoline_3_001.prefab";
        private const string MovementPath = "Assets/_Game/Data/MovementSettings.asset";
        private const string RootName = "Trampolines (D-0392)";

        private const float ModelScale = 1.3f;      // the pack's 5.8 across, 1.02 tall -> 7.5 across, 1.33 tall: a jump of 2 gets on
        private const float BedShare = 0.7f;        // the bounce trigger covers this share of the width (the rim does not throw)
        private const float PieceHeight = 14f;      // the piece's own throw (medium); each placed one sets its own
        private const float OverWind = 6.5f;        // a fan's trampoline throws this far over the wind's bottom
        private const float RimClear = 1.5f;        // floor left between the fan's blades and the trampoline's rim
        private const float Spare = 1.5f;           // the air drift must cover the gap this many times over
        private const float ToyRadius = 0.3f, ToyHeight = 1.8f;

        [MenuItem("Shift Jam/Traversal/Make Toy Trampoline Piece (D-0392)")]
        public static void MakePieceMenu() => Debug.Log(MakePiece());

        [MenuItem("Shift Jam/Traversal/Land Fan Trampolines (D-0392)")]
        public static void LandMenu() => Debug.Log(Land());

        /// <summary>Headless: -executeMethod ShiftJam.TrampolineLander.RunBatch</summary>
        public static void RunBatch()
        {
            string made = MakePiece();
            string landed = Land();
            Debug.Log(made + "\n" + landed);
            EditorApplication.Exit(landed.Contains("LANDED") ? 0 : 1);
        }

        // ------------------------------------------------------------------------------------------------ the piece

        public static string MakePiece()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (model == null) return $"{Tag} NOT: the pack's trampoline is missing ({ModelPath})";
            Scene stage = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject("ToyTrampoline");
                SceneManager.MoveGameObjectToScene(root, stage);
                Transform visual = Child(root.transform, "Visual");
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, visual);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * ModelScale;
                // The pack's own colliders and its animation scripts (a spin, a bob, a scale pulse) are switched off:
                // ours replace the first, and the pad's squash is the only motion.
                foreach (Collider c in inst.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (MonoBehaviour m in inst.GetComponentsInChildren<MonoBehaviour>(true))
                    if (m != null && m.GetType().Namespace != null && m.GetType().Namespace.StartsWith("ithappy")) m.enabled = false;
                Bounds b = Drawn(inst);
                inst.transform.localPosition += new Vector3(-b.center.x, -b.min.y, -b.center.z);   // standing on the pivot, centred
                b = Drawn(inst);

                // Our own colliders on a child the squash never touches: each drawn mesh as it is (the drum, its bed). Not
                // convex: the drum has more faces than a hull may (256), and nothing here moves by physics.
                Transform solid = Child(root.transform, "Solid");
                foreach (MeshFilter mf in inst.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null) continue;
                    Transform part = new GameObject(mf.name).transform;
                    part.SetParent(solid, false);
                    part.SetPositionAndRotation(mf.transform.position, mf.transform.rotation);
                    part.localScale = mf.transform.lossyScale;
                    var mc = part.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    mc.convex = false;
                }

                // The bounce: a trigger from just under the bed's top to a body's height over it.
                Transform bounce = Child(root.transform, "Bounce");
                const float under = 0.25f, over = 1.6f;
                bounce.localPosition = new Vector3(0f, b.max.y + (over - under) * 0.5f, 0f);
                var box = bounce.gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(b.size.x * BedShare, under + over, b.size.z * BedShare);
                var pad = bounce.gameObject.AddComponent<LaunchPad>();
                var so = new SerializedObject(pad);
                so.FindProperty("anySize").boolValue = false;
                so.FindProperty("requiredSize").intValue = (int)ShiftSize.Toy;
                so.FindProperty("height").floatValue = PieceHeight;
                so.FindProperty("cooldown").floatValue = 0.35f;
                so.FindProperty("visual").objectReferenceValue = visual;
                so.FindProperty("squash").floatValue = 0.6f;
                so.FindProperty("softLanding").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PiecePath);
                return $"{Tag} PIECE: {PiecePath}: {b.size.x:F1} across, {b.max.y:F2} tall, the bounce {box.size.x:F1} across; throws a toy {PieceHeight} (set Height on each placed one), Soft Landing on";
            }
            finally { EditorSceneManager.ClosePreviewScene(stage); }
        }

        // ------------------------------------------------------------------------------------------- the fans' trampolines

        public static string Land()
        {
            var log = new StringBuilder();
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} in Play: nothing done.";
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!Application.isBatchMode) return $"{Tag} Greybox is not the open scene: nothing done.";
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else if (scene.isDirty && !Application.isBatchMode) return $"{Tag} Greybox has unsaved changes in the editor: nothing done (save or revert them first).";

            var piece = AssetDatabase.LoadAssetAtPath<GameObject>(PiecePath);
            if (piece == null) { log.AppendLine(MakePiece()); piece = AssetDatabase.LoadAssetAtPath<GameObject>(PiecePath); }
            var move = AssetDatabase.LoadAssetAtPath<MovementSettings>(MovementPath);
            if (piece == null || move == null) return log + $"{Tag} NOT: {(piece == null ? "no trampoline piece" : "no MovementSettings")}";

            GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (old != null) Object.DestroyImmediate(old);
            Transform root = new GameObject(RootName).transform;
            Physics.SyncTransforms();

            Bounds pieceDrawn = Drawn(piece);
            float padHalf = pieceDrawn.extents.x;
            bool ok = true; int placed = 0;
            var fans = Object.FindObjectsByType<Updraft>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(u => u.gameObject.scene == scene).OrderBy(u => u.transform.parent != null ? u.transform.parent.name : u.name).ToList();
            foreach (Updraft wind in fans)
            {
                Transform fanPiece = wind.transform.parent;
                Transform fan = fanPiece != null ? fanPiece.Find("Fan") : null;
                if (fan == null) continue;   // a wind with no standing fan under it (the playroom's floor column)
                string name = fanPiece.name;
                Bounds column = wind.GetComponent<BoxCollider>().bounds;
                float baseY = fanPiece.position.y;
                if (column.min.y - baseY <= move.jumpHeight - 0.3f) { log.AppendLine($"{Tag} '{name}': its wind starts {column.min.y - baseY:F1} up, a jump reaches it: no trampoline"); continue; }
                Bounds blades = Drawn(fan.gameObject);
                Vector3 middle = new Vector3(column.center.x, baseY, column.center.z);
                float apex = column.min.y + OverWind;

                // Eight ways out from the fan. The best is the nearest to the wind (the blades reach further on some
                // sides); between two as near as each other (within 1), the one with more open floor beyond it.
                bool found = false; Vector3 bestAt = default, bestDir = default; float bestOpen = -1f, bestGap = 0f;
                var why = new List<string>();
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * 45f * Mathf.Deg2Rad;
                    Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    string way = $"{i * 45} deg";
                    float reach = Reach(blades, middle, dir);
                    Vector3 spot = middle + dir * (reach + RimClear + padHalf);
                    if (!Physics.Raycast(spot + Vector3.up * 4f, Vector3.down, out RaycastHit floor, 12f, ~0, QueryTriggerInteraction.Ignore)) { why.Add($"{way}: no floor"); continue; }
                    if (Mathf.Abs(floor.point.y - baseY) > 1f) { why.Add($"{way}: the floor is at another height ({floor.point.y:F1})"); continue; }
                    Vector3 at = floor.point;
                    // The air over it, from just over the floor to the top of the throw (a body's height more).
                    float tall = apex + ToyHeight - at.y - 0.6f;
                    var inWay = Physics.OverlapBox(at + Vector3.up * (0.6f + tall * 0.5f), new Vector3(padHalf, tall * 0.5f, padHalf), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
                        .Where(c => c != floor.collider && !(c is TerrainCollider)).Select(c => c.name).Distinct().ToList();
                    if (inWay.Count > 0) { why.Add($"{way}: {string.Join(", ", inWay.Take(3))} in the way"); continue; }
                    // The way over to the wind, a little over its bottom, a toy's width swept.
                    float gap = GapTo(column, at) + ToyRadius;
                    Vector3 from = new Vector3(at.x, column.min.y + 1.5f, at.z);
                    if (Physics.SphereCast(from, ToyHeight * 0.5f, -dir, out RaycastHit wall, gap + 1f, ~0, QueryTriggerInteraction.Ignore)) { why.Add($"{way}: {wall.collider.name} between it and the wind"); continue; }
                    // Open floor beyond it: where a player walks up from, and where it is seen from.
                    float open = Physics.Raycast(at + Vector3.up, dir, out RaycastHit far, 120f, ~0, QueryTriggerInteraction.Ignore) ? far.distance : 120f;
                    if (open < padHalf + 8f) { why.Add($"{way}: only {open:F1} of room beyond it"); continue; }
                    why.Add($"{way}: clear, {gap:F1} from the wind, {open:F0} open");
                    bool nearer = !found || gap < bestGap - 1f || (gap < bestGap + 1f && open > bestOpen);
                    if (nearer) { found = true; bestOpen = open; bestAt = at; bestDir = dir; bestGap = gap; }
                }
                if (!found) { log.AppendLine($"{Tag} NOT '{name}': no clear spot beside it ({string.Join("; ", why)})"); ok = false; continue; }

                var go = (GameObject)PrefabUtility.InstantiatePrefab(piece, root);
                go.name = "Trampoline to " + name;
                go.transform.position = bestAt;
                Physics.SyncTransforms();
                LaunchPad pad = go.GetComponentInChildren<LaunchPad>();
                float top = go.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).Max(c => c.bounds.max.y);
                float height = apex - top;
                var so = new SerializedObject(pad);
                so.FindProperty("height").floatValue = height;
                so.ApplyModifiedPropertiesWithoutUndo();
                placed++;

                // ---- the measures
                var faults = new List<string>();
                float onto = top - bestAt.y;
                if (onto > move.jumpHeight - 0.3f) faults.Add($"its top is {onto:F2} up, a jump of {move.jumpHeight} does not get on");
                // The flight: up to the apex under gravity, then down to the wind's bottom under the quicker fall.
                float g = move.gravity, up = Mathf.Sqrt(2f * g * height) / g, down = Mathf.Sqrt(2f * OverWind / (g * move.FallShare));
                float flight = up + down;
                float push = move.acceleration * move.AirControl, toSpeed = move.Walk / push;
                float drift = flight <= toSpeed ? 0.5f * push * flight * flight : 0.5f * push * toSpeed * toSpeed + move.Walk * (flight - toSpeed);
                if (drift < bestGap * Spare) faults.Add($"a walk drifts {drift:F1} in the {flight:F2} s before it falls under the wind, the gap is {bestGap:F1} (wants {Spare} times that)");
                log.AppendLine($"{Tag} '{name}': trampoline at ({bestAt.x:F1}, {bestAt.y:F1}, {bestAt.z:F1}), {(bestOpen >= 120f ? "120 or more" : bestOpen.ToString("F0"))} of open floor beyond it (the sides: {string.Join("; ", why)}); top {onto:F2} over the floor; throws {height:F1} to y {apex:F1}, the wind starts at y {column.min.y:F1}; {flight:F2} s to steer {bestGap:F1} to the wind (a walk drifts {drift:F1}); soft landing on{(faults.Count > 0 ? "; FAULT: " + string.Join("; ", faults) : "")}");
                if (faults.Count > 0) ok = false;
            }

            if (!ok || placed == 0)
            {
                Object.DestroyImmediate(root.gameObject);
                log.AppendLine($"{Tag} NOTHING SAVED: {(placed == 0 ? "no fan needed one" : "a measure failed")}");
                return log.ToString();
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine($"{Tag} LANDED: {placed} trampoline(s) in {scene.name}, saved");
            return log.ToString();
        }

        // ------------------------------------------------------------------------------------------------ helpers

        private static Transform Child(Transform parent, string name)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        /// <summary>The box round everything drawn under <paramref name="go"/>, in the world.</summary>
        private static Bounds Drawn(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>How far <paramref name="box"/> reaches from <paramref name="from"/> along <paramref name="dir"/> (flat, unit).</summary>
        private static float Reach(Bounds box, Vector3 from, Vector3 dir)
        {
            float most = 0f;
            foreach (float x in new[] { box.min.x, box.max.x })
                foreach (float z in new[] { box.min.z, box.max.z })
                    most = Mathf.Max(most, (x - from.x) * dir.x + (z - from.z) * dir.z);
            return most;
        }

        /// <summary>The flat distance from <paramref name="point"/> to the nearest spot of <paramref name="column"/>'s footprint.</summary>
        private static float GapTo(Bounds column, Vector3 point)
        {
            float dx = Mathf.Max(column.min.x - point.x, 0f, point.x - column.max.x);
            float dz = Mathf.Max(column.min.z - point.z, 0f, point.z - column.max.z);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
#endif
