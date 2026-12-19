#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the dance mat in the bedroom (D-0459). Re-run safe: replaces its own root.</summary>
    public static class DanceLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float Side = 2.6f, High = 0.25f;

        [MenuItem("Shift Jam/Mini Games/Land Dance Mat (D-0459)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Dance");
            if (!l.Open("Dance Mat (D-0459)")) return;
            var s = l.Settings<DanceSettings>(DanceSettings.ResourceName);
            l.Cue(s, "music", Sfx + "Music/Calm_Adventure.wav"); l.Cue(s, "hit", Sfx + "UI/UI_Select_v1.wav"); l.Cue(s, "miss", Sfx + "UI/Error_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Dance mat", "Bedroom"); l.Check(s.music.clip != null && s.music.clip.length >= s.length, "the track is long enough");
            const int N = DanceRun.Across; float half = N * Side * 0.5f; l.Root.position = l.Free(new Vector3(20f, 0f, 30f), Vector2.one * (half + 1.5f), 14f, 160f); Vector3 o = l.Root.position;
            var rings = new Object[N * N]; var lights = new Object[N * N]; Material gold = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            Material[] tones = { l.Paint("DanceA", new Color(0.86f, 0.35f, 0.55f), 0.4f), l.Paint("DanceB", new Color(0.28f, 0.6f, 0.85f), 0.4f) }; Material white = l.Paint("DanceLit", Color.white, 0.4f); white.EnableKeyword("_EMISSION"); white.SetColor("_EmissionColor", Color.white * 0.9f); EditorUtility.SetDirty(white);
            for (int i = 0; i < N * N; i++)
            {
                Transform t = l.Child("Pad " + i, l.Root, o + new Vector3((i % N + 0.5f) * Side - half, 0f, (i / N + 0.5f) * Side - half), Quaternion.identity), b = l.Block("Wood", t);
                b.localPosition = Vector3.up * (High * 0.5f); b.localScale = new Vector3(Side - 0.12f, High, Side - 0.12f); b.GetComponentInChildren<Renderer>().sharedMaterial = tones[i % 2];
                GameObject Disc(string name, float size, float y, Material m) { var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder); d.name = name; Object.DestroyImmediate(d.GetComponent<Collider>()); d.transform.SetParent(t, false); d.transform.localPosition = Vector3.up * y; d.transform.localScale = new Vector3(size, 0.02f, size); d.GetComponent<MeshRenderer>().sharedMaterial = m; return d; }
                rings[i] = Disc("Ring", Side - 0.3f, High + 0.02f, gold).transform; lights[i] = Disc("Lit", Side - 0.3f, High + 0.04f, white);
            }
            var solid = l.Child("Solid", l.Root, o, Quaternion.identity).gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.up * (High * 0.5f); solid.size = new Vector3(half * 2f, High, half * 2f);
            Transform play = l.Child("Play", l.Root, l.Root.position, Quaternion.identity); play.gameObject.layer = 2; var area = play.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 3f; area.size = new Vector3(half * 2f + 1f, 6f, half * 2f + 1f);
            l.Set(play.gameObject.AddComponent<DanceGame>(), ("rings", rings), ("lights", lights), ("side", Side));

            string[] names = { "goes when the ring shows", "goes late", "goes very late", "runs about", "stands in the middle" }; var stars = new int[names.Length]; int steps = 0, need = 0;
            for (int kind = 0; kind < names.Length; kind++) { float sum = 0f; for (int seed = 0; seed < 100; seed++) { DanceRun r = Play(s, seed, kind); sum += r.Hits / 100f; steps = r.Steps.Count; need = r.Needed; if (r.Hits >= r.Needed) stars[kind]++; } l.Say($"{names[kind]}: {sum:F0} of {steps} steps, the star {stars[kind]} of 100"); }
            l.Say($"{need} of {steps} steps win the star"); l.Check(stars[0] >= 95 && stars[1] >= 50, "going in time wins the star"); l.Check(stars[2] < stars[1] && stars[3] + stars[4] == 0, "being late costs it, not looking never wins");
            for (int i = 0; i < N * N; i++) { ((Transform)rings[i]).gameObject.SetActive(i == 2 || i == 3); ((GameObject)lights[i]).SetActive(i == 7); } ((Transform)rings[3]).localScale = new Vector3(1.1f, 0.02f, 1.1f);
            l.Picture("dance_toy", o + new Vector3(2f, 7f, -11f), o, 55f); l.Picture("dance_room", o + new Vector3(-26f, 26f, -30f), o, 65f);
            for (int i = 0; i < N * N; i++) { var r = (Transform)rings[i]; r.localScale = new Vector3(Side - 0.3f, 0.02f, Side - 0.3f); r.gameObject.SetActive(false); ((GameObject)lights[i]).SetActive(false); }
            l.Finish();
        }

        /// <summary>Walks 7.75 a second, and starts for a pad some time after its ring shows.</summary>
        private static DanceRun Play(DanceSettings s, int seed, int kind)
        {
            var run = new DanceRun(s, seed); var dice = new System.Random(seed); const float Dt = 1f / 60f; float half = DanceRun.Across * Side * 0.5f, wait = 0f; Vector2 at = Vector2.zero, to = at; Vector2 Mid(int i) => new Vector2((i % 3 + 0.5f) * Side - half, (i / 3 + 0.5f) * Side - half); int seen = -1;
            for (float t = 0f; !run.Over; t += Dt)
            {
                if (kind == 3) { if ((wait -= Dt) <= 0f) { wait = 0.5f; to = Mid(dice.Next(9)); } }
                else if (kind < 3)
                {
                    DanceRun.Step n = run.Steps[run.Done];
                    if (n.At - t < s.shows && seen != run.Done) { seen = run.Done; wait = kind == 0 ? 0.3f : kind == 1 ? 0.35f + 0.3f * (float)dice.NextDouble() : 0.5f + 0.5f * (float)dice.NextDouble(); }
                    if (seen == run.Done && (wait -= Dt) <= 0f) to = Mid(n.Pad);
                }
                at = Vector2.MoveTowards(at, to, 7.75f * Dt); run.Tick(t, SinkGame.Cell(at.x, at.y, 3, Side));
            }
            return run;
        }
    }
}
#endif
