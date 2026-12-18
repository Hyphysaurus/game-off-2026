#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lays the copycat mats on the bedroom floor (D-0430). Re-run safe: replaces its own root.</summary>
    public static class CopycatLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/";
        private static readonly Vector3 Middle = new Vector3(-62f, 0f, 46f);
        private const float Side = 15f, Out = 17f;

        [MenuItem("Shift Jam/Mini Games/Land Copycat (D-0430)")]
        public static void Land()
        {
            var l = new MiniGameLanding("Copycat");
            if (!l.Open("Copycat (D-0430)")) return;
            var s = l.Settings<CopycatSettings>(CopycatSettings.ResourceName);
            l.Cue(s, "note", Sfx + "UI/UI_Notification_v3.wav");
            l.Cue(s, "right", Sfx + "UI/UI_Confirm_v2.wav");
            l.Cue(s, "wrong", Sfx + "UI/Error_v1.wav");
            l.Star(s.star, "Copycat", "Bedroom");
            float floor = l.TopOf(Middle + Vector3.up * 40f, 60f);
            l.Check(Mathf.Abs(floor) < 0.5f, $"the floor is under it (y {floor:F2})");
            foreach (Collider c in Physics.OverlapBox(new Vector3(Middle.x, floor + 25.1f, Middle.z), new Vector3(Out + Side * 0.6f, 25f, Out + Side * 0.6f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                l.Fail("in the way: " + c.name + " " + c.bounds);
            l.Root.position = new Vector3(Middle.x, floor, Middle.z);

            Material glow = l.Glow("Assets/_Game/Art/MiniGames/CopycatLight.mat"); glow.SetColor("_BaseColor", new Color(1f, 1f, 0.85f, 0.8f)); EditorUtility.SetDirty(glow);
            var mats = new Object[4]; var lights = new Object[4];
            Vector3[] at = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left };
            for (int i = 0; i < 4; i++)
            {
                Transform spot = l.Child("Mat " + (i + 1), l.Root, l.Root.position + at[i] * Out, Quaternion.identity);
                GameObject mat = l.Place(Pack + FindMat(i + 1), spot);
                if (mat == null) { l.Finish(); return; }
                Bounds b = MiniGameLanding.Box(mat.transform);
                float k = Side / Mathf.Max(b.size.x, b.size.z);
                mat.transform.localScale = Vector3.Scale(mat.transform.localScale, new Vector3(k, k * 0.5f, k));   // flat enough to walk onto
                b = MiniGameLanding.Box(mat.transform);
                mat.transform.position += new Vector3(spot.position.x - b.center.x, floor - b.min.y, spot.position.z - b.center.z);
                b = MiniGameLanding.Box(mat.transform);
                if (i == 0) l.Check(b.size.y < 0.3f, $"a mat is {b.size} , low enough for the toy to step onto");
                var lit = GameObject.CreatePrimitive(PrimitiveType.Cube); lit.name = "Light"; Object.DestroyImmediate(lit.GetComponent<Collider>());
                lit.transform.SetParent(spot, false); lit.transform.localScale = new Vector3(Side * 0.94f, 0.06f, Side * 0.94f); lit.transform.position = new Vector3(spot.position.x, b.max.y + 0.05f, spot.position.z);
                var r = lit.GetComponent<MeshRenderer>(); r.sharedMaterial = glow; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mats[i] = spot; lights[i] = lit;
            }
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.name = "Start here"; Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(l.Root, false); ring.transform.localScale = new Vector3(10f, 0.05f, 10f); ring.transform.localPosition = Vector3.up * 0.06f;
            var paint = ring.GetComponent<MeshRenderer>(); paint.sharedMaterial = l.Glow("Assets/_Game/Art/MiniGames/AimLight.mat"); paint.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            l.Root.gameObject.layer = 2;
            var box = l.Root.gameObject.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = Vector3.up * 4f; box.size = new Vector3(16f, 8f, 16f);
            l.Set(l.Root.gameObject.AddComponent<CopycatGame>(), ("mats", mats), ("lights", lights), ("half", Side * 0.5f));
            for (int i = 0; i < 4; i++) ((GameObject)lights[i]).SetActive(i == 1);
            l.Picture("copycat", l.Root.position + new Vector3(0f, 45f, -55f), l.Root.position, 50f);
            foreach (Object o in lights) ((GameObject)o).SetActive(false);
            l.Finish();
        }

        private static string FindMat(int i)
        {
            foreach (string g in AssetDatabase.FindAssets($"Mat_0{i} t:Prefab", new[] { Pack + "Prefabs" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (p.EndsWith($"/Mat_0{i}.prefab")) return p.Substring(Pack.Length);
            }
            return "Prefabs/none.prefab";
        }
    }
}
#endif
