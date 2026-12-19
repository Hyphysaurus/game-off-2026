#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the toy tank battle on the living room floor (D-0428). Re-run safe: replaces its own root.</summary>
    public static class TankLander
    {
        private const string Army = "Assets/_Imports/ithappy/Playroom/Prefabs/Army/", Tanks = "Assets/_Imports/ithappy/Battle_Stadium/Demonstration/Prefabs/",
            Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private static readonly Vector3 Middle = new Vector3(420f, -160f, -275f);
        private static readonly Vector2 Half = new Vector2(36f, 24f), WallHalf = new Vector2(4.6f, 0.5f);

        [MenuItem("Shift Jam/Mini Games/Land Tanks (D-0428)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Tanks");
            if (!l.Open("Tank Battle (D-0428)")) return;
            var s = l.Settings<TankSettings>(TankSettings.ResourceName);
            l.Cue(s, "fire", Sfx + "Toys/Toy_Tank_Shot_v1.wav");
            l.Cue(s, "bounce", Sfx + "UI/UI_Click_v1.wav");
            l.Cue(s, "hit", Sfx + "Toys/Wooden_Toy_Drop_v1.wav");
            l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Cue(s, "lose", Sfx + "UI/Defeat.wav");
            l.Star(s.star, "Tank battle", "Downstairs");

            float floor = l.TopOf(Middle + Vector3.up * 20f, 40f);
            l.Check(Mathf.Abs(floor + 160f) < 0.5f, "the floor is under it");
            foreach (Collider c in Physics.OverlapBox(new Vector3(Middle.x, floor + 30.1f, Middle.z), new Vector3(Half.x + 2f, 30f, Half.y + 2f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                l.Fail("in the way: " + c.name + " " + c.bounds);
            l.Root.position = new Vector3(Middle.x, floor, Middle.z);
            Transform field = l.Child("Field", l.Root, l.Root.position, Quaternion.identity);

            for (int i = 0; i < 8; i++) foreach (float z in new[] { -Half.y, Half.y }) Bags(l, field, new Vector3(-Half.x + 4.5f + i * 9f, 0f, z), 0f, 9f);
            for (int i = 0; i < 6; i++) foreach (float x in new[] { -Half.x, Half.x }) Bags(l, field, new Vector3(x, 0f, -Half.y + 4f + i * 8f), 90f, 8f);
            var walls = new List<Transform>();
            foreach (var (x, z, turned) in new[] { (-14f, 8f, false), (14f, -8f, false), (0f, 0f, true), (-20f, -8f, true), (20f, 8f, true) })
            {
                GameObject w = l.Place(Army + "Army_Brickwall_01.prefab", field, "Wall " + (walls.Count + 1));
                w.transform.localPosition = new Vector3(x, 0f, z); w.transform.localRotation = Quaternion.Euler(0f, turned ? 90f : 0f, 0f);
                walls.Add(w.transform);
            }

            Transform mine = Tank(l, field, 2, "Your tank", new Vector3(-29f, 0f, -17f), 45f);
            Transform[] still = { Tank(l, field, 1, "Tank that stands 1", new Vector3(28f, 0f, 16f), 220f), Tank(l, field, 1, "Tank that stands 2", new Vector3(-6f, 0f, 17f), 180f) };
            Transform[] drive = { Tank(l, field, 3, "Tank that drives 1", new Vector3(28f, 0f, -14f), 290f), Tank(l, field, 3, "Tank that drives 2", new Vector3(8f, 0f, 12f), 200f) };
            int most = s.waves.Max(w => w.x), mostMoving = s.waves.Max(w => w.y);
            l.Check(most <= still.Length && mostMoving <= drive.Length, "there is a toy for every tank of the biggest wave");

            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere); ball.name = "Shell"; Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.transform.SetParent(field, false); ball.transform.localScale = Vector3.one * 1.5f; ball.transform.localPosition = new Vector3(0f, 3.4f, -15f);
            Material glow = l.Glow("Assets/_Game/Art/MiniGames/TankShell.mat"); glow.SetColor("_BaseColor", new Color(1f, 0.9f, 0.35f, 1f)); EditorUtility.SetDirty(glow);
            ball.GetComponent<MeshRenderer>().sharedMaterial = glow;

            l.Root.gameObject.layer = 2;
            var box = l.Root.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * 4f; box.size = new Vector3(Half.x * 2f + 14f, 8f, Half.y * 2f + 14f);
            Transform view = l.Child("View", l.Root, l.Root.position + new Vector3(0f, 78f, -38f), Quaternion.identity);
            view.rotation = Quaternion.LookRotation(l.Root.position + Vector3.back * 1.5f - view.position);
            l.Root.gameObject.AddComponent<ClawGameView>();
            var session = l.Root.gameObject.AddComponent<MiniGameSession>();
            l.NoOutline(l.Root.gameObject);
            l.Set(l.Root.gameObject.AddComponent<TankGame>(), ("session", session), ("view", view), ("field", field), ("half", Half), ("walls", walls.Cast<Object>().ToArray()), ("wallHalf", WallHalf),
                ("mine", mine), ("standing", still.Cast<Object>().ToArray()), ("driving", drive.Cast<Object>().ToArray()), ("shell", ball.transform));

            // the battle, fought by a plain driver and by one who does nothing
            Rect[] boxes = TankGame.WallBoxes(field, walls.ToArray(), WallHalf);
            int won = 0, idle = 0, stuck = 0; float longest = 0f;
            for (int seed = 1; seed <= 40; seed++)
            {
                var b = new TankBattle(s, Half, boxes, seed); float t = 0f; var dice = new System.Random(seed); Vector2 way = Vector2.up; float turn = 0f;
                for (; t < 300f && !b.Over; t += 1f / 60f)
                {
                    if (t >= turn) { turn = t + 0.8f; way = TankBattle.Way((float)dice.NextDouble() * 360f); }
                    TankBattle.Tank seen = b.Seen();
                    b.Tick(1f / 60f, way, seen != null ? TankBattle.Angle(seen.Pos - b.Me.Pos) : b.Me.Heading, seen != null);
                    foreach (TankBattle.Tank k in b.Tanks) if (Mathf.Abs(k.Pos.x) > Half.x || Mathf.Abs(k.Pos.y) > Half.y || float.IsNaN(k.Pos.x)) { l.Fail("a tank left the ring"); t = 999f; break; }
                }
                if (b.Won) won++; if (!b.Over) stuck++; longest = Mathf.Max(longest, t);
                var lazy = new TankBattle(s, Half, boxes, seed);
                for (t = 0f; t < 300f && !lazy.Over; t += 1f / 60f) lazy.Tick(1f / 60f, Vector2.zero, 0f, false);
                if (lazy.Lost) idle++;
            }
            l.Check(won >= 8 && won <= 36, $"a driver who wanders blindly and shoots what it sees wins {won} of 40 ({stuck} not decided in five minutes, longest {longest:F0} s)");
            l.Check(idle >= 36, $"a player who does nothing loses {idle} of 40");

            l.Picture("tanks", view.position, l.Root.position + Vector3.back * 1.5f, s.fieldOfView);
            l.Picture("tanks_low", l.Root.position + new Vector3(-48f, 16f, -34f), l.Root.position, 55f);
            ball.SetActive(false);
            l.Finish();
        }

        private static void Bags(MiniGameLanding l, Transform field, Vector3 at, float turn, float length)
        {
            GameObject b = l.Place(Army + "Army_Sandbags_01.prefab", field, "Sandbags");
            b.transform.localPosition = at; b.transform.localRotation = Quaternion.Euler(0f, turn, 0f); b.transform.localScale = new Vector3(length / 8.6f, 1f, 1f);
        }

        /// <summary>The pack's ready tank without its scripts: only the model.</summary>
        private static Transform Tank(MiniGameLanding l, Transform field, int kind, string name, Vector3 at, float heading)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Tanks + $"Tank_{kind}_001.prefab");
            if (prefab == null) { l.Fail("no tank " + kind); return new GameObject(name).transform; }
            var t = Object.Instantiate(prefab.transform.Find("Model").gameObject, field).transform;
            t.name = name; t.localPosition = at; t.localRotation = Quaternion.Euler(0f, heading, 0f); t.localScale = Vector3.one * 0.8f;
            return t;
        }
    }
}
#endif
