#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the ring tower in the bedroom (D-0461). Re-run safe: replaces its own root.</summary>
    public static class TowerLander
    {
        private const string Wood = "Assets/_Imports/ithappy/Playroom/Prefabs/Wooden_Toys/Wooden_Cylinder_02.prefab", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const int Rings = 4;
        private const float Between = 5f, Thick = 0.6f, Floor = 0.3f;

        [MenuItem("Shift Jam/Mini Games/Land Ring Tower (D-0461)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Tower");
            if (!l.Open("Ring Tower (D-0461)")) return;
            var s = l.Settings<TowerSettings>(TowerSettings.ResourceName);
            l.Cue(s, "lift", Sfx + "UI/UI_Select_v1.wav"); l.Cue(s, "drop", Sfx + "Toys/Wooden_Toy_Drop_v2.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Ring tower", "Bedroom");
            l.Root.position = l.Free(new Vector3(-20f, 0f, 60f), new Vector2(Between + 4f, 5f), 16f, 160f); Vector3 o = l.Root.position;
            Color[] tones = { new Color(0.93f, 0.3f, 0.27f), new Color(0.98f, 0.72f, 0.2f), new Color(0.35f, 0.72f, 0.4f), new Color(0.28f, 0.5f, 0.85f) }; Material gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            var pegs = new Object[3]; var rings = new Object[Rings];
            for (int i = 0; i < 3; i++)
            {
                Transform p = l.Child("Peg " + (i + 1), l.Root, o + Vector3.right * ((i - 1) * Between), Quaternion.identity); pegs[i] = p;
                Transform Round(string name, float width, float high, float y, Material m) { Transform t = l.Child(name, p, p.position + Vector3.up * y, Quaternion.identity); GameObject g = l.Fit(Wood, t, new Vector3(width, high, width)); if (g != null && m != null) foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m; return t; }
                Round("Foot", 4.4f, Floor, Floor * 0.5f, i == 2 ? gold : null); Round("Stick", 0.45f, 3.4f, 1.7f, null);
                var solid = p.gameObject.AddComponent<CapsuleCollider>(); solid.radius = 0.9f; solid.height = 5f; solid.center = Vector3.up * 2f;
            }
            for (int i = 0; i < Rings; i++)
            {
                Transform t = l.Child("Ring " + (i + 1), l.Root, ((Transform)pegs[0]).position + Vector3.up * (Floor + Thick * (Rings - 1 - i + 0.5f)), Quaternion.identity); GameObject g = l.Fit(Wood, t, new Vector3(1.7f + i * 0.75f, Thick - 0.04f, 1.7f + i * 0.75f)); if (g == null) { l.Finish(); return; }
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterial = l.Paint("TowerRing" + (i + 1), tones[i], 0.4f); rings[i] = t;
            }
            Transform play = l.Child("Play", l.Root, l.Root.position, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(Between * 2f + 7f, 6f, 8f);
            l.Set(play.gameObject.AddComponent<TowerGame>(), ("pegs", pegs), ("rings", rings), ("thick", Thick), ("floor", Floor));

            var run = new TowerRun(Rings); void Move(int n, int a, int b) { if (n == 0) return; int c = 3 - a - b; Move(n - 1, a, c); run.Take(a); run.Put(b); Move(n - 1, c, b); } Move(Rings, 0, 2);
            l.Say($"done in {run.Moves} moves, the fewest is {run.Fewest}"); l.Check(run.Done && run.Moves == run.Fewest, "the tower can be moved"); var bad = new TowerRun(Rings); bad.Take(0); bad.Put(1); bad.Take(0); l.Check(!bad.CanPut(1) && bad.CanPut(0) && bad.CanPut(2), "never a big ring on a small one"); l.Check(s.reach >= Between * 0.5f, "every place between the pegs belongs to one");
            l.Picture("tower_toy", o + new Vector3(2f, 6f, -15f), o + Vector3.up * 1.4f, 55f); l.Picture("tower_room", o + new Vector3(-26f, 24f, -32f), o, 65f);
            l.Finish();
        }
    }
}
#endif
