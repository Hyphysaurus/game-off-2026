#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShiftJam
{
    /// <summary>
    /// Shift Jam > House > Land Wall Art (D-0268): one URP decal per row of Resources/WallArt under Room/WallArt, each
    /// with its own material under Art/WallArt (URP's decal shader graph, its picture as Base_Map). Every run replaces
    /// the last one's; the open scene is marked changed, never opened or saved (Ctrl+S keeps it). Replaces D-0260's
    /// hand-placed GraffitiShift (removed here when found).
    /// </summary>
    public static class WallArtBuilder
    {
        const string Tag = "[Wall Art D-0268]";
        const string AssetPath = "Assets/_Game/Resources/" + WallArtSettings.ResourceName + ".asset";
        const string MatFolder = "Assets/_Game/Art/WallArt";
        const string DecalShader = "Packages/com.unity.render-pipelines.universal/Shaders/Decal.shadergraph";
        const string RootName = "WallArt";
        const string OldDecalPath = "Room/Bedroom/GraffitiShift (D-0260)";

        [MenuItem("Shift Jam/House/Land Wall Art (D-0268)")]
        public static void Land()
        {
            var log = new StringBuilder(Tag + "\n");
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning(Tag + " NOT run: stop Play first."); return; }
            GameObject room = GameObject.Find("Room");
            if (room == null) { Debug.LogWarning(Tag + " NOT run: no Room in the open scene (open Greybox)."); return; }
            WallArtSettings s = AssetDatabase.LoadAssetAtPath<WallArtSettings>(AssetPath);
            if (s == null) { s = FirstAsset(log); if (s == null) { Debug.LogWarning(log.ToString()); return; } }
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(DecalShader);
            if (shader == null) { Debug.LogWarning(Tag + " NOT run: URP's decal shader graph is not found."); return; }

            GameObject old = GameObject.Find(OldDecalPath);
            if (old != null) { Object.DestroyImmediate(old); log.AppendLine("removed the hand-placed " + OldDecalPath); }
            Transform rootT = room.transform.Find(RootName);
            if (rootT != null) Object.DestroyImmediate(rootT.gameObject);
            var root = new GameObject(RootName).transform;
            root.SetParent(room.transform, false);
            WorkshopPieces.EnsureFolder(MatFolder);

            foreach (WallArtSettings.Piece p in s.pieces)
            {
                if (p == null || !p.on) continue;
                if (p.picture == null || p.wallFaces.sqrMagnitude < 1e-6f) { log.AppendLine("NOT placed " + p.id + ": no picture or no wall way"); continue; }
                Material mat = MaterialFor(p, shader);
                var go = new GameObject(p.id);
                go.transform.SetParent(root, false);
                Vector3 into = -p.wallFaces.normalized;
                go.transform.SetPositionAndRotation(p.at - into * (p.depth * 0.5f), Quaternion.LookRotation(into, Vector3.up));
                var d = go.AddComponent<DecalProjector>();
                d.material = mat;
                float high = p.width * p.picture.height / Mathf.Max(1f, p.picture.width);
                d.size = new Vector3(p.width, high, p.depth);
                d.pivot = new Vector3(0f, 0f, p.depth * 0.5f);
                log.AppendLine($"{p.id}: {p.width:F0} x {high:F1} at {p.at}, facing {p.wallFaces}");
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(room.scene);
            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString());
        }

        static Material MaterialFor(WallArtSettings.Piece p, Shader shader)
        {
            string path = MatFolder + "/" + p.id + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader) { name = p.id }; AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            mat.SetTexture("Base_Map", p.picture);
            if (mat.HasProperty("Normal_Blend")) mat.SetFloat("Normal_Blend", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>The asset made the first time, with his graffiti over the bed (D-0260's place and size).</summary>
        static WallArtSettings FirstAsset(StringBuilder log)
        {
            var s = ScriptableObject.CreateInstance<WallArtSettings>();
            s.pieces = new[]
            {
                new WallArtSettings.Piece
                {
                    id = "GraffitiShift", on = true,
                    picture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Resources/Titles/title_shift_wide.png"),
                    at = new Vector3(130f, 72f, 0f), wallFaces = Vector3.left, width = 90f, depth = 8f,
                },
            };
            AssetDatabase.CreateAsset(s, AssetPath);
            log.AppendLine("made " + AssetPath + " (his graffiti SHIFT over the bed, as D-0260 placed it)");
            return s;
        }
    }
}
#endif
