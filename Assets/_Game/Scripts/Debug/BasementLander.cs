#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the basement (D-0567): the living room's floor and the ground opened, the rec room under it, its zone, core and checkpoint, and the
    /// big games that filled the playroom and the living room. Then run Land Map Rooms. Re-run safe.</summary>
    public static class BasementLander
    {
        private const float Below = -420f;   // under this a player is put back; it was -200, higher than the basement's floor
        // the basement's games have their homes in Data/GameHomes (D-0568)
        private static readonly (string game, string room, float x, float z)[] Games = new (string, string, float, float)[0];

        [MenuItem("Shift Jam/House/Land Basement (D-0567)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Basement"); if (!l.Open(CourseBuilder.BasementRoot)) return; CourseBuilder.BuildBasement(l); if (!l.Ok) { l.Finish(); return; }
            foreach (Respawn r in l.All.Where(t => t != null).Select(t => t.GetComponent<Respawn>()).Where(r => r != null)) { var so = new SerializedObject(r); float was = so.FindProperty("killHeight").floatValue; if (was > Below) { l.Set(r, ("killHeight", Below)); l.Say($"{r.name} is put back under {Below:F0} now (it was {was:F0})"); } }
            Rect b = CourseBuilder.Basement, w = CourseBuilder.BasementWell; const float Y = CourseBuilder.BasementY, G = CourseBuilder.GroundY;
            WestWingLander.Zone(l, "basement", "Basement", 13, new Vector3(b.xMin, Y - 1f, b.yMin), new Vector3(b.xMax, CourseBuilder.BasementTop + 2f, b.yMax)); WestWingLander.Core(l, "Core_Basement", new Vector3(452f, Y, -66f), "by the foot of the basement stairs", 16f);
            Physics.SyncTransforms(); WestWingLander.Places(l, Games); MiniGamePlaces places = MiniGamePlaces.Load(); foreach (var g in Games) BedroomCalmLander.Move(l, places, g.game);

            l.Check(!Physics.Raycast(new Vector3(w.xMin + 5f, G + 30f, w.center.y), Vector3.down, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore) || hit.collider.transform.IsChildOf(l.Root), $"nothing of the ground or the old floor over the first step ({(hit.collider != null ? hit.collider.name : "nothing")})");
            var walk = new HouseWalker(l); walk.Doors(false);
            try
            {
                float lane = w.center.y - 1f; Vector2 V(float x, float z) => new Vector2(x, z);
                walk.Life("down to the basement", new Vector3(255f, G, lane), V(w.xMin + 4f, lane), V(CourseBuilder.BaseFoot + 16f, lane), V(436f, -34f), V(424f, -50f), V(352f, -56f), V(300f, -100f)); walk.Life("and up again", new Vector3(352f, Y, -56f), V(424f, -50f), V(436f, -34f), V(CourseBuilder.BaseFoot + 16f, lane), V(w.xMin + 4f, lane), V(255f, lane));
                walk.Life("round the basement", new Vector3(300f, Y, -100f), V(340f, -96f), V(340f, -280f)); int fell = 0; for (float x = w.xMin + 6f; x < w.xMax - 4f; x += 6f) foreach (bool jump in new[] { false, true }) if (walk.Falls(new Vector3(x, G, w.yMin - 4f), Vector3.forward, jump)) fell++; for (float z = w.yMin + 4f; z < w.yMax - 2f; z += 5f) foreach (bool jump in new[] { false, true }) if (walk.Falls(new Vector3(w.xMax + 4f, G, z), Vector3.left, jump)) fell++; l.Check(fell == 0, $"no toy falls through the railing ({fell})");
            }
            finally { walk.Doors(true); }
            l.Picture("base-down", new Vector3(262f, -92f, -40f), new Vector3(350f, -175f, -8f), 62f); l.Picture("base-room", new Vector3(448f, -186f, -20f), new Vector3(200f, -262f, -200f), 82f); l.Picture("base-arcade", new Vector3(250f, -196f, -130f), new Vector3(420f, -250f, -210f), 72f); l.Picture("base-west", new Vector3(318f, -190f, -284f), new Vector3(120f, -258f, -60f), 78f); l.Picture("base-toy", new Vector3(300f, -270f, -120f), new Vector3(160f, -262f, -80f), 66f);
            l.Finish();
        }
    }
}
#endif
