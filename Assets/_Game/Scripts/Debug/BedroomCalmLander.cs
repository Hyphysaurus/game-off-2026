#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0552, his playtest of 22 Dec: "the playroom is very much cluttered ... gate a MAJORITY of these new puzzles in
    /// different rooms/outside/or after we get the lights ON", "the night lamps UNDER the bed should glow a lot brighter", "the
    /// galaxy light should sit on the shelf ... where it can light up the room". Then "even the living room is feeling a
    /// bit crowded ... design space upstairs". Re-run safe. First Places, then Land (moves the games as they are), then Land Chase: the
    /// rabbit's hiding places are points of the world, so only its own lander can move it.</summary>
    public static class BedroomCalmLander
    {
        private static readonly string[] Wait = { "Cup Shuffle", "Copycat", "Steady Hand", "Picture By Numbers", "Set the Clock", "Colour Flood" };
        public static readonly string[] Moved = { "Odd Ball", "Push Your Luck", "Reversi", "Pinball", "Rail Puzzle", "Dance Mat", "Ring Tower", "Domino Line", "Goalkeeper", "Crane", "Balloon Landing", "Marble Ring", "Marble Maze", "Catch the Rabbit" };
        private static readonly Vector3 OnShelf = new Vector3(-116.5f, 0f, -52f);

        /// <summary>The new places into Data/MiniGamePlaces.asset; a place that is there already is his and stays.</summary>
        [MenuItem("Shift Jam/House/Bedroom Calm, 1: Places (D-0552)")]
        public static void Places() => Places(Moved);
        internal static void Places(string[] names)
        {
            MiniGamePlaces has = MiniGamePlaces.Load(); if (has == null) { Debug.LogWarning("[Bedroom Calm] no " + MiniGamePlaces.Path); return; }
            var fresh = ScriptableObject.CreateInstance<MiniGamePlaces>(); var all = has.places.ToList(); int n = 0;
            foreach (MiniGamePlaces.Place p in fresh.places) if (names.Contains(p.game) && all.All(q => q.game != p.game)) { all.Add(p); n++; }
            Object.DestroyImmediate(fresh); has.places = all.ToArray(); EditorUtility.SetDirty(has); AssetDatabase.SaveAssets(); Debug.Log($"[Bedroom Calm] {n} places added");
        }

        [MenuItem("Shift Jam/House/Bedroom Calm, 2: Land (D-0552)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Bedroom Calm"); if (!l.Open("Bedroom Calm")) return;
            RoomLights room = l.All.Select(t => t.GetComponent<RoomLights>()).FirstOrDefault(r => r != null && r.Key == "bedroom:lights");
            if (!l.Check(room != null, "the bedroom's lights")) { l.Finish(); return; }

            // the games that wait for the lights
            var games = new List<Object>();
            foreach (string name in Wait) { GameObject g = l.Scene.GetRootGameObjects().FirstOrDefault(r => r.name.StartsWith(name + " (D-")); if (l.Check(g != null, name)) games.Add(g); }
            l.Set(l.Root.gameObject.AddComponent<LightsOnGames>(), ("room", room), ("games", games.ToArray()));
            MiniGamePlaces places = MiniGamePlaces.Load(); foreach (string name in Moved) if (name != "Catch the Rabbit") Move(l, places, name);

            // the lamps under the bed
            NestLight[] lights = l.All.Where(t => t != null && t.root.name.StartsWith("Monster Nest")).Select(t => t.GetComponent<NestLight>()).Where(n => n != null).ToArray(); l.Check(lights.Length == 3, "three lamps under the bed");
            foreach (NestLight n in lights) { var glow = new SerializedObject(n).FindProperty("glow").objectReferenceValue as Light; if (!l.Check(glow != null, n.name)) continue; glow.intensity = 30f; glow.range = 60f; EditorUtility.SetDirty(glow); if (n.GetComponent<KeepLit>() == null) n.gameObject.AddComponent<KeepLit>(); }

            // the galaxy light, on the free end of the shelf by the door
            var lamp = l.FindPart<StarLamp>(); if (!l.Check(lamp != null, "the galaxy light")) { l.Finish(); return; }
            float top = Physics.RaycastAll(OnShelf + Vector3.up * 75f, Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(lamp.transform)).Select(h => h.point.y).DefaultIfEmpty(0f).Max();
            if (l.Check(top > 38f && top < 43f, $"the shelf's top board at {top:F1}"))
            {
                lamp.transform.SetPositionAndRotation(new Vector3(OnShelf.x, top, OnShelf.z), Quaternion.Euler(0f, 90f, 0f)); EditorUtility.SetDirty(lamp.transform);
                foreach (Light star in lamp.Stars) { star.intensity = 1100f; star.range = 200f; EditorUtility.SetDirty(star); }
                l.Set(lamp, ("lampsTo", 0.55f), ("ambientTo", 0.85f));
            }
            l.Finish();
        }

        /// <summary>A game as it is, its Play spot over its place, standing on the highest ground under it; its star goes along.</summary>
        internal static void Move(MiniGameLanding l, MiniGamePlaces places, string name)
        {
            GameObject g = l.Scene.GetRootGameObjects().FirstOrDefault(r => r.name.StartsWith(name + " (D-")); if (!l.Check(g != null, name)) return;
            if (GameHomesLander.Home(g.transform)) return;   // it has a home of its own (D-0568)
            if (!l.Check(places != null && places.Of(g.name, out _), name + " has a place (run Places first)")) return; places.Of(g.name, out MiniGamePlaces.Place to);
            Component play = GameStops.All().FirstOrDefault(c => c.transform.root == g.transform); if (!l.Check(play != null, name + "'s spot")) return;
            Vector3 at = play.transform.position; var box = new Bounds(at, Vector3.one); foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) if (!(r is ParticleSystemRenderer)) box.Encapsulate(r.bounds);
            Vector3 low = box.min - at, high = box.max - at; float top = float.MinValue; string on = ""; Physics.SyncTransforms();
            for (int i = 0; i <= 6; i++) for (int k = 0; k <= 6; k++)
                foreach (RaycastHit h in Physics.RaycastAll(new Vector3(to.wish.x + Mathf.Lerp(low.x, high.x, i / 6f), to.wish.y + 30f, to.wish.z + Mathf.Lerp(low.z, high.z, k / 6f)), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(g.transform)).OrderBy(h => h.distance).Take(1)) if (h.point.y > top) { top = h.point.y; on = h.collider.transform.root.name + "/" + h.collider.name; }
            if (!l.Check(Mathf.Abs(top - to.wish.y) < 2f, $"{name}: ground at {top:F1} ({on}); its box {low:F0} to {high:F0}")) return;
            Vector3 off = at - g.transform.position; g.transform.position = new Vector3(to.wish.x, top, to.wish.z) - new Vector3(off.x, 0f, off.z); EditorUtility.SetDirty(g.transform); Physics.SyncTransforms();
            float tall = Mathf.Max(3f, high.y); string[] way = Physics.OverlapBox(new Vector3(to.wish.x + (low.x + high.x) * 0.5f, top + 0.4f + tall * 0.5f, to.wish.z + (low.z + high.z) * 0.5f), new Vector3((high.x - low.x) * 0.5f, tall * 0.5f, (high.z - low.z) * 0.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Where(c => !c.transform.IsChildOf(g.transform)).Select(c => c.name).Distinct().ToArray();
            l.Check(way.Length == 0, $"{name}: nothing in the way {string.Join(", ", way)}");
            l.Check(GameStops.Stand(play, ShiftSize.Toy, 1f, g.transform, out _, out _), name + ": the toy can stand there");
            string room = MiniGameLanding.RoomAt(play.transform.position + Vector3.up * 0.9f); l.Check(room == to.room, $"{name} counts as {room}");
            foreach (MonoBehaviour b in play.GetComponents<MonoBehaviour>())
            {
                string n = b.GetType().Name; if (!n.EndsWith("Game")) continue; Object s = Resources.Load(n.Substring(0, n.Length - 4) + "Settings");
                if (s != null && s.GetType().GetField("star")?.GetValue(s) is string id && id.Length > 0) l.Star(id, name, room);
            }
        }
    }
}
#endif
