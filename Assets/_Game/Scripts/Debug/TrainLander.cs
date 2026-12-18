#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lays the toy railway on the living room floor (D-0426) from the pack's track. Re-run safe: replaces its own root.</summary>
    public static class TrainLander
    {
        private const string Toys = "Assets/_Imports/ithappy/Playroom/Prefabs/Toys/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private static readonly Vector3 Middle = new Vector3(296f, -160f, -104f);
        private const int Long = 10, Short = 2;
        private const float Piece = 5f, Radius = 17.5f, Spacing = 8.4f;

        [MenuItem("Shift Jam/Mini Games/Land Train (D-0426)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Train");
            if (!l.Open("Train (D-0426)")) return;
            var s = l.Settings<TrainSettings>(TrainSettings.ResourceName);
            l.Cue(s, "rolling", Sfx + "Toys/Locomotive_Moving_Loop.wav");
            l.Cue(s, "whistle", Sfx + "Toys/Locomotive_Whistle_v1.wav");
            l.Cue(s, "load", Sfx + "UI/UI_Confirm_v1.wav");
            l.Cue(s, "crash", Sfx + "Toys/Ball_Bounce_v2.wav");
            l.Cue(s, "done", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Train run", "Living Room");

            var track = new RailOval { longSide = Long * Piece, shortSide = Short * Piece, radius = Radius };
            float floor = l.TopOf(Middle + Vector3.up * 20f, 40f);
            l.Check(Mathf.Abs(floor + 160f) < 1f, $"the floor is under it (y {floor:F2})");
            l.Root.position = new Vector3(Middle.x, floor, Middle.z);
            // the long sides run along x: the start's back points along +x
            Quaternion turn = Quaternion.LookRotation(Vector3.left);
            Vector3 toMiddle = new Vector3(Radius + track.shortSide * 0.5f, 0f, -track.longSide * 0.5f);
            Transform rails = l.Child("Rails", l.Root, l.Root.position - turn * toMiddle, turn);

            Vector3 at = Vector3.zero, ahead = Vector3.back; float along = 0f, off = 0f;
            for (int side = 0; side < 4; side++)
            {
                for (int i = 0; i < ((side & 1) == 0 ? Long : Short); i++) { Lay(l, rails, "Railway_01", at, ahead); at += ahead * Piece; along += Piece; }
                Vector3 left = new Vector3(-ahead.z, 0f, ahead.x);
                Lay(l, rails, "Railway_03", at, ahead); at += (ahead + left) * Radius; ahead = left; along += track.Bend;
                track.At(along - 0.001f, out Vector3 p, out Vector3 f, out _); off = Mathf.Max(off, (p - at).magnitude, (f - ahead).magnitude);
            }
            l.Check(off < 0.05f && at.magnitude < 0.01f && Mathf.Abs(along - track.Length) < 0.01f, $"the track closes, and the train's path lies on it ({track.Length:F0} round, furthest off {off:F3})");

            float first = track.longSide * 0.5f + Spacing, second = first + track.Length * 0.5f;
            Transform one = Station(l, rails, track, first - Spacing, "Station 1"), two = Station(l, rails, track, second - Spacing, "Station 2");
            string[] names = { "Train_Locomotive_01", "Train_Carriage_01", "Train_Logs_01", "Train_Carriage_02" };
            var cars = new Transform[names.Length];
            for (int i = 0; i < names.Length; i++) cars[i] = l.Place(Toys + names[i] + ".prefab", l.Root).transform;
            foreach (Transform c in cars) foreach (Rigidbody b in c.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(b);

            GameObject block = l.Place(AssetDatabase.FindAssets("Cube_Alphabet t:Prefab", new[] { "Assets/_Imports/ithappy/Playroom" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).FirstOrDefault() ?? "none", cars[1], "Block aboard");
            if (block == null) { l.Finish(); return; }
            foreach (Component c in block.GetComponentsInChildren<Component>().Where(c => c is Collider || c is Rigidbody).OrderBy(c => c is Rigidbody ? 1 : 0)) Object.DestroyImmediate(c);
            Vector3 big = MiniGameLanding.Box(block.transform).size;
            block.transform.localScale *= 2.4f / Mathf.Max(big.x, big.y, big.z);

            var mark = GameObject.CreatePrimitive(PrimitiveType.Cube); mark.name = "Stop mark"; Object.DestroyImmediate(mark.GetComponent<Collider>());
            mark.transform.SetParent(l.Root, false); mark.transform.localScale = new Vector3(9f, 0.14f, s.stopWithin * 2f);
            Material glow = l.Glow("Assets/_Game/Art/MiniGames/TrainMark.mat"); glow.SetColor("_BaseColor", new Color(1f, 0.82f, 0.2f, 0.6f)); EditorUtility.SetDirty(glow);
            var paint = mark.GetComponent<MeshRenderer>(); paint.sharedMaterial = glow; paint.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Transform view = l.Child("View", l.Root, l.Root.position, Quaternion.identity);
            track.At(first, out Vector3 stand, out Vector3 stands, out _);
            Transform spot = l.Child("Drive", l.Root, rails.TransformPoint(stand), rails.rotation * Quaternion.LookRotation(stands));
            spot.gameObject.layer = 2;
            var box = spot.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(11f, 8f, 13f); box.center = Vector3.up * 4f;
            spot.gameObject.AddComponent<ClawGameView>();
            var session = spot.gameObject.AddComponent<MiniGameSession>();
            var game = spot.gameObject.AddComponent<TrainGame>();
            l.Set(game, ("session", session), ("rails", rails), ("track.longSide", track.longSide), ("track.shortSide", track.shortSide), ("track.radius", track.radius),
                ("firstStop", first), ("secondStop", second), ("cars", cars.Cast<Object>().ToArray()), ("spacing", Spacing), ("cargo", block.transform),
                ("cargoSeat", new Vector3(0f, 3.8f + 0.02f, 0f)), ("firstPlatform", one), ("secondPlatform", two), ("mark", mark.transform), ("view", view));
            game.Pose(first);
            block.transform.localPosition = new Vector3(0f, 3.82f, 0f);
            mark.transform.SetPositionAndRotation(rails.TransformPoint(stand), spot.rotation);

            // nothing of the house stands on the line
            Physics.SyncTransforms();
            for (float d = 0f; d < track.Length; d += 2f)
            {
                track.At(d, out Vector3 p, out Vector3 f, out _);
                foreach (Collider c in Physics.OverlapBox(rails.TransformPoint(p) + Vector3.up * 3.2f, new Vector3(2.2f, 2.4f, 1f), rails.rotation * Quaternion.LookRotation(f), ~0, QueryTriggerInteraction.Ignore))
                    if (!c.transform.IsChildOf(l.Root)) { l.Fail($"in the way at {d:F0}: {c.name} {c.bounds}"); d = track.Length; break; }
            }
            foreach (float care in new[] { 0f, 1f, 2.5f })
            {
                var run = new TrainRun(s, track, first, second);
                while (!run.Over) run.Tick(1f / 60f, run.Robot(care));
                l.Say($"a driver with care {care}: {run.Delivered} deliveries, tipped {run.Tips}");
                if (care == 1f) l.Check(run.Delivered >= s.starDeliveries && run.Tips == 0, $"a careful driver reaches the star ({run.Delivered} of {s.starDeliveries})");
            }
            var wild = new TrainRun(s, track, first, second);
            while (!wild.Over) wild.Tick(1f / 60f, 1f);
            l.Check(wild.Tips > 0 && wild.Delivered == 0, $"full steam all the way tips over ({wild.Tips} times) and delivers nothing");

            l.Picture("train_all", l.Root.position + new Vector3(0f, 62f, -78f), l.Root.position, 55f);
            l.Picture("train_start", cars[0].position - cars[0].forward * s.behind + Vector3.up * s.above, cars[0].position + cars[0].forward * 10f + Vector3.up * 2f, s.fieldOfView);
            l.Picture("train_side", cars[1].position - cars[0].right * 24f + Vector3.up * 9f, cars[1].position + Vector3.up * 3f, 60f);
            mark.SetActive(false);
            l.Finish();
        }

        private static void Lay(MiniGameLanding l, Transform rails, string name, Vector3 at, Vector3 ahead)
        {
            GameObject go = l.Place(Toys + name + ".prefab", rails);
            if (go == null) return;
            go.transform.localPosition = at; go.transform.localRotation = Quaternion.LookRotation(-ahead);
        }

        /// <summary>The station house on the outside of the track, and the place on its near edge where blocks wait.</summary>
        private static Transform Station(MiniGameLanding l, Transform rails, RailOval track, float s, string name)
        {
            track.At(s, out Vector3 at, out Vector3 ahead, out _);
            Vector3 outside = new Vector3(ahead.z, 0f, -ahead.x);
            GameObject house = l.Place(Toys + "Train_Station_01.prefab", l.Root, name);
            house.transform.SetPositionAndRotation(rails.TransformPoint(at + outside * 9.5f), rails.rotation * Quaternion.LookRotation(-outside));
            Physics.SyncTransforms();
            Bounds b = MiniGameLanding.Box(house.transform);
            foreach (Collider c in Physics.OverlapBox(b.center + Vector3.up * 1f, b.extents - new Vector3(0.2f, 1f, 0.2f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(l.Root)) l.Fail(name + " stands in " + c.name);
            return l.Child(name + " platform", l.Root, rails.TransformPoint(at + outside * 4f) + Vector3.up * 0.1f, Quaternion.identity);
        }
    }
}
#endif
