#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0294: the rooms' first looks (ZoneReveal + RoomReveal): the living room's blanket fort and its Colour Corner, and
    /// the garden's way home to the bedroom window. Each is an object under its zone with three camera keys (its children,
    /// in order: move and turn them in the editor to re-shoot it). Remade on every run (its own objects only). The hallway
    /// has none on purpose: its first run is a Flat Zone that takes the camera itself.
    /// </summary>
    public static class ZoneRevealBuilder
    {
        private const string Tag = "[ZoneReveals]";

        private sealed class Shot
        {
            public string name, zone, parent, id;
            public float duration, near;   // near: it waits until he is this close to what the last key looks at (0: anywhere in the zone)
            public Vector3[] from, at;
        }

        private static readonly Shot[] Shots =
        {
            new Shot
            {
                name = "Reveal_LivingRoom (D-0294)", zone = "downstairs", parent = "Environment/Zones/Downstairs", id = "reveal:downstairs", duration = 3.5f, near = 60f,
                from = new[] { new Vector3(290f, -95f, 20f), new Vector3(325f, -118f, -95f), new Vector3(352f, -138f, -138f) },
                at = new[] { new Vector3(365f, -145f, -185f), new Vector3(365f, -150f, -185f), new Vector3(365f, -152f, -200f) },
            },
            new Shot
            {
                name = "Reveal_Garden (D-0294)", zone = "garden", parent = "Environment/Zones/R0_Outside", id = "reveal:garden", duration = 4f,
                from = new[] { new Vector3(330f, -40f, 560f), new Vector3(170f, -60f, 450f), new Vector3(80f, -20f, 300f) },
                at = new[] { new Vector3(20f, -40f, 200f), new Vector3(30f, -60f, 240f), new Vector3(0f, 40f, 140f) },
            },
        };

        [MenuItem("Shift Jam/House/Land Zone Reveals (D-0294)")]
        private static void LandMenu() => Debug.Log(Land(SceneManager.GetActiveScene()));

        /// <summary>Makes (or remakes) the reveals in the open scene and marks it changed (the caller saves).</summary>
        public static string Land(Scene scene)
        {
            var b = new StringBuilder();
            foreach (Shot s in Shots)
            {
                Transform parent = Objectives.Resolve(scene, s.parent);
                if (parent == null) { b.AppendLine($"{Tag} {s.name}: NOT made, no {s.parent}"); continue; }
                Transform old = parent.Find(s.name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var go = new GameObject(s.name);
                go.transform.SetParent(parent, false);
                for (int i = 0; i < s.from.Length; i++)
                {
                    var key = new GameObject("Key" + (i + 1)).transform;
                    key.SetParent(go.transform, false);
                    key.position = s.from[i];
                    key.rotation = Quaternion.LookRotation(s.at[i] - s.from[i]);
                }
                var reveal = go.AddComponent<RoomReveal>();
                var so = new SerializedObject(reveal);
                so.FindProperty("id").stringValue = s.id;
                so.FindProperty("duration").floatValue = s.duration;
                so.FindProperty("handBack").floatValue = 1f;
                so.ApplyModifiedPropertiesWithoutUndo();
                var trigger = go.AddComponent<ZoneReveal>();
                var t = new SerializedObject(trigger);
                t.FindProperty("zone").stringValue = s.zone;
                t.FindProperty("place").vector3Value = s.at[s.at.Length - 1]; t.FindProperty("near").floatValue = s.near;
                t.ApplyModifiedPropertiesWithoutUndo();
                b.AppendLine($"{Tag} {s.name}: {s.from.Length} keys, zone '{s.zone}', {s.duration} s, once per slot as '{s.id}'.");
            }
            EditorSceneManager.MarkSceneDirty(scene);
            return b.ToString();
        }
    }
}
#endif
