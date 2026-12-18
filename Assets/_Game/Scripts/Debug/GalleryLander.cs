#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the shooting gallery by the armory (D-0427). Re-run safe: replaces its own root.</summary>
    public static class GalleryLander
    {
        private const string Army = "Assets/_Imports/ithappy/Playroom/Prefabs/Army/", Sfx = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/";
        private static readonly Vector3 Middle = new Vector3(352f, 0f, -292f);
        private const float Size = 1.6f;

        [MenuItem("Shift Jam/Mini Games/Land Gallery (D-0427)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Gallery");
            if (!l.Open("Shooting Gallery (D-0427)")) return;
            var s = l.Settings<GallerySettings>(GallerySettings.ResourceName);
            l.Cue(s, "start", Sfx + "UI/UI_Notification_v1.wav");
            l.Cue(s, "rise", Sfx + "UI/UI_Hover_v1.wav");
            l.Cue(s, "hit", Sfx + "Toys/Wooden_Toy_Drop_v1.wav");
            l.Cue(s, "done", Sfx + "UI/UI_Notification_v2.wav");
            l.Star(s.star, "Shooting gallery", "Playroom");

            float floor = l.TopOf(Middle + Vector3.up * 40f, 60f);
            l.Check(Mathf.Abs(floor) < 0.5f, "the floor is under it");
            foreach (Collider c in Physics.OverlapBox(new Vector3(352f, 20f, -281f), new Vector3(22f, 19.8f, 19.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                l.Say("already there: " + c.name + " " + c.bounds.min.ToString("F0") + ".." + c.bounds.max.ToString("F0"));
            l.Root.position = new Vector3(Middle.x, floor, Middle.z);

            var targets = new List<GalleryTarget>();
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 13f;
                GameObject wall = l.Place(Army + "Army_Brickwall_01.prefab", l.Root, "Wall " + (i + 1)); wall.transform.localPosition = new Vector3(x, 0f, -6f);
                GameObject bags = l.Place(Army + "Army_Sandbags_01.prefab", l.Root, "Sandbags " + (i + 1)); bags.transform.localPosition = new Vector3(x, 0f, 3f);
                float top = MiniGameLanding.Box(wall.transform).max.y - floor;
                targets.Add(Soldier(l, targets.Count, new Vector3(x, top, -6f)));
            }
            for (int i = 0; i < 5; i++) targets.Add(Soldier(l, targets.Count, new Vector3((i - 2) * 8f, 0f, 0.5f)));

            GameObject stand = l.Place(Army + "Army_Stand_01.prefab", l.Root, "Stand");
            stand.transform.localPosition = new Vector3(14f, 0f, 26f); stand.transform.localScale = Vector3.one * 1.3f;
            Transform spot = l.Child("Start", l.Root, stand.transform.position, Quaternion.identity); spot.gameObject.layer = 2;
            var box = spot.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = new Vector3(9f, 8f, 6f); box.center = Vector3.up * 4f;
            l.Set(spot.gameObject.AddComponent<GalleryGame>(), ("targets", targets.Cast<Object>().ToArray()));
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder); beam.name = "Beam"; Object.DestroyImmediate(beam.GetComponent<Collider>());
            beam.transform.SetParent(l.Root, false); beam.transform.localPosition = stand.transform.localPosition + Vector3.up * 7f; beam.transform.localScale = new Vector3(8f, 7f, 8f);
            var shine = beam.GetComponent<MeshRenderer>(); shine.sharedMaterial = l.Glow("Assets/_Game/Art/MiniGames/DiscBeam.mat"); shine.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Physics.SyncTransforms();
            foreach (Collider c in Physics.OverlapBox(MiniGameLanding.Box(stand.transform).center + Vector3.up * 0.3f, MiniGameLanding.Box(stand.transform).extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(l.Root) && c.bounds.max.y > floor + 0.5f) l.Fail("the stand is in " + c.name);

            int seen = 0;
            foreach (GalleryTarget t in targets)
            {
                Collider body = t.GetComponentInChildren<Collider>();
                Vector3 eye = l.Root.position + new Vector3(0f, 1.4f, 26f), to = body.bounds.center + Vector3.up * body.bounds.extents.y * 0.5f;
                if (Physics.Raycast(eye, to - eye, out RaycastHit hit, 80f, ~0, QueryTriggerInteraction.Ignore) && hit.collider == body) seen++;
                else l.Say($"not seen from the middle: {t.name}, {(hit.collider != null ? hit.collider.name : "nothing")} is hit first");
            }
            l.Check(seen == targets.Count, $"{seen} of {targets.Count} soldiers can be hit by a toy standing level with the stand");
            int pops = 0; for (float t = 1f; t < s.seconds; t += s.Gap(t / s.seconds)) pops++;
            l.Check(pops >= s.starHits * 1.5f, $"{pops} soldiers stand up in a round, {s.starHits} hits win the star");
            l.Picture("gallery", l.Root.position + new Vector3(0f, 5f, 34f), l.Root.position + Vector3.up * 3f, 60f);
            l.Picture("gallery_stand", l.Root.position + new Vector3(-18f, 14f, 44f), l.Root.position + new Vector3(5f, 2f, 8f), 60f);
            foreach (GalleryTarget t in targets) { t.transform.GetChild(0).localEulerAngles = new Vector3(-88f, 0f, 0f); }
            l.Finish();
        }

        private static GalleryTarget Soldier(MiniGameLanding l, int i, Vector3 at)
        {
            Transform root = l.Child("Soldier " + (i + 1), l.Root, l.Root.position + at, Quaternion.identity);
            Transform pivot = l.Child("Pivot", root, root.position, Quaternion.identity);
            GameObject man = l.Place(Army + $"Army_Soldier_0{4 + i % 5}.prefab", pivot);
            foreach (Collider c in man.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            man.transform.localScale = Vector3.one * Size;
            Bounds b = MiniGameLanding.Box(man.transform);
            man.transform.position += new Vector3(root.position.x - b.center.x, root.position.y - b.min.y, root.position.z - b.center.z);
            b = MiniGameLanding.Box(man.transform);
            var body = pivot.gameObject.AddComponent<BoxCollider>();
            body.center = pivot.InverseTransformPoint(b.center); body.size = new Vector3(Mathf.Max(1.3f, b.size.x), b.size.y, Mathf.Max(0.8f, b.size.z));
            // dark soldiers are lost on the dark wall: a yellow disc stands up behind each
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder); disc.name = "Disc"; Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.transform.SetParent(pivot, false); disc.transform.localPosition = new Vector3(0f, b.size.y * 0.55f, -0.75f);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); disc.transform.localScale = new Vector3(3.4f, 0.04f, 3.4f);
            Material yellow = l.Glow("Assets/_Game/Art/MiniGames/GalleryDisc.mat"); yellow.SetColor("_BaseColor", new Color(1f, 0.8f, 0.2f, 1f)); EditorUtility.SetDirty(yellow);
            var paint = disc.GetComponent<MeshRenderer>(); paint.sharedMaterial = yellow; paint.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var health = root.gameObject.AddComponent<Damageable>();
            l.Set(health, ("maxHealth", 1f), ("invulnerability", 0f), ("takeKnockback", false));
            var t = root.gameObject.AddComponent<GalleryTarget>();
            l.Set(t, ("pivot", pivot), ("body", body));
            return t;
        }
    }
}
#endif
