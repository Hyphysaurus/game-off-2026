#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Lands the pop-up monsters (D-0439). Re-run safe: replaces its own root.</summary>
    public static class PopUpLander
    {
        private const string Pack = "Assets/_Imports/ithappy/Playroom/", Sfx = Pack + "Playroom_Sound_FX/", Art = "Assets/_Game/Art/MiniGames/", Monsters = "Assets/_Game/Prefabs/Monsters/";
        private const float Apart = 8.6f, BoxWide = 8.2f, Tall = 3.6f;

        [MenuItem("Shift Jam/Mini Games/Land Pop Up (D-0439)")]
        public static void Land()
        {
            var l = new MiniGameLanding("PopUp");
            if (!l.Open("Pop-up Monsters (D-0439)")) return;
            var s = l.Settings<PopUpSettings>(PopUpSettings.ResourceName);
            l.Cue(s, "pop", Sfx + "Toys/SoftToy_Rustle_v1.wav"); l.Cue(s, "hit", Sfx + "Toys/Toy_Squeak_Single_v1.wav"); l.Cue(s, "gold", Sfx + "UI/UI_Confirm_v2.wav");
            l.Cue(s, "friend", Sfx + "UI/Error_v3.wav"); l.Cue(s, "miss", Sfx + "Toys/Wooden_Toy_Drop_v1.wav"); l.Cue(s, "done", Sfx + "UI/Win_v2.wav");
            l.Star(s.star, "Pop-up monsters", "Playroom");
            l.Root.position = l.Free(new Vector3(400f, 0f, -90f), new Vector2(15f, 18f), 30f, 220f);
            Vector3 o = l.Root.position;

            var boxes = new Object[PopUpRun.Boxes]; var figures = new Object[PopUpRun.Boxes * PopUpRun.Kinds]; string[] monsters = { "SlimeMonster", "BeholderMonster", "TurtleShellMonster" };
            float high = 0f;
            for (int i = 0; i < PopUpRun.Boxes; i++)
            {
                Vector3 at = o + new Vector3((i % 3 - 1) * Apart, 0f, (1 - i / 3) * Apart);
                Transform box = l.Child("Box " + (i + 1), l.Root, at, Quaternion.identity); boxes[i] = box;
                GameObject card = l.Place(Pack + "Prefabs/Boxes/Cardboard_Box_03.prefab", box);
                if (card == null) { l.Finish(); return; }
                Bounds b = MiniGameLanding.Box(card.transform); card.transform.localScale *= BoxWide / Mathf.Max(b.size.x, b.size.z);
                b = MiniGameLanding.Box(card.transform); card.transform.position += at - new Vector3(b.center.x, b.min.y, b.center.z); high = b.size.y;
                string[] looks = { Monsters + monsters[i % monsters.Length] + ".prefab", Monsters + "StarFishMonster.prefab", Pack + "Prefabs/Toys/Toy_Rabbit_01.prefab" };
                for (int kind = 0; kind < PopUpRun.Kinds; kind++) figures[i * PopUpRun.Kinds + kind] = Figure(l, ((PopUpRun.Who)kind).ToString(), looks[kind], at + Vector3.up * (high * 0.5f), l.Root);
            }
            l.Check(figures.All(f => f != null), $"{figures.Length} figures stand ready; the boxes are {high:F1} high");

            Material gold = l.Glow(Art + "AimLight.mat");
            var ring = AssetDatabase.LoadAssetAtPath<Mesh>(Art + "Ring.asset");
            Transform mark = l.Child("Mark", l.Root, o + Vector3.up * (high + 0.15f), Quaternion.Euler(90f, 0f, 0f)); mark.localScale = new Vector3(0.43f, 0.43f, 0.43f);
            mark.gameObject.AddComponent<MeshFilter>().sharedMesh = ring; var mr = mark.gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = gold; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // the mallet: a wooden handle and a red head, held to the right of the box
            Transform mallet = l.Child("Mallet", l.Root, o + new Vector3(3.4f, high * 0.5f + Tall + 0.4f, -4f), Quaternion.Euler(0f, -40f, 0f) * Quaternion.Euler(-70f, 0f, 0f));
            Transform handle = l.Block("Handle", mallet); handle.localPosition = Vector3.forward * 2.6f; handle.localScale = new Vector3(0.35f, 0.35f, 5.2f);
            GameObject head = l.Place(Pack + "Prefabs/Wooden_Toys/Wooden_Cylinder_01.prefab", mallet, "Head");
            if (head == null) { l.Finish(); return; }
            foreach (Collider c in mallet.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            Bounds hb = MiniGameLanding.Box(head.transform); Transform held = l.Child("Head turn", mallet, mallet.position, mallet.rotation);
            held.localPosition = Vector3.forward * 5.2f; head.transform.SetParent(held, false); head.transform.localRotation = Quaternion.identity; head.transform.localScale = new Vector3(0.36f, 0.36f, 0.36f); head.transform.localPosition = Vector3.zero;
            mallet.localScale = Vector3.one * 0.8f;
            var hr = head.GetComponentInChildren<MeshRenderer>(); head.transform.localPosition = -(Vector3)(Matrix4x4.Scale(head.transform.localScale) * (Vector4)hr.GetComponent<MeshFilter>().sharedMesh.bounds.center);
            hr.sharedMaterial = l.Paint("MalletRed", new Color(0.85f, 0.2f, 0.18f), 0.35f);

            Vector3 aim = o + new Vector3(0f, 2f, -1f);
            Transform view = l.Child("View", l.Root, o + new Vector3(0f, 25f, -29f), Quaternion.identity); view.rotation = Quaternion.LookRotation(aim - view.position);
            Transform spot = l.Child("Play", l.Root, o + Vector3.back * 2f, Quaternion.identity); spot.gameObject.layer = 2;
            var area = spot.gameObject.AddComponent<BoxCollider>(); area.isTrigger = true; area.center = Vector3.up * 4f; area.size = new Vector3(30f, 8f, 32f);
            spot.gameObject.AddComponent<ClawGameView>();
            var session = spot.gameObject.AddComponent<MiniGameSession>();
            l.Set(spot.gameObject.AddComponent<PopUpGame>(), ("session", session), ("view", view), ("boxes", boxes), ("figures", figures), ("deep", Tall + 0.4f), ("mark", mark), ("mallet", mallet));
            Physics.SyncTransforms();
            l.Check(!Physics.Linecast(view.position, aim + Vector3.up * 8f, ~0, QueryTriggerInteraction.Ignore), "the view is clear");

            // the players: react and travel in seconds, how often they fall for the rabbit
            int quick = Stars(s, 0.3f, 0.28f, 0f, 0.05f, "a quick mouse"), keys = Stars(s, 0.3f, 0.06f, 0.16f, 0.05f, "a quick keyboard"), slow = Stars(s, 0.6f, 0.55f, 0f, 0.1f, "a slow mouse"), blind = Stars(s, -1f, 0f, 0f, 0f, "one who only hammers");
            l.Check(quick >= 170 && keys >= 150, "quick players win the star"); l.Check(slow < quick, "slow ones less often"); l.Check(blind <= 2, "hammering anywhere does not");

            l.Picture("popup_view", view.position, aim, s.fieldOfView);
            for (int i = 0; i < PopUpRun.Boxes; i++) for (int kind = 0; kind < PopUpRun.Kinds; kind++) ((Transform)figures[i * 3 + kind]).gameObject.SetActive(kind == i % 3);
            l.Picture("popup_play", view.position, aim, s.fieldOfView);
            l.Picture("popup_room", o + new Vector3(45f, 35f, -60f), o, 60f);
            foreach (Object f in figures) ((Transform)f).gameObject.SetActive(false);
            mark.gameObject.SetActive(false); mallet.gameObject.SetActive(false);
            l.Finish();
        }

        /// <summary>Only the looks of a prefab, its feet at a point, as tall or as wide as fits the box.</summary>
        private static Transform Figure(MiniGameLanding l, string name, string path, Vector3 feet, Transform parent)
        {
            Transform t = l.Child(name, parent, feet, Quaternion.Euler(0f, 180f, 0f));
            GameObject g = l.Place(path, t); if (g == null) return null;
            foreach (Transform halo in g.GetComponentsInChildren<Transform>(true).Where(c => c.name.Contains("Halo")).ToArray()) if (halo != null) Object.DestroyImmediate(halo.gameObject);
            for (int pass = 0; pass < 4; pass++)
                foreach (Component c in g.GetComponentsInChildren<Component>(true).Where(c => c != null && (c is MonoBehaviour || c is Collider || c is Rigidbody)).Reverse().ToArray())
                    if (c != null && !g.GetComponentsInChildren<MonoBehaviour>(true).Any(m => m != null && m != c && m.gameObject == c.gameObject && m.GetType().GetCustomAttributes(typeof(RequireComponent), true).Cast<RequireComponent>().Any(r => Needs(r, c)))) Object.DestroyImmediate(c);
            if (g.GetComponentsInChildren<Component>(true).Any(c => c is MonoBehaviour || c is Collider)) l.Fail(name + " still has scripts or colliders");
            foreach (Animator a in g.GetComponentsInChildren<Animator>(true)) a.applyRootMotion = false;
            Bounds b = MiniGameLanding.Box(g.transform);
            t.localScale = Vector3.one * Mathf.Min(Tall / b.size.y, 4.2f / Mathf.Max(b.size.x, b.size.z));
            b = MiniGameLanding.Box(g.transform); g.transform.position += feet - new Vector3(b.center.x, b.min.y, b.center.z);
            return t;
        }
        private static bool Needs(RequireComponent r, Component c) => new[] { r.m_Type0, r.m_Type1, r.m_Type2 }.Any(t => t != null && t.IsInstanceOfType(c));

        private static int Stars(PopUpSettings s, float react, float travel, float perStep, float fooled, string who)
        {
            int stars = 0, sum = 0;
            for (int seed = 0; seed < 200; seed++)
            {
                var run = new PopUpRun(s, seed); var dice = new System.Random(seed + 99); int at = 4, aim = -1; float busy = 0f; var sure = new float[PopUpRun.Boxes];
                while (!run.Over)
                {
                    int came = run.Tick(1f / 60f); if (came >= 0) sure[came] = (float)dice.NextDouble();
                    if (react < 0f) { run.Swing(dice.Next(PopUpRun.Boxes), out _); continue; }
                    busy -= 1f / 60f;
                    if (busy > 0f) continue;
                    if (aim >= 0) { run.Swing(aim, out _); at = aim; aim = -1; busy = 0.05f; continue; }
                    for (int b = 0; b < PopUpRun.Boxes; b++)
                        if (run.In(b) != PopUpRun.Who.Nobody && !run.WasHit(b) && run.Age(b) > react && (run.In(b) != PopUpRun.Who.Friend || sure[b] < fooled) && (aim < 0 || run.Age(b) < run.Age(aim))) aim = b;
                    if (aim >= 0) busy = (aim == at ? 0.05f : travel) + perStep * (Mathf.Abs(aim % 3 - at % 3) + Mathf.Abs(aim / 3 - at / 3));
                }
                sum += run.Points; if (run.Points >= s.starPoints) stars++;
            }
            Debug.Log("[PopUp] " + $"{who}: {sum / 200f:F1} points on average, the star {stars} of 200");
            return stars;
        }
    }
}
#endif
