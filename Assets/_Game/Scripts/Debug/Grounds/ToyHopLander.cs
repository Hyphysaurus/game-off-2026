#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0598: the garden's trampoline threw a kid and nobody else, so a toy that came down on it from high up was sent back to its flag, off the
    /// one thing in the garden that looks soft. It has a second pad now: a toy hops on it, and lands softly after each hop. (Too low for the balcony: that
    /// stays the kid's way.) The grounds' builder calls ForToys too.</summary>
    public static class ToyHopLander
    {
        private const float High = 9f;

        [MenuItem("Shift Jam/House/Garden/A Toy Hops On The Trampoline (D-0598)")]
        public static void Land()
        {
            LaunchPad kid = Object.FindObjectsByType<LaunchPad>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(p => p.name == "Bounce" && p.transform.parent != null && p.transform.parent.name == "Climb" && !p.AnySize && p.RequiredSize == ShiftSize.Kid && p.transform.position.y < -60f);
            if (kid == null) { Debug.LogError("[Trampoline] no kid's pad called Bounce in the garden"); return; }
            LaunchPad toy = ForToys(kid.transform); EditorSceneManager.MarkSceneDirty(kid.gameObject.scene); EditorSceneManager.SaveScene(kid.gameObject.scene);
            Debug.Log($"[Trampoline] a toy hops {High} at {toy.transform.position:F0}, saved");
        }

        /// <summary>Makes a trampoline of the kit work (D-0636): a pad on its bed for a kid, <paramref name="high"/> of the kid's own units up, and the toy's hop. Again: the same two pads.</summary>
        internal static Bounds Bounces(GameObject tramp, float high, bool soft)
        {
            Bounds b = GroundsKit.BoundsOf(tramp); Transform was = tramp.transform.parent.Find("Bounce"); GameObject bed = was != null ? was.gameObject : new GameObject("Bounce");
            bed.transform.SetParent(tramp.transform.parent, false); bed.transform.SetPositionAndRotation(new Vector3(b.center.x, b.max.y + 2f, b.center.z), Quaternion.identity);
            var box = bed.GetComponent<BoxCollider>(); if (box == null) box = bed.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(b.size.x * 0.72f, 8f, b.size.z * 0.72f);
            LaunchPad pad = bed.GetComponent<LaunchPad>(); if (pad == null) pad = bed.AddComponent<LaunchPad>(); var so = new SerializedObject(pad);
            so.FindProperty("anySize").boolValue = false; so.FindProperty("requiredSize").intValue = (int)ShiftSize.Kid; so.FindProperty("height").floatValue = high; so.FindProperty("softLanding").boolValue = soft; so.FindProperty("visual").objectReferenceValue = tramp.transform;
            so.ApplyModifiedPropertiesWithoutUndo(); ForToys(bed.transform); return b;
        }

        [MenuItem("Shift Jam/House/Garden/Playground Trampolines Bounce (D-0636)")]
        public static void Playgrounds()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/Greybox.unity", OpenSceneMode.Single);
            var layout = AssetDatabase.FindAssets("t:GroundsLayout").Select(g => AssetDatabase.LoadAssetAtPath<GroundsLayout>(AssetDatabase.GUIDToAssetPath(g))).First(); int made = 0;
            foreach (Transform area in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("Playground ") && t.parent != null && t.parent.name.StartsWith("Grounds")))
            {
                Transform tramp = area.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith("trampoline")); if (tramp == null) continue;
                int i = int.Parse(area.name.Substring(11)) - 1; Bounds b = Bounces(tramp.gameObject, layout.playgrounds[i].bounce, true); made++;
                Debug.Log($"[Trampoline] {area.name}: a kid flies {layout.playgrounds[i].bounce} of its units, a toy hops {High}, bed at {b.center.x:F0}, {b.max.y:F0}, {b.center.z:F0}");
            }
            if (made == 0) { Debug.LogError("[Trampoline] FAILED: no trampoline in a playground"); return; }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); Debug.Log($"[Trampoline] {made} saved");
        }

        internal static LaunchPad ForToys(Transform bed)
        {
            Transform was = bed.parent.Find("Bounce (toy)"); GameObject g = was != null ? was.gameObject : new GameObject("Bounce (toy)"); g.transform.SetParent(bed.parent, false); g.transform.SetPositionAndRotation(bed.position, bed.rotation); g.layer = bed.gameObject.layer;
            var of = bed.GetComponent<BoxCollider>(); var box = g.GetComponent<BoxCollider>(); if (box == null) box = g.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = of.center; box.size = of.size; LaunchPad pad = g.GetComponent<LaunchPad>(); if (pad == null) pad = g.AddComponent<LaunchPad>();
            var to = new SerializedObject(pad); var from = new SerializedObject(bed.GetComponent<LaunchPad>()); to.FindProperty("anySize").boolValue = false; to.FindProperty("requiredSize").intValue = (int)ShiftSize.Toy; to.FindProperty("height").floatValue = High; to.FindProperty("softLanding").boolValue = true;
            to.FindProperty("visual").objectReferenceValue = from.FindProperty("visual").objectReferenceValue; to.FindProperty("squash").floatValue = 0.9f; to.ApplyModifiedPropertiesWithoutUndo(); return pad;   // a toy hardly dents it
        }
    }
}
#endif
