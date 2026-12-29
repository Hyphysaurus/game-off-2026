#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0566: how a door hangs in the house (the bedroom's, the playroom's, the garage's). The upstairs' and the garage's
    /// builders hang them with this, HouseDoorLander hangs the ones already there again.</summary>
    public static partial class CourseBuilder
    {
        private const string DoorPack = "Assets/_Imports/ithappy/Playroom/Prefabs/Room_Modules/";
        internal const float DoorReach = 44f;   // how much deeper than the wall the place is where E works on it

        /// <summary>How far each door swings, and how far past that before it settles. The playroom's stands beside the globe's table, the
        /// garage's goes on round until a life-size body gets between its edge and the great hall's first step, and stops short of the Christmas tree (D-0638).</summary>
        internal static (float angle, float over) DoorSwing(string id) => id == "playroom" ? (88f, 2.5f) : id == "garage" ? (110f, 3f) : id == "tool-room" ? (156f, 4f) : id == "study-stairs" ? (88f, 2.5f) : (100f, 6f);

        /// <summary>The playroom's desk fan and its trampoline, on the floor before the door: far enough in for the door to swing past the blades.</summary>
        internal static void FanOffDoor(MiniGameLanding l, UpstairsLayout u)
        {
            foreach (string path in u.fan) { Transform f = Objectives.Resolve(l.Scene, path); if (l.Check(f != null, path + " out of the playroom door's way")) f.position = new Vector3(f.position.x, f.position.y, u.fanZ); }
        }

        /// <summary>
        /// The pack's doorway and door in an opening <paramref name="wide"/> by <paramref name="high"/> through a wall <paramref name="deep"/>
        /// thick. The door's root looks from the room into the hall; the door opens the other way, into the room, so it never swings at
        /// someone in the hall, over the stairs or through a window.
        /// The pack's doorway has a door of its own in it, shut for good: with a hinged one hung over it, one door swung and the other
        /// stayed shut in the frame ("opening a door didn't actually animate its opening"). Here that one is switched off and gives the
        /// hinged one its place, size and hinge, so there is one door. The doorway's front, which its door is level with and has its
        /// hinge pins on, is turned to the side the door opens to. Frame and shut door are solid where they are seen.
        /// </summary>
        internal static void Hang(MiniGameLanding l, HouseDoor door, float wide, float high, float deep)
        {
            Transform on = door.transform; foreach (Transform old in on.Cast<Transform>().Where(t => t.name != "From here").ToList()) Object.DestroyImmediate(old.gameObject);
            GameObject frame = l.Place(DoorPack + "Doorway_01.prefab", on, "Doorway_01"); Transform own = frame != null ? frame.transform.Find("Door_01") : null; if (own == null) { l.Fail(on.name + ": the pack's doorway has no door in it"); return; }
            foreach (Collider c in frame.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c); own.gameObject.SetActive(false);
            UnityEngine.Mesh round = frame.GetComponent<MeshFilter>().sharedMesh; Bounds b = round.bounds; var size = new Vector3((wide + 2f) / b.size.x, (high + 1f) / b.size.y, -(deep + 1.6f) / b.size.z);   // less than nothing: its front to the room
            frame.transform.localRotation = Quaternion.identity; frame.transform.localScale = size; frame.transform.localPosition = new Vector3(-b.center.x * size.x, -b.min.y * size.y, -b.center.z * size.z);

            // the leaf, on a hinge of its own: a child of the stretched frame would be bent out of shape as it turns
            Vector3 pin = on.InverseTransformPoint(own.position); Transform hinge = l.Child("Hinge", on, on.TransformPoint(new Vector3(pin.x, 0f, pin.z)), on.rotation);
            GameObject leaf = l.Place(DoorPack + "Door_01.prefab", hinge, "Door_01"); if (leaf == null) return; foreach (Collider c in leaf.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            leaf.transform.localPosition = Vector3.up * pin.y; leaf.transform.localRotation = Quaternion.identity; leaf.transform.localScale = size;
            Vector3[] v = leaf.GetComponent<MeshFilter>().sharedMesh.vertices; float end = v.Max(p => p.x); Vector3[] flat = v.Where(p => p.x > end * 0.02f && (p.x < end * 0.65f || Mathf.Abs(p.y) > end * 0.1f)).ToArray();   // the board without its pins and its knob (half way up)
            float z0 = flat.Min(p => p.z) * size.z, z1 = flat.Max(p => p.z) * size.z, y0 = flat.Min(p => p.y) * size.y + pin.y, y1 = flat.Max(p => p.y) * size.y + pin.y, x0 = v.Min(p => p.x) * size.x, x1 = end * size.x;
            BoxCollider Box(string name, Transform to, Vector3 lo, Vector3 hi) { var c = new GameObject(name).AddComponent<BoxCollider>(); c.transform.SetParent(to, false); Vector3 a = Vector3.Min(lo, hi), z = Vector3.Max(lo, hi); c.center = (a + z) * 0.5f; c.size = z - a; return c; }
            BoxCollider board = Box("Board", hinge, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1)); board.enabled = false;
            BoxCollider shut = Box("Shut", on, new Vector3(-wide * 0.5f, 0f, pin.z + z0), new Vector3(wide * 0.5f, high, pin.z + z1));

            // the frame: its posts and its head
            Vector3[] f = round.vertices; int[] tri = round.triangles; float post = f.Min(p => Mathf.Abs(p.x - b.center.x)) * size.x, head = b.max.y, half = (deep + 1.6f) * 0.5f;
            for (int i = 0; i < tri.Length; i += 3) for (int k = 0; k < 3; k++) { Vector3 p = f[tri[i + k]], q = f[tri[i + (k + 1) % 3]]; if ((p.x - b.center.x) * (q.x - b.center.x) < 0f) head = Mathf.Min(head, Mathf.Lerp(p.y, q.y, (b.center.x - p.x) / (q.x - p.x))); }
            foreach (float s in new[] { -1f, 1f }) Box("Post", on, new Vector3(s * post, 0f, -half), new Vector3(s * (wide * 0.5f + 1f), high + 1f, half));
            Box("Head", on, new Vector3(-wide * 0.5f - 1f, head * size.y, -half), new Vector3(wide * 0.5f + 1f, high + 1f, half));

            (float angle, float over) = DoorSwing(new SerializedObject(door).FindProperty("id").stringValue);
            l.Set(door, ("leaf", hinge), ("shut", shut), ("board", board), ("openAngle", angle), ("seconds", 0.9f), ("overswing", over));
        }

        private static readonly List<(Transform hinge, Quaternion home, Collider board)> StoodOpen = new List<(Transform, Quaternion, Collider)>();

        /// <summary>For walks in the editor: the house's doors as the game leaves them once they are open (the way free, the leaf solid
        /// where it stands), or shut again.</summary>
        public static void HouseDoorsOpen(bool open)
        {
            foreach ((Transform hinge, Quaternion home, Collider board) in StoodOpen) { if (hinge != null) hinge.localRotation = home; if (board != null) board.enabled = false; }
            StoodOpen.Clear(); if (!open) { Physics.SyncTransforms(); return; }
            foreach (HouseDoor d in Object.FindObjectsByType<HouseDoor>(FindObjectsSortMode.None))
            {
                var so = new SerializedObject(d); var hinge = so.FindProperty("leaf").objectReferenceValue as Transform; var board = so.FindProperty("board").objectReferenceValue as Collider; if (hinge == null) continue;
                StoodOpen.Add((hinge, hinge.localRotation, board)); hinge.localRotation *= Quaternion.Euler(0f, so.FindProperty("openAngle").floatValue, 0f); if (board != null) board.enabled = true;
            }
            Physics.SyncTransforms();
        }
    }
}
#endif
