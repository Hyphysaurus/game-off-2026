#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands dress alike in the bedroom (D-0492). Re-run safe: replaces its own root.</summary>
    public static class DressLander
    {
        private const string Folk = "Assets/_Imports/ithappy/Funny_Characters/Prefabs/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Size = 2.2f;
        private static readonly string[] Names = { "Hat", "Glasses", "Moustache", "Colour" };
        private static readonly string[][] Choices =
        {
            new[] { "Hats/Hat_068", "Hats/Hat_091", "Hats/Hat_048", "Hats/Hat_071", "Hats/Hat_051", "Hats/Hat_022" },
            new[] { "", "Glasses/Glasses_004", "Glasses/Glasses_001", "Glasses/Glasses_012" },
            new[] { "", "Mustache/Mustache_Black_010", "Mustache/Mustache_White_008" },
            new[] { "Body/Body_Red_001", "Body/Body_Blue_001", "Body/Body_Yellow_001", "Body/Body_White_001", "Body/Body_Orange_001", "Body/Body_Brown_001" }
        };

        [MenuItem("Shift Jam/Mini Games/Land Dress Alike (D-0492)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Dress");
            if (!l.Open("Dress Alike (D-0492)")) return;
            var s = l.Settings<DressSettings>(DressSettings.ResourceName);
            l.Cue(s, "change", Sfx + "Props/Paper_Rustle_v1.wav"); l.Cue(s, "good", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "bad", Sfx + "UI/Error_v3.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Dress alike", "Bedroom");
            l.Root.position = l.Free(new Vector3(60f, 0f, -60f), new Vector2(6f, 4.5f), 9f, 130f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Transform step = l.Block("Step", l.Root); step.localPosition = new Vector3(0f, 0.3f, 0.6f); step.localScale = new Vector3(11f, 0.6f, 3.6f); var solid = l.Child("Solid", l.Root, o + new Vector3(0f, 0.3f, 0.6f), Quaternion.identity).gameObject.AddComponent<BoxCollider>(); solid.size = new Vector3(11f, 0.6f, 3.6f);
            Transform Person(string name, float x)
            {
                Transform p = l.Child(name, l.Root, o + new Vector3(x, 0.6f, 0.6f), Quaternion.Euler(0f, 180f, 0f)); p.localScale = Vector3.one * Size;
                for (int i = 0; i < Choices.Length; i++)
                {
                    Transform slot = l.Child(Names[i], p, p.position, p.rotation); slot.localScale = Vector3.one; foreach (string path in Choices[i])
                    {
                        if (path == "") { Transform none = l.Child("Nothing", slot, slot.position, slot.rotation); none.localScale = Vector3.one; continue; }
                        GameObject g = l.Place(Folk + path + ".prefab", slot); if (g == null) return null; foreach (Component c in g.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Animator || c is MonoBehaviour)) Object.DestroyImmediate(c); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity;
                        if (i == 3) foreach (Transform b in g.GetComponentsInChildren<Transform>()) if (b.name == "LeftArm" || b.name == "RightArm") b.Rotate(slot.TransformDirection(Vector3.forward), b.name == "LeftArm" ? 68f : -68f, Space.World);
                    }
                }
                return p;
            }
            Transform guest = Person("Guest", -2.7f), doll = Person("Doll", 2.7f); if (guest == null || doll == null) { l.Finish(); return; } int[] many = Choices.Select(c => c.Length).ToArray();
            Material red = l.Paint("BullCurtain", new Color(0.62f, 0.1f, 0.16f), 0.15f), gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); Transform curtain = l.Child("Curtain", l.Root, o + new Vector3(-2.7f, 0.6f, -1.1f), Quaternion.identity); for (int i = 0; i < 7; i++) { GameObject fold = GameObject.CreatePrimitive(PrimitiveType.Cylinder); fold.name = "Fold"; Object.DestroyImmediate(fold.GetComponent<Collider>()); fold.transform.SetParent(curtain, false); fold.transform.localPosition = new Vector3((i - 3f) * 0.6f, 2.9f, i % 2 * 0.1f); fold.transform.localScale = new Vector3(0.72f, 2.9f, 0.4f); fold.GetComponent<MeshRenderer>().sharedMaterial = red; }
            Transform pointer = l.Child("Pointer", l.Root, o + new Vector3(2.7f, 2f, -0.6f), Quaternion.identity); foreach (float x in new[] { -1f, 1f }) { GameObject tip = GameObject.CreatePrimitive(PrimitiveType.Cube); tip.name = "Tip"; Object.DestroyImmediate(tip.GetComponent<Collider>()); tip.transform.SetParent(pointer, false); tip.transform.localPosition = new Vector3(x * 1.75f, 0f, 0f); tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f); tip.transform.localScale = new Vector3(0.42f, 0.42f, 0.1f); tip.GetComponent<MeshRenderer>().sharedMaterial = gold; }

            Vector3 eye = o + new Vector3(0f, 4.6f, -13f), look = o + new Vector3(0f, 3.1f, 0.6f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look - eye)); Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = new Vector3(0f, 2.5f, 0f); area.size = new Vector3(12f, 5f, 8f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>();
            var game = spot.gameObject.AddComponent<DressGame>(); l.Set(game, ("session", session), ("view", view), ("guest", guest), ("doll", doll), ("curtain", curtain), ("curtainUp", 7f), ("pointer", pointer)); var so = new SerializedObject(game); SerializedProperty h = so.FindProperty("heights"); float[] high = { 5.4f, 4.35f, 3.75f, 2.2f }; h.arraySize = 4; for (int i = 0; i < 4; i++) h.GetArrayElementAtIndex(i).floatValue = high[i]; so.ApplyModifiedPropertiesWithoutUndo();

            string[] names = { "remembers well", "now and then forgets a piece", "remembers the hat and the colour", "picks anything" }; float[][] keeps = { new[] { 0.99f, 0.99f, 0.99f, 0.99f }, new[] { 0.95f, 0.9f, 0.9f, 0.97f }, new[] { 1f, 0f, 0f, 1f }, new[] { 0f, 0f, 0f, 0f } };
            for (int k = 0; k < 4; k++) { int star = 0; float n = 0f; for (int seed = 0; seed < 300; seed++) { var run = new DressRun(s, many, seed); var dice = new System.Random(seed + 4); while (!run.Over) { run.Tick(0.05f); if (run.Now != DressRun.Phase.Dress) continue; for (int i = 0; i < 4; i++) { int want = dice.NextDouble() < keeps[k][i] ? run.Guest[i] : dice.Next(many[i]); run.Change(i, want - run.Mine[i]); } run.Done(); } n += run.Round / 300f; if (run.Now == DressRun.Phase.Won) star++; } l.Say($"{names[k]}: the star {star} of 300, {n:F1} guests"); if (k == 0) l.Check(star >= 285, "a good memory wins the star"); if (k > 1) l.Check(star <= 15, "half of it does not"); }
            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, look - Vector3.forward * 2f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            void Show(int[] a, int[] b, float up, string name) { DressGame.Wear(guest, a); DressGame.Wear(doll, b); curtain.position = o + new Vector3(-2.7f, 0.6f + up, -1.1f); l.Picture(name, eye, look, s.fieldOfView); } Show(new[] { 0, 1, 1, 0 }, new[] { 1, 2, 2, 1 }, 7f, "dress_a"); Show(new[] { 2, 3, 0, 2 }, new[] { 3, 3, 0, 4 }, 7f, "dress_b"); Show(new[] { 4, 0, 1, 3 }, new[] { 5, 1, 2, 5 }, 0f, "dress_c"); DressGame.Wear(guest, new[] { 0, 1, 1, 0 }); DressGame.Wear(doll, new[] { 2, 0, 0, 1 }); curtain.position = o + new Vector3(-2.7f, 0.6f, -1.1f); pointer.gameObject.SetActive(false); l.Picture("dress_room", o + new Vector3(-16f, 9f, -18f), o + Vector3.up * 2f, 60f); l.Finish();
        }
    }
}
#endif
