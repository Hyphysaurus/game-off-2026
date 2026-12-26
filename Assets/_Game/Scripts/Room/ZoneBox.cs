using System.Collections.Generic;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A zone's box in the house with no card (D-0224): the bedroom and the window sill, placed by the chart maker
    /// (Shift Jam > Objectives > Land Sticker Chart). The rooms with an arrival card (ArrivalCard, D-0221) are zone boxes
    /// too, under their card's id. Every box is kept in one list while it is switched on; Objectives asks it which
    /// zone holds the player (the smallest box that does: the window's box sits inside the playroom's). Nothing touches
    /// the box itself in play, so a box costs nothing per frame. On the Ignore Raycast layer, so aim and sight never
    /// stop on it. The box must not be turned (the maker places them square to the world); a turned one is read by the
    /// square box round it.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ZoneBox : MonoBehaviour
    {
        [SerializeField, Tooltip("Which zone: its id on ObjectiveSet > Zones.")] private string id = "";

        /// <summary>One box in the list: who keeps it, its zone's id, its box in the world, and its zone's row (-2 until asked).</summary>
        private struct Box
        {
            public Component owner;
            public string id;
            public Bounds bounds;
            public int zone;
        }

        private static readonly List<Box> Boxes = new List<Box>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Boxes.Clear();

        public string Id => id ?? "";

        /// <summary>The maker's.</summary>
        public void Setup(string zoneId) => id = zoneId ?? "";

        private void Reset() => GetComponent<BoxCollider>().isTrigger = true;
        private void Awake() => GetComponent<BoxCollider>().isTrigger = true;
        private void OnEnable() => Track(this, id, GetComponent<BoxCollider>());
        private void OnDisable() => Untrack(this);

        /// <summary>Puts <paramref name="owner"/>'s box in the list under the zone <paramref name="zoneId"/> (its box read
        /// once, now). An ArrivalCard calls it too. Empty ids and missing boxes are left out.</summary>
        public static void Track(Component owner, string zoneId, BoxCollider box)
        {
            if (owner == null || box == null || string.IsNullOrEmpty(zoneId)) return;
            Untrack(owner);
            Transform t = box.transform;
            Vector3 half = Vector3.Scale(box.size * 0.5f, t.lossyScale);
            half = new Vector3(Mathf.Abs(half.x), Mathf.Abs(half.y), Mathf.Abs(half.z));
            // The square box round a turned one (each world axis takes its share of the three turned half-sizes).
            Matrix4x4 turn = Matrix4x4.Rotate(t.rotation);
            var extents = new Vector3(
                Mathf.Abs(turn.m00) * half.x + Mathf.Abs(turn.m01) * half.y + Mathf.Abs(turn.m02) * half.z,
                Mathf.Abs(turn.m10) * half.x + Mathf.Abs(turn.m11) * half.y + Mathf.Abs(turn.m12) * half.z,
                Mathf.Abs(turn.m20) * half.x + Mathf.Abs(turn.m21) * half.y + Mathf.Abs(turn.m22) * half.z);
            Boxes.Add(new Box { owner = owner, id = zoneId, bounds = new Bounds(t.TransformPoint(box.center), extents * 2f), zone = -2 });
        }

        /// <summary>The boxes of the rooms indoors in the scene <paramref name="sceneHandle"/>, each with its zone's id (D-0570: which lamp
        /// shines on what). A zone out of doors is left out.</summary>
        public static void Rooms(int sceneHandle, List<(string id, Bounds box)> into)
        {
            into.Clear();
            ChartZone[] zones = Objectives.Set != null ? Objectives.Set.zones : null;
            foreach (Box b in Boxes)
            {
                if (b.owner == null || b.owner.gameObject.scene.handle != sceneHandle) continue;
                int row = zones != null ? RowOf(b.id, zones) : -1;
                if (row >= 0 && zones[row].outdoors) continue;
                into.Add((b.id, b.bounds));
            }
        }

        /// <summary>Takes <paramref name="owner"/>'s box out of the list.</summary>
        public static void Untrack(Component owner)
        {
            for (int i = Boxes.Count - 1; i >= 0; i--) if (Boxes[i].owner == owner || Boxes[i].owner == null) Boxes.RemoveAt(i);
        }

        /// <summary>The zone row (an index into <paramref name="zones"/>) of the SMALLEST box in the scene
        /// <paramref name="sceneHandle"/> that holds <paramref name="point"/>, or -1. Each box's row is found once.
        /// Nothing is allocated.</summary>
        public static int ZoneAt(Vector3 point, int sceneHandle, ChartZone[] zones)
        {
            int best = -1;
            float bestSize = float.MaxValue;
            for (int i = 0; i < Boxes.Count; i++)
            {
                Box b = Boxes[i];
                if (b.owner == null || b.owner.gameObject.scene.handle != sceneHandle || !b.bounds.Contains(point)) continue;
                if (b.zone == -2) { b.zone = RowOf(b.id, zones); Boxes[i] = b; }
                if (b.zone < 0) continue;
                if (zones[b.zone].outdoors && (!OpenSky(point) || UnderARoom(point, sceneHandle, zones))) continue;   // D-0323, D-0334: indoors, whatever its box says
                Vector3 s = b.bounds.size;
                float size = s.x * s.y * s.z;
                if (size < bestSize) { bestSize = size; best = b.zone; }
            }
            return best;
        }

        /// <summary>A player's zone point (D-0297): the middle of its body, half its height over its feet (the toy is 1.8
        /// tall at scale 1), not its feet. A foot a hair under a room's floor (a grow, a landing, a box whose floor is the
        /// room's floor) fell out of the room's box and into the garden's, which wraps the whole plot under y 0.</summary>
        public static Vector3 PointOf(Transform player)
        {
            if (player == null) return Vector3.zero;
            Shifter s = player.GetComponentInParent<Shifter>();
            float scale = s != null ? Mathf.Max(1e-3f, s.Scale) : 1f;
            return player.position + Vector3.up * (BodyHeight * 0.5f * scale);
        }

        /// <summary>D-0334: <paramref name="point"/> is over or under one of the house's rooms: inside the floor plan (across,
        /// ignoring height) of a box whose zone is not out of doors. The house's shell and its covers have no colliders
        /// (D-0279), so the sky test alone saw sky over the Stairway Run's last climb (beside the hallway, under a cover) and
        /// the garden's star fired there; that climb is inside the living room's floor plan.</summary>
        public static bool UnderARoom(Vector3 point, int sceneHandle, ChartZone[] zones)
        {
            for (int i = 0; i < Boxes.Count; i++)
            {
                Box b = Boxes[i];
                if (b.owner == null || b.owner.gameObject.scene.handle != sceneHandle) continue;
                if (b.zone == -2) { b.zone = RowOf(b.id, zones); Boxes[i] = b; }
                if (b.zone < 0 || zones[b.zone].outdoors) continue;
                Bounds r = b.bounds;
                if (point.x >= r.min.x && point.x <= r.max.x && point.z >= r.min.z && point.z <= r.max.z) return true;
            }
            return false;
        }

        /// <summary>D-0323: nothing solid over <paramref name="point"/> (no floor, ceiling or roof above it): out of doors.</summary>
        public static bool OpenSky(Vector3 point) =>
            !Physics.Raycast(point, Vector3.up, 3000f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        /// <summary>The toy's height at scale 1 (its walking capsule), in our units.</summary>
        public const float BodyHeight = 1.8f;

        /// <summary>True when some box of the zone row <paramref name="row"/> in the scene, grown by
        /// <paramref name="margin"/> on every side, holds <paramref name="point"/> (D-0297: the zone a player is in is kept
        /// while it is that near, so a dip at a room's edge never hands it to a bigger box around it).</summary>
        public static bool Near(int row, Vector3 point, float margin, int sceneHandle, ChartZone[] zones)
        {
            if (row < 0) return false;
            for (int i = 0; i < Boxes.Count; i++)
            {
                Box b = Boxes[i];
                if (b.owner == null || b.owner.gameObject.scene.handle != sceneHandle) continue;
                if (b.zone == -2) { b.zone = RowOf(b.id, zones); Boxes[i] = b; }
                if (b.zone != row) continue;
                Bounds grown = b.bounds;
                grown.Expand(margin * 2f);
                if (grown.Contains(point)) return true;
            }
            return false;
        }

        /// <summary>The zone row of the box in the scene <paramref name="sceneHandle"/> nearest to <paramref name="point"/>
        /// (a save point between two boxes), or -1 when the scene has none. Nothing is allocated.</summary>
        public static int Nearest(Vector3 point, int sceneHandle, ChartZone[] zones)
        {
            int best = -1;
            float bestGap = float.MaxValue;
            for (int i = 0; i < Boxes.Count; i++)
            {
                Box b = Boxes[i];
                if (b.owner == null || b.owner.gameObject.scene.handle != sceneHandle) continue;
                if (b.zone == -2) { b.zone = RowOf(b.id, zones); Boxes[i] = b; }
                if (b.zone < 0) continue;
                float gap = b.bounds.SqrDistance(point);
                if (gap < bestGap) { bestGap = gap; best = b.zone; }
            }
            return best;
        }

        private static int RowOf(string zoneId, ChartZone[] zones)
        {
            if (zones == null) return -1;
            for (int z = 0; z < zones.Length; z++)
                if (zones[z] != null && !zones[z].wholeScene && zones[z].id == zoneId) return z;
            return -1;
        }

        /// <summary>The zone rows are read again (a new asset in the editor): each box finds its row afresh.</summary>
        public static void Forget()
        {
            for (int i = 0; i < Boxes.Count; i++) { Box b = Boxes[i]; b.zone = -2; Boxes[i] = b; }
        }

        private void OnDrawGizmosSelected()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.color = new Color(1f, 0.82f, 0.4f, 0.9f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}
