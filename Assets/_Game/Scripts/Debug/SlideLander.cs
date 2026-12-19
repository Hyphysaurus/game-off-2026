#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the sliding picture in the bedroom (D-0465): a pack poster cut in nine. Re-run safe.</summary>
    public static class SlideLander
    {
        private const string Poster = "Assets/_Imports/ithappy/Playroom/Prefabs/Decor/Poster_14.prefab", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private const float High = 9f, Foot = 1.6f;

        [MenuItem("Shift Jam/Mini Games/Land Sliding Picture (D-0465)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Slide");
            if (!l.Open("Sliding Picture (D-0465)")) return;
            var s = l.Settings<SlideSettings>(SlideSettings.ResourceName);
            l.Cue(s, "slide", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "win", Sfx + "UI/Win_v2.wav"); l.Star(s.star, "Sliding picture", "Bedroom");
            l.Root.position = l.Free(new Vector3(-20f, 0f, -60f), new Vector2(5f, 7f), 14f, 140f); if (!l.Ok) { l.Finish(); return; } Vector3 o = l.Root.position;

            // the poster's own picture: where its front lies on the texture, and its shape
            GameObject sample = l.Place(Poster, l.Root); if (sample == null) { l.Finish(); return; }
            MeshFilter f = sample.GetComponentInChildren<MeshFilter>(); Mesh mesh = f.sharedMesh; Texture picture = f.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_BaseMap"); Vector3 size = mesh.bounds.size; int thin = size.x < size.y ? (size.x < size.z ? 0 : 2) : size.y < size.z ? 1 : 2;
            Vector3[] normals = mesh.normals; Vector2[] uv = mesh.uv; Rect front = default; float area = -1f;
            foreach (int side in new[] { -1, 1 })
            {
                var on = Enumerable.Range(0, uv.Length).Where(i => normals[i][thin] * side > 0.8f).Select(i => uv[i]).ToList(); if (on.Count < 3) continue;
                Rect r = Rect.MinMaxRect(on.Min(u => u.x), on.Min(u => u.y), on.Max(u => u.x), on.Max(u => u.y)); if (r.width * r.height > area) { area = r.width * r.height; front = r; }
            }
            Bounds whole = MiniGameLanding.Box(sample.transform); float[] edges = new[] { whole.size.x, whole.size.y, whole.size.z }.OrderBy(v => v).ToArray(); float wide = High * edges[1] / edges[2]; Object.DestroyImmediate(sample);
            l.Say($"the picture: {(picture == null ? "none" : picture.name + " " + picture.width + " x " + picture.height)}, its front at {front}, {wide:F1} wide, {High} high"); if (!l.Check(picture != null && area > 0.0001f, "the poster has a picture")) { l.Finish(); return; }

            Transform board = l.Child("Board", l.Root, o + new Vector3(0f, Foot + High * 0.5f, 3f), Quaternion.identity); var pieces = new Object[SlideRun.Gap + 1]; var cell = new Vector3(wide / SlideRun.Side, High / SlideRun.Side, 0.5f);
            for (int i = 0; i < pieces.Length; i++)
            {
                int column = i % SlideRun.Side, row = i / SlideRun.Side; Transform p = l.Child("Piece " + (i + 1), board, board.position, Quaternion.identity); p.localPosition = new Vector3((column - 1) * cell.x, (1 - row) * cell.y, 0f); pieces[i] = p;
                Transform wood = l.Block("Wood", p); wood.localScale = new Vector3(cell.x * 0.97f, cell.y * 0.97f, 0.5f);
                var m = l.Paint("SlidePiece" + (i + 1), Color.white, 0.1f); m.SetTexture("_BaseMap", picture); m.SetTextureScale("_BaseMap", new Vector2(front.width, front.height) / SlideRun.Side); m.SetTextureOffset("_BaseMap", new Vector2(front.x + front.width * column / SlideRun.Side, front.y + front.height * (SlideRun.Side - 1 - row) / SlideRun.Side)); EditorUtility.SetDirty(m);
                var face = GameObject.CreatePrimitive(PrimitiveType.Quad); face.name = "Picture"; Object.DestroyImmediate(face.GetComponent<Collider>()); face.transform.SetParent(p, false); face.transform.localPosition = Vector3.back * 0.27f; face.transform.localScale = new Vector3(cell.x * 0.93f, cell.y * 0.93f, 1f); face.GetComponent<MeshRenderer>().sharedMaterial = m;
            }
            Material dark = l.Paint("JamGround", new Color(0.3f, 0.32f, 0.36f), 0.15f);
            void Part(string name, Vector3 at, Vector3 big, Material m) { Transform t = l.Block(name, board); t.localPosition = at; t.localScale = big; if (m != null) t.GetComponentInChildren<Renderer>().sharedMaterial = m; }
            Part("Back", Vector3.forward * 0.45f, new Vector3(wide + 0.2f, High + 0.2f, 0.3f), dark); foreach (int side in new[] { -1, 1 }) { Part("Frame", new Vector3(side * (wide * 0.5f + 0.35f), 0f, 0.1f), new Vector3(0.6f, High + 1.3f, 1.1f), null); Part("Frame", new Vector3(0f, side * (High * 0.5f + 0.35f), 0.1f), new Vector3(wide + 0.1f, 0.6f, 1.1f), null); Part("Foot", new Vector3(side * wide * 0.4f, -High * 0.5f - Foot * 0.5f - 0.3f, 0.3f), new Vector3(0.6f, Foot - 0.6f + 0.6f, 2.6f), null); }
            var solid = board.gameObject.AddComponent<BoxCollider>(); solid.center = Vector3.down * (Foot * 0.5f); solid.size = new Vector3(wide + 1.3f, High + Foot, 1.2f);

            Vector3 eye = board.position + new Vector3(0f, 0.3f, -15.5f); Transform view = l.Child("View", l.Root, eye, Quaternion.LookRotation(board.position - eye));
            Transform spot = l.Child("Play", l.Root, o + Vector3.back * 2.5f, Quaternion.identity); spot.gameObject.layer = 2; var near = spot.gameObject.AddComponent<BoxCollider>(); near.isTrigger = true; near.center = Vector3.up * 3f; near.size = new Vector3(9f, 6f, 8f);
            spot.gameObject.AddComponent<ClawGameView>(); var session = spot.gameObject.AddComponent<MiniGameSession>(); l.Set(spot.gameObject.AddComponent<SlideGame>(), ("session", session), ("view", view), ("pieces", pieces));

            Dictionary<string, int> far = Distances(); l.Check(far.Count == 181440, far.Count + " ways it can lie, the farthest " + far.Values.Max() + " moves from done"); var need = Enumerable.Range(0, 200).Select(seed => { var r = new SlideRun(); r.Mix(s.mix, seed); return far[string.Concat(r.At)]; }).OrderBy(v => v).ToArray(); int luck = 0;
            for (int seed = 0; seed < 200; seed++) { var r = new SlideRun(); r.Mix(s.mix, seed); var dice = new System.Random(seed); Vector2Int[] ways = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }; for (int i = 0; i < 1000 && !r.Done; i++) r.Slide(ways[dice.Next(4)]); if (r.Done) luck++; }
            l.Say($"200 mixes: {need[0]} to {need[199]} moves needed, half of them {need[100]} or more; by luck within 1000 presses {luck} of 200"); l.Check(need[10] >= 8 && luck <= 10, "a real puzzle, and solvable every time");
            var keys = new SlideRun(); bool right = keys.Slide(Vector2Int.right) && keys.At[8] == 7 && keys.Slide(Vector2Int.down) && keys.At[7] == 4; l.Check(right, "right moves the left neighbour right, down moves the upper one down");

            Physics.SyncTransforms(); l.Check(!Physics.Linecast(eye, board.position + Vector3.back, ~0, QueryTriggerInteraction.Ignore), "the view is clear");
            l.Picture("slide_done", eye, board.position, s.fieldOfView); l.Picture("slide_room", o + new Vector3(-20f, 14f, -26f), o + Vector3.up * 3f, 60f);
            var mixed = new SlideRun(); mixed.Mix(s.mix, 3); Vector3[] home = pieces.Select(p => ((Transform)p).localPosition).ToArray(); for (int i = 0; i < home.Length; i++) ((Transform)pieces[mixed.At[i]]).localPosition = home[i]; ((Transform)pieces[SlideRun.Gap]).gameObject.SetActive(false); l.Picture("slide_mixed", eye, board.position, s.fieldOfView);
            for (int i = 0; i < home.Length; i++) ((Transform)pieces[i]).localPosition = home[i]; ((Transform)pieces[SlideRun.Gap]).gameObject.SetActive(true);
            l.Finish();
        }

        /// <summary>How far every way the pieces can lie is from the finished picture.</summary>
        private static Dictionary<string, int> Distances()
        {
            var start = new SlideRun(); var far = new Dictionary<string, int> { [string.Concat(start.At)] = 0 }; var open = new Queue<int[]>(); open.Enqueue((int[])start.At.Clone()); Vector2Int[] ways = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (open.Count > 0) { int[] at = open.Dequeue(); int d = far[string.Concat(at)]; foreach (Vector2Int way in ways) { var r = new SlideRun(); at.CopyTo(r.At, 0); if (!r.Slide(way)) continue; string key = string.Concat(r.At); if (far.ContainsKey(key)) continue; far[key] = d + 1; open.Enqueue((int[])r.At.Clone()); } }
            return far;
        }
    }
}
#endif
