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
            LaunchPad kid = Object.FindObjectsByType<LaunchPad>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(p => p.name == "Bounce" && !p.AnySize && p.RequiredSize == ShiftSize.Kid && p.transform.position.y < -60f);
            if (kid == null) { Debug.LogError("[Trampoline] no kid's pad called Bounce in the garden"); return; }
            LaunchPad toy = ForToys(kid.transform); EditorSceneManager.MarkSceneDirty(kid.gameObject.scene); EditorSceneManager.SaveScene(kid.gameObject.scene);
            Debug.Log($"[Trampoline] a toy hops {High} at {toy.transform.position:F0}, saved");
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
