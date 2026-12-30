#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>D-0657: makes the inline skates (his choice of 30 Dec, option A of his mockup: the pack's Shoe_Skate_002, as large and as high as there) fit
    /// the toy's feet; the mesh lies in _Imports/Generated/Skates, not in the repo, because it is a pack's. Their settings, their place in the toy box and their
    /// chest on the books at the start of the flat hallway. And the marks along rails and ways, which he found too obvious: quieter.</summary>
    public static class SkatesLander
    {
        private const string Root = "Skates (D-0657)", Art = "Assets/_Game/Art/Skates/", Source = "Assets/_Imports/ithappy/Funny_Characters/Prefabs/Shoe/Shoe_Skate_002.prefab", Item = "Assets/_Game/Resources/Treasure/skates.asset";

        /// <summary>From his mockup: how large they are against the toy, and where they sit; and from where up the boot goes with the shin.</summary>
        private const float Large = 0.86f, CuffFrom = 0.11f, CuffTo = 0.24f; private static readonly Vector3 Sit = new Vector3(0f, 0.02f, -0.045f);

        [MenuItem("Shift Jam/House/Skates And Quiet Rails: Land (D-0657)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Skates"); if (!l.Open(Root)) return; Directory.CreateDirectory(Art); var theirs = AssetDatabase.LoadAssetAtPath<GameObject>(Source); SkinnedMeshRenderer skate = theirs != null ? theirs.GetComponentInChildren<SkinnedMeshRenderer>(true) : null; if (!l.Check(skate != null, Source)) { l.Finish(); return; }
            GameObject player = l.All.Where(t => t != null && t.name == "Player" && t.GetComponent<PlayerMotor>() != null).Select(t => t.gameObject).FirstOrDefault(); if (!l.Check(player != null, "the player")) { l.Finish(); return; }
            var shoes = player.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r => r.sharedMesh != null && r.sharedMesh.name.EndsWith("_Shoes")).ToArray(); SkinnedMeshRenderer his = shoes.FirstOrDefault(r => r.sharedMesh.name == "Character_02_Shoes"); if (!l.Check(his != null, $"{shoes.Length} pairs of shoes on the player")) { l.Finish(); return; }

            Material[] mats = skate.sharedMaterials;

            // ---------- the meshes ----------
            var pairs = new List<SkatesSettings.Pair>(); foreach (SkinnedMeshRenderer r in shoes) pairs.Add(new SkatesSettings.Pair { shoes = r.sharedMesh, skates = Skinned(skate.sharedMesh, r, l) });
            Mesh still = Build(skate.sharedMesh); l.Check(Mathf.Abs(still.bounds.min.y + 0.118f) < 0.01f, $"the wheels reach {still.bounds.min.y:F3} under the foot"); still.name = "Skates_Still"; still = Keep(still, "Skates_Still");

            // ---------- the pair as it lies about ----------
            var go = new GameObject("Skates"); go.AddComponent<MeshFilter>().sharedMesh = still; go.AddComponent<MeshRenderer>().sharedMaterials = mats; go.transform.rotation = his.transform.rotation; var pair = new GameObject("Skates pair"); go.transform.SetParent(pair.transform, true); Bounds b = go.GetComponent<Renderer>().bounds; float k = 2.3f / Mathf.Max(b.size.x, b.size.z); go.transform.localScale *= k; b = go.GetComponent<Renderer>().bounds; go.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
            GameObject look = PrefabUtility.SaveAsPrefabAsset(pair, Art + "Skates.prefab"); Object.DestroyImmediate(pair); l.Say($"the pair is {b.size:F2}");

            // ---------- settings, chest, toy box ----------
            var s = l.Settings<SkatesSettings>("Skates"); s.lift = -still.bounds.min.y - 0.012f; s.goes = 0.12f; s.pairs = pairs.ToArray(); s.materials = mats; var travel = AssetDatabase.LoadAssetAtPath<TravelSettings>("Assets/_Game/Resources/Travel.asset"); s.sparkle = travel.burst; s.chime = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Imports/ShiftJamMix/gem_pickup (GameBurp CHIME Ascending Sparkle 01).wav"); l.Check(s.sparkle != null && s.chime != null, "a sparkle and a chime"); EditorUtility.SetDirty(s);
            var like = AssetDatabase.LoadAssetAtPath<TreasureItem>("Assets/_Game/Resources/Treasure/springs.asset"); var item = AssetDatabase.LoadAssetAtPath<TreasureItem>(Item);
            if (item == null) { item = Object.Instantiate(like); item.name = "skates"; item.title = "SKATES"; item.line = "Jump on a rail. They will be on your feet."; AssetDatabase.CreateAsset(item, Item); } item.grants = TreasureItem.Grants.Skates; item.key = "Space"; item.padKey = "A"; item.model = look; item.modelSize = 0.5f; EditorUtility.SetDirty(item);
            var box = AssetDatabase.LoadAssetAtPath<ToyBoxSettings>("Assets/_Game/Resources/ToyBox.asset"); if (!box.gear.Any(g => g != null && g.kind == ToyBoxSettings.GearKind.Skates)) { var gear = box.gear.ToList(); gear.Add(new ToyBoxSettings.Gear { kind = ToyBoxSettings.GearKind.Skates, title = "SKATES", key = "RAIL", padKey = "RAIL", words = "Always with you. Come down on a rail and they are on your feet.", missing = "Somebody left a chest on the books, right where the flat hallway begins.", clue = "Scratched into the frame: \"Left one brakes. Right one does not.\"", bright = 1.3f }); box.gear = gear.ToArray(); }
            foreach (ToyBoxSettings.Gear g in box.gear) if (g.kind == ToyBoxSettings.GearKind.Skates) { g.model = look; g.clue = g.clue.Replace("into the plate", "into the frame"); } EditorUtility.SetDirty(box);
            Physics.SyncTransforms(); Vector3 want = new Vector3(10.5f, 20f, -146.2f); bool found = false; RaycastHit top = default; foreach (RaycastHit h in Physics.RaycastAll(want, Vector3.down, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) if (h.collider.name == "StepBox") { top = h; found = true; break; }
            if (l.Check(found, "the box at the top of the books")) { Transform chest = l.Child("Treasure chest (skates)", l.Root, top.point, Quaternion.LookRotation(Vector3.back)); chest.gameObject.AddComponent<TreasureChest>().Fit(item, false); l.Say($"the chest stands at {top.point:F1}"); }

            // ---------- the marks along the ways ----------
            travel.onWays = false; travel.untilRidden = true; travel.railOver = 0.02f; travel.lampsShare = 0.65f; travel.pulsesEvery = 46f; travel.pulsesSpeed = 20f; travel.pulseSize = new Vector2(0.075f, 1.7f); travel.seen = 60f; travel.pulseGone = 5f; travel.pulseWhole = 12f; travel.humLoud = 0.2f; travel.chimeLoud = 0.25f;
            const string glint = "Assets/_Game/Data/House/Travel_Glint.mat"; var shine = AssetDatabase.LoadAssetAtPath<Material>(glint); if (shine == null) { shine = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(shine, glint); }
            shine.SetFloat("_Surface", 1f); shine.SetFloat("_Blend", 0f); shine.SetFloat("_SrcBlend", 5f); shine.SetFloat("_DstBlend", 10f); shine.SetFloat("_ZWrite", 0f); shine.SetOverrideTag("RenderType", "Transparent"); shine.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); shine.renderQueue = 3000; shine.SetColor("_BaseColor", new Color(1f, 0.94f, 0.78f, 0.55f)); EditorUtility.SetDirty(shine); travel.pulseLook = shine; EditorUtility.SetDirty(travel);
            var strips = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/House/Travel_Glow.mat"); strips.SetColor("_BaseColor", new Color(0.2f, 0.62f, 0.56f)); if (strips.HasProperty("_Color")) strips.SetColor("_Color", new Color(0.2f, 0.62f, 0.56f)); EditorUtility.SetDirty(strips);
            l.Finish();
        }

        /// <summary>The pack's skates in the toy's measure. The shape "In" draws all that is under the sole up into it.</summary>
        private static Mesh Build(Mesh from)
        {
            using var all = MeshUtility.AcquireReadOnlyMeshData(from); Mesh.MeshData d = all[0]; int n = d.vertexCount;   // the pack's meshes are closed to scripts
            using var v = new NativeArray<Vector3>(n, Allocator.Temp); using var m = new NativeArray<Vector3>(n, Allocator.Temp); using var uv = new NativeArray<Vector2>(n, Allocator.Temp); d.GetVertices(v); d.GetNormals(m); d.GetUVs(0, uv);
            Vector3[] at = v.Select(p => p * Large + Sit).ToArray(), out_ = m.ToArray(); var mesh = new Mesh { vertices = at, normals = out_, uv = uv.ToArray(), subMeshCount = d.subMeshCount };
            for (int s = 0; s < d.subMeshCount; s++) { var sub = d.GetSubMesh(s); using var t = new NativeArray<int>(sub.indexCount, Allocator.Temp); d.GetIndices(t, s); mesh.SetTriangles(t.ToArray(), s); }
            mesh.RecalculateBounds(); mesh.RecalculateTangents(); mesh.AddBlendShapeFrame("In", 100f, at.Select(p => new Vector3(0f, Mathf.Max(0f, 0.012f - p.y), 0f)).ToArray(), null, null); mesh.AddBlendShapeFrame("Puff", 100f, out_.Select((q, i) => at[i].y < 0.09f ? q * 0.014f : Vector3.zero).ToArray(), null, null); return mesh;
        }

        private static Mesh Skinned(Mesh from, SkinnedMeshRenderer on, MiniGameLanding l)
        {
            Mesh m = Build(from); Matrix4x4[] binds = on.sharedMesh.bindposes; Animator body = on.GetComponentInParent<Animator>(true); int Of(HumanBodyBones b) => Array.IndexOf(on.bones, body.GetBoneTransform(b));
            int lf = Of(HumanBodyBones.LeftFoot), rf = Of(HumanBodyBones.RightFoot), ls = Of(HumanBodyBones.LeftLowerLeg), rs = Of(HumanBodyBones.RightLowerLeg); m.name = "Skates_" + on.sharedMesh.name; if (!l.Check(lf >= 0 && rf >= 0 && ls >= 0 && rs >= 0, $"{m.name}: feet {lf}, {rf} and shins {ls}, {rs}")) return null;
            float left = Mathf.Sign(binds[lf].inverse.GetColumn(3).x);
            m.boneWeights = m.vertices.Select(p => { bool l_ = p.x * left > 0f; float shin = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(CuffFrom, CuffTo, p.y)); return new BoneWeight { boneIndex0 = l_ ? lf : rf, weight0 = 1f - shin, boneIndex1 = l_ ? ls : rs, weight1 = shin }; }).ToArray();
            m.bindposes = binds; return Keep(m, m.name);
        }

        /// <summary>In the same asset when made again: MeshPile's own keeping leaves out bones and shapes.</summary>
        private static Mesh Keep(Mesh m, string name)
        {
            string path = MeshPile.Folder + "Skates/" + name + ".asset"; var have = AssetDatabase.LoadAssetAtPath<Mesh>(path); if (have == null) { AssetDatabase.CreateAsset(m, path); return m; }
            EditorUtility.CopySerialized(m, have); have.name = name; EditorUtility.SetDirty(have); Object.DestroyImmediate(m); return have;
        }
    }
}
#endif
