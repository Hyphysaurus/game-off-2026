#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the upstairs (D-0542) and checks it: a life-size body taken along the whole way, the Stairway Run's road clear,
    /// the glide out of the playroom window clear, and the games room a zone of its own.</summary>
    public static class UpstairsLander
    {
        private const float Tall = 63f, Round = 10.5f, StepUp = 10.5f;   // 1.8 tall, 0.3 round and a step of 0.3, 35 times

        [MenuItem("Shift Jam/House/Land Upstairs (D-0542)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Upstairs"); if (!l.Open(CourseBuilder.UpstairsRoot)) return;
            var u = AssetDatabase.LoadAssetAtPath<UpstairsLayout>(UpstairsLayout.Path); if (u == null) { u = ScriptableObject.CreateInstance<UpstairsLayout>(); AssetDatabase.CreateAsset(u, UpstairsLayout.Path); }
            CourseBuilder.BuildUpstairs(l, u); if (!l.Ok) { l.Finish(); return; }
            string shell = HouseShellBuilder.Land(l.Scene); l.Check(!shell.Contains("NOT landed"), "the house shell laid again"); Physics.SyncTransforms();
            Zone(l, u);

            Moving = true; Ways(l, u); Moving = false;

            // the road and the window
            Transform track = Objectives.Resolve(l.Scene, u.downstairs)?.Find(u.track); var inTheWay = new HashSet<string>();
            if (l.Check(track != null, "the Stairway Run's road found")) foreach (BoxCollider r in track.GetComponentsInChildren<BoxCollider>()) { Vector3 size = Vector3.Scale(r.size, r.transform.lossyScale) * 0.5f; size = new Vector3(Mathf.Abs(size.x) * 0.98f, Mathf.Max(Mathf.Abs(size.y), 4f), Mathf.Abs(size.z) * 0.98f); foreach (Collider c in Physics.OverlapBox(r.transform.TransformPoint(r.center) + r.transform.up * 4.5f, size, r.transform.rotation, ~0, QueryTriggerInteraction.Ignore)) if (c.transform.IsChildOf(l.Root)) inTheWay.Add($"{c.name} at {r.bounds.center}"); }
            l.Check(inTheWay.Count == 0, "nothing new stands on the road" + (inTheWay.Count > 0 ? ": " + string.Join("; ", inTheWay.Take(6)) : ""));
            bool glide = true; foreach (float x in new[] { 462f, 480f, 498f }) if (Physics.SphereCast(new Vector3(x, 45f, 24f), 1.5f, new Vector3(0f, -0.2f, 1f), out RaycastHit hit, 160f, ~0, QueryTriggerInteraction.Ignore) && hit.transform.IsChildOf(l.Root)) { glide = false; l.Say($"the glide from x {x} meets {hit.transform.name} at {hit.point}"); }
            l.Check(glide, "the glide out of the playroom window is free");

            l.Picture("up-stairs", new Vector3(345f, -40f, 48f), new Vector3(440f, -20f, 74f), 75f); l.Picture("up-gallery", new Vector3(150f, 70f, 112f), new Vector3(420f, 14f, 90f), 70f); l.Picture("up-arch", new Vector3(200f, 60f, -30f), new Vector3(330f, 30f, -84f), 70f); l.Picture("up-landing", new Vector3(446f, 12f, 70f), new Vector3(380f, -20f, 150f), 80f); l.Picture("up-hall", new Vector3(316f, 55f, 70f), new Vector3(150f, 30f, 122f), 72f); l.Picture("up-bridge", new Vector3(292f, 62f, 104f), new Vector3(400f, 14f, 40f), 75f);
            l.Picture("up-games", new Vector3(146f, 78f, 50f), new Vector3(240f, 5f, -80f), 75f); l.Picture("up-bedroom-door", new Vector3(20f, 70f, 60f), new Vector3(130f, 45f, 97f), 55f); l.Picture("up-playroom-door", new Vector3(440f, 60f, -90f), new Vector3(400f, 40f, 22f), 55f); l.Picture("up-outside", new Vector3(560f, 120f, 420f), new Vector3(300f, 20f, 80f), 50f); l.Picture("up-porch", new Vector3(500f, -140f, 215f), new Vector3(385f, -40f, 110f), 65f); l.Picture("up-above", new Vector3(330f, 420f, 260f), new Vector3(310f, 0f, 20f), 55f);
            l.Finish();
        }

        /// <summary>The four ways a life-size player can go up here, the doors open.</summary>
        internal static void Ways(MiniGameLanding l, UpstairsLayout u)
        {
            List<Collider> shut = Object.FindObjectsByType<HouseDoor>(FindObjectsSortMode.None).SelectMany(d => d.GetComponentsInChildren<Collider>()).Where(c => c.name == "Shut").ToList(); l.Check(shut.Count >= 2, "the doors up here"); foreach (Collider c in shut) c.enabled = false; Physics.SyncTransforms();
            float lane = u.stairsNorth - Round - 1f, landX = (u.landing.xMin + u.landing.xMax) * 0.5f, top = u.hall.xMax - 14f, landZ = u.FlightZ, doorX = (u.playroomDoor.x + u.playroomDoor.y) * 0.5f, doorZ = (u.bedroomDoor.x + u.bedroomDoor.y) * 0.5f, archX = (u.arch.x + u.arch.y) * 0.5f;
            Walk(l, "the living room to the hall", new Vector3(245f, -160f, lane - 3f), V(285f, lane - 3f), V(330f, lane), V(landX + 6f, lane), V(landX + 6f, 90f), V(landX, landZ), V(top - 20f, landZ));
            // the hall to the playroom's own door: past an open leaf and over the stairwell's board, so with the real controller, in HouseSolidLander
            // past what stands there since the games have homes (D-0568): south of the rug and its cushions, round the couch table, up to the cushions at the gallery's end
            Walk(l, "the hall to the bedroom", new Vector3(top - 20f, 0f, landZ), V(290f, 100f), V(160f, doorZ), V(105f, doorZ));
            Walk(l, "the hall to the games room", new Vector3(top - 20f, 0f, landZ), V(290f, 100f), V(archX, 82f), V(archX, 0f), V(227f, -30f), V(227f, -60f));
            Walk(l, "the games room to the playroom, through the wide arch", new Vector3(227f, 0f, -50f), V(255f, -58f), V(272f, (u.wideArch.x + u.wideArch.y) * 0.5f + 4f), V(345f, (u.wideArch.x + u.wideArch.y) * 0.5f));
            Walk(l, "round the flight's railing to the floor before the playroom's door", new Vector3(top - 20f, 0f, landZ), V(300f, 95f), V(376f, 76f), V(376f, 44f), V(360f, 92f), V(300f, 95f));
            foreach (Collider c in shut) c.enabled = true;

        }

        private static Vector3 V(float x, float z) => new Vector3(x, 0f, z);

        /// <summary>A body taken from point to point: its feet on the highest ground under it, never up more than a step, and
        /// nothing solid in its round or its height.</summary>
        internal static void Walk(MiniGameLanding l, string name, Vector3 from, params Vector3[] to)
        {
            Vector3 at = from; float most = 0f; var hits = new List<string>();
            foreach (Vector3 goal in to)
                while (new Vector2(goal.x - at.x, goal.z - at.z).magnitude > 1f)
                {
                    Vector3 next = Vector3.MoveTowards(new Vector3(at.x, 0f, at.z), new Vector3(goal.x, 0f, goal.z), 2f); float ground = float.MinValue;
                    for (int i = 0; i <= 12; i++) { Vector3 ring = i == 12 ? Vector3.zero : Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * (Round * 0.95f); foreach (RaycastHit h in Physics.RaycastAll(new Vector3(next.x, at.y + StepUp + 0.5f, next.z) + ring, Vector3.down, StepUp + 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (!Loose(h.collider)) ground = Mathf.Max(ground, h.point.y); }
                    if (ground == float.MinValue) { l.Fail($"{name}: no ground at {next}, feet were at {at.y:F0}"); return; }
                    most = Mathf.Max(most, ground - at.y); at = new Vector3(next.x, ground, next.z);
                    foreach (Collider c in Physics.OverlapCapsule(at + Vector3.up * (Round + 0.4f), at + Vector3.up * (Tall - Round), Round - 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (!Loose(c)) hits.Add($"{c.name} at {at}");
                }
            l.Check(hits.Count == 0, $"life size walks {name}, highest step {most:F1}" + (hits.Count > 0 ? $"; {hits.Count} touches: " + string.Join("; ", hits.GroupBy(h => h.Split(" at ")[0]).Take(6).Select(g => g.First())) : ""));
        }

        /// <summary>Things a life-size player pushes or steps over: bodies, monsters, the toy road's guards.</summary>
        private static bool Loose(Collider c) => c.attachedRigidbody != null || c.bounds.size.y < 4f && c.bounds.size.magnitude < 40f || c.GetComponentInParent<CharacterController>() != null || Moving && MiniGameLanding.IsGame(c.transform.root.name);
        private static bool Moving;   // two games still stand in the new door's way until they are landed again

        private static void Zone(MiniGameLanding l, UpstairsLayout u)
        {
            var set = Resources.Load<ObjectiveSet>("ObjectiveSet"); var so = new SerializedObject(set); SerializedProperty zones = so.FindProperty("zones"); bool have = set.zones.Any(z => z.id == "games-room");
            if (!have)
            {
                int i = zones.arraySize++; SerializedProperty z = zones.GetArrayElementAtIndex(i); z.FindPropertyRelative("id").stringValue = "games-room"; z.FindPropertyRelative("title").stringValue = "Games Room"; z.FindPropertyRelative("room").stringValue = "Games Room"; z.FindPropertyRelative("order").intValue = 8; z.FindPropertyRelative("scene").stringValue = ObjectiveSet.House;
                foreach (string no in new[] { "wholeScene", "fromStart", "outdoors" }) z.FindPropertyRelative(no).boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(set); l.Say("a zone for the games room added to the sticker chart");
            }
            foreach (Rect r in new[] { u.games, Rect.MinMaxRect(u.hall.xMin, u.hall.yMin, u.landing.xMax, u.hall.yMax), Rect.MinMaxRect(u.bridge.xMin, u.bridge.yMin, u.landing.xMax, u.bridge.yMax) }) { var g = new GameObject("Zone games room"); g.layer = 2; g.transform.SetParent(l.Root, false); g.transform.position = new Vector3(r.center.x, u.tall * 0.5f, r.center.y); var b = g.AddComponent<BoxCollider>(); b.isTrigger = true; b.size = new Vector3(r.width, u.tall + 2f, r.height); g.AddComponent<ZoneBox>().Setup("games-room"); }
        }
    }
}
#endif
