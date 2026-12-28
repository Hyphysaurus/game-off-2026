#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The house read from its own tiles (D-0279): every room's Floor and Ceiling renderers, measured where they stand
    /// now. The house shell (skirts, roofs), the nets under the overhangs (D-0282) and the porch read the house through
    /// this one reader, so they agree on what a room is, which rooms are upstairs and which floors stand over nothing.
    /// Children of the house root named in HouseShellSettings > Not Rooms are not rooms, and neither are the makers' own
    /// roots, whose names all start "House " (House Shell, House Nets, House Openings...).
    /// </summary>
    public sealed class HouseTiles
    {
        public struct Tile { public string room; public Rect rect; public float bottom, top; }
        public struct RoomCount { public string name; public int floors, ceilings; public bool roofed; }

        /// <summary>Ground floor tiles are cut out of an overhang as they are (grown, two neighbours' cuts overlapped and
        /// left a thin strip between them that the sliver rule then dropped: a 2-wide gap in the bedroom's net).</summary>
        private const float Seam = 0f;
        /// <summary>Overhang pieces thinner than this are dropped: what is left in a seam between two ground floor tiles
        /// (it lies over the ground floor anyway).</summary>
        private const float Sliver = 4f;

        /// <summary>The upper rooms' floor tiles (every room but the ground floor).</summary>
        public readonly List<Tile> upper = new List<Tile>();
        /// <summary>The ground floor room's floor tiles (x, z).</summary>
        public readonly List<Rect> groundFloors = new List<Rect>();
        /// <summary>Every room's ceiling tiles.</summary>
        public readonly List<Tile> ceilings = new List<Tile>();
        /// <summary>Each room read, in the house root's order, with its tile counts.</summary>
        public readonly List<RoomCount> rooms = new List<RoomCount>();
        /// <summary>The ground floor's roof: the top of its ceiling tiles (float.MinValue when it has none).</summary>
        public float groundTop = float.MinValue;

        /// <summary>True when <paramref name="child"/> of the house root is a room.</summary>
        public static bool IsRoom(Transform child, HouseShellSettings s) =>
            System.Array.IndexOf(s.notRooms, child.name) < 0 && !child.name.StartsWith("House ");

        public static HouseTiles Read(Transform house, HouseShellSettings s)
        {
            var t = new HouseTiles();
            foreach (Transform room in house)
            {
                if (!IsRoom(room, s)) continue;
                bool isGround = room.name == s.groundFloor;
                int floors = 0, ceilings = 0;
                foreach (Renderer rd in room.GetComponentsInChildren<Renderer>(false))
                {
                    if (rd is ParticleSystemRenderer) continue;
                    Bounds bb = rd.bounds;
                    var rect = Rect.MinMaxRect(bb.min.x, bb.min.z, bb.max.x, bb.max.z);
                    if (rd.name.StartsWith("Floor"))
                    {
                        floors++;
                        if (isGround) t.groundFloors.Add(rect);
                        else t.upper.Add(new Tile { room = room.name, rect = rect, bottom = bb.min.y, top = bb.max.y });
                    }
                    else if (rd.name.StartsWith("Ceiling"))
                    {
                        ceilings++;
                        if (isGround) t.groundTop = Mathf.Max(t.groundTop, bb.max.y);
                        t.ceilings.Add(new Tile { room = room.name, rect = rect, bottom = bb.min.y, top = bb.max.y });
                    }
                }
                // D-0635: a floor tile that is switched off has given way to a cut one under another root (the basement's way down):
                // there is still a floor there. Without this the shell took the stairs for the open air and bricked them off from the living room.
                if (isGround) foreach (MeshFilter f in room.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (f.gameObject.activeInHierarchy || !f.name.StartsWith("Floor") || f.sharedMesh == null) continue;
                    Bounds m = f.sharedMesh.bounds; Vector3 a = f.transform.TransformPoint(m.min), b = f.transform.TransformPoint(m.max); floors++;
                    t.groundFloors.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z)));
                }
                t.rooms.Add(new RoomCount { name = room.name, floors = floors, ceilings = ceilings, roofed = System.Array.IndexOf(s.noRoof, room.name) < 0 });
            }
            return t;
        }

        /// <summary>True when the room gets a roof (HouseShellSettings > No Roof does not name it).</summary>
        public bool Roofed(string room)
        {
            foreach (RoomCount c in rooms) if (c.name == room) return c.roofed;
            return false;
        }

        /// <summary>The ground floor's floor is under this point (x, z).</summary>
        public bool OverGround(Vector2 p)
        {
            foreach (Rect r in groundFloors) if (r.Contains(p)) return true;
            return false;
        }

        /// <summary>An upper floor tile at about this height (its underside within 8) holds this point.</summary>
        public bool UpperFloorAt(Vector2 p, float bottom)
        {
            foreach (Tile u in upper) if (Mathf.Abs(u.bottom - bottom) < 8f && u.rect.Contains(p)) return true;
            return false;
        }

        /// <summary>Where <paramref name="room"/>'s floor stands over nothing: the box round its floor tiles, less the
        /// ground floor's tiles. The box, not the tiles one by one, so a gap left between two floor pieces on purpose (the
        /// hallway's hop) is inside it. <paramref name="bottom"/>: the lowest underside of the room's floor tiles. Empty for
        /// the ground floor or a room with no floor tiles.</summary>
        public List<Rect> Overhang(string room, out float bottom)
        {
            var parts = new List<Rect>();
            bottom = 0f;
            bool any = false;
            Rect box = default;
            foreach (Tile u in upper)
            {
                if (u.room != room) continue;
                box = any ? Rect.MinMaxRect(Mathf.Min(box.xMin, u.rect.xMin), Mathf.Min(box.yMin, u.rect.yMin), Mathf.Max(box.xMax, u.rect.xMax), Mathf.Max(box.yMax, u.rect.yMax)) : u.rect;
                bottom = any ? Mathf.Min(bottom, u.bottom) : u.bottom;
                any = true;
            }
            if (!any) return parts;
            parts.Add(box);
            foreach (Rect g in groundFloors)
            {
                Rect cut = Rect.MinMaxRect(g.xMin - Seam, g.yMin - Seam, g.xMax + Seam, g.yMax + Seam);
                var next = new List<Rect>();
                foreach (Rect p in parts) next.AddRange(Subtract(p, cut));
                parts = next;
            }
            parts.RemoveAll(p => p.width < Sliver || p.height < Sliver);
            return parts;
        }

        /// <summary>The rooms over the ground, in the house root's order.</summary>
        public IEnumerable<string> UpperRooms()
        {
            var seen = new HashSet<string>();
            foreach (Tile u in upper) if (seen.Add(u.room)) yield return u.room;
        }

        /// <summary><paramref name="a"/> less <paramref name="b"/>, as up to four boxes (x, z).</summary>
        public static IEnumerable<Rect> Subtract(Rect a, Rect b)
        {
            if (!a.Overlaps(b)) { yield return a; yield break; }
            if (b.yMin > a.yMin) yield return Rect.MinMaxRect(a.xMin, a.yMin, a.xMax, b.yMin);
            if (b.yMax < a.yMax) yield return Rect.MinMaxRect(a.xMin, b.yMax, a.xMax, a.yMax);
            float y0 = Mathf.Max(a.yMin, b.yMin), y1 = Mathf.Min(a.yMax, b.yMax);
            if (b.xMin > a.xMin) yield return Rect.MinMaxRect(a.xMin, y0, b.xMin, y1);
            if (b.xMax < a.xMax) yield return Rect.MinMaxRect(b.xMax, y0, a.xMax, y1);
        }
    }
}
#endif
