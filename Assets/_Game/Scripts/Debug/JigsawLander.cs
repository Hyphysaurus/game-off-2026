#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the jigsaw on the playroom floor (D-0425). Where each piece belongs is read from the pack's own texture
    /// mapping. Re-run safe: replaces its own root.</summary>
    public static class JigsawLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/";
        private static readonly Vector3 Middle = new Vector3(453f, 0f, -26f);
        private const float Size = 1.65f, Cell = 3.2f;

        [MenuItem("Shift Jam/Mini Games/Land Jigsaw (D-0425)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Jigsaw");
            if (!l.Open("Jigsaw (D-0425)")) return;
            var s = l.Settings<JigsawSettings>(JigsawSettings.ResourceName);
            l.Cue(s, "pick", Sfx + "Toys/SoftToy_Rustle_v1.wav");
            l.Cue(s, "drop", Sfx + "UI/UI_Click_v1.wav");
            l.Cue(s, "place", Sfx + "UI/UI_Confirm_v1.wav");
            l.Cue(s, "finished", Sfx + "UI/Win_v1.wav");
            l.Star(s.star, "Jigsaw", "Playroom");

            float floor = l.TopOf(Middle + Vector3.up * 60f, 80f);
            l.Check(Mathf.Abs(floor) < 1f, "the floor is under it");
            l.Root.position = new Vector3(Middle.x, floor, Middle.z);
            Transform frame = l.Child("Frame", l.Root, l.Root.position + Vector3.up * 0.03f, Quaternion.identity);
            frame.localScale = new Vector3(Size, 1f, Size);

            // where on the picture each piece's middle lies, in the piece's own units: u = u0 + x / width of the picture
            var put = new List<(Transform piece, Vector2 at)>();
            for (int i = 1; i <= 20; i++)
            {
                GameObject go = l.Place(Pack + $"Prefabs/Paper/Puzzle_{i:00}.prefab", frame);
                if (go == null) continue;
                foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                Mesh m = go.GetComponentInChildren<MeshFilter>().sharedMesh;
                Material[] mats = go.GetComponentInChildren<MeshRenderer>().sharedMaterials;
                int face = System.Array.FindIndex(mats, x => x != null && x.name == "Puzzle");
                Vector3[] v = m.vertices; Vector2[] uv = m.uv; Vector3[] n = m.normals;
                var top = m.GetTriangles(Mathf.Max(0, face)).Distinct().Where(k => n[k].y > 0.7f).ToArray();
                int a = top.OrderBy(k => v[k].x).First(), b = top.OrderBy(k => v[k].x).Last(), c2 = top.OrderBy(k => v[k].z).First(), d = top.OrderBy(k => v[k].z).Last();
                // least squares would be finer; the mapping is a plain projection, so the far ends are enough
                float du = (uv[b].x - uv[a].x) / (v[b].x - v[a].x), dv = (uv[d].y - uv[c2].y) / (v[d].z - v[c2].z);
                put.Add((go.transform, new Vector2((uv[a].x - du * v[a].x) / du, (uv[a].y - dv * v[a].z) / dv)));
                if (i <= 3) l.Say($"piece {i}: du {du:F4} dv {dv:F4} middle {put[put.Count - 1].at}");
            }
            float x0 = put.Min(p => p.at.x), z0 = put.Min(p => p.at.y);
            int cols = Mathf.RoundToInt((put.Max(p => p.at.x) - x0) / Cell) + 1, rows = Mathf.RoundToInt((put.Max(p => p.at.y) - z0) / Cell) + 1;
            var taken = new HashSet<int>(); float worst = 0f;
            foreach (var (piece, at) in put)
            {
                int cx = Mathf.RoundToInt((at.x - x0) / Cell), cz = Mathf.RoundToInt((at.y - z0) / Cell);
                worst = Mathf.Max(worst, Mathf.Abs(at.x - x0 - cx * Cell), Mathf.Abs(at.y - z0 - cz * Cell));
                taken.Add(cz * cols + cx);
                piece.localPosition = new Vector3((cx - (cols - 1) * 0.5f) * Cell, 0f, (cz - (rows - 1) * 0.5f) * Cell);
            }
            l.Check(put.Count == 20 && cols * rows == 20 && taken.Count == 20 && worst < 0.15f, $"the picture is {cols} x {rows}, every place taken once, furthest off {worst:F3}");
            List<Vector3> spots = JigsawGame.Spots(cols, rows, Cell, 7);
            l.Check(spots.Count >= 20 - s.startInPlace, $"{spots.Count} loose spots round it");

            // the furthest a loose piece lies, and its longest knob
            Vector3 half = new Vector3(((cols * 0.5f + 2f) * Cell + 2.75f) * Size, 30f, ((rows * 0.5f + 2f) * Cell + 2.75f) * Size);
            foreach (Collider c in Physics.OverlapBox(l.Root.position + Vector3.up * 30.1f, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) l.Fail("in the way: " + c.name + " " + c.bounds);

            Material glow = l.Glow("Assets/_Game/Art/MiniGames/JigsawLight.mat"); glow.SetColor("_BaseColor", new Color(1f, 0.85f, 0.25f, 0.75f));
            Material bed = l.Glow("Assets/_Game/Art/MiniGames/JigsawBed.mat"); bed.SetColor("_BaseColor", new Color(0.08f, 0.1f, 0.14f, 0.75f));
            EditorUtility.SetDirty(glow); EditorUtility.SetDirty(bed);
            Flat("Bed", frame, bed, new Vector3(cols * Cell + 0.8f, 0.02f, rows * Cell + 0.8f), Vector3.down * 0.01f);
            Transform lit = Flat("Place light", frame, glow, new Vector3(Cell, 0.03f, Cell), Vector3.zero);
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere); ball.name = "Hand"; Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.transform.SetParent(frame, false); ball.transform.localScale = new Vector3(0.6f, 1.2f, 0.6f); ball.transform.localPosition = Vector3.up;
            ball.GetComponent<MeshRenderer>().sharedMaterial = glow;

            l.Root.gameObject.layer = 2;
            var spot = l.Root.gameObject.AddComponent<BoxCollider>(); spot.isTrigger = true;
            spot.size = new Vector3(half.x * 2f, 6f, half.z * 2f); spot.center = Vector3.up * 3f;
            Transform view = l.Child("View", l.Root, l.Root.position + new Vector3(0f, 68f, 28f), Quaternion.identity);
            view.rotation = Quaternion.LookRotation(l.Root.position - view.position);
            l.Root.gameObject.AddComponent<ClawGameView>();
            var session = l.Root.gameObject.AddComponent<MiniGameSession>();
            l.NoOutline(l.Root.gameObject);
            l.Set(l.Root.gameObject.AddComponent<JigsawGame>(), ("session", session), ("view", view), ("frame", frame), ("pieces", put.Select(p => (Object)p.piece).ToArray()),
                ("light_", lit), ("hand", ball.transform), ("cell", Cell), ("columns", cols), ("rows", rows));

            l.Picture("jigsaw_done", view.position, l.Root.position, s.fieldOfView);
            Vector3[] home = put.Select(p => p.piece.localPosition).ToArray();
            for (int i = 0; i < put.Count; i++) if (i * 7 % 20 >= s.startInPlace) put[i].piece.localPosition = spots[i % spots.Count];
            l.Picture("jigsaw_start", view.position, l.Root.position, s.fieldOfView);
            l.Picture("jigsaw_toy", l.Root.position + new Vector3(-26f, 6f, 30f), l.Root.position, 60f);
            for (int i = 0; i < put.Count; i++) put[i].piece.localPosition = home[i];
            l.Finish();
        }

        private static Transform Flat(string name, Transform parent, Material m, Vector3 size, Vector3 at)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = name; Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false); go.transform.localScale = size; go.transform.localPosition = at;
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }
    }
}
#endif
