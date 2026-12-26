#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>
    /// D-0562: the house as it is seen from the garden (22 Dec, "let's continue polishing the outdoors"). It was a heap of boxes: flat roofs, the
    /// inside of the wardrobe standing behind it as a brown block, brick that ended before the corners, a door frame on a bare wall, the
    /// hallway's and the tunnel's dark boxes. This lays over it, and changes nothing inside: pitched shingle roofs on the bedroom's and the
    /// playroom's blocks, a brick wing with its own gable round the wardrobe, one low roof over the hallway and the tunnel, a chimney on the
    /// hallway's tall end, corner boards, a stone foot, and shuttered windows on the blank walls. Everything is under the scene's root "House
    /// Outside" and off the house map; made again from nothing each run. What a player can touch or land on is solid. The numbers are the
    /// house's own walls (his to change here); a check at the end looks for any piece that reaches into a room.
    /// </summary>
    public static class HouseOutsideLander
    {
        public const string RootName = "House Outside";
        private const string Folder = "Assets/_Game/Data/House/", Pack = "Assets/_Imports/ithappy/Playroom/Prefabs/Room_Modules/";
        private const float Lawn = -160.3f, Low = -29.4f, High = 130f, Off = 0.35f, Lift = 3.5f;   // the lawn; the ground floor's flat roof; the upper rooms' wall tops; how far a new face stands off an old one; a roof over its walls
        private enum Skin { Brick, Shingle, Shingle2, Trim, Stone, Shutter, Glass }

        // the blocks: west, east, south, north (the walls' outer faces)
        private static readonly Rect Bed = Rect.MinMaxRect(-135f, -135f, 135f, 135f), Garage = Rect.MinMaxRect(-130f, -130f, 130f, 130f), Play = Rect.MinMaxRect(280f, -308f, 680f, 28f), Down = Rect.MinMaxRect(25f, -335f, 685f, 65f), Wing = Rect.MinMaxRect(279f, -490f, 476f, -368f), West = Rect.MinMaxRect(-135f, -335f, 280f, -200f);   // West: the upper floors of the west wing (D-0567); its ground floor ends at the garage's own west face
        private const float WingTop = 171f, BedRise = 88f, PlayRise = 88f, WingRise = 42f, WestTop = 176f, WestRise = 48.5f, AlleyLow = -14f, AlleyPitch = 0.1f;
        private const float LeanSouth = -341f, LeanLow = -28.5f, LeanPitch = 0.3267f;   // the low roof: its eave, its height there, how steep
        private const float HallEast = 457f, HallNorth = 162f, HallTop = 121.2f;   // the stair hall over the veranda (D-0567): one box from the bedroom to past the landing, its own flat roof
        private const float BayWest = -84f, HoodWest = 10f, HoodSouth = -199f, HallSouth = -161f;
        private static float Lean(float z) => LeanLow + (z - LeanSouth) * LeanPitch;
        private static float PlayPitch => PlayRise / (Play.height * 0.5f);

        // no piece may reach into these: west, east, floor, top, south, north
        private static readonly (string name, Bounds inside)[] Rooms =
        {
            In("bedroom", -130f, 130f, 0f, 130f, -130f, 130f), In("playroom", 285f, 675f, 0f, 130f, -302f, 22f), In("games room", 135f, 281f, 0f, 120f, -119f, 60f), In("upstairs hall", 135f, 456f, 0f, 120f, 62f, 161f), In("hallway", -60f, 232f, 0f, 27f, -160f, -140f),
            In("hallway's tall end", 232f, 281f, 0f, 130f, -196f, -140f), In("wardrobe", 280f, 475f, 0f, 170f, -489f, -369f), In("tunnel", 60f, 231f, -27f, 11f, -186f, -174f), In("downstairs", 30f, 680f, -160f, -30f, -330f, 60f), In("garage", -128f, 24f, -160f, -31f, -128f, 128f),
            In("tool room", -128f, 24f, -160f, -31f, -330f, -131f), In("study", -130f, 279f, 0f, 110f, -330f, -202f), In("attic", -130f, 279f, 116f, 176f, -330f, -202f), In("attic's middle", -130f, 279f, 176f, 206f, -284f, -248f),
        };
        private static readonly (string name, Bounds inside)[] Stairs = { In("stairs", 272f, 456f, -152f, -8f, 8f, 59f), In("stairs' landing", 400f, 456f, -48f, 0f, 62f, 161f), In("upper flight's lower half", 360f, 400f, -20f, 0f, 112f, 161f), In("bridge and turn", 286f, 456f, 0f, 120f, 28f, 62f) };
        private static (string, Bounds) In(string name, float x0, float x1, float y0, float y1, float z0, float z1) { var b = new Bounds(); b.SetMinMax(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1)); return (name, b); }

        // ------------------------------------------------------------------ what is being made

        private sealed class Sheet { public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>(); }
        private static Dictionary<Skin, Sheet> _sheets; private static List<(string what, Vector3[] points)> _made; private static List<(Vector3 min, Vector3 max)> _solid; private static List<Vector3[]> _ramps; private static float _tile;

        [MenuItem("Shift Jam/House/The House From The Garden (D-0562)")]
        public static void Land()
        {
            var l = new MiniGameLanding("HouseOutside"); if (!l.Open(RootName)) return;
            var shell = AssetDatabase.LoadAssetAtPath<HouseShellSettings>(HouseShellSettings.AssetPath); if (!l.Check(shell != null && shell.skirt != null, "the house's brick")) { l.Finish(); return; }
            _sheets = new Dictionary<Skin, Sheet>(); _made = new List<(string, Vector3[])>(); _solid = new List<(Vector3, Vector3)>(); _ramps = new List<Vector3[]>(); _tile = shell.textureTile;

            Roofs(); Walls(); Boards(); Foot(l); Chimney();
            Transform looks = l.Child("Look", l.Root, Vector3.zero, Quaternion.identity); looks.gameObject.AddComponent<MapPiece>().Show = MapPiece.Showing.Hide;
            Windows(l, looks);
            foreach (var pair in _sheets)
            {
                Sheet s = pair.Value; string path = Folder + "Outside_" + pair.Key + ".asset"; var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool made = mesh == null; if (made) mesh = new Mesh { name = "Outside_" + pair.Key }; else mesh.Clear();
                mesh.indexFormat = IndexFormat.UInt32; mesh.SetVertices(s.v); mesh.SetUVs(0, s.uv); mesh.SetTriangles(s.t, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds(); if (made) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
                var g = new GameObject(pair.Key.ToString()); g.transform.SetParent(looks, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = pair.Key == Skin.Brick ? shell.skirt : Paint(pair.Key); r.shadowCastingMode = ShadowCastingMode.TwoSided; g.isStatic = true;
            }
            Transform solid = l.Child("Solid", l.Root, Vector3.zero, Quaternion.identity);
            foreach (var (min, max) in _solid) { var c = solid.gameObject.AddComponent<BoxCollider>(); c.center = (min + max) * 0.5f; c.size = max - min; }
            Ramps(l, solid);

            // ---- the parts of the house that were not drawn from the lawn: the games' "far away" part had been put on them
            foreach (string name in new[] { CourseBuilder.UpstairsRoot, "House Garage", "Garage Climb", "Bedroom Calm", CourseBuilder.WingRoot, "Driveway Court" }) { MiniGameFar far = l.Scene.GetRootGameObjects().FirstOrDefault(g => g.name == name)?.GetComponent<MiniGameFar>(); if (far != null) { Object.DestroyImmediate(far); l.Say(name + " is drawn from everywhere now"); } }
            Check(l); Pictures(l); l.Finish();
        }

        private static Material Paint(Skin s)
        {
            (Color c, float smooth) = s switch { Skin.Shingle => (new Color(0.235f, 0.3f, 0.385f), 0.12f), Skin.Shingle2 => (new Color(0.2f, 0.255f, 0.335f), 0.12f), Skin.Trim => (new Color(0.9f, 0.87f, 0.79f), 0.2f), Skin.Stone => (new Color(0.45f, 0.42f, 0.4f), 0.1f), Skin.Shutter => (new Color(0.3f, 0.47f, 0.44f), 0.2f), _ => (new Color(0.2f, 0.31f, 0.38f), 0.85f) };
            string path = Folder + "Outside_" + s + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m != null) return m;   // his colours stay
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); AssetDatabase.CreateAsset(m, path); return m;
        }

        // ------------------------------------------------------------------ shapes

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>A flat piece with its front to <paramref name="way"/>.</summary>
        private static void Poly(Skin s, string what, Vector3 way, params Vector3[] p)
        {
            if (!_sheets.TryGetValue(s, out Sheet sheet)) _sheets[s] = sheet = new Sheet();
            Vector3 n = Vector3.zero; for (int i = 1; i + 1 < p.Length; i++) n += Vector3.Cross(p[i] - p[0], p[i + 1] - p[0]); if (n.sqrMagnitude < 1e-6f) return; if (Vector3.Dot(n, way) < 0f) { Array.Reverse(p); n = -n; } n.Normalize();
            int at = sheet.v.Count; bool flat = Mathf.Abs(n.y) > 0.95f, alongX = Mathf.Abs(n.z) >= Mathf.Abs(n.x);
            foreach (Vector3 q in p) { sheet.v.Add(q); sheet.uv.Add((flat ? new Vector2(q.x, q.z) : new Vector2(alongX ? q.x : q.z, q.y)) / _tile); }
            for (int i = 1; i + 1 < p.Length; i++) sheet.t.AddRange(new[] { at, at + i, at + i + 1 });
            _made.Add((what, p));
        }

        private static void Box(Skin s, string what, Vector3 min, Vector3 max, bool solid)
        {
            Vector3 a = Vector3.Min(min, max), b = Vector3.Max(min, max);
            Poly(s, what, Vector3.right, V(b.x, a.y, a.z), V(b.x, b.y, a.z), V(b.x, b.y, b.z), V(b.x, a.y, b.z)); Poly(s, what, Vector3.left, V(a.x, a.y, a.z), V(a.x, b.y, a.z), V(a.x, b.y, b.z), V(a.x, a.y, b.z));
            Poly(s, what, Vector3.up, V(a.x, b.y, a.z), V(b.x, b.y, a.z), V(b.x, b.y, b.z), V(a.x, b.y, b.z)); Poly(s, what, Vector3.down, V(a.x, a.y, a.z), V(b.x, a.y, a.z), V(b.x, a.y, b.z), V(a.x, a.y, b.z));
            Poly(s, what, Vector3.forward, V(a.x, a.y, b.z), V(b.x, a.y, b.z), V(b.x, b.y, b.z), V(a.x, b.y, b.z)); Poly(s, what, Vector3.back, V(a.x, a.y, a.z), V(b.x, a.y, a.z), V(b.x, b.y, a.z), V(a.x, b.y, a.z));
            if (solid) _solid.Add((a, b));
        }

        /// <summary>A case hung under something against the house's north wall: open at the top and to the house, never solid.</summary>
        private static void Case(Skin s, string what, Vector3 a, Vector3 b)
        {
            Poly(s, what, Vector3.right, V(b.x, a.y, a.z), V(b.x, b.y, a.z), V(b.x, b.y, b.z), V(b.x, a.y, b.z)); Poly(s, what, Vector3.left, V(a.x, a.y, a.z), V(a.x, b.y, a.z), V(a.x, b.y, b.z), V(a.x, a.y, b.z));
            Poly(s, what, Vector3.down, V(a.x, a.y, a.z), V(b.x, a.y, a.z), V(b.x, a.y, b.z), V(a.x, a.y, b.z)); Poly(s, what, Vector3.forward, V(a.x, a.y, b.z), V(b.x, a.y, b.z), V(b.x, b.y, b.z), V(a.x, b.y, b.z));
        }

        /// <summary>A board from one point to another: its middle on the line.</summary>
        private static void Beam(Skin s, string what, Vector3 from, Vector3 to, float wide, float tall)
        {
            Vector3 way = (to - from).normalized, side = Vector3.Cross(Vector3.up, way).normalized * (wide * 0.5f), up = Vector3.Cross(way, side).normalized * (tall * 0.5f); if (up.y < 0f) up = -up;
            Vector3 P(Vector3 end, int x, int y) => end + side * x + up * y;
            Poly(s, what, side, P(from, 1, -1), P(to, 1, -1), P(to, 1, 1), P(from, 1, 1)); Poly(s, what, -side, P(from, -1, -1), P(to, -1, -1), P(to, -1, 1), P(from, -1, 1)); Poly(s, what, up, P(from, -1, 1), P(to, -1, 1), P(to, 1, 1), P(from, 1, 1)); Poly(s, what, -up, P(from, -1, -1), P(to, -1, -1), P(to, 1, -1), P(from, 1, -1));
            Poly(s, what, -way, P(from, -1, -1), P(from, 1, -1), P(from, 1, 1), P(from, -1, 1)); Poly(s, what, way, P(to, -1, -1), P(to, 1, -1), P(to, 1, 1), P(to, -1, 1));
        }

        /// <summary>A slope of shingles: rows from the eave up, each a little proud of the one above. <paramref name="span"/> says from where to where a
        /// row runs along the eave, at so far up the slope (level, not along it).</summary>
        private static void Slope(string what, Vector3 eave, Vector3 along, Vector3 uphill, float pitch, float from, float to, Func<float, Vector2> span, bool under = true)
        {
            Vector3 n = (Vector3.up - uphill * pitch).normalized; float steep = Mathf.Sqrt(1f + pitch * pitch); int rows = Mathf.Max(1, Mathf.RoundToInt((to - from) * steep / 13f));
            Vector3 P(float s, float u, float lift) => eave + uphill * s + Vector3.up * (s * pitch) + along * u + n * lift;
            for (int i = 0; i < rows; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)rows), b = Mathf.Lerp(from, to, (i + 1f) / rows), over = i < rows - 1 ? 0.6f : 0f; Vector2 lo = span(a), hi = span(b); if (lo.y - lo.x < 0.05f && hi.y - hi.x < 0.05f) continue; Skin s = i % 2 == 0 ? Skin.Shingle : Skin.Shingle2;
                Poly(s, what, n, P(a, lo.x, 1.7f), P(a, lo.y, 1.7f), P(b + over, hi.y, 0.3f), P(b + over, hi.x, 0.3f)); Poly(s, what, -uphill, P(a, lo.x, -0.2f), P(a, lo.y, -0.2f), P(a, lo.y, 1.7f), P(a, lo.x, 1.7f));
                if (under) Poly(Skin.Trim, what, -n, P(a, lo.x, -2.2f), P(a, lo.y, -2.2f), P(b, hi.y, -2.2f), P(b, hi.x, -2.2f));
                _ramps.Add(new[] { P(a, lo.x, 0.8f), P(a, lo.y, 0.8f), P(b, hi.y, 0.8f), P(b, hi.x, 0.8f) });
            }
        }

        // ------------------------------------------------------------------ roofs

        private const float Eave = 8f, Rake = 7f;

        private static void Roofs()
        {
            // the bedroom's block: its ridge runs south to north, a gable to the pond and one to the swings
            float half = Bed.width * 0.5f, p = BedRise / half, low = High + Lift - Eave * p, top = High + Lift + BedRise; float s0 = Bed.yMin - Rake, s1 = Bed.yMax + Rake;
            foreach (float side in new[] { -1f, 1f }) { Slope("bedroom roof", V(side * (half + Eave), low, 0f), Vector3.forward, Vector3.left * side, p, 0f, half + Eave, _ => new Vector2(s0, s1)); Beam(Skin.Trim, "bedroom eave", V(side * (half + Eave), low - 0.6f, s0), V(side * (half + Eave), low - 0.6f, s1), 1.8f, 5f); }
            foreach (float z in new[] { s0, s1 }) foreach (float side in new[] { -1f, 1f }) Beam(Skin.Trim, "bedroom gable board", V(side * (half + Eave), low - 0.8f, z), V(0f, top - 0.8f, z), 2.2f, 6f);
            Beam(Skin.Shingle2, "bedroom ridge", V(0f, top + 1.2f, s0), V(0f, top + 1.2f, s1), 9f, 3f);
            foreach (float side in new[] { -1f, 1f }) { float z = side * (Bed.yMax + Off); Poly(Skin.Brick, "bedroom gable", Vector3.forward * side, V(-half - Off, High - 1f, z), V(half + Off, High - 1f, z), V(half + Off, High + 1f, z), V(0f, top - 2f, z), V(-half - Off, High + 1f, z)); }

            // the playroom's block: its ridge runs west to east
            half = Play.height * 0.5f; p = PlayPitch; low = High + Lift - Eave * p; top = High + Lift + PlayRise; float mid = Play.center.y, w = Play.xMin - Rake, e = Play.xMax + Rake;
            float atWing = WingTop + Lift - Eave * WingRise / (Wing.width * 0.5f), past = Wing.xMax + Off;   // lower than the wing's eave the south slope starts on the wing's other side
            foreach (float side in new[] { -1f, 1f })
            {
                float first = low, steep = p; bool south_ = side < 0f; Slope("playroom roof", V(0f, low, mid + side * (half + Eave)), Vector3.right, Vector3.back * side, p, 0f, half + Eave, s => new Vector2(!south_ ? w : first + s * steep < atWing ? past : mid - half - Eave + s < West.yMax + 2f ? West.xMax + Off : w, e));   // D-0567: no overhang into the west wing's attic
                Beam(Skin.Trim, "playroom eave", V(south_ ? past : w, low - 0.6f, mid + side * (half + Eave)), V(e, low - 0.6f, mid + side * (half + Eave)), 1.8f, 5f);
                foreach (float x in new[] { w, e }) { float from = south_ && x == w ? Mathf.Max((atWing - 1f - low) / p, West.yMax + 2f - (mid - half - Eave)) : 0f; Beam(Skin.Trim, "playroom gable board", V(x, low - 0.8f + from * p, mid + side * (half + Eave - from)), V(x, top - 0.8f, mid), 2.2f, 6f); }
            }
            Beam(Skin.Shingle2, "playroom ridge", V(w, top + 1.2f, mid), V(e, top + 1.2f, mid), 9f, 3f);
            foreach (float side in new[] { -1f, 1f }) { float x = side < 0f ? Play.xMin - Off : Play.xMax + Off; Poly(Skin.Brick, "playroom gable", Vector3.right * side, V(x, High - 1f, Play.yMin), V(x, High - 1f, Play.yMax), V(x, High + 1f, Play.yMax), V(x, top - 2f, mid), V(x, High + 1f, Play.yMin)); }

            // the wing: its ridge runs north into the playroom's south slope
            half = Wing.width * 0.5f; p = WingRise / half; low = WingTop + Lift - Eave * p; top = WingTop + Lift + WingRise; mid = Wing.center.x; float south = Wing.yMin - Rake, wingLow = low, wingPitch = p;
            const float Hang = Eave + 0.4f;   // its west eave ends at the west wing's (D-0567)
            foreach (float side in new[] { -1f, 1f }) { float first = side < 0f ? Hang : 0f; if (side < 0f) Slope("wing roof", V(mid + side * (half + Eave), low, 0f), Vector3.forward, Vector3.left * side, p, 0f, Hang, _ => new Vector2(south, West.yMin - Eave - 0.5f)); Slope("wing roof", V(mid + side * (half + Eave), low, 0f), Vector3.forward, Vector3.left * side, p, first, half + Eave, s => new Vector2(south, Meets(wingLow + s * wingPitch) + 4f)); Beam(Skin.Trim, "wing eave", V(mid + side * (half + Eave), low - 0.6f, south), V(mid + side * (half + Eave), low - 0.6f, side < 0f ? West.yMin - Eave - 0.5f : Meets(low) + 2f), 1.8f, 5f); Beam(Skin.Trim, "wing gable board", V(mid + side * (half + Eave), low - 0.8f, south), V(mid, top - 0.8f, south), 2.2f, 6f); }
            Beam(Skin.Shingle2, "wing ridge", V(mid, top + 1.2f, south), V(mid, top + 1.2f, Meets(top) + 3f), 9f, 3f);
            Poly(Skin.Brick, "wing gable", Vector3.back, V(Wing.xMin - Off, WingTop - 1f, Wing.yMin - Off), V(Wing.xMax + Off, WingTop - 1f, Wing.yMin - Off), V(Wing.xMax + Off, WingTop + 1f, Wing.yMin - Off), V(mid, top - 2f, Wing.yMin - Off), V(Wing.xMin - Off, WingTop + 1f, Wing.yMin - Off));

            WestRoof();

            // one low roof over the tunnel and the hallway, up to the bedroom's wall (over the living room's end it was too, before the west wing)
            var eave = V(0f, LeanLow, LeanSouth); float At(float z) => z - LeanSouth;
            void Part(float z0, float z1, float x0, float x1) => Slope("low roof", eave, Vector3.right, Vector3.forward, LeanPitch, At(z0), At(z1), _ => new Vector2(x0, x1));
            Part(HoodSouth, HallSouth - 1f, 3f, 230.6f); Part(HallSouth - 1f, -138.9f, BayWest - Rake, 230.6f); Part(-138.9f, Bed.yMin - Off, BayWest - Rake, Play.xMin - 0.5f); Part(Bed.yMin - Off, -119.4f, Bed.xMax + Off, Play.xMin - 0.5f);
            Beam(Skin.Trim, "low roof side", V(3f, Lean(HoodSouth) - 0.6f, HoodSouth), V(3f, Lean(HallSouth - 1f) - 0.6f, HallSouth - 1f), 1.8f, 5f); Beam(Skin.Trim, "low roof eave", V(BayWest - Rake, Lean(HallSouth - 1f) - 0.6f, HallSouth - 1f), V(3f, Lean(HallSouth - 1f) - 0.6f, HallSouth - 1f), 1.8f, 5f); Beam(Skin.Trim, "low roof side", V(BayWest - Rake, Lean(HallSouth - 1f) - 0.6f, HallSouth - 1f), V(BayWest - Rake, Lean(Bed.yMin) - 0.6f, Bed.yMin - Off), 1.8f, 5f);

            // and small ones on the ground floor's ledges, south-east and north-east
            Slope("south-east ledge", V(0f, LeanLow, LeanSouth), Vector3.right, Vector3.forward, 0.5f, 0f, Play.yMin - Off - LeanSouth, _ => new Vector2(Wing.xMax + 0.5f, Down.xMax + Rake)); Beam(Skin.Trim, "south-east eave", V(Wing.xMax + 0.5f, LeanLow - 0.6f, LeanSouth), V(Down.xMax + Rake, LeanLow - 0.6f, LeanSouth), 1.8f, 5f); Beam(Skin.Trim, "south-east side", V(Down.xMax + Rake, LeanLow - 0.6f, LeanSouth), V(Down.xMax + Rake, LeanLow - 0.6f + (Play.yMin - LeanSouth) * 0.5f, Play.yMin), 1.8f, 5f);
            Slope("north-east ledge", V(0f, LeanLow, 71f), Vector3.right, Vector3.back, 0.42f, 0f, 71f - Play.yMax - Off, _ => new Vector2(546.5f, Down.xMax + Rake)); Beam(Skin.Trim, "north-east eave", V(546.5f, LeanLow - 0.6f, 71f), V(Down.xMax + Rake, LeanLow - 0.6f, 71f), 1.8f, 5f); Beam(Skin.Trim, "north-east side", V(Down.xMax + Rake, LeanLow - 0.6f, 71f), V(Down.xMax + Rake, LeanLow - 0.6f + (71f - Play.yMax) * 0.42f, Play.yMax), 1.8f, 5f);
        }

        /// <summary>The west wing's own roof (D-0567), its ridge west to east, up to the playroom's block; and a nearly flat one over the Tool Room's end in the alley
        /// between it and the bedroom.</summary>
        private static void WestRoof()
        {
            float half = West.height * 0.5f, p = WestRise / half, low = WestTop + Lift - Eave * p, top = WestTop + Lift + WestRise, mid = West.center.y, w = West.xMin - Rake, e = West.xMax + Off;
            foreach (float side in new[] { -1f, 1f }) { Slope("west wing roof", V(0f, low, mid + side * (half + Eave)), Vector3.right, Vector3.back * side, p, 0f, half + Eave, _ => new Vector2(w, e)); Beam(Skin.Trim, "west wing eave", V(w, low - 0.6f, mid + side * (half + Eave)), V(side < 0f ? Wing.xMin - 0.6f : e, low - 0.6f, mid + side * (half + Eave)), 1.8f, 5f); foreach (float x in new[] { w, e }) Beam(Skin.Trim, "west wing gable board", V(x, low - 0.8f, mid + side * (half + Eave)), V(x, top - 0.8f, mid), 2.2f, 6f); }
            Beam(Skin.Shingle2, "west wing ridge", V(w, top + 1.2f, mid), V(e + 1f, top + 1.2f, mid), 9f, 3f);
            foreach (float x in new[] { West.xMin - Off, West.xMax + Off }) { float s = West.yMin - Off, n = West.yMax + Off, foot = x < 0f ? WestTop - 1f : High - 1f; Poly(Skin.Brick, "west wing gable", x < 0f ? Vector3.left : Vector3.right, V(x, foot, s), V(x, foot, n), V(x, WestTop + 1f, n), V(x, top - 2f, mid), V(x, WestTop + 1f, s)); }
            // the alley: up from the west to the tunnel's end
            float from = Garage.xMin - Off - Rake, into = BayWest - Off - from; Slope("alley roof", V(from, AlleyLow, 0f), Vector3.forward, Vector3.right, AlleyPitch, 0f, HoodWest - Off - from, s => new Vector2(West.yMax + Off, s < into - 0.5f ? Bed.yMin - Off : HallSouth - Off - 0.1f));
            Beam(Skin.Trim, "alley eave", V(from, AlleyLow - 0.6f, West.yMax + Off), V(from, AlleyLow - 0.6f, Bed.yMin - Off), 1.8f, 5f);
        }

        private static void WestWalls()
        {
            float s = West.yMin - Off, n = West.yMax + Off, w = West.xMin - Off, g = Garage.xMin - Off, e = Wing.xMin - Off, low = -1.2f;
            Poly(Skin.Brick, "tool room south", Vector3.back, V(g, Lawn - 1f, s), V(Down.xMin + 0.4f, Lawn - 1f, s), V(Down.xMin + 0.4f, Low, s), V(g, Low, s)); Poly(Skin.Brick, "west wing south", Vector3.back, V(g, Low, s), V(e, Low, s), V(e, low, s), V(g, low, s)); Poly(Skin.Brick, "west wing south", Vector3.back, V(w, low, s), V(e, low, s), V(e, WestTop, s), V(w, WestTop, s));
            Poly(Skin.Brick, "tool room west", Vector3.left, V(g, Lawn - 1f, s), V(g, Lawn - 1f, Garage.yMin), V(g, AlleyLow, Garage.yMin), V(g, AlleyLow, s)); Poly(Skin.Brick, "west wing west", Vector3.left, V(g, AlleyLow, s), V(g, AlleyLow, n), V(g, low, n), V(g, low, s)); Poly(Skin.Brick, "west wing west", Vector3.left, V(w, low, s), V(w, low, n), V(w, WestTop, n), V(w, WestTop, s)); Poly(Skin.Trim, "west wing's overhang", Vector3.down, V(w, low, s), V(g, low, s), V(g, low, n), V(w, low, n));
            Poly(Skin.Brick, "west wing north", Vector3.forward, V(w, AlleyLow - 3f, n), V(Play.xMin - Off, AlleyLow - 3f, n), V(Play.xMin - Off, WestTop, n), V(w, WestTop, n));
            _solid.Add((V(g, Lawn - 1f, s), V(Down.xMin, Low, s + 1f))); _solid.Add((V(g, Lawn - 1f, s), V(g + 1f, AlleyLow, Garage.yMin))); _solid.Add((V(w, low, s), V(e, WestTop, s + 1f))); _solid.Add((V(w, low, s), V(w + 1f, WestTop, n))); _solid.Add((V(w, low, n - 1f), V(Play.xMin, WestTop, n)));
        }

        private static void WestCorners(CornerOf corner)
        {
            corner("west wing corner", Garage.xMin, West.yMin, -1, -1, Lawn + 8f, -31f); corner("west wing corner", West.xMin, West.yMin, -1, -1, 0f, WestTop + 1f); corner("west wing corner", West.xMin, West.yMax, -1, 1, 0f, WestTop + 1f); Box(Skin.Trim, "tool room's joint", V(Down.xMin - 4f, Lawn + 8f, West.yMin - Off), V(Down.xMin + 4f, -31f, West.yMin - Off - 1f), true);
        }
        private delegate void CornerOf(string what, float x, float z, int outX, int outZ, float y0, float y1, float wide = 8f);

        /// <summary>Where the playroom's south slope is this high (z).</summary>
        private static float Meets(float y) => Play.yMin + (y - High - Lift) / PlayPitch;

        // ------------------------------------------------------------------ walls

        private static void Walls()
        {
            // the wing: brick round the wardrobe, on to the playroom's wall, and over its roof up to the wing's own
            float s = Wing.yMin - Off, n = Wing.yMax;
            Poly(Skin.Brick, "wing south", Vector3.back, V(Wing.xMin - Off, -1.2f, s), V(Wing.xMax + Off, -1.2f, s), V(Wing.xMax + Off, WingTop, s), V(Wing.xMin - Off, WingTop, s));
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side < 0f ? Wing.xMin - Off : Wing.xMax + Off; Vector3 way = Vector3.right * side;
                Poly(Skin.Brick, "wing side", way, V(x, -1.2f, s), V(x, -1.2f, n), V(x, WingTop, n), V(x, WingTop, s));
                Poly(Skin.Brick, "wing link", way, V(x, Lawn - 1f, n - 4f), V(x, Lawn - 1f, Down.yMin), V(x, WingTop, Down.yMin), V(x, WingTop, n - 4f)); _solid.Add((V(x - 0.5f, Lawn - 1f, n - 1f), V(x + 0.5f, WingTop, Down.yMin + 0.5f)));
                Poly(Skin.Brick, "wing link", way, V(x, Low, Down.yMin), V(x, Low, Play.yMin), V(x, WingTop, Play.yMin), V(x, WingTop, Down.yMin));
                if (side > 0f) { Poly(Skin.Brick, "wing over the roof", way, V(x, High + Lift - 1f, Play.yMin), V(x, WingTop + 2f, Meets(WingTop + 2f)), V(x, WingTop + 2f, Play.yMin)); continue; }
                float end = Meets(WingTop + 2f); Poly(Skin.Brick, "wing over the roof", way, V(x, High - 2f, Play.yMin), V(x, High - 2f, end), V(x, WingTop + 2f, end), V(x, WingTop + 2f, Play.yMin)); Poly(Skin.Brick, "wing over the roof", Vector3.forward, V(x, High - 2f, end), V(x + 1.4f, High - 2f, end), V(x + 1.4f, WingTop + 2f, end), V(x, WingTop + 2f, end)); Poly(Skin.Brick, "wing over the roof", Vector3.down, V(x, High - 2f, Play.yMin), V(x + 1.4f, High - 2f, Play.yMin), V(x + 1.4f, High - 2f, end), V(x, High - 2f, end));
            }
            // D-0594: the upstairs stands out over the veranda (HallNorth), on struts from the veranda's posts; the stairs hang under it as a bay of their own
            const float Bay = 319f, Shaft = 398f, BayFoot = -51.6f, Under = 110f, Eaves = -6.6f; float north = HallNorth + 0.15f, o = 0.9f;
            void Band(string what, float y, float tall, params Vector2[] line) { for (int i = 0; i + 1 < line.Length; i++) Beam(Skin.Trim, what, V(line[i].x, y, line[i].y), V(line[i + 1].x, y, line[i + 1].y), 2f, tall); }
            Band("stair bay's foot", BayFoot + 2.4f, 6f, new Vector2(Shaft - o, 62f), new Vector2(Shaft - o, Under - o), new Vector2(Bay - o, Under - o), new Vector2(Bay - o, north + o), new Vector2(HallEast + o, north + o), new Vector2(HallEast + o, 62f));
            Band("upstairs hall's foot", Eaves + 2.2f, 7f, new Vector2(135.4f, north + o), new Vector2(HallEast + o, north + o), new Vector2(HallEast + o, 125f));
            foreach (float x in new[] { 141.5f, 221f, 300.3f }) { Beam(Skin.Trim, "strut", V(x, -44f, 123f), V(x, Eaves - 1.4f, HallNorth - 5f), 4f, 4f); Beam(Skin.Trim, "strut's head", V(x, Eaves - 2f, 125f), V(x, Eaves - 2f, HallNorth + 0.6f), 4.4f, 3f); }
            foreach (float x in new[] { 379.7f, 452f }) { Beam(Skin.Trim, "bay's strut", V(x, -88f, 123f), V(x, BayFoot - 1f, HallNorth - 5f), 4f, 4f); Beam(Skin.Trim, "strut's head", V(x, BayFoot - 1.8f, 113f), V(x, BayFoot - 1.8f, HallNorth + 0.6f), 4.4f, 3f); }
            // the bay: the hallway's west end carried down to the lawn, its south face over to the tunnel's corner
            float bs = HallSouth - Off, bw = BayWest - Off, under = 2.3f;
            Poly(Skin.Brick, "bay south", Vector3.back, V(bw, AlleyLow - 3f, bs), V(HoodWest, AlleyLow - 3f, bs), V(HoodWest, Lean(bs) - under, bs), V(bw, Lean(bs) - under, bs)); _solid.Add((V(bw, AlleyLow - 3f, bs), V(HoodWest + 1f, 27f, bs + 1f)));
            Poly(Skin.Brick, "bay west", Vector3.left, V(bw, AlleyLow - 3f, bs), V(bw, AlleyLow - 3f, Bed.yMin), V(bw, Lean(Bed.yMin) - under, Bed.yMin), V(bw, Lean(bs) - under, bs)); _solid.Add((V(bw, AlleyLow - 3f, bs), V(bw + 1f, 27f, -129f)));
            Poly(Skin.Brick, "tunnel's corner, over", Vector3.left, V(HoodWest - Off, 13f, HoodSouth), V(HoodWest - Off, 13f, bs), V(HoodWest - Off, Lean(bs) - under, bs), V(HoodWest - Off, Lean(HoodSouth) - under, HoodSouth));
            WestWalls();
            Poly(Skin.Brick, "south-east ledge's end", Vector3.right, V(Down.xMax + Off, Low - 1f, Down.yMin), V(Down.xMax + Off, Low - 1f, Play.yMin), V(Down.xMax + Off, LeanLow + (Play.yMin - LeanSouth) * 0.5f - under, Play.yMin), V(Down.xMax + Off, Low, Down.yMin));
            Poly(Skin.Brick, "north-east ledge's end", Vector3.right, V(Down.xMax + Off, Low - 1f, Down.yMax), V(Down.xMax + Off, Low - 1f, Play.yMax), V(Down.xMax + Off, LeanLow + (71f - Play.yMax) * 0.42f - under, Play.yMax), V(Down.xMax + Off, Low, Down.yMax));
            Poly(Skin.Brick, "north-east ledge's other end", Vector3.left, V(547f, Low - 1f, Down.yMax), V(547f, Low - 1f, Play.yMax), V(547f, LeanLow + (71f - Play.yMax) * 0.42f - under, Play.yMax), V(547f, Low, Down.yMax));
        }

        // ------------------------------------------------------------------ boards, foot, chimney, windows

        private static void Boards()
        {
            // at the corners: they stand 1.2 proud of both walls and cover the 5 where the brick stopped short
            void Corner(string what, float x, float z, int outX, int outZ, float y0, float y1, float wide = 8f)
            {
                float w = wide - 1.2f; bool solid = y0 < Lawn + 30f;   // two boards, one on each wall: a post would stand in the room behind
                Box(Skin.Trim, what, V(x + outX * 1.2f, y0, z + outZ * 1.2f), V(x - outX * 0.4f, y1, z - outZ * w), solid); Box(Skin.Trim, what, V(x - outX * 0.4f, y0, z + outZ * 1.2f), V(x - outX * w, y1, z - outZ * 0.4f), solid);
            }
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) { if (x < 0 || z > 0) Corner("bedroom corner", x * Bed.xMax, z * Bed.yMax, x, z, 0f, High + 1f); if (x < 0 && z > 0) Corner("garage corner", x * Garage.xMax, z * Garage.yMax, x, z, Lawn + 8f, -5f); }
            Corner("bedroom corner", Bed.xMax, Bed.yMin, 1, -1, 44f, High + 1f); foreach (int z in new[] { -1, 1 }) Corner("playroom corner", Play.xMax, z < 0 ? Play.yMin : Play.yMax, 1, z, 0f, High + 1f);
            WestCorners(Corner); Corner("ground floor corner", Down.xMax, Down.yMin, 1, -1, Lawn + 8f, -31f); Corner("ground floor corner", Down.xMax, Down.yMax, 1, 1, Lawn + 8f, -31f);
            foreach (int x in new[] { -1, 1 }) Corner("wing corner", x < 0 ? Wing.xMin : Wing.xMax, Wing.yMin, x, -1, Lawn + 8f, WingTop + 1f); Corner("playroom corner", Play.xMin, Play.yMax, -1, 1, HallTop + 1f, High + 1f); Corner("stair hall's corner", HallEast, HallNorth, 1, 1, -51f, HallTop - 0.3f, 6f); Corner("stair hall's corner", 135f, HallNorth, -1, 1, 0.5f, HallTop - 0.3f, 6f); Corner("stair bay's corner", 319f, HallNorth, -1, 1, -51f, -7f, 6f); Corner("bay corner", BayWest, HallSouth, -1, -1, AlleyLow + 6f, 26f, 7f);

            // under the eaves, and where one storey stands out over the other
            void Level(string what, float y, params Vector2[] line) { for (int i = 0; i + 1 < line.Length; i++) Beam(Skin.Trim, what, V(line[i].x, y, line[i].y), V(line[i + 1].x, y, line[i + 1].y), 2f, 7f); }
            Vector2 A(float x, float z) => new Vector2(x, z); float o = 0.9f;
            Level("bedroom frieze", High - 1.5f, A(Bed.xMin - o, Bed.yMin - o), A(Bed.xMin - o, Bed.yMax + o)); Level("bedroom frieze", High - 1.5f, A(Bed.xMax + o, Bed.yMin - o), A(Bed.xMax + o, -120f)); Level("playroom frieze", High - 1.5f, A(Wing.xMax + 1f, Play.yMin - o), A(Play.xMax + o, Play.yMin - o)); Level("playroom frieze", High - 1.5f, A(458f, Play.yMax + o), A(Play.xMax + o, Play.yMax + o));
            Level("bedroom floor line", -1.5f, A(BayWest - 1f, Bed.yMin - o), A(Bed.xMin - o, Bed.yMin - o), A(Bed.xMin - o, 129f)); Level("playroom floor line", -1.5f, A(Wing.xMax + 1f, Play.yMin - o), A(Play.xMax + o, Play.yMin - o), A(Play.xMax + o, Play.yMax + o), A(HallEast + 1f, Play.yMax + o));
            Level("ground floor's top", -31f, A(Garage.xMin - Off - o, Garage.yMin), A(Garage.xMin - Off - o, West.yMin - Off - o), A(Wing.xMin - 1f, West.yMin - Off - o)); Level("west wing floor line", -1.5f, A(West.xMin - o, West.yMax + o), A(West.xMin - o, West.yMin - o), A(Wing.xMin - 1f, West.yMin - o)); Level("west wing frieze", WestTop - 1.5f, A(Wing.xMin - 1f, West.yMin - o), A(West.xMin - o, West.yMin - o), A(West.xMin - o, West.yMax + o), A(Play.xMin - 1f, West.yMax + o)); Level("ground floor's top", -31f, A(Wing.xMax + 1f, Down.yMin - o), A(Down.xMax + o, Down.yMin - o), A(Down.xMax + o, Down.yMax + o), A(548f, Down.yMax + o));
            Level("upstairs hall's top", HallTop + 0.8f, A(133.9f, 136f), A(133.9f, HallNorth + 1f), A(HallEast + 1f, HallNorth + 1f), A(HallEast + 1f, 29f)); Level("wing frieze", WingTop - 1.5f, A(Wing.xMin - o, Meets(WingTop)), A(Wing.xMin - o, Wing.yMin - o)); Level("wing frieze", WingTop - 1.5f, A(Wing.xMax + o, Wing.yMin - o), A(Wing.xMax + o, Meets(WingTop)));
        }

        /// <summary>A stone foot round the house, ten high and 1.4 proud, not across a door nor through a game.</summary>
        private static void Foot(MiniGameLanding l)
        {
            const float Out = 1.4f, Tall = 10f; var games = l.Scene.GetRootGameObjects().Where(g => MiniGameLanding.IsGame(g.name)).SelectMany(g => g.GetComponentsInChildren<Renderer>()).Where(r => r.enabled && !(r is ParticleSystemRenderer) && r.bounds.size.magnitude < 120f).Select(r => (r.transform.root.name, r.bounds)).ToList();
            void Run(float x0, float z0, float x1, float z1, int outX, int outZ)
            {
                Vector3 a = V(Mathf.Min(x0, x1), Lawn - 1f, Mathf.Min(z0, z1)), b = V(Mathf.Max(x0, x1), Lawn + Tall, Mathf.Max(z0, z1)); if (outX > 0) b.x += Out; if (outX < 0) a.x -= Out; if (outZ > 0) b.z += Out; if (outZ < 0) a.z -= Out;
                var box = new Bounds(); box.SetMinMax(a, b); foreach (string g in games.Where(g => g.bounds.Intersects(box)).Select(g => g.name).Distinct()) l.Say("LOOK: the stone foot touches " + g); Box(Skin.Stone, "foot", a, b, true);
            }
            Run(Garage.xMin, 57f, Garage.xMin, Garage.yMax, -1, 0); Run(Garage.xMin, West.yMin - Off, Garage.xMin, -57f, -1, 0); Run(Garage.xMin - Out, West.yMin - Off, Down.xMin, West.yMin - Off, 0, -1);
            Run(Down.xMin, Down.yMin, Wing.xMin, Down.yMin, 0, -1);
            Run(Wing.xMin - Off, Wing.yMin, Wing.xMin - Off, Down.yMin, -1, 0); Run(Wing.xMin - Off - Out, Wing.yMin, Wing.xMax + Off + Out, Wing.yMin, 0, -1); Run(Wing.xMax + Off, Wing.yMin, Wing.xMax + Off, Down.yMin, 1, 0);
            Run(Wing.xMax, Down.yMin, Down.xMax + Out, Down.yMin, 0, -1); Run(Down.xMax, Down.yMin, Down.xMax, Down.yMax, 1, 0); Run(546f, Down.yMax, Down.xMax + Out, Down.yMax, 0, 1);
        }

        private static void Chimney()
        {
            Box(Skin.Brick, "chimney", V(236f, 129f, -190f), V(271f, 252f, -150f), true); Box(Skin.Stone, "chimney's cap", V(233f, 252f, -193f), V(274f, 258f, -147f), true); Box(Skin.Trim, "chimney's band", V(234.6f, 238f, -191.4f), V(272.4f, 242f, -148.6f), false);
            foreach (float z in new[] { -180f, -160f }) Box(Skin.Brick, "chimney pot", V(247f, 258f, z - 6f), V(260f, 271f, z + 6f), true);
        }

        private static void Windows(MiniGameLanding l, Transform on)
        {
            // a pack window made shallow, dark glass behind it, a shutter either side
            void One(string what, Vector3 foot, Vector3 way, float high, bool shutters = true)
            {
                GameObject g = l.Place(Pack + "Window_01.prefab", on, "Window " + what); if (g == null) return; foreach (Collider c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                float k = high / 64.1f; g.transform.localScale = new Vector3(k, k, k * 0.5f); g.transform.rotation = Quaternion.LookRotation(way); Bounds b = GroundsKit.BoundsOf(g); float back = Vector3.Dot(way, b.center) - Vector3.Dot(new Vector3(Mathf.Abs(way.x), 0f, Mathf.Abs(way.z)), b.extents), wall = Vector3.Dot(way, foot);
                g.transform.position += way * (wall + 0.1f - back) + Vector3.up * (foot.y - b.min.y); b = GroundsKit.BoundsOf(g); Vector3 side = Vector3.Cross(Vector3.up, way), mid = new Vector3(way.x != 0f ? foot.x : b.center.x, b.center.y, way.z != 0f ? foot.z : b.center.z); g.transform.position += side * (Vector3.Dot(foot, side) - Vector3.Dot(b.center, side)); b = GroundsKit.BoundsOf(g);
                float half = 47.4f * k * 0.5f; Vector3 at = foot + Vector3.up * (high * 0.5f);
                // a life-size body on the lawn walks up to the ground floor's: they stop it as the wall does
                if (foot.y < -90f) { Vector3 wide = new Vector3(Mathf.Abs(side.x), 0f, Mathf.Abs(side.z)) * (half * (shutters ? 1.65f : 1f)) + Vector3.up * (high * 0.5f); _solid.Add((Vector3.Min(at - wide, at - wide + way * 5.5f), Vector3.Max(at + wide, at + wide + way * 5.5f))); }
                Poly(Skin.Glass, "glass " + what, way, at + way * 0.7f - side * half * 0.86f - Vector3.up * high * 0.43f, at + way * 0.7f + side * half * 0.86f - Vector3.up * high * 0.43f, at + way * 0.7f + side * half * 0.86f + Vector3.up * high * 0.45f, at + way * 0.7f - side * half * 0.86f + Vector3.up * high * 0.45f);
                if (shutters) foreach (float s in new[] { -1f, 1f }) { Vector3 c = at + side * s * (half + half * 0.3f + 0.6f), e = new Vector3(Mathf.Abs(side.x), 0f, Mathf.Abs(side.z)) * (half * 0.3f) + Vector3.up * (high * 0.46f); Box(Skin.Shutter, "shutter " + what, c - e, c + e + way * 1.8f, false); for (int i = 0; i < 6; i++) { Vector3 r = c + way * 1.9f + Vector3.up * (high * (-0.38f + i * 0.15f)); Box(Skin.Shutter, "slat " + what, r - e * 0f - new Vector3(Mathf.Abs(side.x), 0f, Mathf.Abs(side.z)) * half * 0.24f - Vector3.up * 1.2f, r + new Vector3(Mathf.Abs(side.x), 0f, Mathf.Abs(side.z)) * half * 0.24f + Vector3.up * 1.2f + way * 0.8f, false); } }
            }
            One("bedroom west", V(Bed.xMin - Off, 38f, -62f), Vector3.left, 56f); One("bedroom west", V(Bed.xMin - Off, 38f, 62f), Vector3.left, 56f);
            One("over the old door", V(-55f, 38.6f, -137.5f), Vector3.back, 72f); One("bedroom south", V(62f, 50f, Bed.yMin - Off), Vector3.back, 58f);
            One("bedroom attic", V(0f, 150f, Bed.yMax + Off), Vector3.forward, 36f); One("bedroom attic", V(0f, 150f, Bed.yMin - Off), Vector3.back, 36f); One("playroom attic", V(Play.xMax + Off, 150f, Play.center.y), Vector3.right, 36f);
            foreach (float z in new[] { -236f, -140f, -44f }) One("playroom east", V(Play.xMax + Off, 38f, z), Vector3.right, 58f); foreach (float x in new[] { 535f, 620f }) One("playroom south", V(x, 38f, Play.yMin - Off), Vector3.back, 58f);
            foreach (float x in CourseBuilder.StudyWindows) One("study", V(x, 38f, West.yMin - Off), Vector3.back, 58f); foreach (float x in CourseBuilder.AtticWindows) One("west attic", V(x, CourseBuilder.AtticY + 10f, West.yMin - Off), Vector3.back, 36f, false); One("tool room", V(CourseBuilder.ToolWindow, -116f, West.yMin - Off), Vector3.back, 58f);
            One("west attic", V(West.xMin - Off, CourseBuilder.AtticY + 14f, West.center.y), Vector3.left, 40f); One("study west", V(West.xMin - Off, 38f, -316f), Vector3.left, 50f, false);
            foreach (float z in new[] { -282f, -190f, -98f }) One("ground floor east", V(Down.xMax + Off, -112f, z), Vector3.right, 58f);
            foreach (float x in new[] { 330f, 425f }) { One("wing up", V(x, 72f, Wing.yMin - Off), Vector3.back, 62f); One("wing down", V(x, -118f, Wing.yMin - Off), Vector3.back, 60f); }
            One("wing west", V(Wing.xMin - Off, 72f, -428f), Vector3.left, 62f); One("wing east", V(Wing.xMax + Off, 72f, -428f), Vector3.right, 62f); One("wing east", V(Wing.xMax + Off, -118f, -428f), Vector3.right, 60f);
        }

        // ------------------------------------------------------------------ solid roofs, checks, pictures

        private static void Ramps(MiniGameLanding l, Transform on)
        {
            var v = new List<Vector3>(); var t = new List<int>(); foreach (Vector3[] q in _ramps) { int i = v.Count; Vector3[] p = Vector3.Cross(q[1] - q[0], q[2] - q[0]).y >= 0f ? q : q.Reverse().ToArray(); v.AddRange(p); t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 }); }
            string path = Folder + "Outside_RoofsSolid.asset"; var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool made = mesh == null; if (made) mesh = new Mesh { name = "Outside_RoofsSolid" }; else mesh.Clear(); mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); if (made) AssetDatabase.CreateAsset(mesh, path); else EditorUtility.SetDirty(mesh);
            on.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh; l.Say($"{_ramps.Count} rows of shingles solid, {_solid.Count} solid boards and walls");
        }

        private static void Check(MiniGameLanding l)
        {
            // no piece reaches into a room: its corners pulled in to the room's box, and more than a sliver of it left there
            var bad = new List<string>(); const float Skin_ = 2.5f;
            foreach (var (what, points) in _made)
                foreach (var (name, inside) in Rooms.Concat(Stairs))
                {
                    var b = new Bounds(points[0], Vector3.zero); foreach (Vector3 p in points) b.Encapsulate(p); Bounds room = inside; room.Expand(-Skin_ * 2f); if (!b.Intersects(room)) continue;
                    // the box touches it: does the piece itself? tried on a net of points over it
                    bool hit = false; for (int i = 1; i + 1 < points.Length && !hit; i++) for (int a = 0; a <= 12 && !hit; a++) for (int c = 0; c <= 12 - a && !hit; c++) hit = room.Contains(points[0] + (points[i] - points[0]) * (a / 12f) + (points[i + 1] - points[0]) * (c / 12f)); if (hit) bad.Add(what + " in the " + name);
                }
            l.Check(bad.Count == 0, $"{_made.Count} pieces of the house's outside, none in a room" + (bad.Count > 0 ? ": " + string.Join("; ", bad.Distinct().Take(12)) : ""));
            // and what is solid of it stands in no room, nor on the stairs (D-0565: a piece that is only drawn from outside is not seen in there)
            var filled = new List<string>(); foreach (var (min, max) in _solid) foreach (var (name, inside) in Rooms.Concat(Stairs)) { var b = new Bounds(); b.SetMinMax(min, max); Bounds room = inside; room.Expand(-3f); if (b.Intersects(room)) filled.Add($"{min:F0} to {max:F0} in the {name}"); }
            l.Check(filled.Count == 0, $"{_solid.Count} solid pieces, none in a room or on the stairs" + (filled.Count > 0 ? ": " + string.Join("; ", filled.Take(8)) : ""));
            // nothing of the garden's stands in the new walls: the stars and games near the house
            Physics.SyncTransforms(); foreach (var (min, max) in _solid) foreach (Collider c in Physics.OverlapBox((min + max) * 0.5f, (max - min) * 0.5f, Quaternion.identity, ~0, QueryTriggerInteraction.Collide)) if (MiniGameLanding.IsGame(c.transform.root.name) || c.GetComponentInParent<Checkpoint>() != null && c.isTrigger && c.bounds.size.magnitude < 40f) l.Say($"LOOK: a new wall ({min:F0} to {max:F0}) touches {c.transform.root.name}/{c.name}");
            Physics.SyncTransforms(); l.Check(Physics.Raycast(V(-60f, 400f, 0f), Vector3.down, out RaycastHit hit2, 400f, ~0, QueryTriggerInteraction.Ignore) && hit2.point.y > High + 10f && hit2.collider.transform.root == l.Root, "a toy that drops on the bedroom's roof lands on the shingles");
        }

        private static void Pictures(MiniGameLanding l)
        {
            l.Picture("house-north", V(300f, -60f, 520f), V(270f, 0f, 0f), 62f); l.Picture("house-south", V(300f, -90f, -1000f), V(270f, 10f, -200f), 55f);
        }
    }
}
#endif
