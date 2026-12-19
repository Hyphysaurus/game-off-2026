#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands keep it up in the garden (D-0478). Re-run safe: replaces its own root.</summary>
    public static class AloftLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Keep It Up (D-0478)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Aloft");
            if (!l.Open("Keep It Up (D-0478)")) return;
            var s = l.Settings<AloftSettings>(AloftSettings.ResourceName);
            l.Cue(s, "hit", Sfx + "Toys/Ball_Bounce_v1.wav"); l.Cue(s, "fell", Sfx + "UI/Defeat.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Keep it up", "Garden"); float room = s.half + 2.5f;
            var wish = new Vector3(560f, 0f, 250f); wish.y = l.TopOf(new Vector3(wish.x, -100f, wish.z), 120f); l.Root.position = l.Free(wish, new Vector2(room, room), 16f, 220f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            Material gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"), white = l.Paint("KickPost", new Color(0.95f, 0.95f, 0.93f), 0.35f), dark = l.Paint("PegHole", new Color(0.3f, 0.19f, 0.12f), 0.2f);
            const int Stones = 20; for (int i = 0; i < Stones; i++) { float a = i * 2f * Mathf.PI / Stones; Transform b = l.Block("Edge", l.Root); b.position = o + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (s.half + 1.6f) + Vector3.up * 0.12f; b.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f); b.localScale = new Vector3(0.35f, 0.24f, 1.9f); b.GetComponentInChildren<Renderer>().sharedMaterial = white; }
            Transform play = l.Child("Play", l.Root, o, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(8f, 6f, 8f);
            GameObject Round(string name, float size, float up, Material m) { GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(play.parent, false); g.transform.localPosition = Vector3.up * up; g.transform.localScale = new Vector3(size, 0.02f, size); g.GetComponent<MeshRenderer>().sharedMaterial = m; return g; }
            GameObject mark = Round("Mark", s.reach * 2f, 0.12f, gold), shadow = Round("Shadow", s.ball * 1.4f, 0.16f, dark);
            Transform ball = l.Child("Ball", l.Root, o + Vector3.up * s.ball, Quaternion.identity); l.Fit(Pack + "Prefabs/Toys/Ball_01.prefab", ball, Vector3.one * (s.ball * 2f));
            l.Set(play.gameObject.AddComponent<AloftGame>(), ("ball", ball), ("mark", mark.transform), ("shadow", shadow.transform));

            string[] names = { "sprints, quick", "sprints, slow to start", "only walks", "stands", "runs anywhere" }; float[] speed = { 12.2f, 12.2f, 7.75f, 0f, 12.2f }, late = { 0.25f, 0.5f, 0.25f, 0f, 0f }; var star = new int[5];
            for (int k = 0; k < 5; k++) { float hits = 0f; for (int seed = 0; seed < 200; seed++) { int n = Play(s, seed, speed[k], late[k], k == 4, 1f / 60f); hits += n / 200f; if (n >= s.starHits) star[k]++; } l.Say($"{names[k]}: {hits:F1} hits on average, the star {star[k]} of 200"); }
            l.Check(star[0] >= 180 && star[1] >= 60, "keeping under it wins the star"); l.Check(star[2] <= 60 && star[3] + star[4] <= 2, "walking seldom does, standing or running anywhere does not");
            float slow = 0f, fast = 0f; for (int seed = 0; seed < 60; seed++) { slow += Play(s, seed, 12.2f, 0.4f, false, 1f / 30f) / 60f; fast += Play(s, seed, 12.2f, 0.4f, false, 1f / 120f) / 60f; } l.Say($"30 pictures a second {slow:F1} hits, 120 {fast:F1}"); l.Check(Mathf.Abs(slow - fast) < 3f, "the frame rate changes little");
            mark.transform.localPosition = new Vector3(5f, 0.12f, 3f); shadow.transform.localPosition = new Vector3(3f, 0.16f, 1.8f); ball.localPosition = new Vector3(3f, 7f, 1.8f); l.Picture("aloft_play", o + new Vector3(-2f, 5f, -13f), o + new Vector3(2f, 3f, 2f), 60f); ball.localPosition = Vector3.up * s.ball; mark.SetActive(false); shadow.SetActive(false); l.Picture("aloft_garden", o + new Vector3(-28f, 20f, -32f), o, 60f);
            l.Finish();
        }

        private static int Play(AloftSettings s, int seed, float speed, float late, bool anywhere, float dt)
        {
            var run = new AloftRun(s, seed); var dice = new System.Random(seed); Vector2 at = Vector2.zero, to = Vector2.zero; float since = 0f;
            for (int n = 0; !run.Over && run.Hits < 200; n++) { since += dt; if (since >= late) to = anywhere ? (n % 45 == 0 ? new Vector2((float)dice.NextDouble() * 2f - 1f, (float)dice.NextDouble() * 2f - 1f) * s.half : to) : run.Mark; if (speed > 0f) at = Vector2.MoveTowards(at, to, speed * dt); if (run.Tick(dt, new Vector3(at.x, 0f, at.y)) == AloftRun.Event.Hit) since = 0f; }
            return run.Hits;
        }
    }
}
#endif
