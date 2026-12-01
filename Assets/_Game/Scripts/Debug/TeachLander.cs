#if UNITY_EDITOR
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0368: the first teaching beats, as assets in Data/Teach, and their moments in Greybox: an object "Teaching (D-0368)"
    /// holding the moments that are not tied to a place (after the opening, after moving, on the game's events), and a
    /// TeachNearby on the flashlight (E to use). Re-run safe: an existing beat asset keeps his words (only made when
    /// missing); the scene's moments are made again. All words PLACEHOLDERS. Shift Jam > Teach > Land Teaching Beats (D-0368).
    /// </summary>
    public static class TeachLander
    {
        private const string Tag = "[Teach]";
        private const string Folder = "Assets/_Game/Data/Teach";
        private const string RootName = "Teaching (D-0368)";

        [MenuItem("Shift Jam/Teach/Land Teaching Beats (D-0368)")]
        public static void Land()
        {
            var log = new StringBuilder();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Game/Scenes/Greybox.unity") scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            else if (scene.isDirty && !Application.isBatchMode) { Debug.LogWarning($"{Tag} Greybox has unsaved changes: nothing done."); return; }
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Game/Data", "Teach");

            TeachBeat move = Beat("move", TeachBeat.Voice.Tip, "Move", "<b>WASD</b> move   <b>Mouse</b> look around", 1.5f, log);
            TeachBeat jump = Beat("jump-run", TeachBeat.Voice.Tip, "Jump and run", "<b>Space</b> jump   hold <b>Shift</b> to run", 0.5f, log);
            TeachBeat use = Beat("use", TeachBeat.Voice.Tip, "Use things", "<b>E</b> picks things up and uses them", 0.3f, log);
            TeachBeat next = Beat("whats-next", TeachBeat.Voice.Tip, "What next?", "Hold <b>Tab</b> to see what to do next", 2f, log);
            TeachBeat chart = Beat("sticker-chart", TeachBeat.Voice.Tip, "Your stars", "<b>Esc</b> then <b>Sticker Chart</b>: every star found, and the ones still hiding", 3f, log);
            TeachBeat guns = Beat("two-guns", TeachBeat.Voice.Tip, "Two guns", "<b>1</b>-<b>4</b> switch   <b>X</b> put away   <b>Z</b> drop", 1f, log);
            TeachBeat monster = Beat("first-monster", TeachBeat.Voice.Toy, "", "Eek! What is THAT? ...maybe light scares it?", 0.4f, log);

            GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName);
            root.AddComponent<TeachAfterOpening>().SetBeat(move);
            root.AddComponent<TeachAfterMoving>().SetBeat(jump);
            Add(root, next, TeachOnEvent.Moment.StepDone, 1);
            Add(root, chart, TeachOnEvent.Moment.StarAwarded, 1);
            Add(root, guns, TeachOnEvent.Moment.WeaponTaken, 2);
            Add(root, monster, TeachOnEvent.Moment.MonsterSpotted, 1);

            // E to use: on the flashlight (the first thing to take), its old moment replaced
            Flashlight lamp = Object.FindObjectsByType<Flashlight>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            if (lamp != null)
            {
                foreach (TeachNearby n in lamp.GetComponents<TeachNearby>()) Object.DestroyImmediate(n);
                lamp.gameObject.AddComponent<TeachNearby>().SetBeat(use);
                EditorUtility.SetDirty(lamp.gameObject);
                log.AppendLine($"{Tag} E-to-use on the flashlight '{lamp.name}'");
            }
            else log.AppendLine($"{Tag} NOT: no flashlight for the E beat");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            log.AppendLine($"{Tag} LANDED: 7 beats in {Folder}, their moments in '{RootName}' and on the flashlight.");
            Debug.Log(log.ToString());
        }

        private static void Add(GameObject root, TeachBeat beat, TeachOnEvent.Moment moment, int count)
        {
            var t = root.AddComponent<TeachOnEvent>();
            t.SetBeat(beat);
            var so = new SerializedObject(t);
            so.FindProperty("moment").enumValueIndex = (int)moment;
            so.FindProperty("count").intValue = count;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The beat asset, made only when missing (his words, once edited, are never overwritten).</summary>
        private static TeachBeat Beat(string id, TeachBeat.Voice voice, string title, string words, float delay, StringBuilder log)
        {
            string path = $"{Folder}/Teach_{id}.asset";
            var beat = AssetDatabase.LoadAssetAtPath<TeachBeat>(path);
            if (beat != null) return beat;
            beat = ScriptableObject.CreateInstance<TeachBeat>();
            beat.id = id; beat.voice = voice; beat.title = title; beat.words = words; beat.delay = delay;
            AssetDatabase.CreateAsset(beat, path);
            log.AppendLine($"{Tag} beat '{id}' made");
            return beat;
        }
    }
}
#endif
