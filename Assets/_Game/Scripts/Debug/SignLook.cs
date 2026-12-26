#if UNITY_EDITOR
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0609, his "in world signage ... do a pass so that its cohesive with the rest of our design": one look for every sign in the world.
    /// Rounded letters (Fredoka, what most of the world already wears), cream on a deep purple plate, the first line and the keys in gold:
    /// the HUD's colours. Words with no plate behind them get a dark outline instead. Words in Unity's own default letters are what it
    /// looks for, and the plates that were brown card. Mini-game boards keep their own colours.
    /// Menu: Shift Jam > Signs > Give Every Sign The One Look. Safe to run again. It changes the open scenes and the two weapon prefabs,
    /// and saves the prefabs only: saving the scene is yours.
    /// </summary>
    public static class SignLook
    {
        public const string FontPath = "Assets/_Game/Resources/HUD/Fredoka SDF.asset", PlatePath = "Assets/_Game/Data/SignPlate.mat";
        private const string OldCardPath = "Assets/_Game/Data/SignCard.mat", LoosePath = "Assets/_Game/Data/SignWordsLoose.mat", TwoFacedPath = "Assets/_Game/Data/SignWordsTwoFaced.mat";
        private static readonly string[] Prefabs = { "Assets/_Game/Prefabs/Pieces/Weapons/WeaponBench.prefab", "Assets/_Game/Prefabs/Pieces/Weapons/SupplyCrate.prefab" };
        private static readonly Color Paper = new Color(0.15f, 0.16f, 0.2f);

        [MenuItem("Shift Jam/Signs/Give Every Sign The One Look")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("SignLook: stop Play first; nothing was changed."); return; }
            var log = new StringBuilder(); int n = 0;
            foreach (string path in Prefabs)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                int done = 0; foreach (TextMeshPro t in root.GetComponentsInChildren<TextMeshPro>(true)) if (Dress(t, log)) done++;
                if (done > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root); n += done;
            }
            foreach (TextMeshPro t in Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (Dress(t, log)) { n++; EditorUtility.SetDirty(t); EditorSceneManager.MarkSceneDirty(t.gameObject.scene); }
            Debug.Log("SignLook: " + n + " signs changed.\n" + log);
        }

        private static bool Dress(TextMeshPro t, StringBuilder log)
        {
            Transform holder = t.transform.parent; string on = holder != null ? holder.name : "";
            bool plaque = t.name.StartsWith("Plaque"), plain = t.font != null && t.font.name.StartsWith("LiberationSans");
            bool card = holder != null && Plate(holder);
            if (!plaque && !plain && !card) return false;
            t.font = Font;   // first: it brings its own material along
            Vector3 size = t.transform.lossyScale;   // the race gates' numbers were pulled wide with their beam
            if (size.x > size.y * 1.5f) { Vector3 own = t.transform.localScale; own.x *= size.y / size.x; t.transform.localScale = own; EditorUtility.SetDirty(t.transform); }
            if (plaque) { t.fontSharedMaterial = Words(TwoFacedPath, true); t.color = PixelKit.Gold; }
            else if (card || on.Contains("Instructions")) { t.color = PixelKit.Cream; t.text = Gilded(t.text); }
            else if (t.name == "Sign") { t.fontSharedMaterial = Words(LoosePath, false); t.color = PixelKit.Cream; }
            else if (t.name == "Title" || t.name == "Words") t.color = Paper;   // printed on paper: the house map, the maths books
            log.AppendLine("  " + on + "/" + t.name + ": " + t.text.Replace("\n", " / "));
            return true;
        }

        /// <summary>The brown card behind it, if it had one, is the shared plate from now on. True: there is a plate.</summary>
        private static bool Plate(Transform holder)
        {
            if (!holder.name.StartsWith("Sign_") && holder.name != "StuntSign" && !holder.name.Contains("Instructions")) return false;   // a mini game's "Card" is a playing card
            bool any = false;
            foreach (Transform c in holder)
            {
                if ((c.name != "Card" && c.name != "Sign board") || !c.TryGetComponent(out MeshRenderer r)) continue;
                any = true; if (r.sharedMaterial != PlateLook) { r.sharedMaterial = PlateLook; EditorUtility.SetDirty(r); }
            }
            return any;
        }

        /// <summary>The first of several lines and every single key in gold.</summary>
        private static string Gilded(string text)
        {
            if (text.Contains("<color=")) return text;
            string gold = "<color=#" + ColorUtility.ToHtmlStringRGB(PixelKit.Gold) + ">";
            text = Regex.Replace(text, "<b>([A-Z])</b>", gold + "<b>$1</b></color>");
            int end = text.IndexOf('\n');
            return end > 0 ? gold + text.Substring(0, end) + "</color>" + text.Substring(end) : text;
        }

        public static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        public static Material PlateLook
        {
            get
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(PlatePath); if (m != null) return m;
                m = new Material(AssetDatabase.LoadAssetAtPath<Material>(OldCardPath)); m.SetColor("_BaseColor", PixelKit.Deep);
                AssetDatabase.CreateAsset(m, PlatePath); return m;
            }
        }

        /// <summary>The letters with a dark outline. <paramref name="oneSided"/>: not seen from behind, for a plaque with words on both sides.</summary>
        private static Material Words(string path, bool oneSided)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m != null) return m;
            m = new Material(Font.material); m.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f); m.SetColor(ShaderUtilities.ID_OutlineColor, PixelKit.Ink); m.EnableKeyword("OUTLINE_ON");
            m.SetFloat("_CullMode", oneSided ? 2f : 0f);
            AssetDatabase.CreateAsset(m, path); return m;
        }
    }
}
#endif
