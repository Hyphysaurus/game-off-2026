#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// Lands the grounds round the house (D-0280) into the open Greybox from Data/Garden/GroundsLayout (where) and
    /// Resources/GaiaYardSettings (the kit). Menu: Shift Jam > House > Land Grounds (D-0280); marked changed, not saved.
    /// It runs the parts in turn (each a file of its own): the terrain, each pond, picnic row, clothesline, playground,
    /// flower bed and shed, the paths, the fence and gate, then the greenery round them. Everything it makes is under
    /// R0_Outside/Grounds (D-0280), made again from nothing each run.
    /// The gameplay pieces of the garden (the window's opening, the sill checkpoint, the spare plane, the landing / pond /
    /// fence checkpoints, the Goal, the garden's arrival box) live under R0_Outside/Garden Gameplay and are never remade:
    /// this only moves them to the layout's places (each keeping its height above the ground). Then it brings the house
    /// shell, the nets under its overhangs (D-0282), the house and garden atmospheres and the mountain backdrop up to
    /// date, as each depends on the ground. Since D-0281 it also builds the porches and the climb home (GroundsPorch): the
    /// game ends on the bedroom window's sill, and the gate's old Goal is the checkpoint CP_gate.
    /// </summary>
    public static class GroundsBuilder
    {
        private const string Tag = "[Grounds]";
        public const string RootName = "Grounds (D-0280)", GameplayName = "Garden Gameplay";
        private const string OldYardRoot = "Backyard (Gaia)";

        [MenuItem("Shift Jam/House/Land Grounds (D-0280)")]
        public static void LandMenu() => Debug.Log(Land(SceneManager.GetActiveScene()));

        public static string Land(Scene scene)
        {
            var b = new StringBuilder();
            GaiaYardSettings kit = Kit();
            var layout = AssetDatabase.LoadAssetAtPath<GroundsLayout>(GroundsLayout.AssetPath);
            if (layout == null) return $"{Tag} NOT landed: no {GroundsLayout.AssetPath}.";
            var shell = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath);
            if (shell == null) return $"{Tag} NOT landed: no {HouseShellSettings.AssetPath} (land the house shell once first).";
            Terrain ground = BackdropBuilder.Wearing(scene, kit.ground);
            if (ground == null) return $"{Tag} NOT landed: no yard terrain (GaiaYardSettings > Ground in the scene).";
            Transform outside = Objectives.Resolve(scene, layout.outsideRoot);
            if (outside == null) return $"{Tag} NOT landed: no {layout.outsideRoot}.";

            Transform gameplay = Gameplay(scene, outside, b);
            var lifts = new Dictionary<Transform, float>();
            if (gameplay != null)
                foreach (Transform t in gameplay) lifts[t] = t.position.y - (ground.SampleHeight(t.position) + ground.transform.position.y);

            foreach (string old in new[] { RootName, OldYardRoot })
            {
                Transform o = outside.Find(old);
                if (o != null) Object.DestroyImmediate(o.gameObject);
            }
            var root = new GameObject(RootName).transform;
            root.SetParent(outside, false);
            var k = new GroundsKit(kit, layout, ground, root);

            List<Rect> house = HouseRects(scene, shell);
            Vector2 houseCentre = house.Count > 0 ? house.Aggregate(house[0], (acc, r) => Rect.MinMaxRect(Mathf.Min(acc.xMin, r.xMin), Mathf.Min(acc.yMin, r.yMin), Mathf.Max(acc.xMax, r.xMax), Mathf.Max(acc.yMax, r.yMax))).center : Vector2.zero;
            GroundsFence.Gate gate = GroundsFence.GateOf(layout);
            foreach (Rect r in house) k.KeepOut(r, layout.houseClearance + 20f);
            k.KeepOut(gate.centre, gate.width);
            k.KeepOut(layout.landing, 45f);
            foreach (Vector2 cp in layout.checkpoints) k.KeepOut(cp, 30f);
            GroundsPorch.KeepOut(k); GroundsLanterns.KeepOut(k);
            // nothing grows where a mini game stands
            foreach (GameObject game in scene.GetRootGameObjects().Where(g => MiniGameLanding.IsGame(g.name)))
                foreach (Renderer r in game.GetComponentsInChildren<Renderer>()) { Bounds gb = r.bounds; if (!(r is ParticleSystemRenderer) && gb.size.x < 120f && gb.size.z < 120f) k.KeepOut(Rect.MinMaxRect(gb.min.x, gb.min.z, gb.max.x, gb.max.z), 14f); }

            GroundsTerrain.Shape(k, house, gate);
            for (int i = 0; i < layout.ponds.Length; i++) GroundsPond.Build(k, layout.ponds[i], i);
            for (int i = 0; i < layout.picnicRows.Length; i++) GroundsPicnic.Build(k, layout.picnicRows[i], i);
            for (int i = 0; i < layout.clotheslines.Length; i++) GroundsClothesline.Build(k, layout.clotheslines[i], i);
            for (int i = 0; i < layout.playgrounds.Length; i++) GroundsPlayground.Build(k, layout.playgrounds[i], i);
            for (int i = 0; i < layout.flowerBeds.Length; i++) GroundsFlowerBed.Build(k, layout.flowerBeds[i], i, houseCentre);
            for (int i = 0; i < layout.sheds.Length; i++) GroundsShed.Build(k, layout.sheds[i], i);
            for (int i = 0; i < layout.porches.Length; i++) GroundsPorch.Build(k, layout.porches[i], i);
            GroundsPaths.Build(k);
            GroundsFence.Build(k, gate); GroundsFence.Pen(k, gate);
            GroundsWoods.Build(k);   // after the paths, ponds and features: it keeps off all of them
            GroundsGreenery.Build(k, gate);
            GroundsLanterns.Build(k);
            GroundsSolid.Fit(k);   // D-0561: what stops you is what you see
            GroundsPorch.Climb(k, gameplay, scene);   // before Place: it makes the gate's old Goal the checkpoint Place moves
            b.Append(k.log);

            if (gameplay != null) Place(k, gameplay, lifts, gate, b);
            Arrival(layout, b);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            b.Append(HouseShellBuilder.Land(scene));
            b.Append(HouseNetsBuilder.Land(scene));
            b.Append(AtmosphereWiring.Land(scene));
            b.Append(BackdropBuilder.Land(scene));
            return b.ToString();
        }

        // ------------------------------------------------------------------ the house and the gameplay pieces

        /// <summary>Each room's footprint (x, z): its renderers' bounds; the house shell's data says what the rooms are.</summary>
        private static List<Rect> HouseRects(Scene scene, HouseShellSettings shell)
        {
            var rects = new List<Rect>();
            Transform houseRoot = Objectives.Resolve(scene, shell.houseRoot);
            if (houseRoot == null) return rects;
            foreach (Transform room in houseRoot)
            {
                if (!HouseTiles.IsRoom(room, shell)) continue;   // the outside, the rides and the makers' own roots
                bool any = false; Bounds all = default;
                foreach (Renderer r in room.GetComponentsInChildren<Renderer>(false))
                {
                    if (r is ParticleSystemRenderer) continue;
                    if (!any) { all = r.bounds; any = true; } else all.Encapsulate(r.bounds);
                }
                if (any) rects.Add(Rect.MinMaxRect(all.min.x, all.min.z, all.max.x, all.max.z));
            }
            return rects;
        }

        /// <summary>The garden's gameplay pieces: R0_Outside/Garden Gameplay; moved there (once) from the old yard's root,
        /// and the objectives' paths to them moved with them.</summary>
        private static Transform Gameplay(Scene scene, Transform outside, StringBuilder b)
        {
            Transform have = outside.Find(GameplayName);
            if (have != null) return have;
            Transform old = outside.Find(OldYardRoot + "/Gameplay");
            if (old == null) { b.AppendLine($"{Tag} GAMEPLAY: no {GameplayName} and no old {OldYardRoot}/Gameplay: the garden has no window opening, checkpoints or Goal."); return null; }
            old.SetParent(outside, true);
            old.name = GameplayName;
            string from = $"{OldYardRoot}/Gameplay/", to = $"{GameplayName}/";
            var set = AssetDatabase.LoadAssetAtPath<ObjectiveSet>("Assets/_Game/Resources/ObjectiveSet.asset");
            int n = 0;
            if (set != null)
            {
                string Fix(string p) { if (string.IsNullOrEmpty(p) || !p.Contains(from)) return p; n++; return p.Replace(from, to); }
                foreach (var s in set.steps) { s.target = Fix(s.target); foreach (var r in s.doneWhen) for (int i = 0; i < r.objects.Length; i++) r.objects[i] = Fix(r.objects[i]); }
                foreach (var s in set.stars) foreach (var r in s.doneWhen) for (int i = 0; i < r.objects.Length; i++) r.objects[i] = Fix(r.objects[i]);
                EditorUtility.SetDirty(set);
            }
            b.AppendLine($"{Tag} GAMEPLAY: moved out of the old yard to {outside.name}/{GameplayName} (kept from now on); {n} objective paths moved with it.");
            return old;
        }

        private static void Place(GroundsKit k, Transform gameplay, Dictionary<Transform, float> lifts, GroundsFence.Gate gate, StringBuilder b)
        {
            GroundsLayout L = k.layout;
            var at = new Dictionary<string, Vector2> { ["CP_landing"] = L.landing, ["CP_gate"] = gate.Goal, ["GoalBalloons"] = gate.Goal };
            if (L.checkpoints.Length > 0) at["CP_pond"] = L.checkpoints[0];
            if (L.checkpoints.Length > 1) at["CP_fence"] = L.checkpoints[1];
            var moved = new List<string>();
            foreach (KeyValuePair<string, Vector2> pair in at)
            {
                Transform t = gameplay.Find(pair.Key);
                if (t == null) continue;
                float lift = lifts.TryGetValue(t, out float l) ? l : 0f;
                t.position = new Vector3(pair.Value.x, k.GroundAt(pair.Value.x, pair.Value.y) + lift, pair.Value.y);
                moved.Add(pair.Key);
            }
            Transform arrival = gameplay.Find("Arrival garden");
            if (arrival != null)
            {
                Vector2 c = (L.plotMin + L.plotMax) * 0.5f, s = L.plotMax - L.plotMin;
                arrival.position = new Vector3(c.x, k.G + 80f, c.y);
                if (arrival.TryGetComponent(out BoxCollider box)) { box.center = Vector3.zero; box.size = new Vector3(s.x, 160f, s.y); }
                moved.Add("Arrival garden");
            }
            b.AppendLine($"{Tag} GAMEPLAY: {string.Join(", ", moved)} set to the layout (each at its height above the ground); the window's opening, sill and spare plane stay at the window.");
        }

        private static void Arrival(GroundsLayout L, StringBuilder b)
        {
            var set = AssetDatabase.LoadAssetAtPath<ObjectiveSet>("Assets/_Game/Resources/ObjectiveSet.asset");
            if (set == null) return;
            var so = new SerializedObject(set);
            SerializedProperty arrivals = so.FindProperty("arrivals");
            var kit = AssetDatabase.LoadAssetAtPath<GaiaYardSettings>(GaiaYardSettings.AssetPath);
            for (int i = 0; arrivals != null && i < arrivals.arraySize; i++)
            {
                SerializedProperty a = arrivals.GetArrayElementAtIndex(i);
                if (a.FindPropertyRelative("id").stringValue != "garden") continue;
                Vector2 c = (L.plotMin + L.plotMax) * 0.5f, s = L.plotMax - L.plotMin;
                a.FindPropertyRelative("centre").vector3Value = new Vector3(c.x, kit.groundY + 80f, c.y);
                a.FindPropertyRelative("size").vector3Value = new Vector3(s.x, 160f, s.y);
                SerializedProperty line = a.FindPropertyRelative("line");
                if (line.stringValue == "Find the gate in the back fence" || line.stringValue == "Find a way through the back wall") line.stringValue = "Find the gate out of the garden";
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
            b.AppendLine($"{Tag} OBJECTIVES: the garden's arrival box covers the plot.");
        }

        // ------------------------------------------------------------------ the kit

        /// <summary>The makers' hands on the grounds as they stand (D-0561): nothing is laid again. Null when there are none.</summary>
        internal static GroundsKit Standing(Scene scene)
        {
            GaiaYardSettings kit = Kit(); var layout = AssetDatabase.LoadAssetAtPath<GroundsLayout>(GroundsLayout.AssetPath); if (layout == null) return null;
            Terrain ground = BackdropBuilder.Wearing(scene, kit.ground); Transform outside = Objectives.Resolve(scene, layout.outsideRoot), root = outside != null ? outside.Find(RootName) : null;
            return ground == null || root == null ? null : new GroundsKit(kit, layout, ground, root);
        }

        internal static GaiaYardSettings Kit()
        {
            var s = AssetDatabase.LoadAssetAtPath<GaiaYardSettings>(GaiaYardSettings.AssetPath);
            if (s == null) { s = ScriptableObject.CreateInstance<GaiaYardSettings>(); AssetDatabase.CreateAsset(s, GaiaYardSettings.AssetPath); }
            const string FN = "Assets/Toon Fantasy Nature/Prefabs/", SP = "Assets/Toon Suburban Pack/Prefabs/Exterior Props/", TNA = "Assets/Toon Series/Toon Nature Assets/Prefabs/";
            Fill(s.trees, FN + "Vegetation/Trees/", "TFF_Oak_Tree_01A", "TFF_Oak_Tree_01B", "TFF_Oak_Tree_01C", "TFF_Aspen_Tree_01A", "TFF_Aspen_Tree_02B", "TFF_Birch_Tree_01A", "TFF_Birch_Tree_02A");
            Fill(s.bushes, FN + "Vegetation/Plants/", "TFF_Bush_01A", "TFF_Bush_01B", "TFF_Bush_02A", "TFF_Bush_03A", "TFF_Bush_03C");
            Fill(s.grass, FN + "Vegetation/Plants/", "TFF_Grass_Patch_01A", "TFF_Grass_Patch_01B", "TFF_Grass_Patch_02A", "TFF_Grass_Patch_02B");
            Fill(s.flowers, FN + "Vegetation/Plants/", "TFF_Flower_Patch_01A", "TFF_Flower_Patch_01B", "TFF_Flower_Patch_01C", "TFF_Flower_Patch_01D", "TFF_Flower_Patch_02A");
            Fill(s.reeds, FN + "Vegetation/Plants/", "TFF_Reed_01A", "TFF_Reed_02A", "TFF_Reed_03A");
            Fill(s.lilies, FN + "Vegetation/Water Plants/", "TFF_Water_LillY_Leaf_01A", "TFF_Water_LillY_Leaf_02A", "TFF_Lotus_Flower_01A", "TFF_Lotus_Leaf_01A");
            Fill(s.rocks, SP, "TSP_Rock_Small_01A", "TSP_Rock_Small_02A", "TSP_Rock_Small_03A");
            Fill(s.pondLog, FN + "Vegetation/Trees/", "TFF_Tree_Log_01A");
            Fill(s.fence, SP, "TSP_Fence_Wood_01A");
            Fill(s.fencePost, SP, "TSP_Fence_Wood_01A_Pole");
            Fill(s.stones, SP, "TSP_Pavement_01A_Round");
            Fill(s.picnicTable, SP, "TSP_Wood_Table_01A");
            Fill(s.umbrella, SP, "TSP_Umbrella_01A", "TSP_Umbrella_01B", "TSP_Umbrella_01C");
            Fill(s.bench, SP, "TSP_Bench_01A");
            Fill(s.grill, SP, "TSP_Grill_01A");
            Fill(s.clothesPole, FN + "Structures/", "TFF_Wooden_Pole_01A");
            Fill(s.shed, TNA + "Wood Structures/", "Shed_1A", "Shed_2A");
            Fill(s.swing, FN + "Structures/", "TFF_Wooden_Swing_01A");
            Fill(s.trampoline, "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Obstacles/", "trampoline_1_001");
            const string HK = "Assets/Toon Suburban Pack/Prefabs/Buildings/House Kit Pieces/", VP = "Assets/Toon Suburban Pack/Prefabs/Vegetation/Plants/";
            Fill(s.porchPost, HK, "TSP_House_Pole_01A");
            Fill(s.porchRail, HK, "TSP_House_Rail_01A");
            Fill(s.porchBench, SP, "TSP_Bench_01A");
            Fill(s.porchPot, VP, "TSP_Exterior_Flower_Pot_01A", "TSP_Exterior_Flower_Pot_01B");
            Fill(s.bedFlowers, VP, BedFlowers);
            Fill(s.bedBushes, FN + "Vegetation/Plants/", "TFF_Bush_01A", "TFF_Bush_01B", "TFF_Bush_02A", "TFF_Bush_03A");
            Fill(s.wheelbarrow, "Assets/Toon Series/Toon Farm Pack/Prefabs/Market Presets/", "TFP_Wheelbarrow_02A_Preset_1");
            Fill(s.lamp, FN + "Props/", "TFF_Gas_Lamp_01A");
            Fill(s.slab, FN + "Rocks/", "TFF_Stone_Slab_01A");
            Fill(s.mailbox, SP, "TSP_Mailbox_01A");
            Fill(s.shovel, "Assets/Toon Adventure Island/Prefabs/Treasure/", "TAI_Shovel_01A");
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssetIfDirty(s);
            return s;
        }

        internal static readonly string[] BedFlowers = { "TSP_Flower_01A", "TSP_Flower_01B", "TSP_Flower_01C", "TSP_Flower_01D", "TSP_Flower_04A", "TSP_Flower_04B", "TSP_Flower_04C", "TSP_Flower_04D", "TSP_Flower_03A", "TSP_Flower_03B", "TSP_Flower_03C", "TSP_Flower_03D", "TSP_Flower_03E", "TSP_Flower_02A", "TSP_Flower_02B", "TSP_Flower_02C", "TSP_Flower_02D" };

        private static void Fill(GaiaYardSettings.Piece p, string folder, params string[] names)
        {
            if (p.prefabs != null && p.prefabs.Length > 0 && p.prefabs.All(x => x != null)) return;
            p.prefabs = names.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(folder + n + ".prefab")).Where(x => x != null).ToArray();
            if (p.prefabs.Length < names.Length) Debug.LogWarning($"{Tag} only {p.prefabs.Length} of {names.Length} prefabs found in {folder}");
        }
    }
}
#endif
