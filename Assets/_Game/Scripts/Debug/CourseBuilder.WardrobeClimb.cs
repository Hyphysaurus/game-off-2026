#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0646, scene four of act one: the wardrobe is where a toy learns to climb a trellis, run along walls and swing on bars, all of it on
    /// clothes. Up a knitted scarf to the first shelf, between shoe boxes, up two hat boxes, along the coat hangers in the dark with a torch to light them;
    /// then a second scarf, more boxes and more hangers in one go, and out on top of the wardrobe. From there a string of lights goes down across the
    /// playroom to the window, which stays shut until it has been ridden. Jumpers lie wherever one can fall. No size shifts in here, as before. Numbers:
    /// WardrobeLayout. New parts are under the scene's root "House Wardrobe Climb"; the old way up is switched off, not deleted. It can be run again.</summary>
    public static partial class CourseBuilder
    {
        internal const string WardrobeRoot = "House Wardrobe Climb", OldWardrobe = "Environment/Zones/R3_Playroom/Playroom Wardrobe";

        [MenuItem("Shift Jam/House/Wardrobe Climb: Land (D-0646)")] public static void LandWardrobeMenu() => Debug.Log(LandWardrobe());

        public static string LandWardrobe()
        {
            var l = new MiniGameLanding("Wardrobe"); if (!l.Open(WardrobeRoot)) return l.Log.ToString();
            var s = AssetDatabase.LoadAssetAtPath<WardrobeLayout>(WardrobeLayout.Path); if (s == null) { s = ScriptableObject.CreateInstance<WardrobeLayout>(); AssetDatabase.CreateAsset(s, WardrobeLayout.Path); }
            Log.Clear(); DownMats.Load(); var made = new WardrobeMaker(l, s); made.Make(); if (l.Ok) made.Checks(); if (l.Ok) DropCheck.Report(l);
            foreach (string line in Log.ToString().Split('\n').Where(x => x.Contains("MISSING"))) l.Fail(line.Trim());
            if (l.Ok) { EditorSceneManager.MarkSceneDirty(l.Scene); EditorSceneManager.SaveScene(l.Scene); AssetDatabase.SaveAssets(); }
            return l.Log + (l.Ok ? "[Wardrobe] LANDED and saved." : "[Wardrobe] FAILED, the scene was not saved.");
        }

        private sealed class WardrobeMaker
        {
            private const string Air = "Assets/Procedural Worlds/Ambient Sounds/Audio/Sounds/Ambient/sfx-ambient-wind_0-0_lp.wav", Clothes = "Assets/ithappy/Christmas_Pack_FREE/Prefabs/", Gameplay = "Environment/Zones/R0_Outside/Garden Gameplay";
            private readonly MiniGameLanding l; private readonly WardrobeLayout s; private readonly Transform root, old; private readonly Carpentry look, over; private Material wood, card, lid, glow, warm, hanger, cable, scrape; private Material[] wool;
            private Trellis first, second; private readonly List<MonkeyBars> rows = new List<MonkeyBars>(); private GrindRail lights; private Transform exit; private int coins;

            internal WardrobeMaker(MiniGameLanding landing, WardrobeLayout layout) { l = landing; s = layout; root = l.Root; old = Objectives.Resolve(l.Scene, OldWardrobe); l.Check(old != null, "the wardrobe's inside"); look = new Carpentry(Child(root, "Clothes and boxes"), "Wardrobe"); over = new Carpentry(Child(root, "Lights on edges"), "WardrobeGo"); }

            private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

            internal void Make()
            {
                if (!l.Ok) return; Transform shelf = old.Find("Shelf_40"); if (!l.Check(shelf != null, "its first shelf")) return; wood = shelf.GetComponent<Renderer>().sharedMaterial;
                card = Look("Wardrobe_Card", new Color(0.8f, 0.62f, 0.42f), 0.1f); lid = Look("Wardrobe_Lid", new Color(0.26f, 0.5f, 0.55f), 0.15f); hanger = Look("Wardrobe_Hanger", new Color(0.93f, 0.78f, 0.55f), 0.3f); cable = Look("Wardrobe_Cable", new Color(0.12f, 0.3f, 0.2f), 0.3f); scrape = Look("Wardrobe_Scrape", new Color(0.93f, 0.85f, 0.7f), 0.1f);
                wool = new[] { Look("Wool_Red", new Color(0.74f, 0.2f, 0.2f), 0f), Look("Wool_Cream", new Color(0.93f, 0.87f, 0.74f), 0f), Look("Wool_Green", new Color(0.3f, 0.52f, 0.36f), 0f), Look("Wool_Blue", new Color(0.29f, 0.41f, 0.62f), 0f), Look("Wool_Plum", new Color(0.5f, 0.3f, 0.5f), 0f) };
                glow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Data/House/Travel_Glow.mat"); if (!l.Check(glow != null, "the travel light's colour")) return; warm = Bulb();
                foreach (string n in new[] { "Flight0", "Trampoline", "Box18", "Box12", "WardrobeTorch", "CoreC_Grow", "TopPortal" }) { Transform t = old.Find(n); if (l.Check(t != null, "out of the way: " + n)) t.gameObject.SetActive(false); }
                Bottom(); Shoes(); HatBoxes(); CoatRail(); Test(); Out(); Entrance(); Window(); Words(); look.Lay(); over.Lay(false); Physics.SyncTransforms(); l.Say($"{coins} coins");
            }

            // ---------- the way up ----------

            private void Bottom()
            {
                Transform on = Child(root, "1 The scarf"); first = Scarf(on, "Scarf", s.scarf, 0f, new[] { s.scarf, s.scarf + Vector3.up * (s.scarfHigh * 0.5f), s.scarf + Vector3.up * s.scarfHigh }, s.scarfHoles);
                Jumpers(on, "Jumpers on the floor", Rect.MinMaxRect(302f, -488f, 474f, -430.5f), 0f, 11); Jumpers(on, "Jumpers on the first shelf", Rect.MinMaxRect(338f, -428f, 474f, -370f), 40f, 12);
                Line(on, "Way", null, new[] { V(305f, 1f, -446.7f), s.scarf + V(0f, 0.8f, -0.9f), s.scarf + V(0f, s.scarfHigh, -0.9f), s.scarf + V(0f, s.scarfHigh + 2f, 2.5f) }, Lamp(on, V(319f, 24f, -446f), 46f, 260f), Lamp(on, V(326f, 62f, -422f), 34f, 150f, true));
                for (int i = 0; i < 4; i++) Coin(on, "wardrobe-scarf", s.scarf + V(i % 2 == 0 ? -1.8f : 1.8f, 8f + i * 9f, -0.9f));
            }

            private void Shoes()
            {
                Transform on = Child(root, "2 The shoe boxes"); WardrobeLayout.Lane a = s.shoes; Lane(on, a);
                float rise = (a.deck - a.floor) / (s.shirts + 1); for (int i = 0; i < s.shirts; i++) { float x = a.from.x - 3f * (s.shirts - i); Carpentry.Slab(on, "Folded shirt", V(x, a.floor, a.z - 4f), V(a.from.x, a.floor + rise * (i + 1), a.z + 4f), wool[(i + 1) % wool.Length]); }
                Mark(on, a.deck, V(a.to.x + 5f, 0f, a.z), V(5f, 4f, a.half * 2f - 1f), 90f);
            }

            /// <summary>Two decks with shoe boxes between them, on the one side and on the other.</summary>
            private void Lane(Transform on, WardrobeLayout.Lane a)
            {
                Transform back = Child(on, "Deck to start from"), end = Child(on, "Deck to end on"), walls = Child(on, "Boxes to run along"); back.gameObject.AddComponent<ClimbFace>().Set(ClimbFace.Kind.Holds);
                Carpentry.Slab(back, "Boards", V(a.from.x, a.floor, a.z - a.half), V(a.from.y, a.deck, a.z + a.half), wood); Carpentry.Slab(end, "Boards", V(a.to.x, a.floor, a.z - a.half), V(a.to.y, a.deck, a.z + a.half), wood);
                Grip(back, V(a.from.y, a.deck, a.z - a.half), V(a.from.y, a.deck, a.z + a.half), Vector3.right);
                foreach (float x in new[] { a.from.y - 0.4f, a.to.x }) over.Box(glow, V(x, a.deck, a.z - s.gap - 1f), V(x + 0.4f, a.deck + 0.05f, a.z + s.gap + 1f));
                var way = new List<Vector3> { V(a.from.x + 2f, a.deck + 0.8f, a.z), V(a.from.y - 1f, a.deck + 0.8f, a.z) };
                for (int i = 0; i < a.boxes; i++)
                {
                    int side = i % 2 == 0 ? 1 : -1; float x0 = a.first + i * a.every, x1 = x0 + a.length, face = a.z + side * s.gap, far = face + side * s.boxDeep, top = a.deck + a.over; GameObject w = Cube("Shoe boxes", walls, V((x0 + x1) * 0.5f, (a.floor + top) * 0.5f, (face + far) * 0.5f), V(a.length, top - a.floor, s.boxDeep), card);
                    w.AddComponent<RunWall>(); w.AddComponent<ClimbFace>().Set(ClimbFace.Kind.Not); float each = (top - a.floor) / 4f;
                    for (int k = 0; k < 4; k++) { float y = a.floor + each * (k + 1); look.Box(k % 2 == 0 ? lid : wool[(i + k) % wool.Length], V(x0 - 0.06f, y - 1.5f, face - side * 0.05f), V(x1 + 0.06f, y - 0.08f, far + side * 0.06f)); }
                    foreach (float y in new[] { a.deck + 2.9f, a.deck + 8.6f }) over.Box(glow, V(x0 + 0.6f, y - 0.14f, face - side * 0.02f), V(x1 - 0.6f, y + 0.14f, face - side * 0.09f));
                    way.Add(V(x0 + 5f, a.deck + 5.5f, face - side * 0.8f)); way.Add(V(x1 - 6f, a.deck + 5.5f, face - side * 0.8f)); if (i > 0) Coin(on, on.name.StartsWith("2") ? "wardrobe-shoes" : "wardrobe-hats", V(x0 + 0.5f, a.deck + 5.8f, a.z));
                }
                way.Add(V(a.to.x + 2f, a.deck + 0.8f, a.z)); way.Add(V(a.to.y - 2f, a.deck + 0.8f, a.z)); float mid = (a.from.y + a.to.x) * 0.5f;
                Line(on, "Way", Air, way.ToArray(), Lamp(on, V(a.from.y + 6f, a.deck + 9f, a.z), 30f, 130f), Lamp(on, V(mid, a.deck + 9f, a.z), 32f, 130f, true), Lamp(on, V(a.to.x + 8f, a.deck + 9f, a.z), 30f, 130f));
            }

            private void HatBoxes()
            {
                Transform on = Child(root, "3 The hat boxes"); WardrobeLayout.Lane a = s.shoes; float z0 = a.z - a.half, z1 = a.z + a.half, south = s.railZ - 10f;
                Carpentry.Slab(on, "Hat box", V(s.hatA.x, a.floor, z0), V(s.hatA.y, s.hatA.z, z1), wool[4]); Carpentry.Slab(on, "Hat box", V(s.hatB.x, a.floor, z0), V(s.hatB.y, s.hatB.z, z1), wool[3]); Carpentry.Slab(on, "Hat box", V(s.hatB.x, s.frontTop, south), V(s.hatB.y, s.hatB.z, z0), wool[0]);
                Holds(on, V(s.hatA.x, a.deck, z0 + 3f), V(s.hatA.x, s.hatA.z, z1 - 3f), Vector3.left); Holds(on, V(s.hatB.x, s.hatA.z, z0 + 3f), V(s.hatB.x, s.hatB.z, z1 - 3f), Vector3.left);
                Holds(on, V(s.hatB.x, s.frontTop, south + 1f), V(s.hatB.x, s.hatB.z, -433f), Vector3.left);   // back up for whoever fell off the hangers
                foreach (Vector3 h in new[] { s.hatA, s.hatB }) look.Box(wool[1], V(h.x - 0.05f, h.z - 1.2f, z0 - 0.05f), V(h.y + 0.05f, h.z + 0.02f, z1 + 0.05f)); look.Box(wool[1], V(s.hatB.x - 0.05f, s.hatB.z - 1.2f, south - 0.05f), V(s.hatB.y + 0.05f, s.hatB.z + 0.02f, z0));
                Line(on, "Way", null, new[] { V(s.hatA.x - 0.9f, a.deck + 0.8f, a.z), V(s.hatA.x - 0.9f, s.hatA.z + 0.5f, a.z), V(s.hatB.x - 0.9f, s.hatA.z + 0.8f, a.z), V(s.hatB.x - 0.9f, s.hatB.z + 0.5f, a.z), V(s.hatB.x + 4f, s.hatB.z + 0.8f, a.z), V(s.hatB.x + 4f, s.hatB.z + 0.8f, s.railZ) }, Lamp(on, V(s.hatA.x - 6f, 62f, a.z - 6f), 36f, 220f));
            }

            private void CoatRail()
            {
                Transform on = Child(root, "4 The coat rail"); float bar = s.hatB.z + s.barHigh, z = s.railZ, w = s.barWide * 0.5f; Carpentry.Slab(on, "Shelf", V(s.front.x, s.frontTop - 2f, -489f), V(s.front.y, s.frontTop, -432f), wood); Jumpers(on, "Jumpers under the coat rail", Rect.MinMaxRect(s.front.x + 2f, -487f, s.hatB.x - 1f, -433.5f), s.frontTop, 13);
                Carpentry.Slab(on, "Hat in the middle", V(s.middle.x, s.frontTop, z - w), V(s.middle.y, s.hatB.z, z + w), wool[2]); Carpentry.Slab(on, "Hat box at the end", V(s.end.x, s.frontTop, z - w - 2f), V(s.end.y, s.hatB.z, z + w + 2f), wool[4]);
                look.Box(wool[1], V(s.middle.x - 0.05f, s.hatB.z - 1.2f, z - w - 0.05f), V(s.middle.y + 0.05f, s.hatB.z + 0.02f, z + w + 0.05f)); look.Box(wool[1], V(s.end.x - 0.05f, s.hatB.z - 1.2f, z - w - 2.05f), V(s.end.y + 0.05f, s.hatB.z + 0.02f, z + w + 2.05f));
                var one = new List<float>(); for (float x = s.hatB.x - 1.3f; x > s.middle.y + 0.9f; x -= s.even) one.Add(x); var two = new List<float> { s.middle.x - 1.3f }; foreach (float g in s.gaps) two.Add(two[two.Count - 1] - g);
                Row(on, "Hangers", one.Select(x => V(x, bar, z)).ToArray(), s.rod); Row(on, "Hangers in the dark", two.Select(x => V(x, bar, z)).ToArray(), s.rod); l.Check(two[two.Count - 1] - s.end.y > 0.6f && two[two.Count - 1] - s.end.y < 2.6f, $"the last hanger is {two[two.Count - 1] - s.end.y:F1} from the hat box at the end");
                look.Beam(DownMats.Stair, V(s.end.y - 1f, s.rod, z), V(s.hatB.y - 1f, s.rod, z), 1f, 1f); foreach (float x in new[] { 353f, 395f, 445f, 472f }) look.Box(DownMats.Stair, V(x - 0.4f, s.rod, z - 0.4f), V(x + 0.4f, s.upperTop - 2f, z + 0.4f));
                Mark(on, s.hatB.z, V(s.hatB.x + 6f, 0f, z + 3f), V(6f, 4f, 9f), -90f); Mark(on, s.hatB.z, V((s.middle.x + s.middle.y) * 0.5f, 0f, z), V(6f, 4f, 12f), -90f); Mark(on, s.hatB.z, V(s.end.y - 5f, 0f, z), V(6f, 4f, 14f), -90f);

                // his torch, on the hat box, looking along the hangers
                GameObject torch = Object.Instantiate(old.Find("WardrobeTorch").gameObject, on); torch.name = "Torch"; torch.SetActive(true); torch.transform.SetPositionAndRotation(V(462f, s.hatB.z + 2.3f, z - 5.5f), Quaternion.Euler(0f, 274f, 270f));
                Line(on, "Way", null, new[] { V(s.hatB.x, bar - 1.2f, z), V(s.middle.y, bar - 1.2f, z), V(s.middle.x, bar - 1.2f, z), V(s.end.y, bar - 1.2f, z) }); foreach (int i in new[] { 5, 11, 17 }) Coin(on, "wardrobe-hangers", V(one[i], bar - 1.6f, z)); foreach (int i in new[] { 4, 10, 16 }) Coin(on, "wardrobe-hangers", V(two[i] + 1f, bar - 1.6f, z));

                // beside the dark half: a hat with a star
                Rect h = s.starHat; Carpentry.Slab(on, "Hat", V(h.xMin + 1.5f, s.frontTop, h.yMin + 1f), V(h.xMax - 1.5f, s.starHatTop - 0.4f, h.yMax - 1f), wool[3]); Carpentry.Slab(on, "Brim", V(h.xMin, s.starHatTop - 0.6f, h.yMin), V(h.xMax, s.starHatTop, h.yMax), wool[1]);
                var gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Garden/Materials/Yard_Gold.mat"); l.Check(gold != null, "the stars' gold"); YardQuestLander.Star(on, "top-shelf", V(h.center.x, s.starHatTop + 1.7f, h.center.y), YardQuestLander.StarMesh(), gold);
            }

            private void Test()
            {
                Transform on = Child(root, "5 All three once more"); float z = s.railZ, cx = s.up + s.bend; var way = new List<Vector3> { V(s.up, s.upFoot, z), V(s.up, (s.upFoot + s.upBend) * 0.5f, z) };
                for (int a = 0; a <= 90; a += 15) way.Add(V(cx - s.bend * Mathf.Cos(a * Mathf.Deg2Rad), s.upBend + s.bend * Mathf.Sin(a * Mathf.Deg2Rad), z)); way.Add(V(cx + s.back * 0.5f, s.upBend + s.bend, z)); way.Add(V(cx + s.back, s.upBend + s.bend, z));
                second = Scarf(on, "Scarf up and over", way[0], 270f, way.ToArray(), s.upHoles); Line(on, "Way up the scarf", null, way.Select((p, i) => p + (i < 2 ? V(0.9f, 0f, 0f) : V(0.6f, -0.6f, 0f))).ToArray(), Lamp(on, V(342f, 82f, z + 8f), 34f, 200f));
                Soft(on, "Hat box at the end", Rect.MinMaxRect(s.end.x, z - 9f, s.end.y + 5f, z + 9f), s.hatB.z, 9f); Carpentry.Slab(on, "Upper shelf", V(s.upper.x, s.upperTop - 2f, -489f), V(s.upper.y, s.upperTop, -432f), wood); Jumpers(on, "Jumpers on the upper shelf", Rect.MinMaxRect(s.upper.x + 15f, -487f, s.upper.y - 1f, -433.5f), s.upperTop, 14);

                Transform run = Child(on, "Boxes"); WardrobeLayout.Lane a2 = s.hats; Lane(run, a2); Mark(on, a2.deck, V(a2.from.x + 6f, 0f, a2.z), V(6f, 4f, a2.half * 2f - 2f), 90f); Mark(on, a2.deck, V(s.acrossX, 0f, a2.z + 3f), V(12f, 4f, 8f), 0f);

                var at = new List<Vector3> { V(s.acrossX, a2.deck + s.barHigh, s.across.x) }; foreach (float g in s.acrossGaps) at.Add(at[at.Count - 1] + Vector3.forward * g); Row(on, "Hangers across", at.ToArray(), s.acrossRod); float last = at[at.Count - 1].z; l.Check(s.lastZ.x - last > 0.6f && s.lastZ.x - last < 2.6f, $"the last hanger is {s.lastZ.x - last:F1} from the boxes at the end");
                look.Beam(DownMats.Stair, V(s.acrossX, s.acrossRod, -488.5f), V(s.acrossX, s.acrossRod, s.across.y + 1.5f), 1f, 1f); foreach (float x in new[] { -441f, s.across.y + 1f }) look.Box(DownMats.Stair, V(s.acrossX - 0.4f, s.acrossRod, x - 0.4f), V(s.acrossX + 0.4f, 170f, x + 0.4f));
                Rect t = s.towel; Carpentry.Slab(on, "Towel", V(t.xMin, s.towelTop - 1f, t.yMin), V(t.xMax, s.towelTop, t.yMax), wool[1]); for (float x = t.xMin + 3f; x < t.xMax - 2f; x += 6f) look.Box(wool[3], V(x, s.towelTop - 1.03f, t.yMin - 0.03f), V(x + 1.6f, s.towelTop + 0.03f, t.yMax + 0.03f)); Soft(on, "Towel", t, s.towelTop, 6f);
                Carpentry.Slab(on, "Folded shirt", V(t.xMax - 6f, 80f, t.yMax - 0.1f), V(t.xMax, 81.5f, t.yMax + 4f), wool[2]);   // from the old shelf back on to the towel
                Line(on, "Way across", null, new[] { at[0] + Vector3.down * 1.2f, V(s.acrossX, at[0].y - 1.2f, last) }, Lamp(on, V(s.acrossX + 9f, 98f, -418f), 38f, 220f)); foreach (int i in new[] { 5, 12, 18 }) Coin(on, "wardrobe-across", at[i] + V(0f, -1.6f, 1f));

                float x0 = s.lastWide.x, x1 = s.lastWide.y, cx1 = (x0 + x1) * 0.5f; Carpentry.Slab(on, "Boxes at the end", V(x0, 80f, s.lastZ.x), V(x1, s.lastTop.x, s.lastZ.y), wool[4]); Carpentry.Slab(on, "Hat box", V(x0, 80f, s.lastZ.y), V(x1, s.lastTop.y, -368.8f), wool[0]); Carpentry.Slab(on, "Hat box", V(x0, s.lastTop.y, s.lastZ.z), V(x1, s.lastTop.z, -368.8f), wool[2]);
                Holds(on, V(x0 + 2f, s.lastTop.x, s.lastZ.y), V(x1 - 2f, s.lastTop.y, s.lastZ.y), Vector3.back); Holds(on, V(x0 + 2f, s.lastTop.y, s.lastZ.z), V(x1 - 2f, s.lastTop.z, s.lastZ.z), Vector3.back); Jumpers(on, "Jumpers round the last boxes", Rect.MinMaxRect(400f, -398f, 474f, -370f), 80f, 15);
                Mark(on, s.lastTop.x, V(cx1, 0f, (s.lastZ.x + s.lastZ.y) * 0.5f), V(12f, 4f, 9f), 0f); Line(on, "Way up", null, new[] { V(cx1, s.lastTop.x + 0.8f, s.lastZ.y - 0.9f), V(cx1, s.lastTop.y + 0.5f, s.lastZ.y - 0.9f), V(cx1, s.lastTop.y + 0.8f, s.lastZ.z - 0.9f), V(cx1, s.lastTop.z + 0.8f, s.lastZ.z - 0.9f), V(cx1, s.lastTop.z + 1.5f, -371f) }, Lamp(on, V(cx1, 118f, -378f), 44f, 420f));
            }

            // ---------- out on top, and the string of lights ----------

            private void Out()
            {
                Transform on = Child(root, "6 The string of lights"); float cx = (s.lastWide.x + s.lastWide.y) * 0.5f; exit = l.Child("Way out", on, s.exit, Quaternion.Euler(0f, s.exitYaw, 0f)); Mark(on, s.exit.y - 0.1f, s.exit, V(10f, 5f, 10f), s.exitYaw);
                Transform door = l.Child("Out on top", on, V(cx, s.lastTop.z + 2f, -370.5f), Quaternion.identity); door.gameObject.layer = 2; var box = door.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = V(6f, 4f, 2.4f);
                var summit = door.gameObject.AddComponent<Portal>();
                l.Set(summit, ("anySize", false), ("requiredSize", ShiftSize.Toy), ("cooldown", 2f));
                WirePassage(summit);
                Transform shine = Object.Instantiate(old.Find("EntryGlow").gameObject, on).transform; shine.name = "Light from outside"; shine.SetPositionAndRotation(V(cx, s.lastTop.z + 1.9f, -368.95f), Quaternion.identity); shine.localScale = V(5f, 3.8f, 1f);

                Transform t = Child(on, "String"); for (int i = 0; i < s.lights.Length; i++) Point(t, i, s.lights[i]); lights = t.gameObject.AddComponent<GrindRail>(); t.GetComponent<MeshRenderer>().sharedMaterial = cable; lights.Set(false, false, s.cable);
                // arrows on the wardrobe's top, from where he comes out to where the string begins
                Vector3 go = s.lights[0] - s.exit; go.y = 0f; go.Normalize(); Vector3 aside = Vector3.Cross(Vector3.up, go), low = V(0f, s.exit.y + 0.02f, 0f); for (int i = 0; i < 3; i++) { Vector3 tip = V(s.exit.x, 0f, s.exit.z) + low + go * (2.6f + i * 1.9f); foreach (int side in new[] { -1, 1 }) over.Beam(glow, tip, tip - go * 1f + aside * side, 0.35f, 0.05f); }
                Transform bulbs = Child(on, "Bulbs"); int n = 0; for (float d = 5f; d < lights.Length - 3f; d += s.bulbs, n++)
                {
                    Vector3 p = lights.Point(d, out _); GameObject g = l.Place(Clothes + "Garland_002.prefab", bulbs, "Bulb"); if (g == null) return; g.transform.localScale = Vector3.one * s.bulb; g.transform.rotation = Quaternion.Euler(180f, d * 37f, 0f); foreach (Collider c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); Bounds b = B(g); g.transform.position += p + Vector3.down * (s.cable + 0.02f) - V(b.center.x, b.max.y, b.center.z);
                    Bounds at = B(g); over.Box(warm, at.center - Vector3.one * 0.3f, at.center + Vector3.one * 0.3f);
                }
                var cue = t.gameObject.AddComponent<TravelCue>(); var lamps = new List<Light>(); foreach (float k in new[] { 0.04f, 0.3f, 0.6f, 0.93f }) lamps.Add(Lamp(on, lights.Point(lights.Length * k, out _) + Vector3.down * 3f, 40f, 260f)); l.Set(cue, ("rail", lights), ("over", s.cable + 0.05f), ("lamps", lamps.Cast<Object>().ToArray()));
                for (float d = 30f; d < lights.Length - 24f; d += 42f) for (int i = 0; i < 4; i++) Coin(on, "wardrobe-lights", lights.Point(d + i * 4f, out _) + Vector3.up * (s.cable + 1.15f)); l.Say($"the string of lights is {lights.Length:F0} long, {n} bulbs");
            }

            // Rebuilding the climb replaces its summit portal. Keep the hall and the
            // safe as two ways into the same climb, with a single reveal on the way out.
            private void WirePassage(Portal summit)
            {
                var start = old.Find("Start");
                var hall = Objectives.Resolve(l.Scene, "Environment/Zones/R2_FlatzoneHallway/ExitPortal")?.GetComponent<Portal>();
                var shortcut = old.parent.Find("WardrobeHole")?.GetComponent<Portal>();
                var reveal = old.parent.Find("Reveal")?.GetComponent<RoomReveal>();
                if (!l.Check(start != null && hall != null && shortcut != null && reveal != null, "wardrobe entrances and rooftop reveal")) return;

                var hooks = Objectives.Resolve(l.Scene, ObjectivesBuilder.HooksName)?.GetComponentsInChildren<ObjectiveHook>(true);
                ObjectiveHook Step(string id) => hooks?.FirstOrDefault(h => h.What == ObjectiveHook.Kind.Step && h.Id == id);
                var enter = Step("wardrobe");
                var climb = Step("core-c");
                if (!l.Check(enter != null && climb != null, "wardrobe step hooks")) return;

                void Wire(Portal portal, Transform to, ObjectiveHook hook, bool showRoom)
                {
                    var so = new SerializedObject(portal);
                    so.FindProperty("target").objectReferenceValue = to;
                    var calls = so.FindProperty("onUsed.m_PersistentCalls.m_Calls");
                    for (int i = calls.arraySize - 1; i >= 0; --i)
                    {
                        var target = calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_Target").objectReferenceValue;
                        if (target == reveal || target == enter || target == climb) calls.DeleteArrayElementAtIndex(i);
                    }
                    int add = calls.arraySize;
                    calls.arraySize = add + (showRoom ? 2 : 1);
                    Listener(calls.GetArrayElementAtIndex(add), hook, typeof(ObjectiveHook).AssemblyQualifiedName, nameof(ObjectiveHook.Fire));
                    if (showRoom) Listener(calls.GetArrayElementAtIndex(add + 1), reveal, typeof(RoomReveal).AssemblyQualifiedName, nameof(RoomReveal.Play));
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                Wire(hall, start, enter, false);
                Wire(shortcut, start, enter, false);
                Wire(summit, exit, climb, true);
            }

            /// <summary>What says "in here" from the playroom: light in the crack of the doors, a sock hanging out, and marks on the floor where the safe was pushed.</summary>
            private void Entrance()
            {
                Transform on = Child(root, "0 The way in"); over.Box(warm, V(633.55f, 14f, -265.22f), V(633.85f, 112f, -264.78f)); PointLight("Light in the crack", on, V(629f, 34f, -265f), 34f, 260f, new Color(1f, 0.82f, 0.55f));
                GameObject sock = l.Place(Clothes + "Christmass_sock_001.prefab", on, "Sock"); if (sock == null) return; foreach (Collider c in sock.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c); sock.transform.localScale = Vector3.one * 45f; sock.transform.rotation = Quaternion.Euler(0f, 90f, 0f); Bounds b = B(sock); sock.transform.position += V(633.4f, 32f, -265f) - V(b.max.x, b.max.y, b.center.z);
                foreach (float z in new[] { -274f, -256f }) for (int i = 0; i < 3; i++) look.Box(scrape, V(596f + i * 3f, 0.02f, z + i * 0.9f - 0.9f), V(618.5f - i * 2f, 0.06f, z + i * 0.9f - 0.55f));
            }

            private void Window()
            {
                Transform sill = Objectives.Resolve(l.Scene, Gameplay + "/CP_sill"), window = Objectives.Resolve(l.Scene, Gameplay + "/Window"); if (!l.Check(sill != null && window != null && window.TryGetComponent(out WindowOpening _), "the window that opens")) return; var opens = window.GetComponent<WindowOpening>();
                l.Set(opens, ("needs", s.key), ("beenIn", "garden"), ("shutWords", s.shut)); l.Set(sill.GetComponent<Checkpoint>(), ("repeat", true)); l.Set(lights.gameObject.AddComponent<RailRidden>(), ("key", s.key), ("share", s.ridden), ("opens", opens));
            }

            // ---------- what the game says about it ----------

            private void Words()
            {
                var set = Resources.Load<ObjectiveSet>("ObjectiveSet"); var places = StarPlaces.Load(); if (!l.Check(set != null && places != null, "the steps and stars")) return;
                ObjectiveStep climb = set.steps.FirstOrDefault(x => x.id == "core-c"), sill = set.steps.FirstOrDefault(x => x.id == "sill"); ObjectiveStar star = set.stars.FirstOrDefault(x => x.id == "top-shelf"); if (!l.Check(climb != null && sill != null && star != null, "the wardrobe's step and star")) return;
                string top = WardrobeRoot + "/6 The string of lights/Checkpoint"; climb.text = "Climb up through the wardrobe"; climb.target = WardrobeRoot + "/6 The string of lights/Out on top"; if (!climb.doneWhen.Any(r => r.objects.Contains(top))) climb.doneWhen = climb.doneWhen.Append(new ObjectiveRule { when = ObjectiveEvent.CheckpointClaimed, objects = new[] { top }, scene = "Greybox", needed = 1 }).ToArray();
                sill.text = "Ride the lights to the window, then out"; star.title = "A hat in the dark"; star.doneWhen = new ObjectiveRule[0];
                foreach (StepTalk t in set.stepTalk) if (t.step == "core-c") t.line = "Scarves, shoe boxes, hangers... I can climb all of that."; else if (t.step == "sill") t.line = "Those lights go all the way to the window!";
                foreach (ArrivalWords a in set.arrivals) if (a.id == "wardrobe") { a.line = "Climb the clothes, all the way out on top"; a.centre = V(377.5f, 85f, -428.7f); a.size = V(196f, 170f, 121f); }
                EditorUtility.SetDirty(set); ArrivalCard card = l.Scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ArrivalCard>(true)).FirstOrDefault(c => c.Id == "wardrobe"); if (!l.Check(card != null, "the wardrobe's arrival card")) return; card.transform.position = V(377.5f, 85f, -428.7f); card.GetComponent<BoxCollider>().size = V(196f, 170f, 121f); card.GetComponent<BoxCollider>().center = Vector3.zero;
                for (int i = 0; i < places.places.Length; i++) if (places.places[i].id == "top-shelf") { places.places[i].position = V(s.starHat.center.x, s.starHatTop + 1.7f, s.starHat.center.y); places.places[i].source = "YardStar on Star top-shelf"; } EditorUtility.SetDirty(places);
            }

            // ---------- parts ----------

            private static Material Look(string name, Color c, float smooth)
            {
                string at = "Assets/_Game/Data/House/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(at); if (m != null) return m;
                m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f); AssetDatabase.CreateAsset(m, at); return m;
            }

            private static Material Bulb()
            {
                const string at = "Assets/_Game/Data/House/Wardrobe_Light.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(at); if (m != null) return m;
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Wardrobe_Light" }; m.SetColor("_BaseColor", new Color(1.5f, 1.12f, 0.62f)); AssetDatabase.CreateAsset(m, at); return m;
            }

            /// <summary>A knitted scarf one can climb: the lattice, and wool in stripes behind it wherever there is lattice.</summary>
            private Trellis Scarf(Transform on, string name, Vector3 foot, float yaw, Vector3[] way, TrellisShape.Hole[] holes)
            {
                Transform t = l.Child(name, on, foot, Quaternion.Euler(0f, yaw, 0f)); t.gameObject.AddComponent<MeshFilter>(); t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = wool[1]; t.gameObject.AddComponent<MeshCollider>(); t.gameObject.AddComponent<ClimbFace>().Set(ClimbFace.Kind.Not); for (int i = 0; i < way.Length; i++) Point(t, i, way[i]);
                var made = t.gameObject.AddComponent<Trellis>(); made.Set(s.scarfWide, s.scarfCell, s.scarfThick, holes); TrellisShape p = made.Shape; if (!l.Check(p != null, name + " has a shape")) return made; Vector3 P(int i, int j) => p.CrossingAt(i, j) - p.Out(i * p.CellAlong) * (s.scarfThick * 1.4f);
                for (int i = 0; i < p.Along; i++) for (int j = 0; j < p.Aside; j++)
                {
                    if (!p.Cell(i, j)) continue; int to = j; while (to + 1 < p.Aside && p.Cell(i, to + 1)) to++; Material m = wool[(i / 5) % 3 == 0 ? 0 : (i / 5) % 3 == 1 ? 2 : 0]; Vector3 n = p.Out((i + 0.5f) * p.CellAlong);
                    look.Face(m, n, P(i, j), P(i + 1, j), P(i + 1, to + 1), P(i, to + 1)); look.Face(m, -n, P(i, j), P(i + 1, j), P(i + 1, to + 1), P(i, to + 1)); j = to;
                }
                Vector3 up = p.On(0f); for (int j = 0; j <= p.Aside; j++) look.Beam(wool[j % 2], p.CrossingAt(0, j), p.CrossingAt(0, j) - up * 0.75f, 0.14f, 0.14f); return made;   // tassels
            }

            private void Row(Transform on, string name, Vector3[] at, float rod)
            {
                Transform t = Child(on, name); for (int i = 0; i < at.Length; i++) Point(t, i, at[i]); t.gameObject.AddComponent<MeshFilter>(); t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = hanger; var r = t.gameObject.AddComponent<MonkeyBars>(); r.Set(0f, s.barWide, 0.13f, false); rows.Add(r);
                for (int i = 0; i < r.Count; i++)
                {
                    Vector3 half = r.Across(i) * (s.barWide * 0.5f), neck = at[i] + Vector3.up * ((rod - at[i].y) * 0.62f); look.Beam(hanger, at[i] - half, neck, 0.3f, 0.3f); look.Beam(hanger, at[i] + half, neck, 0.3f, 0.3f);
                    look.Box(DownMats.Trim, V(neck.x - 0.12f, neck.y - 0.1f, neck.z - 0.12f), V(neck.x + 0.12f, rod + 0.7f, neck.z + 0.12f));
                }
            }

            /// <summary>A face to climb by its buttons: from the lower corner to the upper one, looking to <paramref name="outward"/>.</summary>
            private void Holds(Transform on, Vector3 a, Vector3 b, Vector3 outward)
            {
                Transform own = Child(on, "Buttons to climb by"); own.gameObject.AddComponent<ClimbFace>().Set(ClimbFace.Kind.Holds); Vector3 thick = outward * 0.2f, side = Vector3.Cross(Vector3.up, outward); side = V(Mathf.Abs(side.x), 0f, Mathf.Abs(side.z)); Carpentry.Slab(own, "Panel", a - outward * 0.05f, b + thick, lid); Vector3 out2 = outward * 0.2f;
                over.Box(glow, V(a.x, b.y - 0.3f, a.z) + side * 0.4f + out2, V(b.x, b.y - 0.14f, b.z) - side * 0.4f + outward * 0.32f); float wide = Vector3.Dot(b - a, side); int n = 0;
                for (float y = a.y + 1.1f; y < b.y - 0.8f; y += 1.05f, n++) for (float d = n % 2 == 0 ? 0.9f : 1.75f; d < wide - 0.7f; d += 1.7f) { Vector3 p = V(a.x, y, a.z) + side * (d + Mathf.Sin(n * 2.4f + d * 5f) * 0.25f) + out2; look.Box(wool[(n + (int)(d * 3f)) % 2], p - side * 0.24f - Vector3.up * 0.22f, p + side * 0.24f + Vector3.up * 0.22f + outward * 0.3f); }
                Grip(own, V(a.x, b.y, a.z) + thick, V(b.x, b.y, b.z) + thick, outward);
            }

            /// <summary>Jumpers strewn over a surface, sleeves out; whoever falls on to them comes down softly.</summary>
            private void Jumpers(Transform on, string name, Rect r, float top, int seed)
            {
                var dice = new System.Random(seed); float D(float a, float b) => a + (b - a) * (float)dice.NextDouble(); int n = 0;
                for (float x = r.xMin + 5f; x < r.xMax - 4f; x += 7.6f) for (float z = r.yMin + 5f; z < r.yMax - 4f; z += 7.6f, n++)
                {
                    float turn = D(0f, Mathf.PI * 2f); Vector3 at = V(x + D(-1.5f, 1.5f), top + 0.06f + (n % 7) * 0.05f, z + D(-1.5f, 1.5f)), to = V(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), side = Vector3.Cross(Vector3.up, to); Material m = wool[dice.Next(wool.Length)];
                    look.Beam(m, at - to * 2.8f, at + to * 2.8f, 4.6f, 0.24f); look.Beam(m, at + to * 2f + side * 1.8f, at + to * D(-2f, 1.2f) + side * 5f, 1.5f, 0.2f); look.Beam(m, at + to * 2f - side * 1.8f, at + to * D(-2f, 1.2f) - side * 5f, 1.5f, 0.2f); look.Beam(wool[1], at - to * 2.6f, at - to * 2.1f, 4.65f, 0.27f);
                }
                Soft(on, name, r, top, 8f);
            }

            private void Soft(Transform on, string name, Rect r, float top, float high) { Transform t = l.Child("Soft: " + name, on, V(r.center.x, top + high * 0.5f, r.center.y), Quaternion.identity); t.gameObject.layer = 2; var box = t.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = V(r.width, high, r.height); t.gameObject.AddComponent<SoftFall>(); }

            private static void Point(Transform on, int i, Vector3 at) { var g = new GameObject("Point " + i); g.transform.SetParent(on, false); g.transform.position = at; }
            private static void Grip(Transform under, Vector3 a, Vector3 b, Vector3 outward) { var e = new GameObject("Grip").AddComponent<GripEdge>(); e.transform.SetParent(under, false); e.Shape(a, b, outward, GripEdge.Sizes.Toy); }
            private Light Lamp(Transform on, Vector3 at, float range, float bright, bool cool = false) => PointLight("Lamp", on, at, range, bright, cool ? new Color(0.45f, 0.95f, 0.92f) : new Color(1f, 0.84f, 0.62f));
            private void Coin(Transform on, string trail, Vector3 at) { int i = coins++; var g = new GameObject($"Coin {trail} {i:00}") { layer = 2 }; Transform all = on.Find("Coins"); if (all == null) all = Child(on, "Coins"); g.transform.SetParent(all, false); g.transform.position = at; g.AddComponent<Collectible>().Setup(trail, i, s.coin); }

            /// <summary>Somebody who falls comes back here, looking the way it goes on.</summary>
            private void Mark(Transform on, float top, Vector3 at, Vector3 size, float yaw)
            {
                Transform t = l.Child("Checkpoint", on, V(at.x, top + 0.1f, at.z), Quaternion.Euler(0f, yaw, 0f)); t.gameObject.layer = 2; var box = t.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * (size.y * 0.5f); box.size = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.5f ? V(size.z, size.y, size.x) : size;
                l.Set(t.gameObject.AddComponent<Checkpoint>(), ("anySize", false), ("requiredSize", ShiftSize.Toy), ("repeat", true));
            }

            /// <summary>Lights that run along a way, and lamps that come on when he is near.</summary>
            private void Line(Transform on, string name, string sound, Vector3[] at, params Light[] lamps)
            {
                Transform t = Child(on, name); for (int i = 0; i < at.Length; i++) Point(t, i, at[i]); AudioClip clip = null; if (sound != null) { clip = AssetDatabase.LoadAssetAtPath<AudioClip>(sound); if (clip == null) l.Fail("no sound at " + sound); }
                l.Set(t.gameObject.AddComponent<TravelCue>(), ("over", 0f), ("hum", clip), ("lamps", lamps.Cast<Object>().ToArray()));
            }

            // ---------- is it all as it should be ----------

            private static bool Free(Vector3 feet, float wide = 0.34f) => !Physics.CheckCapsule(feet + Vector3.up * (wide + 0.05f), feet + Vector3.up * (1.8f - wide), wide, ~0, QueryTriggerInteraction.Ignore);
            private static string In(Vector3 feet) => string.Join(", ", Physics.OverlapCapsule(feet + Vector3.up * 0.39f, feet + Vector3.up * 1.46f, 0.34f, ~0, QueryTriggerInteraction.Ignore).Select(c => c.name).Distinct());

            internal void Checks()
            {
                var grind = AssetDatabase.LoadAssetAtPath<GrindSettings>("Assets/_Game/Resources/Grind.asset"); var run = AssetDatabase.LoadAssetAtPath<WallRunSettings>("Assets/_Game/Resources/WallRun.asset"); var climb = AssetDatabase.LoadAssetAtPath<ClimbSettings>("Assets/_Game/Resources/Climb.asset"); var bars = AssetDatabase.LoadAssetAtPath<BarSettings>("Assets/_Game/Resources/Bars.asset"); TrellisSettings net = TrellisSettings.Load();
                // the scarves: room for the body all along, and a shelf to climb on to at the first one's end
                foreach (Trellis t in new[] { first, second })
                {
                    var way = new TrellisMotion(net.moves); TrellisShape p = t.Shape; string hit = ""; MeshCollider own = t.GetComponent<MeshCollider>(); own.enabled = false; Physics.SyncTransforms(); for (float a = 0.9f; a < p.Length - net.moves.edge; a += 0.4f) foreach (float u in new[] { -3f, 0f, 3f }) { Vector3 f = way.Feet(p, a, u); if (!Free(f, 0.3f)) hit = $"{a:F0} up: {In(f)}"; } own.enabled = true; Physics.SyncTransforms(); l.Check(hit == "", $"{t.name}: {p.Length:F0} long, room all along {hit}");
                    bool through = true; for (float a = net.moves.edge; a < p.Length - net.moves.edge; a += 0.3f) { bool any = false; for (float u = -p.Wide * 0.5f + 0.3f; u < p.Wide * 0.5f; u += 0.3f) any |= p.Holds(a, u); through &= any; } l.Check(through, t.name + ": the holes can be climbed round");
                }
                Vector3 end = new TrellisMotion(net.moves).Feet(first.Shape, first.Shape.Length - net.moves.edge, 0f), over1 = end + Vector3.forward * 1.2f + Vector3.up * 2.44f; bool lip = Physics.Raycast(over1, Vector3.down, out RaycastHit under, 1.7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore); l.Check(lip && under.normal.y > 0.7f && Free(under.point + Vector3.up * 0.02f), $"over the first scarf's end on to {(lip ? under.collider.name + $" at {under.point.y:F1}" : "nothing")}, his feet at {end.y:F1} before");
                foreach (var (from, to, what) in new[] { (s.shoes.deck, s.hatA.z, "first hat box"), (s.hatA.z, s.hatB.z, "second hat box"), (s.frontTop, s.hatB.z, "back up to the hangers"), (s.lastTop.x, s.lastTop.y, "first box at the end"), (s.lastTop.y, s.lastTop.z, "last box") }) l.Check((to - from) / climb.up * climb.drain < 60f, $"{what}: {to - from:F1} to climb, {(to - from) / climb.up * climb.drain:F0} of 100 stamina");
                foreach (MonkeyBars r in rows)
                {
                    float widest = 0f, all = 0f; string hit = ""; for (int i = 0; i < r.Count; i++) { if (i > 0) { float g = (r.At(i) - r.At(i - 1)).magnitude; widest = Mathf.Max(widest, g); all += g; } Vector3 f = r.At(i) + Vector3.down * bars.hang; if (!Free(f)) hit = $"at {f:F0}: {In(f)}"; }
                    l.Check(hit == "" && widest <= bars.least * bars.reachPlain - 0.05f && all / bars.cruise * bars.drain < 60f, $"{r.name}: {r.Count} hangers, {all:F0} long, {all / bars.cruise * bars.drain:F0} of 100 stamina, widest gap {widest:F1} (a plain jump reaches {bars.least * bars.reachPlain:F1}) {hit}");
                }
                foreach (WardrobeLayout.Lane a in new[] { s.shoes, s.hats }) foreach (float kick in new[] { 0.35f, 0.65f, 1f }) Kicks(a, run, kick);

                // the string of lights
                GrindRail q = lights; var hits = new List<string>(); for (float d = 0.2f; d < q.Length; d += 0.4f) { Vector3 feet = q.Point(d, out _) + Vector3.up * (q.Thick + 0.02f); if (!Free(feet)) hits.Add($"{d:F0}: {In(feet)}"); } l.Check(hits.Count == 0, $"{q.Length:F0} of lights, clear all the way {string.Join("; ", hits.Take(5))}");
                foreach (float start in new[] { 0f, 14f }) foreach (bool sprint in new[] { false, true })
                {
                    float at = start, v = 8f, slow = 99f, fast = 0f, time = 0f, cruise = sprint ? grind.sprint : grind.cruise; while (at <= q.Length && time < 90f) { const float dt = 1f / 60f; q.Point(at, out Vector3 to); v -= to.y * grind.slope * dt; v = Mathf.MoveTowards(v, cruise, (v < cruise ? grind.gathers : grind.loses) * dt); v = Mathf.Clamp(v, grind.slowest, grind.fastest); at += v * dt; time += dt; slow = Mathf.Min(slow, v); fast = Mathf.Max(fast, v); }
                    Vector3 p = q.Point(q.Length, out Vector3 way) + Vector3.up * (q.Thick + 0.02f), go = way * v + Vector3.up * grind.endLift; string on = "nothing"; Vector3 where = p; for (float t = 0f; t < 3f; t += 0.02f) { Vector3 next = p + go * 0.02f; if (Physics.SphereCast(p + Vector3.up * 0.4f, 0.3f, next - p, out RaycastHit hit, (next - p).magnitude, ~0, QueryTriggerInteraction.Ignore)) { if (hit.normal.y > 0.7f) { on = hit.collider.name; where = hit.point; break; } l.Say($"    he touches {hit.collider.name} at {hit.point:F1}"); go.x = go.z = 0f; next = p + Vector3.up * (go.y * 0.02f); } p = next; go.y -= 25f * 0.02f; }
                    l.Check(where.y > 40f && on != "nothing", $"the lights from {start:F0}{(sprint ? ", sprinting" : "")}: {time:F0} s, {slow:F0} to {fast:F0} fast, off the end at {v:F0} on to {on} at {where:F1}");
                }
                l.Check(Free(s.exit + Vector3.up * 0.05f), "room where he comes out " + In(s.exit)); l.Check(Physics.Raycast(s.exit + Vector3.up, Vector3.down, out RaycastHit roof, 2f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(roof.point.y - s.exit.y) < 0.3f, $"he comes out on the wardrobe's top, {roof.point.y:F2}");
                Vector3 stand = V((s.lastWide.x + s.lastWide.y) * 0.5f, s.lastTop.z + 0.05f, -371.5f); l.Check(Free(stand), "room at the way out " + In(stand)); l.Check(Objectives.Resolve(l.Scene, WardrobeRoot + "/6 The string of lights/Checkpoint") != null, "the step's checkpoint is found by its path");
                foreach (Vector3 f in new[] { V(s.shoes.to.x + 5f, s.shoes.deck, s.shoes.z), V(s.hatB.x + 6f, s.hatB.z, s.railZ + 3f), V(s.end.y - 5f, s.hatB.z, s.railZ), V(s.hats.from.x + 6f, s.hats.deck, s.hats.z), V(s.acrossX, s.hats.deck, s.hats.z + 3f), V((s.lastWide.x + s.lastWide.y) * 0.5f, s.lastTop.x, (s.lastZ.x + s.lastZ.y) * 0.5f) }) l.Check(Free(f + Vector3.up * 0.05f) && Physics.Raycast(f + Vector3.up * 0.5f, Vector3.down, 0.7f, ~0, QueryTriggerInteraction.Ignore), $"one can stand at {f:F0} {In(f + Vector3.up * 0.05f)}");
            }

            /// <summary>Along the boxes, by somebody who kicks off each one after <paramref name="kick"/> seconds.</summary>
            private void Kicks(WardrobeLayout.Lane a, WallRunSettings run, float kick)
            {
                const float G = 25f; int Side(int i) => i % 2 == 0 ? 1 : -1; float x = a.from.y - 1.5f, y = a.deck, z = a.z, v = 12.2f, vy = Mathf.Sqrt(2f * G * 2f), vz = 3.6f, t = 0f, low = 0f, top = -99f; int walls = 0, on = 0; bool wall = false; string end = "";
                while (end == "" && t < 40f)
                {
                    const float dt = 1f / 60f; t += dt; x += v * dt; y += vy * dt; int here = -1; for (int i = 0; i < a.boxes; i++) { float x0 = a.first + i * a.every; if (x >= x0 && x <= x0 + a.length && (on == 0 || Side(i) == on)) here = i; }
                    if (!wall) { vy -= G * dt; z += vz * dt; float feel = s.gap - 0.35f; if (Mathf.Abs(z - a.z) >= feel - run.reach * 0.6f && here >= 0 && on != 0 == (Side(here) == on) && y > a.floor && y + 0.9f < a.deck + a.over) { wall = true; walls++; on = Side(here); vy = Mathf.Max(run.startsUp, vy * run.keepsRise); low = 0f; } z = Mathf.Clamp(z, a.z - 6f, a.z + 6f); }
                    else { low += dt; vy -= run.sinks * dt; v = Mathf.MoveTowards(v, run.speed, run.gathers * dt); if (low >= kick || here < 0 || low >= run.seconds) { wall = false; vz = -on * run.jumpOut; on = -on; vy = Mathf.Sqrt(2f * G * run.jumpHeight); } }
                    top = Mathf.Max(top, y); if (x > a.to.x + 0.3f && y <= a.deck) end = x < a.to.y ? "on the deck" : "over the deck"; else if (y <= a.floor) end = $"DOWN at x {x:F0} after {walls} walls";
                }
                l.Check(end == "on the deck", $"boxes at {a.deck:F0}, a kick after {kick:F2} s: {walls} walls, {t:F1} s, {end}, {top - a.deck:F0} over it at most");
            }
        }
    }
}
#endif
