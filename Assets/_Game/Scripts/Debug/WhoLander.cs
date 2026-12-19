#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands who is it? in the playroom (D-0487). Run GolfLander after it. Re-run safe: replaces its own root.</summary>
    public static class WhoLander
    {
        private const string Folk = "Assets/_Imports/ithappy/Funny_Characters/Prefabs/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Step = 2.7f, Size = 1.5f;
        private static readonly string[] Looks = { "Body/Body_Red_001", "Body/Body_Blue_001", "Body/Body_Yellow_001", "Hats/Hat_068", "Glasses/Glasses_004", "Mustache/Mustache_Black_010" };

        [MenuItem("Shift Jam/Mini Games/Land Who Is It (D-0487)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Who");
            if (!l.Open("Who Is It (D-0487)")) return;
            var s = l.Settings<WhoSettings>(WhoSettings.ResourceName);
            l.Cue(s, "ask", Sfx + "UI/UI_Click_v1.wav"); l.Cue(s, "wrong", Sfx + "UI/Error_v3.wav"); l.Cue(s, "hit", Sfx + "UI/UI_Confirm_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav"); l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Who is it?", "Playroom");
            l.Root.position = l.Free(new Vector3(520f, 0f, -100f), new Vector2(Step * 3f + 1.5f, 6.5f), 12f, 200f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); float X(int i) => (i - 2.5f) * Step;
            Transform low = l.Block("Step", l.Root); low.localPosition = new Vector3(0f, 0.25f, 1f); low.localScale = new Vector3(Step * 6f + 0.6f, 0.5f, 3f); Transform high = l.Block("Step", l.Root); high.localPosition = new Vector3(0f, 1.1f, 4f); high.localScale = new Vector3(Step * 6f + 0.6f, 2.2f, 3f);
            var solid = l.Child("Solid", l.Root, o, Quaternion.identity); foreach (Transform t in new[] { low, high }) { var b = solid.gameObject.AddComponent<BoxCollider>(); b.center = t.localPosition; b.size = t.localScale; }
            GameObject Look(string path, Transform on) { GameObject g = l.Place(Folk + path + ".prefab", on); if (g == null) return null; foreach (Component c in g.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Animator || c is MonoBehaviour)) Object.DestroyImmediate(c); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; if (path.StartsWith("Body")) foreach (Transform b in g.GetComponentsInChildren<Transform>()) if (b.name == "LeftArm" || b.name == "RightArm") b.Rotate(on.TransformDirection(Vector3.forward), b.name == "LeftArm" ? 68f : -68f, Space.World); return g; }
            var people = new Object[WhoRun.People]; for (int i = 0; i < people.Length; i++)
            {
                bool back = i >= WhoGame.Wide; Transform p = l.Child("Person " + (i + 1), l.Root, o + new Vector3(X(i % WhoGame.Wide), back ? 2.2f : 0.5f, back ? 4f : 1f), Quaternion.Euler(0f, 180f, 0f)); p.localScale = Vector3.one * Size;
                foreach (string look in Looks) if (Look(look, p) == null) { l.Finish(); return; } people[i] = p;
            }
            // what can be asked about, in front
            var things = new Object[WhoRun.Things]; for (int t = 0; t < things.Length; t++)
            {
                Transform thing = l.Child("Ask " + (t + 1), l.Root, o + new Vector3(X(t), 0f, -3.6f), Quaternion.identity); things[t] = thing; Transform block = l.Block("Block", thing); block.localPosition = Vector3.up * 0.25f; block.localScale = new Vector3(2.1f, 0.5f, 2.1f);
                Transform held = l.Child("Shown", thing, thing.position, Quaternion.Euler(0f, 180f, 0f)); GameObject g = Look(Looks[t], held); if (g == null) { l.Finish(); return; } Bounds b = MiniGameLanding.Box(held); held.localScale = Vector3.one * Mathf.Min(1.7f / Mathf.Max(b.size.x, b.size.z), 1.6f / b.size.y); b = MiniGameLanding.Box(held); held.position += thing.position + Vector3.up * 0.55f - new Vector3(b.center.x, b.min.y, b.center.z);
            }
            Transform cursor = l.Child("Cursor", l.Root, ((Transform)things[0]).position, Quaternion.identity); GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cube); ring.name = "Light"; Object.DestroyImmediate(ring.GetComponent<Collider>()); ring.transform.SetParent(cursor, false); ring.transform.localPosition = new Vector3(0f, 0.04f, 0f); ring.transform.localScale = new Vector3(2.5f, 0.06f, 2.5f); ring.GetComponent<MeshRenderer>().sharedMaterial = gold;

            Vector3 eye = o + new Vector3(0f, 10.5f, -17f), look_ = o + new Vector3(0f, 1.8f, 0.4f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(look_ - eye));
            Transform spot = l.Child("Play", l.Root, o, Quaternion.identity); spot.gameObject.layer = 2; var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = new Vector3(0f, 3f, -1f); area.size = new Vector3(Step * 6f + 1.5f, 6f, 10f); spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>(); l.Set(spot.gameObject.AddComponent<WhoGame>(), ("session", session), ("view", view), ("cursor", cursor), ("people", people), ("things", things));

            string[] names = { "asks what halves them", "asks in order, down the row", "asks anything", "only names people" }; var won = new int[4]; for (int k = 0; k < 4; k++) { float left = 0f; for (int seed = 0; seed < 500; seed++) { WhoRun r = Play(s, seed, k); if (r.Won) { won[k]++; left += r.Turns; } } l.Say($"{names[k]}: the star {won[k]} of 500" + (won[k] > 0 ? $", {left / won[k]:F1} turns left" : "")); }
            l.Check(won[0] >= 350, "good questions win the star"); l.Check(won[3] <= 25 && won[2] < won[0], "naming people blindly does not"); Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, o + new Vector3(0f, 3.5f, 0.5f), ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            var show = new WhoRun(s, 4); for (int i = 0; i < people.Length; i++) for (int t = 0; t < WhoRun.Things; t++) ((Transform)people[i]).GetChild(t).gameObject.SetActive((show.Has[i] >> t & 1) == 1); Bounds one = MiniGameLanding.Box((Transform)people[0]); l.Say($"a person is {one.size:F1}");
            l.Picture("who_view", eye, look_, s.fieldOfView); l.Picture("who_near", o + new Vector3(-3f, 3.6f, -7f), o + new Vector3(-3f, 2f, 1f), 50f); l.Finish();
        }

        private static WhoRun Play(WhoSettings s, int seed, int kind)
        {
            var run = new WhoRun(s, seed); var dice = new System.Random(seed + 2); int next = 0;
            while (!run.Over)
            {
                int[] left = Enumerable.Range(0, WhoRun.People).Where(i => run.In[i]).ToArray(); if (left.Length == 1 || kind == 3) { run.Name(left[dice.Next(left.Length)]); next = 0; continue; }
                int Split(int t) { int n = left.Count(i => (run.Has[i] >> t & 1) == 1); return Mathf.Min(n, left.Length - n); }
                int thing = kind == 0 ? Enumerable.Range(0, 6).OrderByDescending(Split).First() : kind == 1 ? next++ % 6 : dice.Next(6);
                run.Ask(thing);
            }
            return run;
        }
    }
}
#endif
