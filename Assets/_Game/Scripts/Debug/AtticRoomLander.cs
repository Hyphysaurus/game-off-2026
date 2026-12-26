#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0599, his note from the attic ("walking as an adult is still quite cramped"): the toy's moon landing (rocket, plate, moon lamp on its box, stones, the
    /// eye that floats over it) stood in the middle of the floor and the exercise bike beside it, so a life-size body had to squeeze round both. The moon landing is under
    /// the south window now, the bike with its cobweb along the wall behind the train's first station. In the scene and in ThingHomes alike. Re-run safe.</summary>
    public static class AtticRoomLander
    {
        private static readonly Vector3 Moon = new Vector3(54f, 0f, -36f), Bike = new Vector3(200f, 0f, -316.5f), Web = new Vector3(4f, 0f, -3f); private const float BikeTurn = 12f;
        private static bool OnTheMoon(Vector3 p) => p.x > 34f && p.x < 96f && p.z > -292f && p.z < -248f && p.y > 110f && p.y < 175f;

        [MenuItem("Shift Jam/House/Room In The Middle Of The Attic (D-0599)")]
        public static void Land()
        {
            var l = new MiniGameLanding("AtticRoom"); if (!l.Open("Attic Room (made and gone)")) return;
            ThingHomes homes = ThingHomes.Load(); GameObject things = l.Scene.GetRootGameObjects().FirstOrDefault(g => g.name == ThingHomesLander.RootName); Transform attic = things != null ? things.transform.Find("Attic") : null;
            Transform bike = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Exercise bike"), disc = Objectives.Resolve(l.Scene, "Arcade (D-0424)/Disc: Moon Drop");
            if (!l.Check(homes != null && attic != null && bike != null && disc != null, "the attic's things, the bike and the disc")) { l.Finish(); return; }

            Vector3 stood = bike.position, now = new Vector3(Bike.x, stood.y, Bike.z), way = now - stood; bool Under(string name, Vector3 p) => name == "Cobweb" && Mathf.Abs(p.x - stood.x) < 7f && Mathf.Abs(p.z - stood.z) < 7f && Mathf.Abs(p.y - stood.y) < 9f; Vector3 There(Vector3 p) => new Vector3(now.x + Web.x, p.y, now.z + Web.z); int moved = 0, written = 0;
            foreach (Transform t in attic.Cast<Transform>().ToList()) { if (OnTheMoon(t.position)) { t.position += Moon; moved++; } else if (Under(t.name, t.position)) { t.position = There(t.position); moved++; } else continue; EditorUtility.SetDirty(t); }
            if (OnTheMoon(disc.position)) { disc.position += Moon; EditorUtility.SetDirty(disc); moved++; }
            for (int i = 0; i < homes.pieces.Length; i++) { ThingHomes.Piece p = homes.pieces[i]; if (p.room != "Attic") continue; if (OnTheMoon(p.position)) p.position += Moon; else if (Under(p.name, p.position)) p.position = There(p.position); else continue; homes.pieces[i] = p; written++; }
            for (int i = 0; i < homes.things.Length; i++) { ThingHomes.Thing t = homes.things[i]; if (t.room != "Attic" || !OnTheMoon(t.position)) continue; t.position += Moon; t.what = "where the rocket should land, by the moon lamp under the window"; homes.things[i] = t; written++; }
            bike.SetPositionAndRotation(now, Quaternion.Euler(0f, BikeTurn, 0f)); EditorUtility.SetDirty(bike); if (way.sqrMagnitude > 1f) l.Say($"the bike went {way:F0}"); EditorUtility.SetDirty(homes); Physics.SyncTransforms();
            l.Say($"{moved} things moved, {written} written down, the bike at {bike.position:F0}"); if (moved != written) l.Say("LOOK: the scene and the homes do not agree");

            var w = new HouseWalker(l); w.Doors(false); const float A = CourseBuilder.AtticY; Vector2 V(float x, float z) => new Vector2(x, z);
            w.Life("from the attic's stairs to its west end", new Vector3(CourseBuilder.HighTop + 14f, A, -250f), V(20f, -262f), V(-70f, -262f));
            w.Life("straight through the middle to the train", new Vector3(-70f, A, -262f), V(20f, -266f), V(112f, -262f));
            w.Life("to the desk with the paper dolls", new Vector3(20f, A, -262f), V(60f, -290f));
            w.Life("past the moon landing to the window beside it", new Vector3(100f, A, -262f), V(112f, -240f), V(190f, -240f));
            w.Life("round the train to the bike", new Vector3(190f, A, -240f), V(222f, -262f), V(226f, -300f)); w.Doors(true);
            l.Picture("attic-room-west", new Vector3(-100f, A + 62f, -230f), new Vector3(120f, A, -290f), 75f); l.Picture("attic-room-east", new Vector3(200f, A + 62f, -226f), new Vector3(60f, A, -300f), 75f);
            Object.DestroyImmediate(l.Root.gameObject); l.Finish();
        }
    }
}
#endif
