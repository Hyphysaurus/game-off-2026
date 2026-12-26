#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// Stands the first neighbours on the street (toy sized, like the house characters), each by its place, under one
    /// root in the Street scene. Run again, it leaves anyone already standing alone, so words and places changed by hand
    /// stay. All names and lines are placeholders for him to rewrite.
    /// </summary>
    public static class StreetNeighbours
    {
        private const string House = "Assets/_Game/Scenes/Greybox.unity", Street = "Assets/_Game/Scenes/House/Street.unity";
        private const string Root = "Street Neighbours";
        private const float Height = 1.8f, From = -60f;

        private struct Neighbour
        {
            public string name, colour, doneStar, hat;
            public int seed;
            public float speed;
            public Vector2[] stops;
            public string[] lines, done;
        }

        private static readonly Neighbour[] All =
        {
            new Neighbour { name = "Yard Seller", seed = 21, colour = "Yellow", speed = 1.6f, doneStar = "street-spring",
                stops = new[] { new Vector2(2160f, 364f), new Vector2(2160f, 352f) },
                lines = new[] { "Everything must go. Even the chest that bites.", "Those shoes on the table have a bit of spring left in them.", "Up the trampoline, across the table, up the games." },
                done = new[] { "You got all the way up! Nobody has bought a thing, but what a show." } },
            new Neighbour { name = "Lemonade Kid", seed = 34, colour = "Orange", speed = 2.2f, doneStar = "street-lemon",
                stops = new[] { new Vector2(1955f, 578f), new Vector2(1955f, 596f) },
                lines = new[] { "Lemonade! Fresh-ish!", "I spilled some. Watch your feet.", "Something shiny is up at the stand." },
                done = new[] { "You found it. Lemonade's still a coin, though." } },
            new Neighbour { name = "Private Plastic", hat = "Hat_086", seed = 55, colour = "Green", speed = 2.6f, doneStar = "street-dog",
                stops = new[] { new Vector2(2112f, -42f), new Vector2(2112f, -8f) },
                lines = new[] { "Halt! The enemy sleeps by that kennel.", "One of us has to get past it. I nominate you.", "Quietly, soldier." },
                done = new[] { "You walked right past the beast. Promotion." } },
            new Neighbour { name = "Bin Collector", hat = "Hat_029", seed = 71, colour = "Blue", speed = 2.4f, doneStar = "street-roof",
                stops = new[] { new Vector2(1784f, -140f), new Vector2(1814f, -140f), new Vector2(1844f, -140f) },
                lines = new[] { "Bin day. Same as yesterday, I think.", "Something is glinting on top of my lorry. Not my job.", "There's a way up if you can reach the cable." },
                done = new[] { "You went on the lorry. I didn't see anything." } },
        };

        [MenuItem("Shift Jam/Characters/Place Street Neighbours")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            HouseCharacterPieces.MakeController(HouseCharacterPieces.MakeClips());
            EditorSceneManager.OpenScene(House, OpenSceneMode.Single);
            Scene street = EditorSceneManager.OpenScene(Street, OpenSceneMode.Additive);
            Physics.SyncTransforms();

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HouseCharacterPieces.PrefabPath);
            GameObject root = null;
            foreach (GameObject r in street.GetRootGameObjects()) if (r.name == Root) root = r;
            if (root == null) { root = new GameObject(Root); SceneManager.MoveGameObjectToScene(root, street); }

            var report = new StringBuilder("[StreetNeighbours]");
            foreach (Neighbour n in All)
            {
                if (root.transform.Find(n.name) != null) { report.Append("\n" + n.name + ": already there, left alone"); continue; }
                var stops = new List<Vector3>();
                foreach (Vector2 s in n.stops)
                {
                    bool hit = Physics.Raycast(new Vector3(s.x, From, s.y), Vector3.down, out RaycastHit ground, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    stops.Add(hit ? ground.point : new Vector3(s.x, ArriveLevel, s.y));
                    report.Append("\n" + n.name + " stop " + stops[stops.Count - 1].ToString("F1") + " on " + (hit ? ground.collider.name : "NOTHING"));
                }
                for (int i = 0; i < stops.Count; i++)
                {
                    Vector3 a = stops[i], b = stops[(i + 1) % stops.Count];
                    if (Physics.CapsuleCast(a + Vector3.up * 0.6f, a + Vector3.up * 1.4f, 0.45f, (b - a).normalized, out RaycastHit block, Vector3.Distance(a, b), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        report.Append("\n" + n.name + " WAY BLOCKED by " + block.collider.name);
                }

                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, street);
                go.name = n.name;
                go.transform.SetParent(root.transform, true);
                go.transform.position = stops[0];
                go.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // toward the road

                var body = go.GetComponent<CharacterBody>();
                body.WearRolled(n.seed, null, n.colour);
                if (n.hat != null)
                {
                    CharacterLook look = body.Look;
                    look.Set(CharacterSlot.Hat, n.hat);
                    look.Set(CharacterSlot.Hair, "");
                    look.Set(CharacterSlot.Glasses, "");
                    body.Wear(look);
                    var dress = new SerializedObject(body);
                    dress.FindProperty("lookText").stringValue = look.ToText();
                    dress.ApplyModifiedPropertiesWithoutUndo();
                }
                float tall = go.GetComponent<CharacterBody>().Height;
                if (tall > 0.01f) go.transform.localScale *= Height / tall;

                var character = new SerializedObject(go.GetComponent<HouseCharacter>());
                character.FindProperty("characterName").stringValue = n.name;
                Words(character.FindProperty("lines"), n.lines);
                Words(character.FindProperty("doneLines"), n.done);
                character.FindProperty("doneStar").stringValue = n.doneStar;
                character.FindProperty("sayStep").boolValue = false;
                character.ApplyModifiedPropertiesWithoutUndo();

                go.AddComponent<Rigidbody>().isKinematic = true;
                var stroll = new SerializedObject(go.AddComponent<CharacterStroll>());
                SerializedProperty list = stroll.FindProperty("stops");
                list.arraySize = stops.Count;
                for (int i = 0; i < stops.Count; i++) list.GetArrayElementAtIndex(i).vector3Value = stops[i];
                stroll.FindProperty("speed").floatValue = n.speed;
                stroll.ApplyModifiedPropertiesWithoutUndo();
                foreach (Component c in go.GetComponents<Component>()) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
                PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
                report.Append("\n" + n.name + " wears " + body.LookText);
            }
            EditorSceneManager.MarkSceneDirty(street);
            EditorSceneManager.SaveScene(street);
            Debug.Log(report.ToString());
            EditorSceneManager.OpenScene(House, OpenSceneMode.Single);
        }

        private const float ArriveLevel = -146f;

        private static void Words(SerializedProperty list, string[] words)
        {
            list.arraySize = words.Length;
            for (int i = 0; i < words.Length; i++) list.GetArrayElementAtIndex(i).stringValue = words[i];
        }
    }
}
#endif
