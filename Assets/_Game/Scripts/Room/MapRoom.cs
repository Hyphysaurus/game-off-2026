using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A room of the house, for the dollhouse map (D-0394): a box standing on this object (its floor's middle), a name, and
    /// the floor of the house it is on. The map draws the house's own furniture and walls that lie inside the box, cut off
    /// at Cut Height so the room is seen from above; until the save slot has been in the room the map shows a closed
    /// cardboard box in its place.
    /// THE HOUSE CAN GROW: nothing lists the rooms. Each one in the open scene registers itself. A new room: an empty
    /// object at its floor's middle, this component, an Id (never change it afterwards: saves hold it), a Title, a Size,
    /// and the Floor Name of the storey it is on (rooms sharing the word show together; a new word is a new storey).
    /// The object must not be turned (the box is square to the world). A room inside another (a closet, a sill) wins
    /// where both hold a thing: the smaller box does.
    /// </summary>
    public sealed class MapRoom : MonoBehaviour
    {
        private const string SeenPrefix = "maproom:";

        [SerializeField, Tooltip("Its name in the save. Unique in the house; never change it once people have saves. The same word as the old atlas's sheet (bedroom, living-room) keeps what a slot had already visited.")] private string id = "";
        [SerializeField, Tooltip("The name the map shows.")] private string title = "";
        [SerializeField, Tooltip("The storey it is on. Rooms sharing this word show together on the map.")] private string floorName = "Upstairs";
        [SerializeField, Tooltip("The room's box: across (x), floor to ceiling (y), deep (z). It stands on this object.")] private Vector3 size = new Vector3(100f, 130f, 100f);
        [SerializeField, Min(1f), Tooltip("The map draws nothing of this room above this height over its floor: walls and tall furniture are cut here. Lower for a room with a low ceiling.")] private float cutHeight = 55f;
        [SerializeField, Min(0f), Tooltip("Things smaller than this (their longest side) are left off the map.")] private float smallestPiece = 6f;
        [SerializeField, Min(0f), Tooltip("How far past the box a thing's middle may be and still belong to the room: its walls stand on the box's edge.")] private float wallMargin = 4f;
        [SerializeField, Tooltip("On: the map lays a flat slab under the room (a garden on terrain has no floor of its own to draw).")] private bool groundSlab;
        [SerializeField] private Color groundColour = new Color(0.42f, 0.62f, 0.32f);

        private static readonly List<MapRoom> all = new List<MapRoom>();
        /// <summary>Every room switched on in the loaded scenes, in no order.</summary>
        public static IReadOnlyList<MapRoom> All => all;

        public string Id => id;
        public string Title => string.IsNullOrEmpty(title) ? name : title;
        public string FloorName => floorName;
        public float CutHeight => cutHeight;
        public float SmallestPiece => smallestPiece;
        public float WallMargin => wallMargin;
        public bool GroundSlab => groundSlab;
        public Color GroundColour => groundColour;
        public Vector3 Size => size;
        public float FloorY => transform.position.y;
        public float Volume => size.x * size.y * size.z;
        /// <summary>The room's box in the world.</summary>
        public Bounds Box => new Bounds(transform.position + Vector3.up * (size.y * 0.5f), size);

        public bool Contains(Vector3 point, float margin = 0f)
        {
            Vector3 d = point - transform.position;
            return Mathf.Abs(d.x) <= size.x * 0.5f + margin && Mathf.Abs(d.z) <= size.z * 0.5f + margin &&
                d.y >= -margin - 1f && d.y <= size.y + margin;
        }

        /// <summary>True once this save slot has been in the room (or the old atlas says so, for a slot from before the map).</summary>
        public bool Visited => id.Length > 0 && Application.isPlaying &&
            (SaveGame.Seen(SaveGame.Slot, SeenPrefix + id) || HouseAtlasDiscovery.HasVisited(id));

        /// <summary>This save slot has been in the room with this name, whatever scene is open.</summary>
        public static bool Been(string room) => !string.IsNullOrEmpty(room) && Application.isPlaying && (SaveGame.Seen(SaveGame.Slot, SeenPrefix + room) || HouseAtlasDiscovery.HasVisited(room));

        public void MarkVisited()
        {
            if (id.Length > 0) SaveGame.MarkSeen(SaveGame.Slot, SeenPrefix + id);
        }

        /// <summary>The room holding <paramref name="point"/>: the smallest when several do. Null outside every room.</summary>
        public static MapRoom At(Vector3 point, IReadOnlyList<MapRoom> among = null, bool wallsToo = false)
        {
            among ??= all;
            MapRoom best = null;
            for (int i = 0; i < among.Count; i++)
            {
                MapRoom room = among[i];
                if (room != null && room.Contains(point, wallsToo ? room.wallMargin : 0f) && (best == null || room.Volume < best.Volume)) best = room;
            }
            return best;
        }

        private void OnEnable()
        {
            foreach (MapRoom other in all)
                if (other.id == id) Debug.LogWarning($"[Map] two map rooms share the Id '{id}': {other.name} and {name}. Give each its own.", this);
            all.Add(this);
        }

        private void OnDisable() => all.Remove(this);

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.3f);
            Bounds b = Box;
            Gizmos.DrawWireCube(b.center, b.size);
            Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.35f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * cutHeight, new Vector3(size.x, 0f, size.z));
        }
    }
}
