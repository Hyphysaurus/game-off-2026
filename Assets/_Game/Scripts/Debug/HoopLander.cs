#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the hoop's game (D-0423). Re-run safe: replaces its own root; the hoop and the ball stay his. D-0567, his "basketball
    /// should be outside": the playroom's hoop hangs on the garage's wall by its big door now, over a strip of the drive's concrete with
    /// lines painted on it (root "Driveway Court"), and its star is the garden's.</summary>
    public static class HoopLander
    {
        private const string Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";

        [MenuItem("Shift Jam/Mini Games/Land Hoop (D-0423)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Hoop");
            if (!l.Open("Hoop Game (D-0423)")) return;
            Transform court = Court(l, out Transform hoop, out Transform ball); if (court == null) { l.Finish(); return; } const float Floor = Lawn;
            var s = l.Settings<HoopSettings>(HoopSettings.ResourceName);
            l.Cue(s, "shoot", Sfx + "Toys/SoftToy_Rustle_v1.wav");
            l.Cue(s, "score", Sfx + "UI/UI_Confirm_v1.wav");
            l.Cue(s, "rim", Sfx + "Toys/Ball_Bounce_v2.wav");
            l.Cue(s, "floor", Sfx + "Toys/Ball_Bounce_v1.wav");
            l.Cue(s, "done", Sfx + "UI/UI_Notification_v2.wav");
            l.Star(s.star, "Hoop shots", "Garden");

            // the ring's middle, measured on the hoop's own mesh: rays down find the ring's near and far edge
            var solid = hoop.GetComponent<Collider>();
            Bounds hb = solid.bounds;
            Vector3 wall = -hoop.forward; wall.y = 0f;   // the hoop's model faces the room
            if (Vector3.Dot(hb.center - hoop.position, wall) > 0f) wall = -wall;
            wall.Normalize();
            float ringFar = 0f, ringNear = 0f; bool hole = false;
            Vector3 front = hoop.position; front.y = hb.max.y + 5f;
            float depth = Mathf.Abs(Vector3.Dot(hb.size, wall));
            for (float d = depth; d > 3f; d -= 0.1f)
            {
                bool hit = solid.Raycast(new Ray(front - wall * d, Vector3.down), out RaycastHit h, 60f) && h.point.y > Floor + 35f;
                if (!hole && !hit && ringNear > 0f) { ringNear = d; hole = true; }
                else if (!hole && hit) ringNear = d;
                else if (hole && hit) { ringFar = d; break; }
            }
            float middle = (ringNear + ringFar) * 0.5f, radius = (ringNear - ringFar) * 0.5f;
            l.Check(hole && radius > 5f && radius < 10f, $"the ring: its middle {middle:F1} from the wall, {radius:F1} in radius");
            Vector3 at = hoop.position - wall * middle; at.y = Floor + 39.4f;
            Transform ring = l.Child("Ring", l.Root, at, Quaternion.LookRotation(wall));
            ring.gameObject.layer = 2;
            var sphere = ring.gameObject.AddComponent<SphereCollider>(); sphere.isTrigger = true; sphere.radius = radius * 0.7f;
            sphere.center = Vector3.down * 2f;

            float r = ball.GetComponent<Collider>().bounds.extents.y;
            // at a line on the floor, not at the ball: E at the ball picks it up (ThirdPersonGrab asks first)
            // the nearest clear floor in front of the hoop: straight on first, then a little to either side
            Vector3 foot = Vector3.zero; bool found = false;
            for (float d = 30f; d <= 100f && !found; d += 2f)
                foreach (float side in new[] { 0f, 6f, -6f, 12f, -12f, 24f, -24f })
                {
                    Vector3 p = at - wall * d + Vector3.Cross(Vector3.up, wall) * side;
                    if (!Physics.Raycast(new Vector3(p.x, Floor + 70f, p.z), Vector3.down, out RaycastHit under, 75f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(under.point.y - Floor) > 1f) continue;
                    if (Physics.CheckBox(under.point + Vector3.up * 34f, new Vector3(11f, 32f, 11f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                    foot = under.point; found = true; l.Say($"the throw line is {d:F0} from the ring, {side:F0} to the side, at {foot}");
                    break;
                }
            if (!l.Check(found, "clear floor for the throw line")) { l.Finish(); return; }
            l.Root.position = foot;
            ring.position = at;
            l.Root.gameObject.layer = 2;
            var spot = l.Root.gameObject.AddComponent<BoxCollider>(); spot.isTrigger = true; spot.center = Vector3.up * 8f; spot.size = new Vector3(20f, 16f, 20f);
            Transform view = l.Child("View", l.Root, at - wall * 92f + Vector3.up * 38f, Quaternion.identity);
            view.rotation = Quaternion.LookRotation(at + Vector3.up * 3f - view.position);
            Transform hand = l.Child("Ball waits here", l.Root, at - wall * 58f + Vector3.up * 10f, Quaternion.identity);

            var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = "Aim light"; Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.transform.SetParent(l.Root, false); marker.transform.localScale = Vector3.one * 4.5f;
            var light = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat");
            light.SetColor("_BaseColor", new Color(1f, 0.85f, 0.25f, 0.95f)); EditorUtility.SetDirty(light);
            var look = marker.GetComponent<MeshRenderer>();
            look.sharedMaterial = light; look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
            line.name = "Throw line"; Object.DestroyImmediate(line.GetComponent<Collider>());
            line.transform.SetParent(l.Root, false); line.transform.localPosition = Vector3.up * 0.12f;
            line.transform.rotation = Quaternion.LookRotation(wall); line.transform.localScale = new Vector3(20f, 0.12f, 2.4f);
            var paint = line.GetComponent<MeshRenderer>();
            paint.sharedMaterial = light; paint.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            l.Root.gameObject.AddComponent<ClawGameView>();
            var session = l.Root.gameObject.AddComponent<MiniGameSession>();
            var game = l.Root.gameObject.AddComponent<HoopGame>();
            l.Set(game, ("session", session), ("view", view), ("ring", ring), ("hand", hand), ("ball", ball.GetComponent<Rigidbody>()), ("marker", marker.transform),
                ("toBoard", middle - 1.5f), ("ballRadius", r));
            l.Set(ring.gameObject.AddComponent<HoopRing>(), ("game", game), ("hoop", solid));

            // every ending of a shot is possible, and fair shots go in
            l.Check(HoopGame.Judge(s, 0f, 0f) == HoopGame.Shot.Clean && HoopGame.Judge(s, 0f, 6f) == HoopGame.Shot.Board && HoopGame.Judge(s, 6f, 0f) == HoopGame.Shot.Rim && HoopGame.Judge(s, 18f, 0f) == HoopGame.Shot.Miss, "middle, board, rim and miss are judged as meant");
            float window = s.cleanWithin / s.sweepWidth * s.sweepSeconds;
            l.Check(window > 0.3f && s.cleanWithin / s.sweepWidth * s.quickestSweep > 0.15f, "a fair time to press, at the start and at the quickest");
            l.Say($"the light is over the hoop for {window:F2} s a pass at the start");
            bool clear = !Physics.Linecast(view.position, at + Vector3.up * 4f - wall * (radius + 2f), out RaycastHit block, ~0, QueryTriggerInteraction.Ignore);
            l.Check(clear, "nothing stands between the view and the hoop" + (clear ? "" : ": " + block.collider.name));

            Vector3 was = ball.position;
            ball.position = hand.position; marker.transform.position = ring.position + ring.right * 8f + Vector3.up * 1.5f;
            l.Picture("hoop_view", view.position, view.position + view.forward * 10f, s.fieldOfView);
            ball.position = was;
            l.Picture("hoop_line", foot - wall * 55f + Vector3.up * 70f + ring.right * 20f, foot + wall * 10f + Vector3.up * 8f, 60f);
            marker.SetActive(false);
            l.Check(MiniGameLanding.RoomAt(foot + Vector3.up) == "Garden", "the throw line counts as the garden's");
            Component play = GameStops.All().FirstOrDefault(c => c.transform.root == l.Root); foreach (var (size, scale) in new[] { (ShiftSize.Toy, 1f), (ShiftSize.Kid, 35f) }) l.Check(play != null && GameStops.Stand(play, size, scale, l.Root, out _, out _), $"the {size} can stand there");
            l.Picture("hoop-court", new Vector3(-330f, Lawn + 90f, 190f), new Vector3(-140f, Lawn + 25f, 60f), 50f);
            l.Finish();
        }

        private const float Lawn = -160.05f, Wall = -130.6f, Side = 90f;   // the drive's concrete; the garage's outside; how far north of the big door's middle
        private const string CourtName = "Driveway Court";

        /// <summary>The strip of concrete beside the big door, its lines, the hoop on the wall and the ball under it. The first run takes
        /// the hoop and the ball out of the playroom; a later one keeps them where he has put them, and lays the strip again.</summary>
        private static Transform Court(MiniGameLanding l, out Transform hoop, out Transform ball)
        {
            Transform court = l.Scene.GetRootGameObjects().FirstOrDefault(g => g.name == CourtName)?.transform, room = Objectives.Resolve(l.Scene, "Environment/Zones/R3_Playroom"); if (court == null) court = new GameObject(CourtName).transform;
            Transform Of(string name) { Transform t = court.Find(name); return t != null ? t : room != null ? room.Find(name) : null; }
            hoop = Of("Hoop"); ball = Of("Basketball_Ball_01"); if (!l.Check(hoop != null && ball != null, "the hoop and the ball")) return null;
            foreach (Transform t in court.Cast<Transform>().Where(t => t.name.StartsWith("Court ")).ToList()) Object.DestroyImmediate(t.gameObject);
            var concrete = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/MiniGames/GarageFloor.mat"); Material white = l.Paint("CourtLine", new Color(0.94f, 0.95f, 0.96f), 0.15f); if (concrete == null) concrete = l.Paint("GarageFloor", new Color(0.55f, 0.56f, 0.58f), 0.35f);
            GameObject Slab(string name, float x0, float x1, float top, float z0, float z1, Material m, bool solid) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "Court " + name; g.transform.SetParent(court, false); g.transform.position = new Vector3((x0 + x1) / 2f, top - 1.5f, (z0 + z1) / 2f); g.transform.localScale = new Vector3(x1 - x0, 3f, z1 - z0); g.GetComponent<Renderer>().sharedMaterial = m; if (!solid) { Object.DestroyImmediate(g.GetComponent<Collider>()); g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } return g; }
            Slab("slab", -232f, -131.5f, Lawn, 52f, 128f, concrete, true);
            // the key: a box under the hoop, and an arc round it in short straight pieces
            const float Up = 0.06f; foreach (float z in new[] { Side - 17f, Side + 17f }) Slab("line", -182f, -132f, Lawn + Up, z - 0.6f, z + 0.6f, white, false); Slab("line", -183.2f, -182f, Lawn + Up, Side - 17.6f, Side + 17.6f, white, false);
            for (int i = 0; i < 14; i++) { float a = Mathf.Lerp(-90f, 90f, (i + 0.5f) / 14f) * Mathf.Deg2Rad; GameObject g = Slab("arc", -1f, 1f, Lawn + Up, -1f, 1f, white, false); g.transform.position = new Vector3(-182.6f - Mathf.Cos(a) * 17f, Lawn + Up - 1.5f, Side + Mathf.Sin(a) * 17f); g.transform.rotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f); g.transform.localScale = new Vector3(1.2f, 3f, 4.2f); }
            var strip = new Bounds(new Vector3(-182f, Lawn, 90f), new Vector3(112f, 30f, 86f)); int grass = 0; foreach (LODGroup g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(g => g.name.StartsWith("TFF_Grass") && strip.Contains(g.transform.position))) { g.gameObject.SetActive(false); grass++; }
            if (hoop.parent != court)
            {
                Bounds b = MiniGameLanding.Box(hoop); float foot = b.min.y; hoop.SetParent(court, true); hoop.RotateAround(b.center, Vector3.up, 180f); b = MiniGameLanding.Box(hoop); hoop.position += new Vector3(Wall - b.max.x, Lawn + foot - b.min.y, Side - b.center.z);
                Bounds round = MiniGameLanding.Box(ball); ball.SetParent(court, true); ball.position += new Vector3(-158f, Lawn + 0.05f, Side + 26f) - new Vector3(round.center.x, round.min.y, round.center.z); foreach (Transform t in new[] { hoop, ball }) { t.gameObject.isStatic = t == hoop; EditorUtility.SetDirty(t); }
                l.Say($"the hoop and the ball moved out to the drive; {grass} grass patch(es) off it");
            }
            Physics.SyncTransforms(); return court;
        }
    }
}
#endif
