#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>
    /// D-0416 step 1 (branch post-jam): finds the house's ledge-grip candidates by measuring, so the grip edges are chosen
    /// from real heights, not guessed. His words: "not every ledge, find the most suitable ones, and consider how this plays
    /// out in toy mode and life sized mode".
    /// WHAT IT MEASURES: for each size (toy, life size), every wall face whose top stands higher than that size's jump
    /// reaches and no higher than its hands reach from the top of a jump. Below that band a jump already gets you up (a
    /// grip there only slows you); above it nothing reaches. The faces are found by rays straight down on a grid over each
    /// MapRoom box: a column's upward faces are its standing places, and two neighbouring columns whose standing places
    /// differ by a height in the band have a ledge between them. Neighbouring ledge cells on the same object, facing the
    /// same way, at the same height, join into one ledge.
    /// WHAT IT WRITES (nothing in the scene, nothing saved): Logs/ledges/ledges.md (every ledge, room by room, longest first,
    /// with flags), ledges.csv, and a top-down picture per room (Logs/ledges/room-*.png: grey = height, orange = toy ledges,
    /// blue = life-size ledges).
    /// Flags (reasons a ledge may be a poor pick, for the hand-picking): soft (pillow, cushion, mattress, blanket), moving
    /// (a physics body that is not kinematic), unseen (no renderer: an invisible wall), boundary (the garden's edge pieces,
    /// kept over the life-size jump on purpose), short (under two body widths).
    /// </summary>
    public static class LedgeSurvey
    {
        private const string Tag = "[LedgeSurvey]";
        private const string ScenePath = "Assets/_Game/Scenes/Greybox.unity";
        private const string OutFolder = "Logs/ledges";
        private const float DefaultBodyHeight = 1.8f;   // the toy's height at scale 1 (GlideSettings' tooltip), if no player is found
        private const float BodyWidthShare = 0.35f;     // a body is about this share of its height across

        private static readonly string[] SoftWords = { "pillow", "cushion", "mattress", "blanket", "duvet", "beanbag", "bean_bag" };
        private static readonly string[] BoundaryWords = { "boundary", "fence", "hedge", "gatepanel", "gate_panel", "backwall", "back wall", "carguard" };

        internal sealed class SizeSpec
        {
            public string Name, Short;
            public float Scale, JumpTop, HandsTop, Cell, BodyHeight, BodyWidth;
            public Color32 Colour;
        }

        internal sealed class Cell
        {
            public int X, Z;
            public float Low, Top;            // the standing place below, the ledge's top
            public Vector2Int Facing;         // from the top toward the low side
            public Collider Owner;
            public Vector3 Point;             // on the top, at the edge
        }

        internal sealed class Ledge
        {
            public SizeSpec Size;
            public string Room;
            public Collider Owner;
            public Vector2Int Facing;
            public readonly List<Cell> Cells = new List<Cell>();
            public float Length, Top, Rise;
            public Vector3 Middle;
            public readonly List<string> Flags = new List<string>();

            /// <summary>The edge's two ends at the top, world (the cells' points, spread along the edge).</summary>
            public void Ends(out Vector3 a, out Vector3 b)
            {
                Vector3 along = new Vector3(Facing.y, 0f, Facing.x);
                float lo = float.PositiveInfinity, hi = float.NegativeInfinity;
                foreach (Cell c in Cells) { float t = Vector3.Dot(c.Point, along); lo = Mathf.Min(lo, t); hi = Mathf.Max(hi, t); }
                Vector3 mid = Middle - along * Vector3.Dot(Middle, along);
                a = mid + along * (lo - Size.Cell * 0.5f); b = mid + along * (hi + Size.Cell * 0.5f);
                a.y = b.y = Top;
            }

            /// <summary>Out from the wall, toward the low side, world.</summary>
            public Vector3 Out => new Vector3(Facing.x, 0f, Facing.y);
        }

        private sealed class Column
        {
            public readonly List<float> Stand = new List<float>();     // heights of standing places, low to high
            public readonly List<Collider> StandOwner = new List<Collider>();
            public readonly List<float> Faces = new List<float>();     // every face down the column, any slope
        }

        [MenuItem("Shift Jam/Traversal/Survey Ledges (D-0416)")]
        public static void SurveyMenu() => Debug.Log(Survey());

        /// <summary>Headless: -executeMethod ShiftJam.LedgeSurvey.RunBatch</summary>
        public static void RunBatch()
        {
            string said = Survey();
            Debug.Log(said);
            EditorApplication.Exit(said.Contains("WRITTEN") ? 0 : 1);
        }

        public static string Survey()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} in Play: nothing done.";
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!Application.isBatchMode) return $"{Tag} Greybox is not the open scene: nothing done.";
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            List<Ledge> all = Measure(out List<SizeSpec> sizes, out float body, out List<MapRoom> rooms, out string error, pictures: true, out string pictureLines);
            if (error != null) return error;
            string md = Report(all, sizes, body);
            File.WriteAllText(Path.Combine(OutFolder, "ledges.md"), md);
            File.WriteAllText(Path.Combine(OutFolder, "ledges.csv"), Csv(all));
            int toy = all.Count(l => l.Size.Short == "toy"), life = all.Count(l => l.Size.Short == "life");
            int toyClean = all.Count(l => l.Size.Short == "toy" && l.Flags.Count == 0), lifeClean = all.Count(l => l.Size.Short == "life" && l.Flags.Count == 0);
            return $"{Tag} WRITTEN {OutFolder}/ledges.md: {rooms.Count} rooms, toy ledges {toy} ({toyClean} unflagged), life-size ledges {life} ({lifeClean} unflagged); body {body:0.00} tall.\n{pictureLines}";
        }

        /// <summary>Measures every MapRoom of the open scene for both sizes (the lander uses it too). Error is set, and
        /// nothing measured, when the scene lacks what it needs.</summary>
        internal static List<Ledge> Measure(out List<SizeSpec> sizes, out float body, out List<MapRoom> rooms, out string error, bool pictures, out string pictureLines)
        {
            sizes = null; rooms = null; error = null; pictureLines = ""; body = DefaultBodyHeight;
            var move = LoadFirst<MovementSettings>();
            var shift = LoadFirst<ShiftSettings>();
            if (move == null || shift == null) { error = $"{Tag} no MovementSettings or ShiftSettings asset: nothing done."; return new List<Ledge>(); }

            var player = Object.FindFirstObjectByType<PlayerMotor>();
            if (player != null && player.TryGetComponent(out CharacterController cc))
            {
                float scaleNow = Mathf.Max(1e-4f, player.transform.lossyScale.y);
                // The capsule's height in the player's own units (the motor scales everything by the shift scale).
                float own = cc.height * scaleNow / Mathf.Max(1e-4f, shift.toyScale);
                if (own > 0.2f && own < 10f) body = own;
            }

            sizes = new List<SizeSpec>
            {
                MakeSize("Toy", "toy", shift.toyScale, move.jumpHeight, body, new Color32(255, 140, 30, 255)),
                MakeSize("Life size", "life", shift.kidScale, move.jumpHeight, body, new Color32(60, 150, 255, 255)),
            };

            rooms = Object.FindObjectsByType<MapRoom>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .OrderBy(r => r.Size.x * r.Size.z).ToList();   // the smaller box wins where two overlap (as the map does)
            if (rooms.Count == 0) { error = $"{Tag} no MapRoom boxes in Greybox (Land Map Rooms first): nothing done."; return new List<Ledge>(); }

            Physics.SyncTransforms();
            Directory.CreateDirectory(OutFolder);
            var all = new List<Ledge>();
            var pictureText = new StringBuilder();
            foreach (MapRoom room in rooms.OrderBy(r => r.FloorName).ThenBy(r => r.Title))
            {
                var roomLedges = new List<Ledge>();
                Column[,] toyGrid = null; Vector3 toyOrigin = default;
                foreach (SizeSpec size in sizes)
                {
                    roomLedges.AddRange(SurveyRoom(room, rooms, size, player, out Column[,] grid, out Vector3 origin));
                    if (size.Short == "toy") { toyGrid = grid; toyOrigin = origin; }
                }
                all.AddRange(roomLedges);
                if (pictures && toyGrid != null) pictureText.AppendLine(Picture(room, toyGrid, toyOrigin, sizes[0].Cell, roomLedges));
            }
            pictureLines = pictureText.ToString();
            return all;
        }

        private static SizeSpec MakeSize(string name, string shortName, float scale, float jump, float body, Color32 colour)
        {
            // The band: above a full jump (plus a hair, or a jump would land on it anyway) and up to where the hands
            // reach at the jump's top (most of a body height above the feet).
            return new SizeSpec
            {
                Name = name, Short = shortName, Scale = scale, Colour = colour,
                JumpTop = (jump + 0.08f) * scale,
                HandsTop = (jump + body * 0.9f) * scale,
                BodyHeight = body * scale,
                BodyWidth = body * BodyWidthShare * scale,
                Cell = Mathf.Max(0.05f, body * 0.15f * scale),
            };
        }

        private static List<Ledge> SurveyRoom(MapRoom room, List<MapRoom> rooms, SizeSpec size, PlayerMotor player, out Column[,] grid, out Vector3 origin)
        {
            Vector3 floorMid = room.transform.position, box = room.Size;
            origin = new Vector3(floorMid.x - box.x * 0.5f, floorMid.y, floorMid.z - box.z * 0.5f);
            int nx = Mathf.Max(2, Mathf.CeilToInt(box.x / size.Cell)), nz = Mathf.Max(2, Mathf.CeilToInt(box.z / size.Cell));
            grid = new Column[nx, nz];
            float top = floorMid.y + box.y, bottom = floorMid.y - size.BodyHeight;
            var hits = new RaycastHit[64];
            for (int ix = 0; ix < nx; ix++)
            for (int iz = 0; iz < nz; iz++)
            {
                var col = new Column();
                grid[ix, iz] = col;
                Vector3 from = new Vector3(origin.x + (ix + 0.5f) * size.Cell, top, origin.z + (iz + 0.5f) * size.Cell);
                int n = Physics.RaycastNonAlloc(from, Vector3.down, hits, top - bottom, ~0, QueryTriggerInteraction.Ignore);
                var faces = new List<(float y, Collider c, bool up)>(n);
                for (int i = 0; i < n; i++)
                {
                    Collider c = hits[i].collider;
                    if (c == null || IsPlayer(c, player)) continue;
                    faces.Add((hits[i].point.y, c, hits[i].normal.y > 0.7f));
                }
                faces.Sort((a, b) => a.y.CompareTo(b.y));
                for (int i = 0; i < faces.Count; i++)
                {
                    col.Faces.Add(faces[i].y);
                    if (!faces[i].up) continue;
                    float above = i + 1 < faces.Count ? faces[i + 1].y : float.PositiveInfinity;
                    // A standing place: room for a body above it before the next face down the column.
                    if (above - faces[i].y < size.BodyHeight * 0.9f) continue;
                    col.Stand.Add(faces[i].y); col.StandOwner.Add(faces[i].c);
                }
            }

            var cells = new List<Cell>();
            var dirs = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            for (int ix = 0; ix < nx; ix++)
            for (int iz = 0; iz < nz; iz++)
            {
                Column hi = grid[ix, iz];
                for (int s = 0; s < hi.Stand.Count; s++)
                {
                    float topY = hi.Stand[s];
                    foreach (Vector2Int d in dirs)
                    {
                        int jx = ix + d.x, jz = iz + d.y;
                        if (jx < 0 || jz < 0 || jx >= nx || jz >= nz) continue;
                        Column lo = grid[jx, jz];
                        // The neighbour's highest standing place below this top, with nothing in between reaching the top.
                        float best = float.NegativeInfinity;
                        foreach (float y in lo.Stand) if (y < topY - size.JumpTop * 0.5f && y > best) best = y;
                        if (float.IsNegativeInfinity(best)) continue;
                        float rise = topY - best;
                        if (rise <= size.JumpTop || rise > size.HandsTop) continue;
                        // The low side must be open from the standing place up to above the top: a step part way up
                        // (then a jump does it) or a shelf over the edge (no room to hang or pull up) rules it out.
                        bool blocked = false;
                        foreach (float y in lo.Faces)
                            if (y > best + size.Cell * 0.5f && y < topY + size.BodyHeight * 0.5f) { blocked = true; break; }
                        if (blocked) continue;
                        cells.Add(new Cell
                        {
                            X = ix, Z = iz, Low = best, Top = topY, Facing = d, Owner = hi.StandOwner[s],
                            Point = new Vector3(origin.x + (ix + 0.5f + d.x * 0.5f) * size.Cell, topY, origin.z + (iz + 0.5f + d.y * 0.5f) * size.Cell),
                        });
                    }
                }
            }

            // Join neighbouring cells: same owner, same facing, about the same top.
            var ledges = new List<Ledge>();
            var used = new bool[cells.Count];
            var byKey = new Dictionary<(int, int, int, int), List<int>>();
            for (int i = 0; i < cells.Count; i++)
            {
                var k = (cells[i].X, cells[i].Z, cells[i].Facing.x, cells[i].Facing.y);
                if (!byKey.TryGetValue(k, out var list)) byKey[k] = list = new List<int>();
                list.Add(i);
            }
            for (int i = 0; i < cells.Count; i++)
            {
                if (used[i]) continue;
                var ledge = new Ledge { Size = size, Owner = cells[i].Owner, Facing = cells[i].Facing };
                var stack = new Stack<int>(); stack.Push(i); used[i] = true;
                while (stack.Count > 0)
                {
                    Cell c = cells[stack.Pop()];
                    ledge.Cells.Add(c);
                    // Along the edge: across the facing.
                    Vector2Int along = new Vector2Int(c.Facing.y, c.Facing.x);
                    foreach (int step in new[] { 1, -1 })
                    {
                        var k = (c.X + along.x * step, c.Z + along.y * step, c.Facing.x, c.Facing.y);
                        if (!byKey.TryGetValue(k, out var near)) continue;
                        foreach (int j in near)
                        {
                            if (used[j] || cells[j].Owner != c.Owner || Mathf.Abs(cells[j].Top - c.Top) > size.Cell) continue;
                            used[j] = true; stack.Push(j);
                        }
                    }
                }
                ledge.Length = ledge.Cells.Count * size.Cell;
                ledge.Top = ledge.Cells.Average(c => c.Top);
                ledge.Rise = ledge.Cells.Average(c => c.Top - c.Low);
                Vector3 sum = Vector3.zero; foreach (Cell c in ledge.Cells) sum += c.Point;
                ledge.Middle = sum / ledge.Cells.Count;
                ledge.Room = RoomOf(ledge.Middle, rooms) ?? room.Title;
                if (ledge.Room != room.Title) continue;   // counted in the smaller room that holds it
                Flag(ledge, size);
                ledges.Add(ledge);
            }
            return ledges;
        }

        private static void Flag(Ledge l, SizeSpec size)
        {
            string path = l.Owner != null ? PathOf(l.Owner.transform).ToLowerInvariant() : "";
            if (SoftWords.Any(path.Contains)) l.Flags.Add("soft");
            if (BoundaryWords.Any(path.Contains) || (l.Owner != null && LayerMask.LayerToName(l.Owner.gameObject.layer) == "CarGuard")) l.Flags.Add("boundary");
            if (l.Owner != null)
            {
                Rigidbody rb = l.Owner.attachedRigidbody;
                if (rb != null && !rb.isKinematic) l.Flags.Add("moving");
                if (l.Owner.GetComponentInChildren<Renderer>() == null && l.Owner.GetComponentInParent<Renderer>() == null) l.Flags.Add("unseen");
            }
            if (l.Length < size.BodyWidth * 2f) l.Flags.Add("short");
        }

        private static string RoomOf(Vector3 p, List<MapRoom> smallestFirst)
        {
            foreach (MapRoom r in smallestFirst)
            {
                Vector3 c = r.transform.position, s = r.Size;
                if (p.x >= c.x - s.x * 0.5f && p.x <= c.x + s.x * 0.5f && p.z >= c.z - s.z * 0.5f && p.z <= c.z + s.z * 0.5f
                    && p.y >= c.y - 1f && p.y <= c.y + s.y) return r.Title;
            }
            return null;
        }

        private static bool IsPlayer(Collider c, PlayerMotor player) => player != null && c.transform.IsChildOf(player.transform);

        private static string Report(List<Ledge> all, List<SizeSpec> sizes, float body)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Ledge survey (D-0416)");
            sb.AppendLine();
            sb.AppendLine($"Made by Shift Jam > Traversal > Survey Ledges. Body {body:0.00} tall at scale 1.");
            foreach (SizeSpec s in sizes)
                sb.AppendLine($"- **{s.Name}** (scale {s.Scale:0.###}): a ledge = a top {s.JumpTop:0.##} to {s.HandsTop:0.##} above where you stand (a jump reaches {s.JumpTop:0.##}). Grid {s.Cell:0.###}.");
            sb.AppendLine("- Flags: soft, moving, unseen (no renderer), boundary (garden edge, kept out of reach on purpose), short (under two body widths).");
            foreach (var room in all.GroupBy(l => l.Room).OrderBy(g => g.Key))
            {
                sb.AppendLine();
                sb.AppendLine($"## {room.Key}");
                foreach (var bySize in room.GroupBy(l => l.Size.Name))
                {
                    sb.AppendLine();
                    sb.AppendLine($"### {bySize.Key}");
                    sb.AppendLine("| # | object | length | rise | top y | middle (x, z) | faces | flags |");
                    sb.AppendLine("|---|---|---|---|---|---|---|---|");
                    int i = 0;
                    foreach (Ledge l in bySize.OrderBy(l => l.Flags.Count).ThenByDescending(l => l.Length))
                        sb.AppendLine($"| {++i} | {(l.Owner != null ? PathOf(l.Owner.transform) : "?")} | {l.Length:0.0} | {l.Rise:0.0} | {l.Top:0.0} | {l.Middle.x:0}, {l.Middle.z:0} | {Facing(l.Facing)} | {string.Join(", ", l.Flags)} |");
                }
            }
            return sb.ToString();
        }

        private static string Csv(List<Ledge> all)
        {
            var sb = new StringBuilder("room,size,object,length,rise,top,x,y,z,faces,flags\n");
            foreach (Ledge l in all)
                sb.AppendLine($"\"{l.Room}\",{l.Size.Short},\"{(l.Owner != null ? PathOf(l.Owner.transform) : "")}\",{l.Length:0.00},{l.Rise:0.00},{l.Top:0.00},{l.Middle.x:0.00},{l.Middle.y:0.00},{l.Middle.z:0.00},{Facing(l.Facing)},\"{string.Join(" ", l.Flags)}\"");
            return sb.ToString();
        }

        private static string Facing(Vector2Int d) => d.x > 0 ? "east" : d.x < 0 ? "west" : d.y > 0 ? "north" : "south";

        /// <summary>Top-down picture of a room: grey by the highest standing place, ledges drawn over it.</summary>
        private static string Picture(MapRoom room, Column[,] grid, Vector3 origin, float cell, List<Ledge> ledges)
        {
            int nx = grid.GetLength(0), nz = grid.GetLength(1);
            int px = Mathf.Clamp(Mathf.CeilToInt(1024f / Mathf.Max(nx, nz)), 1, 6);
            var tex = new Texture2D(nx * px, nz * px, TextureFormat.RGBA32, false);
            float lo = room.transform.position.y, hi = lo + room.Size.y * 0.8f;
            var pixels = new Color32[tex.width * tex.height];
            for (int ix = 0; ix < nx; ix++)
            for (int iz = 0; iz < nz; iz++)
            {
                Column c = grid[ix, iz];
                float y = c.Stand.Count > 0 ? c.Stand[c.Stand.Count - 1] : lo;
                byte g = (byte)Mathf.Lerp(30f, 230f, Mathf.InverseLerp(lo, hi, y));
                for (int a = 0; a < px; a++) for (int b = 0; b < px; b++)
                    pixels[(iz * px + b) * tex.width + ix * px + a] = new Color32(g, g, g, 255);
            }
            foreach (Ledge l in ledges)
            foreach (Cell c in l.Cells)
            {
                // Ledge cells on a coarser grid (life size) are mapped onto the toy grid by position.
                int ix = Mathf.Clamp(Mathf.FloorToInt((c.Point.x - origin.x) / cell), 0, nx - 1);
                int iz = Mathf.Clamp(Mathf.FloorToInt((c.Point.z - origin.z) / cell), 0, nz - 1);
                int spread = Mathf.Max(1, Mathf.RoundToInt(l.Size.Cell / cell * 0.5f));
                for (int dx = -spread; dx <= spread; dx++) for (int dz = -spread; dz <= spread; dz++)
                {
                    int x = ix + (l.Facing.y != 0 ? dx : 0), z = iz + (l.Facing.x != 0 ? dz : 0);
                    if (x < 0 || z < 0 || x >= nx || z >= nz) continue;
                    Color32 col = l.Flags.Count > 0 ? Color32.Lerp(l.Size.Colour, new Color32(90, 90, 90, 255), 0.6f) : l.Size.Colour;
                    for (int a = 0; a < px; a++) for (int b = 0; b < px; b++)
                        pixels[(z * px + b) * tex.width + x * px + a] = col;
                }
            }
            tex.SetPixels32(pixels); tex.Apply();
            string file = Path.Combine(OutFolder, "room-" + Safe(room.Title) + ".png");
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return $"  {file} ({nx}x{nz} cells of {cell:0.###}, north up)";
        }

        private static string Safe(string s) => new string(s.Select(ch => char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '-').ToArray());

        private static string PathOf(Transform t)
        {
            var parts = new List<string>();
            for (Transform x = t; x != null && parts.Count < 4; x = x.parent) parts.Add(x.name);
            parts.Reverse();
            return string.Join("/", parts);
        }

        private static T LoadFirst<T>() where T : Object
        {
            string guid = AssetDatabase.FindAssets("t:" + typeof(T).Name).FirstOrDefault();
            return guid == null ? null : AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
        }
    }
}
#endif
