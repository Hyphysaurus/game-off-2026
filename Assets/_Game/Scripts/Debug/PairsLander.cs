#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lays the drawing pairs on the playroom floor (D-0434). Re-run safe: replaces its own root.</summary>
    public static class PairsLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/";
        private const float Cell = 9f, Card = 7.6f, Thick = 0.28f;

        [MenuItem("Shift Jam/Mini Games/Land Pairs (D-0434)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Pairs");
            if (!l.Open("Drawing Pairs (D-0434)")) return;
            var s = l.Settings<PairsSettings>(PairsSettings.ResourceName);
            l.Cue(s, "turn", Sfx + "UI/UI_Select_v1.wav"); l.Cue(s, "pair", Sfx + "UI/UI_Confirm_v2.wav"); l.Cue(s, "finished", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Drawing pairs", "Playroom");
            l.Root.position = l.Free(new Vector3(520f, 0f, -150f), new Vector2(21f, 21f), 12f, 200f);
            Transform frame = l.Child("Cards", l.Root, l.Root.position, Quaternion.identity);
            Material back = l.Paint("CardBack", new Color(0.45f, 0.3f, 0.75f), 0.3f);
            var cards = new Object[16];
            List<int> drawings = Flat(l);
            if (!l.Check(drawings.Count >= 8, $"{drawings.Count} different pictures lie flat in the pack: {string.Join(" ", drawings)}")) { l.Finish(); return; }
            for (int i = 0; i < 16; i++)
            {
                Transform c = l.Child("Card " + (i + 1), frame, frame.position, Quaternion.identity);
                Transform slab = l.Block("Slab", c); if (slab == null) { l.Finish(); return; }
                slab.localScale = new Vector3(Card, Thick, Card);
                slab.GetComponentInChildren<Renderer>().sharedMaterial = back;
                Transform face = l.Child("Face", c, c.position, Quaternion.identity);
                GameObject d = l.Place($"{Pack}Prefabs/Paper/Drawing_{drawings[i / 2]:D2}.prefab", face);
                if (d == null) { l.Finish(); return; }
                foreach (Collider k in d.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(k);
                Vector3 size = MiniGameLanding.Box(d.transform).size;
                // the pack's drawings hang on walls: laid flat, its front up
                if (size.z < size.y && size.z < size.x) d.transform.rotation = Quaternion.Euler(90f, 0f, 0f) * d.transform.rotation;
                else if (size.x < size.y && size.x < size.z) d.transform.rotation = Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 90f, 0f) * d.transform.rotation;
                d.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * d.transform.rotation;   // upright for whoever sits at the near side
                Bounds b = MiniGameLanding.Box(d.transform);
                d.transform.localScale *= Card * 0.9f / Mathf.Max(b.size.x, b.size.z);
                b = MiniGameLanding.Box(d.transform);
                d.transform.position += c.position + Vector3.up * (Thick * 0.5f + 0.02f + b.extents.y) - b.center;
                if (i == 0) l.Say($"a drawing in the pack is {size}, laid out {b.size}");
                cards[i] = c;
            }
            Transform mark = l.Block("Mark", frame); mark.localScale = new Vector3(Cell * 0.98f, 0.06f, Cell * 0.98f);
            mark.GetComponentInChildren<Renderer>().sharedMaterial = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            Transform view = l.Child("View", l.Root, l.Root.position + new Vector3(0f, 50f, -24f), Quaternion.identity);
            view.rotation = Quaternion.LookRotation(l.Root.position + Vector3.back * 1.5f - view.position);
            Transform spot = l.Child("Play", l.Root, l.Root.position, Quaternion.identity); spot.gameObject.layer = 2;
            var box = spot.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * 4f; box.size = new Vector3(40f, 8f, 40f);
            spot.gameObject.AddComponent<ClawGameView>();
            var session = spot.gameObject.AddComponent<MiniGameSession>(); l.Set(session, ("leaveDistance", 40f));
            l.Set(spot.gameObject.AddComponent<PairsGame>(), ("session", session), ("view", view), ("frame", frame), ("cards", cards), ("mark", mark), ("cell", Cell), ("lift", Thick * 0.5f + 0.12f));

            foreach (int memory in new[] { 99, 5, 2, 0 })
            {
                int all = 0, star = 0, ended = 0;
                for (int seed = 0; seed < 300; seed++)
                {
                    int misses = Play(seed, memory); if (misses < 999) ended++;
                    all += misses; if (misses <= s.starMisses) star++;
                }
                l.Say($"a player who remembers {(memory == 99 ? "every card" : memory + " cards")}: {all / 300f:F1} misses, the star in {star} of 300 games");
                if (memory == 99) l.Check(ended == 300 && star > 240, "a good memory wins the star");
                if (memory == 0) l.Check(star < 15, "guessing does not");
            }
            var shown = new PairsRun(16, 3);
            for (int i = 0; i < 16; i++) { Transform c = (Transform)cards[shown.At[i]]; c.localPosition = new Vector3((i % 4 - 1.5f) * Cell, Thick * 0.5f + 0.12f, (i / 4 - 1.5f) * Cell); c.localRotation = i % 3 == 0 ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity; }
            mark.localPosition = new Vector3(-0.5f * Cell, 0.04f, -0.5f * Cell);
            l.Picture("pairs_view", view.position, l.Root.position + Vector3.back * 1.5f, s.fieldOfView);
            l.Picture("pairs_toy", l.Root.position + new Vector3(-25f, 7f, -25f), l.Root.position + Vector3.up, 60f);
            mark.gameObject.SetActive(false);
            l.Finish();
        }

        /// <summary>The pack has every picture flat, curled and rolled up: the flat ones, one of each picture (told apart by the
        /// part of the texture they show).</summary>
        private static List<int> Flat(MiniGameLanding l)
        {
            var flat = new List<int>(); var seen = new List<(Object, Vector2)>();
            for (int i = 1; i <= 56; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Pack}Prefabs/Paper/Drawing_{i:D2}.prefab");
                MeshFilter f = prefab != null ? prefab.GetComponentInChildren<MeshFilter>() : null;
                if (f == null || f.sharedMesh == null) continue;
                Vector3 size = f.sharedMesh.bounds.size; float thin = Mathf.Min(size.x, Mathf.Min(size.y, size.z)), wide = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                if (thin > wide * 0.04f) continue;
                Vector2 uv = Vector2.zero; Vector2[] all = f.sharedMesh.uv; foreach (Vector2 u in all) uv += u / all.Length;
                Object look = f.GetComponent<Renderer>().sharedMaterial;
                if (seen.Exists(k => k.Item1 == look && (k.Item2 - uv).magnitude < 0.02f)) continue;
                seen.Add((look, uv)); flat.Add(i);
            }
            return flat;
        }

        private static int Play(int seed, int memory)
        {
            var run = new PairsRun(16, seed); var dice = new System.Random(seed + 1); var known = new List<int>();
            int Pick(System.Func<int, bool> want) { var can = new List<int>(); for (int i = 0; i < 16; i++) if (!run.Open(i) && want(i)) can.Add(i); return can.Count == 0 ? -1 : can[dice.Next(can.Count)]; }
            void See(int i) { known.Remove(i); known.Add(i); if (known.Count > memory) known.RemoveAt(0); }
            for (int turn = 0; turn < 999 && !run.Done; turn++)
            {
                run.Close();
                int first = -1, second = -1;
                foreach (int a in known) foreach (int b in known) if (a != b && !run.Open(a) && !run.Open(b) && run.At[a] / 2 == run.At[b] / 2) { first = a; second = b; }
                if (first < 0) first = Pick(i => !known.Contains(i)); if (first < 0) first = Pick(_ => true);
                run.Turn(first);
                if (second < 0) foreach (int b in known) if (b != first && !run.Open(b) && run.At[b] / 2 == run.At[first] / 2) second = b;
                if (second < 0) second = Pick(i => i != first && !known.Contains(i)); if (second < 0) second = Pick(i => i != first);
                See(first); See(second);
                run.Turn(second);
            }
            return run.Done ? run.Misses : 999;
        }
    }
}
#endif
