#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the computer's game menu and the three discs (D-0424). Re-run safe: replaces its own root. A disc he has
    /// moved goes back to its place on a re-run.</summary>
    public static class ArcadeLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Arcade (D-0424)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Arcade");
            if (!l.Open("Arcade (D-0424)")) return;
            var computer = l.FindPart<FamilyComputer>();
            if (!l.Check(computer != null && computer.Glass != null, "the family computer is in the playroom")) { l.Finish(); return; }
            var s = l.Settings<ArcadeSettings>(ArcadeSettings.ResourceName);
            l.Cue(s, "boot", Sfx + "Props/Computer_Boot_v1.wav");
            l.Cue(s, "move", Sfx + "UI/UI_Click_v1.wav");
            l.Cue(s, "pick", Sfx + "UI/UI_Confirm_v1.wav");
            l.Cue(s, "refuse", Sfx + "UI/Error_v2.wav");
            l.Cue(s, "hit", Sfx + "UI/UI_Click_v1.wav");
            l.Cue(s, "score", Sfx + "UI/UI_Confirm_v1.wav");
            l.Cue(s, "lose", Sfx + "UI/Error_v2.wav");
            l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Cue(s, "disc", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Disc scores", "Playroom");

            // the menu's own play spot, exactly over Paddle Rally's
            var box = computer.GetComponent<BoxCollider>();
            Transform spot = l.Child("Game menu", l.Root, computer.transform.position, computer.transform.rotation);
            spot.gameObject.layer = computer.gameObject.layer;
            Vector3 big = computer.transform.lossyScale; spot.localScale = big;
            var mine = spot.gameObject.AddComponent<BoxCollider>(); mine.isTrigger = true; mine.center = box.center; mine.size = box.size;
            Transform glass = computer.Glass;
            Transform view = l.Child("View", l.Root, glass.position - glass.forward * 34f + Vector3.up * 2f, Quaternion.identity);
            view.rotation = Quaternion.LookRotation(glass.position - view.position);
            spot.gameObject.AddComponent<ClawGameView>();
            var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<ArcadeComputer>(), ("session", session), ("computer", computer), ("view", view));
            l.Picture("arcade_view", view.position, glass.position, 40f);

            Disc(l, "bricks", "Brick Bounce", "CD_01", 0f, new Vector3(300, 0, -60), new Vector3(370, 0, -60), new Vector3(400, 0, -100), new Vector3(440, 0, -60));
            Disc(l, "worm", "Hungry Worm", "CD_02", 0f, new Vector3(80, 0, -100), new Vector3(40, 0, -60), new Vector3(60, 0, 80));
            Disc(l, "bugs", "Bug Swarm", "CD_01", -160f, new Vector3(345, -160, -45), new Vector3(440, -160, -110), new Vector3(360, -160, -30));
            Disc(l, "road", "Road Hop", "CD_02", 0f, new Vector3(-60, 0, -100), new Vector3(0, 0, -100), new Vector3(-90, 0, -60));
            Disc(l, "fall", "Block Fall", "CD_01", -160f, new Vector3(230, -160, -310), new Vector3(260, -160, -240), new Vector3(440, -160, -60));
            Disc(l, "crumbs", "Crumb Chase", "CD_02", -160f, new Vector3(470, -160, -300), new Vector3(300, -160, -60), new Vector3(250, -160, -200), new Vector3(400, -160, -330));
            Disc(l, "moon", "Moon Drop", "CD_01", 0f, new Vector3(480, 0, -300), new Vector3(330, 0, -330), new Vector3(480, 0, -60), new Vector3(300, 0, -60), new Vector3(370, 0, -60));
            Disc(l, "merge", "Number Merge", "CD_02", 0f, l.Free(new Vector3(60, 0, 30), new Vector2(12.5f, 12.5f), 66f, 170f));
            Disc(l, "moles", "Mole Garden", "CD_01", -160f, new Vector3(636, -160, -90), new Vector3(560, -160, -40), new Vector3(640, -160, -50), new Vector3(500, -160, -180));
            Disc(l, "sky", "Falling Stones", "CD_02", l.TopOf(new Vector3(560f, -100f, 250f), 120f), l.Free(new Vector3(470f, l.TopOf(new Vector3(560f, -100f, 250f), 120f), 150f), new Vector2(12.5f, 12.5f), 66f, 220f));
            Disc(l, "cave", "Cave Flyer", "CD_01", 0f, l.Free(new Vector3(-40f, 0f, 60f), new Vector2(12.5f, 12.5f), 66f, 200f));
            Games(l);
            l.Finish();
        }

        private static void Disc(MiniGameLanding l, string game, string title, string prop, float floor, params Vector3[] spots)
        {
            foreach (float room in new[] { 12f, 6.5f })   // open floor first, then just room for the beam
            foreach (Vector3 spot in spots)
            {
                if (!Physics.Raycast(spot + Vector3.up * 60f, Vector3.down, out RaycastHit hit, 70f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - floor) > 1.5f) continue;
                if (Physics.CheckBox(hit.point + Vector3.up * 34f, new Vector3(room, 32.5f, room), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                Transform t = l.Child("Disc: " + title, l.Root, hit.point + Vector3.up * 5.4f, Quaternion.identity);
                t.gameObject.layer = 2;
                var touch = t.gameObject.AddComponent<SphereCollider>(); touch.isTrigger = true; touch.radius = 5f;
                Transform look = l.Child("Look", t, t.position, Quaternion.identity);
                GameObject cd = l.Place(Pack + "Prefabs/Other/" + prop + ".prefab", look);
                if (cd == null) return;
                foreach (Collider c in cd.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                cd.transform.localScale *= 1.4f;
                cd.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // on its edge, its face to the room
                cd.transform.position += look.position - MiniGameLanding.Box(cd.transform).center;
                Bounds b = MiniGameLanding.Box(cd.transform);
                // a beam of light, seen from across the room at either size: a disc alone is lost on the carpet
                var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                beam.name = "Beam"; Object.DestroyImmediate(beam.GetComponent<Collider>());
                beam.transform.SetParent(look, false);
                beam.transform.position = hit.point + Vector3.up * 10f; beam.transform.localScale = new Vector3(9f, 10f, 9f);
                Material gold = l.Glow("Assets/_Game/Art/MiniGames/DiscBeam.mat");
                gold.SetColor("_BaseColor", new Color(1f, 0.82f, 0.25f, 0.2f)); EditorUtility.SetDirty(gold);
                var shine = beam.GetComponent<MeshRenderer>(); shine.sharedMaterial = gold; shine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                l.Check(b.size.y > 4f && b.min.y > hit.point.y + 0.5f, $"disc '{game}' stands at {t.position}, {b.size} big, clear of the floor");
                l.Set(t.gameObject.AddComponent<DiscPickup>(), ("game", game), ("title", title), ("look", look));
                l.Picture("disc_" + game, t.position + (game == "worm" ? new Vector3(-40f, 24f, 45f) : new Vector3(30f, 24f, 52f)), t.position, 45f);
                return;
            }
            l.Fail("no free floor for the disc '" + game + "'");
        }

        /// <summary>Plays each disc game by a simple robot, outside play: it must run, score, and end.</summary>
        private static void Games(MiniGameLanding l)
        {
            var screen = new PixelScreen();
            for (int g = 0; g < ArcadeComputer.MakeGames(0).Length; g++)
            {
                int over = 0, clumsy = 0, clumsyBest = 0, best = 0, target = 0; string id = "", scores = "";
                for (int seed = 1; seed <= 8; seed++)
                {
                    ScreenGame game = ArcadeComputer.MakeGames(seed * 100)[g];
                    id = game.Id; target = game.Target;
                    game.Start();
                    float t = 0f;
                    for (; t < 600f && !game.Over; t += 1f / 60f)
                    {
                        ScreenKeys k = game.Robot(t);
                        if (seed > 4) k.Move = new Vector2(Mathf.Sin(t * 1.7f + seed), Mathf.Sin(t * 0.9f));   // a player who only wags the stick
                        game.Tick(1f / 60f, k);
                        if (seed == 1 && Mathf.Abs(t - (id == "road" || id == "merge" ? 2.5f : 12f)) < 0.005f) { game.Draw(screen); Save(screen, "arcade_" + id); }
                    }
                    if (game.Over) { over++; if (seed > 4) clumsy++; } if (seed > 4) clumsyBest = Mathf.Max(clumsyBest, game.Score);
                    best = Mathf.Max(best, game.Score); scores += " " + game.Score + (game.Over ? "" : "+");
                    if (seed == 1) { game.Draw(screen); ArcadeComputer.DrawOver(screen, game, game.Score, true); Save(screen, "arcade_" + id + "_over"); }
                }
                l.Check(best >= target && (clumsy == 4 || (clumsy > 0 && clumsyBest < target)),   // it can end, and one that goes on goes nowhere
                     $"{id}: four robot games and four clumsy ones scored{scores} (target {target}; + still going after ten minutes); {clumsy} of the 4 clumsy ones ended");
            }
            ArcadeComputer.DrawMenu(screen, ArcadeComputer.MakeGames(0), 9, id => id != "bugs", id => id == "worm" ? 160 : 45);
            Save(screen, "arcade_menu");
        }

        private static void Save(PixelScreen s, string name)
        {
            const int Big = 5;
            var t = new Texture2D(PixelScreen.Width * Big, PixelScreen.Height * Big, TextureFormat.RGB24, false);
            var c = new Color32[t.width * t.height];
            for (int y = 0; y < t.height; y++) for (int x = 0; x < t.width; x++) c[y * t.width + x] = s.Dots[y / Big * PixelScreen.Width + x / Big];
            t.SetPixels32(c); t.Apply();
            Directory.CreateDirectory("Logs/minigames");
            File.WriteAllBytes("Logs/minigames/" + name + ".png", t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }
    }
}
#endif
