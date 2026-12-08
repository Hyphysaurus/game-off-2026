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
    /// D-0416: places the grip edges picked from the ledge survey (LedgeSurvey) into Greybox, measured, not by hand: each
    /// pick names an object and the survey finds its ledges again, so an edge sits exactly on the top it was measured on.
    /// Re-run safe: the root "Grip Edges (D-0416)" is made again each run. Also makes Resources/Ledge (LedgeSettings) if
    /// it is missing, for tuning in the Inspector.
    /// The picks (toy only; the life-size adult reaches the house's furniture with a jump, and no adult-scale climb is
    /// built yet): the veranda deck's edge from the lawn, the Claw Prize Shelf's header board, four books on the
    /// playroom bookshelf, the playroom safe (two pieces), the couch run's box; then (7 Dec) the bedroom step book, the
    /// bedside shuttle book, the fridge door, the window ramp and the playroom ramp. Every edge paints its own glow.
    /// </summary>
    public static class GripEdgeLander
    {
        private const string Tag = "[GripEdges]";
        private const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        private const string RootName = "Grip Edges (D-0416)";
        private const string SettingsPath = "Assets/_Game/Resources/Ledge.asset";
        private const string GlowFolder = "Assets/_Game/Resources/Ledge", GlowPath = GlowFolder + "/GripGlow.mat";
        private const string GlowShader = "Universal Render Pipeline/Particles/Unlit";

        private sealed class Pick
        {
            public string Name, Object;   // a readable name, and a part of the object's path (LedgeSurvey's 4-level path)
            public int Most = 1;          // the longest this many of its ledges
            public float Least = 1.5f;    // shorter than this (world units) is not placed
        }

        private static readonly Pick[] Picks =
        {
            new Pick { Name = "Veranda deck", Object = "Porch 2 (Veranda)/Deck", Most = 2, Least = 4f },
            new Pick { Name = "Claw Prize Shelf header", Object = "Claw Prize Shelf/Header board", Most = 2, Least = 2f },
            new Pick { Name = "Bookshelf, Book 11", Object = "R3_Playroom/Book_11" },
            new Pick { Name = "Bookshelf, Book 07", Object = "R3_Playroom/Book_07" },
            new Pick { Name = "Bookshelf, Book 05", Object = "R3_Playroom/Book_05" },
            new Pick { Name = "Bookshelf, Book 02", Object = "R3_Playroom/Book_02" },
            new Pick { Name = "Playroom safe", Object = "R3_Playroom/Safe", Most = 2 },
            new Pick { Name = "Couch run box", Object = "Couch run (D-0340)/box_001" },
            // His second list (7 Dec): the survey's clean edges skipped the first time. The paper blocks under the bed
            // were dropped: their outline is a ring of 0.8-long pieces, no straight edge to hold.
            new Pick { Name = "Bedroom step book", Object = "R1_Bedroom/Furniture/StepBook_2" },
            new Pick { Name = "Bedside shuttle book", Object = "Bedside (D-0310)/Shuttle book" },
            new Pick { Name = "Fridge door", Object = "Fridge_01/Fridge_01_Door_02", Least = 4f },
            new Pick { Name = "Window ramp", Object = "Garden Gameplay/Window Ramp" },
            new Pick { Name = "Playroom ramp", Object = "R3_Playroom/Ramp1" },
        };

        private static readonly string[] Unfit = { "soft", "moving", "unseen", "boundary" };

        [MenuItem("Shift Jam/Traversal/Land Grip Edges (D-0416)")]
        public static void LandMenu() => Debug.Log(Land());

        /// <summary>Headless: -executeMethod ShiftJam.GripEdgeLander.RunBatch</summary>
        public static void RunBatch()
        {
            string said = Land();
            Debug.Log(said);
            EditorApplication.Exit(said.Contains("LANDED") ? 0 : 1);
        }

        public static string Land()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} in Play: nothing done.";
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!Application.isBatchMode) return $"{Tag} Greybox is not the open scene: nothing done.";
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else if (scene.isDirty && !Application.isBatchMode) return $"{Tag} Greybox has unsaved changes in the editor: nothing done (save or revert them first).";

            var log = new StringBuilder();
            if (AssetDatabase.LoadAssetAtPath<LedgeSettings>(SettingsPath) == null)
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<LedgeSettings>(), SettingsPath);
                log.AppendLine($"{Tag} made {SettingsPath} (the defaults).");
            }

            log.AppendLine(MakeGlowMaterial());

            // Measured without the old edges in the way (they have no colliders, but a clean slate is plainer).
            GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (old != null) Object.DestroyImmediate(old);

            List<LedgeSurvey.Ledge> all = LedgeSurvey.Measure(out _, out _, out _, out string error, pictures: false, out _);
            if (error != null) return log + error;
            List<LedgeSurvey.Ledge> toy = all.Where(l => l.Size.Short == "toy" && !l.Flags.Any(f => Unfit.Contains(f)) && l.Owner != null).ToList();

            Transform root = new GameObject(RootName).transform;
            int placed = 0, missed = 0;
            foreach (Pick pick in Picks)
            {
                var mine = toy.Where(l => PathOf(l.Owner.transform).Contains(pick.Object) && l.Length >= pick.Least)
                    .OrderByDescending(l => l.Length).Take(pick.Most).ToList();
                if (mine.Count == 0) { missed++; log.AppendLine($"{Tag} MISSED {pick.Name}: no clean ledge of {pick.Least} or more on '{pick.Object}'."); continue; }
                int i = 0;
                foreach (LedgeSurvey.Ledge l in mine)
                {
                    l.Ends(out Vector3 a, out Vector3 b);
                    var go = new GameObject(mine.Count > 1 ? $"{pick.Name} {++i}" : pick.Name);
                    go.transform.SetParent(root, false);
                    var edge = go.AddComponent<GripEdge>();
                    edge.Shape(a, b, l.Out, GripEdge.Sizes.Toy);
                    placed++;
                    log.AppendLine($"{Tag} {go.name}: {l.Room}, length {edge.Length:0.0}, top {edge.Top:0.0}, rise {l.Rise:0.0} from below, hangs {Facing(l.Out)}, on {PathOf(l.Owner.transform)}");
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            log.AppendLine(saved && missed == 0
                ? $"{Tag} LANDED {placed} grip edges under '{RootName}', Greybox saved."
                : $"{Tag} {(saved ? "LANDED" : "NOT SAVED")} {placed} grip edges, {missed} pick(s) missed (see above).");
            return log.ToString();
        }

        /// <summary>The glow paint's material in Resources (a build carries its shader only if something saved uses it).
        /// Made once; set up again each run so a changed rule reaches it.</summary>
        public static string MakeGlowMaterial()
        {
            if (!AssetDatabase.IsValidFolder(GlowFolder)) AssetDatabase.CreateFolder("Assets/_Game/Resources", "Ledge");
            var m = AssetDatabase.LoadAssetAtPath<Material>(GlowPath);
            Shader shader = Shader.Find(GlowShader);
            if (shader == null) return $"{Tag} no shader '{GlowShader}': the paint is made at run time in the editor only.";
            bool made = m == null;
            if (made) { m = new Material(shader) { name = "GripGlow" }; AssetDatabase.CreateAsset(m, GlowPath); }
            else m.shader = shader;
            GripEdge.SetUpGlow(m);
            EditorUtility.SetDirty(m);
            AssetDatabase.SaveAssets();
            return $"{Tag} {(made ? "made" : "set up")} {GlowPath}.";
        }

        [MenuItem("Shift Jam/Traversal/Make Grip Glow Material (D-0416)")]
        public static void GlowMenu() => Debug.Log(MakeGlowMaterial());

        private static string Facing(Vector3 o) => Mathf.Abs(o.x) > Mathf.Abs(o.z) ? (o.x > 0f ? "east" : "west") : (o.z > 0f ? "north" : "south");

        private static string PathOf(Transform t)
        {
            var parts = new List<string>();
            for (Transform x = t; x != null && parts.Count < 4; x = x.parent) parts.Add(x.name);
            parts.Reverse();
            return string.Join("/", parts);
        }
    }
}
#endif
