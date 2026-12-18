#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the claw machine's inside star (D-0421): the bucket on the roof, the case's unseen walls, the star in its
    /// corner, the way out at the chute, the no-shift box, and the links on ClawGame. Re-run safe: replaces its own root.
    /// Places are in the machine's own space (Toy_Claw_01), so they follow it if it is moved and this is run again.</summary>
    public static class ClawStarLander
    {
        private const string RootName = "Claw Star (D-0421)";
        private const string Bucket = "Assets/ithappy/Fantasy_FREE/Prefabs/bucket_001.prefab";
        private const string StarMesh = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Props/star_001.prefab";
        private const string Sfx = "Assets/ithappy/Claw_Machine_Free/SFX/";

        private const float Floor = 1.161f, Ceiling = 2.2f;
        private static readonly Vector2 StarAt = new Vector2(-0.42f, 0.318f);       // the front corner under the resting claw
        private static readonly Vector2 BucketAt = new Vector2(-0.22f, -0.22f);     // the roof's back, behind the sign
        private static readonly Vector2 DropAt = new Vector2(0.3f, -0.1f);          // over the open floor beside the chute
        private static readonly Vector4 Case = new Vector4(-0.49f, 0.485f, -0.42f, 0.385f);
        private static readonly Rect Hole = Rect.MinMaxRect(0.01f, 0.08f, 0.45f, 0.38f);

        [MenuItem("Shift Jam/Mini Games/Land Claw Star (D-0421)")]
        public static void Land()
        {
            var l = new MiniGameLanding("ClawStar");
            if (!l.Open(RootName)) return;
            var game = l.FindPart<ClawGame>();
            Transform m = l.Find("Toy_Claw_01");
            Transform exit = l.Find("ClawExit (D-0229)");
            Transform lid = l.Find("Claw machine lid");
            Transform summitStar = l.Find("Summit Star");
            if (!l.Check(game != null && m != null && exit != null && lid != null && summitStar != null, "the machine, its exit, its lid and a star to copy are in the scene")) { l.Finish(); return; }
            float unit = m.lossyScale.y;
            Vector3 P(float x, float y, float z) => m.TransformPoint(new Vector3(x, y, z));
            Quaternion turn = m.rotation;

            l.Star("claw-inside", "Star in the claw machine", "Bedroom");
            var s = ClawGameSettings.Load();
            l.Cue(s, "toyIn", Sfx + "Toy_Drop_v2.wav");
            l.Cue(s, "starReached", "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/UI/Win_v1.wav");

            // ---- the case: unseen walls for a body, not for the camera or the claw's own looks
            Transform walls = l.Child("Case walls (unseen)", l.Root, m.position, Quaternion.identity);
            float midY = 0.5f * (Floor + Ceiling), high = Ceiling - Floor + 0.1f, thick = 0.04f;
            float cx = 0.5f * (Case.x + Case.y), cz = 0.5f * (Case.z + Case.w), wx = Case.y - Case.x, wz = Case.w - Case.z;
            void Wall(string name, float x, float z, float sx, float sz)
            {
                Transform w = l.Child(name, walls, P(x, midY, z), turn);
                w.gameObject.layer = Layers.CarGuard;
                w.gameObject.AddComponent<BoxCollider>().size = new Vector3(sx, high, sz) * unit;
            }
            l.Check(Layers.CarGuard >= 0, "the layer nothing looks at exists");
            Wall("Left", Case.x - thick * 0.5f, cz, thick, wz + thick * 2f);
            Wall("Right", Case.y + thick * 0.5f, cz, thick, wz + thick * 2f);
            Wall("Back", cx, Case.z - thick * 0.5f, wx + thick * 2f, thick);
            Wall("Front", cx, Case.w + thick * 0.5f, wx + thick * 2f, thick);
            // over the chute's hole: nothing walks or rolls in (the claw lets prizes go through it, they are moved, not dropped)
            Transform cover = l.Child("Chute cover", walls, P(Hole.center.x, midY, Hole.center.y), turn);
            cover.gameObject.layer = Layers.CarGuard;
            cover.gameObject.AddComponent<BoxCollider>().size = new Vector3(Hole.width, high, Hole.height) * unit;

            // ---- no growing in the case (the zone is tested by its upright box)
            Transform still = l.Child("No shifting in the case", l.Root, P(cx, midY, cz), Quaternion.identity);
            var body = new Bounds(still.position, Vector3.zero);
            foreach (float x in new[] { Case.x, Case.y }) foreach (float z in new[] { Case.z, Case.w }) foreach (float y in new[] { Floor - 0.05f, Ceiling }) body.Encapsulate(P(x, y, z));
            var box = still.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = body.size;
            l.Set(still.gameObject.AddComponent<NoShiftZone>(), ("message", "No room to grow in here"));
            still.gameObject.layer = 2;

            // ---- the star
            float r = 1.15f;
            Transform star = l.Child("Star in the case", l.Root, P(StarAt.x, Floor, StarAt.y) + Vector3.up * (r + 0.03f), turn);
            var rb = star.gameObject.AddComponent<Rigidbody>();
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            star.gameObject.AddComponent<SphereCollider>().radius = r;
            l.Set(star.gameObject.AddComponent<Pushable>(), ("mass", 25f));   // over the toy's lifting weight: shoved, never carried
            Transform shown = Object.Instantiate(summitStar.Find("Shown").gameObject, star).transform;
            shown.name = "Shown"; shown.localPosition = Vector3.zero; shown.localRotation = Quaternion.identity;
            shown.gameObject.SetActive(true);
            foreach (Collider c in shown.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var cs = star.gameObject.AddComponent<ClawStar>();
            l.Set(cs, ("machine", m), ("model", shown.Find("Model")), ("glow", shown.GetComponentInChildren<Light>()),
                ("floor", new Vector4(Case.x, Case.y, Case.z, Case.w)));

            // ---- in: a bucket on the roof, its mouth level with the lid the toy walks on
            float lidTop = lid.GetComponent<BoxCollider>().bounds.max.y;
            Vector3 roofFrom = P(BucketAt.x, 2.9f, BucketAt.y);
            float roof = P(0f, 2.47f, 0f).y;
            if (m.GetComponent<Collider>().Raycast(new Ray(roofFrom, Vector3.down), out RaycastHit rh, 60f)) roof = rh.point.y;
            GameObject bucket = l.Place(Bucket, l.Root, "Bucket on the roof (the way in)");
            if (bucket == null) { l.Finish(); return; }
            foreach (Collider c in bucket.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            Bounds bb = MiniGameLanding.Box(bucket.transform);
            // the rim, not the handle's top, is level with the lid: the highest point out at the bucket's widest
            float wide = 0f, rim = 0f;
            foreach (MeshFilter f in bucket.GetComponentsInChildren<MeshFilter>())
                foreach (Vector3 v in f.sharedMesh.vertices)
                {
                    Vector3 w = f.transform.TransformPoint(v) - new Vector3(bb.center.x, bb.min.y, bb.center.z);
                    float out_ = Mathf.Abs(w.x) > Mathf.Abs(w.z) ? Mathf.Abs(w.x) : Mathf.Abs(w.z);
                    if (out_ > wide + 0.001f) { wide = out_; rim = w.y; }
                    else if (out_ > wide - 0.001f) rim = Mathf.Max(rim, w.y);
                }
            float across = 16.5f / Mathf.Max(0.01f, wide * 2f);
            bucket.transform.localScale = Vector3.Scale(bucket.transform.localScale, new Vector3(across, (lidTop + 0.25f - roof) / Mathf.Max(0.01f, rim), across));
            float grow = across;
            bucket.transform.rotation = turn;
            bb = MiniGameLanding.Box(bucket.transform);
            bucket.transform.position += new Vector3(roofFrom.x - bb.center.x, roof - bb.min.y, roofFrom.z - bb.center.z);
            bb = MiniGameLanding.Box(bucket.transform);
            l.Say($"bucket x{grow:F2}, its rim {rim:F2} of {bb.size.y:F2}: {bb.size} from {bb.min.y:F1} to {bb.max.y:F1}, lid top {lidTop:F1}, roof {roof:F1}");

            Transform door = l.Child("Way in", l.Root, new Vector3(bb.center.x, lidTop + 1f, bb.center.z), Quaternion.identity);
            var mouth = door.gameObject.AddComponent<SphereCollider>(); mouth.isTrigger = true;
            mouth.radius = 4.4f;
            door.gameObject.layer = 2;
            var light = new GameObject("Glow").AddComponent<Light>();
            light.transform.SetParent(door, false); light.transform.localPosition = Vector3.up * 1.5f;
            light.type = LightType.Point; light.range = 10f; light.intensity = 2.2f; light.color = new Color(1f, 0.82f, 0.45f); light.shadows = LightShadows.None;

            Vector3 look = P(StarAt.x, Floor, StarAt.y) - P(DropAt.x, Floor, DropAt.y); look.y = 0f;
            Transform inside = l.Child("Drops in here", l.Root, P(DropAt.x, 1.75f, DropAt.y), Quaternion.LookRotation(look));
            Vector3 front = Vector3.ProjectOnPlane(m.forward, Vector3.up).normalized;
            Transform outside = l.Child("Comes out here", l.Root, exit.position + front * 1.5f, Quaternion.LookRotation(front));

            var d = door.gameObject.AddComponent<ClawCaseDoor>();
            l.Set(d, ("game", game), ("inside", inside), ("outside", outside));

            Transform way = l.Child("Way out (the chute)", l.Root, P(Hole.center.x, Floor + 0.06f, Hole.center.y), turn);
            way.gameObject.layer = 2;
            var wb = way.gameObject.AddComponent<BoxCollider>(); wb.isTrigger = true;
            wb.size = new Vector3(Hole.width + 0.04f, 0.14f, Hole.height + 0.04f) * unit;
            l.Set(way.gameObject.AddComponent<ClawCaseExit>(), ("door", d));
            l.Set(game, ("star", cs));

            // ---- checks
            Physics.SyncTransforms();
            float reach = s.graspReach * (1f - s.overlapNeeded) * 0.95f;
            var so = new SerializedObject(game);
            Vector4 steer = so.FindProperty("steerArea").vector4Value;
            Vector2 near = new Vector2(Mathf.Clamp(StarAt.x, steer.x, steer.y), Mathf.Clamp(StarAt.y, steer.z, steer.w));
            l.Check(Vector2.Distance(near, StarAt) > reach * 1.15f, $"the star starts out of the claw's reach ({Vector2.Distance(near, StarAt):F3} over {reach:F3})");
            float gapX = (StarAt.x - Case.x) * unit - r, gapZ = (Case.w - StarAt.y) * unit - r;
            l.Check(gapX > 0.66f && gapZ > 0.66f, $"a toy (0.6 wide) fits behind the star: {gapX:F2} and {gapZ:F2}");
            l.Check(Clear(inside.position, 0.35f, 1.8f), "the drop-in place is clear");
            l.Check(Clear(outside.position, 0.35f, 1.8f), "the way-out place is clear");
            l.Check(Physics.Raycast(inside.position + Vector3.up, Vector3.down, out RaycastHit ih, 60f, ~0, QueryTriggerInteraction.Ignore) && Mathf.Abs(ih.point.y - P(0f, Floor, 0f).y) < 0.5f, "the toy lands on the case's floor, drop " + ih.distance.ToString("F1") + " on " + (ih.collider != null ? ih.collider.name : "nothing"));
            l.Check(Physics.Raycast(outside.position, Vector3.down, out RaycastHit oh, 60f, ~0, QueryTriggerInteraction.Ignore) && oh.point.y < 3f, "the toy lands on the room's floor, on " + (oh.collider != null ? oh.collider.name : "nothing"));
            l.Check(!still.GetComponent<BoxCollider>().bounds.Contains(new Vector3(-78f, 0.5f, 84f)), "an adult at the machine's front can still shift");

            l.Picture("star_case_front", P(0f, 1.9f, 1.5f), P(-0.1f, 1.3f, 0f), 55f);
            l.Picture("star_case_toy", P(0.3f, 1.3f, -0.2f), P(StarAt.x, 1.2f, StarAt.y), 70f);
            l.Picture("star_roof", P(-0.9f, 3.9f, -0.9f) + Vector3.up * 2f, P(-0.1f, 2.7f, 0f), 60f);
            l.Picture("star_roof_toy", summitStar.position + new Vector3(6f, 4f, -2f), new Vector3(bb.center.x, lidTop, bb.center.z), 70f);
            l.Finish();
        }

        private static bool Clear(Vector3 feet, float radius, float height)
        {
            foreach (Collider c in Physics.OverlapCapsule(feet + Vector3.up * (radius + 0.02f), feet + Vector3.up * (height - radius), radius, ~0, QueryTriggerInteraction.Ignore))
            {
                Debug.Log("[ClawStar] in the way: " + c.name);
                return false;
            }
            return true;
        }
    }
}
#endif
