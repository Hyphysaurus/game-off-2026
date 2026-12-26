#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static ShiftJam.HookPlacesLander;
using static ShiftJam.LineKit;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>
    /// D-0583, the street's places. On the road: the tree the treehouse's lines end at, with a bird table for the toy and a heap of leaves under it;
    /// the ice-cream van that cannot get out and goes round and round; the bin lorry across the road, its roof reached by the trainers on the cable;
    /// the kids' chalk race track. In the gardens (StreetLander.Yards): the yard sale, the lemonade, the dog. Last the poles of the phone line, the
    /// toy's ride home over the gate.
    /// </summary>
    public static partial class StreetLander
    {
        private const float Asphalt = Level - 0.3f, Paved = Level + 0.5f;
        internal const string Room = "Cul-de-sac";
        private const string Pictures = "Assets/_Game/Art/Street/";

        static partial void Places(Action<string, Action<Transform>> step)
        {
            step("On the chart", OnTheChart); step("Island", Island); step("Ice-cream van", Van); step("Bin day", BinDay); step("Chalk", Chalk);
            step("Yard sale", YardSale); step("Lemonade", Lemonade); step("Dog", Dog); step("Things about", About); step("Phone line", PhoneLine);
        }

        // ---------- small helpers ----------

        /// <summary>A place by house i at a height: so far to its right (seen from the street), so far out from its front.</summary>
        private static Vector3 By(int i, float right, float out_, float y) { Vector3 q = Before(i, right, out_); q.y = y; return q; }
        /// <summary>The same on the lawn.</summary>
        private static Vector3 On(int i, float right, float out_) => Before(i, right, out_);
        /// <summary>A place from the middle of the round end.</summary>
        private static Vector3 Round(float yaw, float far, float y) { Vector3 q = At(M, 0f) + Dir(yaw) * far; q.y = y; return q; }
        /// <summary>The way a house looks: to the street.</summary>
        private static Quaternion Looks(int i) => Quaternion.LookRotation(-Toward(Homes[i].yaw));
        private static Material Wears(Material m) => m != null && m.name.Contains("Glass") ? _glass : _k.Worn(m);
        private static Material Plain(string name, float r, float g, float b, float smooth = 0.25f) { Material m = _k.Plain("Street_" + name, new Color(r, g, b)); m.SetFloat("_Smoothness", smooth); return m; }

        /// <summary>A model into a pile: its box's middle over the foot, its lowest point on it. Size is times the model's own.</summary>
        private static Bounds Lay(MeshPile pile, string model, Vector3 foot, float yaw, float size, Vector3? lean = null, Func<string, bool> skip = null)
        {
            GameObject pf = MeshPile.Prefab(model); Quaternion turn = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(lean ?? Vector3.zero) * pf.transform.rotation;
            Matrix4x4 own = Matrix4x4.TRS(Vector3.zero, turn, pf.transform.localScale * size); var b = new Bounds(); bool any = false;
            foreach (var (mesh, at, _) in MeshPile.Of(pf)) { if (skip != null && skip(mesh.name)) continue; Matrix4x4 m = own * at; foreach (Vector3 v in mesh.vertices) { Vector3 q = m.MultiplyPoint3x4(v); if (any) b.Encapsulate(q); else { b = new Bounds(q, Vector3.zero); any = true; } } }
            Vector3 to = foot - new Vector3(b.center.x, b.min.y, b.center.z); pile.Add(pf, Matrix4x4.Translate(to) * own, skip); b.center += to; return b;
        }

        /// <summary>A heap to come down on.</summary>
        private static BoxCollider Soft(Transform p, Vector3 mid, Vector3 size, float yaw = 0f) { BoxCollider c = Touch(p, "Soft landing", mid, size); c.transform.rotation = Quaternion.Euler(0f, yaw, 0f); c.gameObject.AddComponent<SoftFall>(); return c; }

        /// <summary>The toy's way back: claimed in passing, it stands there after a fall.</summary>
        private static void Back(Transform p, string name, Vector3 mid, Vector3 size, Vector3 stand, float yaw)
        {
            BoxCollider here = Touch(p, "Toy's way back (" + name + ")", mid, size); Transform s = Child(p, "Stands", stand); s.rotation = Quaternion.Euler(0f, yaw, 0f);
            _l.Set(here.gameObject.AddComponent<Checkpoint>(), ("anySize", false), ("requiredSize", ShiftSize.Toy), ("repeat", true), ("point", s));
        }

        private static Transform Goal(Transform p, string id, Vector3 at, float wide = 0f) { Transform g = Child(p, "Goal " + id, at); Star(g, id, at); if (wide > 0f) Wide(g, wide, true); return g; }

        /// <summary>A drawn picture's material; a part of the picture where there are several on it.</summary>
        private static Material Paper(string name, string picture, bool clear, Rect? part = null)
        {
            string path = Pictures + name + ".mat", file = Pictures + picture + ".png"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name }; AssetDatabase.CreateAsset(m, path); }
            if (AssetImporter.GetAtPath(file) is TextureImporter t && (t.wrapMode != TextureWrapMode.Clamp || t.anisoLevel != 8 || t.alphaIsTransparency != clear)) { t.wrapMode = TextureWrapMode.Clamp; t.anisoLevel = 8; t.alphaIsTransparency = clear; t.maxTextureSize = 2048; t.SaveAndReimport(); }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(file); if (tex == null) throw new Exception("no picture " + file);
            m.SetTexture("_BaseMap", tex); m.SetFloat("_Smoothness", 0.04f); m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); if (part is Rect r) { m.SetTextureScale("_BaseMap", r.size); m.SetTextureOffset("_BaseMap", r.position); }
            if (clear)
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_SrcBlendAlpha", 1f); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f);
                m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent - 40;
            }
            EditorUtility.SetDirty(m); return m;
        }

        /// <summary>A picture as big as said. Its face is the turn's back (Unity's quad).</summary>
        private static GameObject Picture(Transform p, string name, Vector3 at, Quaternion turn, float wide, float high, Material m)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(g.GetComponent<Collider>()); g.name = name; g.transform.SetParent(p, true); g.transform.SetPositionAndRotation(at, turn); g.transform.localScale = new Vector3(wide, high, 1f);
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; g.isStatic = true; return g;
        }
        /// <summary>Chalk on the road: its top to the yaw.</summary>
        private static void Drawn(Transform p, string name, Vector3 at, float yaw, float wide, float high) => Picture(p, name, at + Vector3.up * 0.07f, Quaternion.Euler(90f, yaw, 0f), wide, high, Paper(name, name, true));

        /// <summary>A piece of cardboard with something written on it, that looks to the yaw; on a stick when it has one.</summary>
        private static void Card(Transform p, string name, Vector3 mid, float yaw, float wide, float high, Material m, float stick = 0f, float leans = 0f)
        {
            Quaternion face = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(leans, 0f, 0f); float thick = Mathf.Min(0.7f, wide * 0.05f); Material board = Plain("Cardboard", 0.72f, 0.56f, 0.38f, 0.05f);
            Shape(PrimitiveType.Cube, p, name, mid, face, V(wide, high, thick), board, wide > 8f); Picture(p, name + " (written)", mid + face * Vector3.forward * (thick * 0.5f + 0.03f), face * Quaternion.Euler(0f, 180f, 0f), wide * 0.98f, high * 0.98f, m);
            if (stick > 0f) Rod(p, name + " stick", mid - face * Vector3.forward * (thick * 0.5f + 0.7f) + Vector3.up * high * 0.3f, mid - face * Vector3.forward * (thick * 0.5f + 0.7f) + Vector3.down * stick, 1.5f, _wood);
        }
        private static Material Price(int i) => Paper("Price_" + i, "Sign_Prices", false, new Rect(i % 2 * 0.5f, i < 2 ? 0.5f : 0f, 0.5f, 0.5f));   // 0: 1$, 1: 5$, 2: FREE, 3: 50 cents

        // ---------- what the game knows about it ----------

        private static void OnTheChart(Transform p)
        {
            var set = Resources.Load<ObjectiveSet>("ObjectiveSet"); const string id = "cul-de-sac"; Vector3 lo = V(1545f, -190f, -318f), hi = V(2310f, 210f, 960f);
            if (set.zones.All(z => z.id != id))
            {
                var so = new SerializedObject(set); SerializedProperty zones = so.FindProperty("zones"), z = zones.GetArrayElementAtIndex(zones.arraySize++); z.FindPropertyRelative("id").stringValue = id; z.FindPropertyRelative("title").stringValue = Room; z.FindPropertyRelative("room").stringValue = Room;
                z.FindPropertyRelative("order").intValue = 14; z.FindPropertyRelative("scene").stringValue = ObjectiveSet.House; foreach (string no in new[] { "wholeScene", "fromStart", "outdoors" }) z.FindPropertyRelative(no).boolValue = false; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(set); _l.Say("a zone for the street added to the sticker chart");
            }
            if (set.arrivals.All(a => a.id != id)) { set.arrivals = set.arrivals.Append(new ArrivalWords { id = id, title = "THE CUL-DE-SAC", line = "Bin day, a yard sale and a dog", colour = new Color(1f, 0.72f, 0.38f), onGround = false, centre = (lo + hi) * 0.5f, size = hi - lo }).ToArray(); EditorUtility.SetDirty(set); _l.Say("an arrival card for the street added"); }
            BoxCollider box = Touch(p, "Arrival " + id, (lo + hi) * 0.5f, hi - lo); box.gameObject.AddComponent<ArrivalCard>().Setup(id);
            Transform room = Child(p, "MapRoom Cul-de-sac", V((lo.x + hi.x) * 0.5f, Lawn, (lo.z + hi.z) * 0.5f)); _l.Set(room.gameObject.AddComponent<MapRoom>(), ("id", id), ("title", Room), ("floorName", "The Street"), ("size", V(hi.x - lo.x, 340f, hi.z - lo.z)), ("cutHeight", 130f), ("groundSlab", true));

            // a core with its lantern by the lane's end, and a flag to travel by
            const string core = "CoreS_Street"; GroundsLanterns.One(_k, p, new GroundsLayout.Lantern { core = core, at = new Vector2(1549f, 412f), post = 300f, where = "by the lantern where the lane meets the street" });
            List<CorePlace> words = set.corePlaces.ToList(); if (words.All(w => w == null || w.core != core)) { words.Add(new CorePlace { core = core, where = "by the lantern where the lane meets the street" }); set.corePlaces = words.ToArray(); EditorUtility.SetDirty(set); }
            var flag = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Pieces/Traversal/WarpPoint.prefab"), p); flag.name = "WarpPoint Cul-de-sac"; flag.transform.SetPositionAndRotation(V(1549f, Paved, 346f), Quaternion.Euler(0f, 90f, 0f));
            _l.Set(flag.GetComponent<WarpPoint>(), ("id", id), ("title", Room), ("order", 20), ("toyOnly", false));

            foreach (var (star, title) in new[] { ("street-roof", "On top of the bin lorry"), ("street-race", "Chalk champion"), ("street-spring", "Spring in your step"), ("street-lemon", "Fresh lemonade"), ("street-dog", "Let sleeping dogs lie"), ("street-line", "The way home") }) _l.Star(star, title, Room);
            var s2 = new SerializedObject(set); SerializedProperty stars = s2.FindProperty("stars");
            for (int i = 0; i < stars.arraySize; i++) if (stars.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == "street-race") { SerializedProperty when = stars.GetArrayElementAtIndex(i).FindPropertyRelative("doneWhen"); when.arraySize = 1; SerializedProperty r = when.GetArrayElementAtIndex(0); r.FindPropertyRelative("when").intValue = (int)ObjectiveEvent.RaceWon; r.FindPropertyRelative("scene").stringValue = Room; r.FindPropertyRelative("objects").arraySize = 0; r.FindPropertyRelative("needed").intValue = 1; }
            s2.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(set);
        }

        // ---------- the tree in the middle ----------

        private static void Island(Transform p)
        {
            GameObject tree = Model(p, "TFF_Aspen_Tree_02B", At(M, Level), V(0f, 40f, 0f), 18f); foreach (Renderer r in tree.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_k.Worn).ToArray(); tree.transform.position += Vector3.up * (Level - 1.4f - Seen(tree).min.y);
            Ring(p, At(M, Street.ToyEnd.y), 5.6f, Vector3.up, _cord); Ring(p, At(M, Street.LifeSizeEnd.y), 5.2f, Vector3.up, _iron);

            // the bird table: where the toy's string ends
            const float top = Level + 36.7f; Vector3 b = V(1780.5f, top, 298f); Shape(PrimitiveType.Cube, p, "Bird table", b + Vector3.down * 0.6f, Quaternion.identity, V(20f, 1.2f, 15f), _wood, true); Rod(p, "Bird table's post", b + Vector3.down * 1.2f, V(b.x, Level - 1f, b.z), 2.6f, _wood); Rod(p, "Brace", b + V(9f, -1f, 0f), V(1796f, top - 9f, 299f), 1.2f, _wood);
            Solid(p, V(b.x, (Level + top) * 0.5f, b.z), V(2.4f, top - Level - 2f, 2.4f), Quaternion.identity, "Post"); foreach (float z in new[] { -7.3f, 7.3f }) Shape(PrimitiveType.Cube, p, "Edge", b + V(0f, 0.25f, z), Quaternion.identity, V(20f, 0.5f, 0.6f), _wood, false);
            Material leaf = Plain("Leaves", 0.78f, 0.42f, 0.13f, 0.05f); var about = new MeshPile(m => m.name.StartsWith("Generic") ? leaf : _k.Worn(m)); Lay(about, "TFP_Nest_01A", b + V(5.4f, 0f, 3.6f), 20f, 6f); Lay(about, "SM_Gen_Env_Leaves_Pile_01", V(1768f, Asphalt, 299f), 20f, 13f); Lay(about, "SM_Gen_Env_Leaves_Pile_02", V(1779f, Paved, 310f), 130f, 10f); Lay(about, "SM_Gen_Env_Leaves_01", V(1795f, Paved, 282f), 60f, 13f); Lay(about, "SM_Gen_Env_Leaves_01", V(1752f, Asphalt, 283f), 200f, 12f);
            about.Make(p, "Leaves and a nest", "Street/Island", At(M, Level)); Soft(p, V(1768f, Level + 4f, 299f), V(38f, 9f, 34f)); for (int i = 0; i < 4; i++) Coins(p, V(1768.6f - i * 1.1f, top - 1f - i * i * 3.1f, 298f));
            Back(p, "island", V(1762f, Level + 5f, 299f), V(56f, 12f, 60f), V(1752f, Asphalt + 0.4f, 312f), 250f);
        }

        // ---------- round and round ----------

        private static void Van(Transform p)
        {
            const float size = 34f, far = 136f; const int points = 40; Vector3 start = Round(200f, far, Asphalt); Transform t = Child(p, "The ice-cream van", start); GameObject van = Model(t, "Van", start, Vector3.zero, size, false);
            foreach (Collider c in van.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c); foreach (Renderer r in van.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(Wears).ToArray(); foreach (Transform q in van.GetComponentsInChildren<Transform>()) q.gameObject.isStatic = false;
            Bounds b = Seen(van); van.transform.position += Vector3.up * (Asphalt - b.min.y); b = Seen(van);
            // life size walks into its body; a toy goes under it between the wheels, and those are what is dangerous
            var body = t.gameObject.AddComponent<BoxCollider>(); body.center = t.InverseTransformPoint(V(b.center.x, Asphalt + 0.5f * (12f + b.size.y), b.center.z)); body.size = V(b.size.x * 0.94f, b.size.y - 12f, b.size.z * 0.97f);
            Transform[] wheels = van.GetComponentsInChildren<Transform>().Where(q => q.name.Contains("Wheel")).ToArray(); float round = 0f;
            foreach (Transform w in wheels) { Bounds o = Seen(w.gameObject); round = Mathf.Max(round, o.size.y * 0.5f); BoxCollider hit = Touch(t, "Under the wheel", o.center + Vector3.forward * 2f, V(o.size.x + 2f, o.size.y, o.size.z * 0.86f)); hit.gameObject.layer = 0; }
            GameObject cone = Model(t, "Ice_cream_001", start, V(0f, 0f, 16f), 1f, false); Bounds i = Seen(cone); cone.transform.localScale *= 58f / i.size.y; i = Seen(cone); cone.transform.position += V(b.center.x, b.max.y - 9f, b.center.z + b.size.z * 0.16f) - V(i.center.x, i.min.y, i.center.z); foreach (Renderer r in cone.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_k.Worn).ToArray();
            var goes = t.gameObject.AddComponent<Patroller>(); var way = new Vector3[points]; for (int n = 0; n < points; n++) way[n] = p.InverseTransformPoint(Round(200f - 360f * n / points, far, Asphalt));   // the way cars go round: against the clock
            _l.Set(goes, ("way", way), ("end", Patroller.End.GoesRound), ("speed", 21f), ("stops", true), ("looksAhead", 122f), ("looksWide", 44f), ("wheels", wheels), ("wheelRadius", round), ("damage", 26f), ("push", 20f), ("lift", 9f), ("again", 1.6f), ("horn", Own("Van_Horn")), ("hit", new Object[] { Sound("Hook_Thud_01") }),
                ("words", "The ice-cream van! The bin lorry has shut it in, so round and round it goes. There is room for me between its wheels..."));
            var tune = t.gameObject.AddComponent<AudioSource>(); tune.clip = Own("Van_Tune").FirstOrDefault() as AudioClip; tune.loop = true; tune.playOnAwake = true; tune.spatialBlend = 1f; tune.minDistance = 42f; tune.maxDistance = 330f; tune.rolloffMode = AudioRolloffMode.Linear; tune.volume = 0.34f; tune.dopplerLevel = 0.3f;
            _l.Say($"the van: {b.size:F0}, wheels {wheels.Length} of {round:F1}, a round takes {2f * Mathf.PI * far / 21f:F0} s. What is on its roof comes with HighFindsLander: run that after this");
        }

        // ---------- bin day ----------

        private const float LorryZ = -222f, WireZ = -160f;

        private static void BinDay(Transform p)
        {
            var pile = new MeshPile(Wears); Bounds lorry = Lay(pile, "TSP_Garbage_Truck_01A", V(1800f, Asphalt, LorryZ), 94f, 34f); pile.Make(p, "The bin lorry", "Street/Lorry", V(1800f, Level, LorryZ), true);
            Material leaf = Plain("Leaves", 0.78f, 0.42f, 0.13f, 0.05f); var things = new MeshPile(m => m.name.StartsWith("Generic") ? leaf : Wears(m)); foreach (var (x, yaw) in new[] { (1734f, 92f), (1866f, 87f) }) Lay(things, "Concrete_Barrier_1A", V(x, Asphalt, -303f), yaw, 33f);
            foreach (var (x, z, lean) in new[] { (1690f, -168f, 0f), (1768f, -174f, 0f), (1903f, -170f, 0f), (1846f, -165f, 90f) }) Lay(things, "Cone_1A", V(x, Asphalt, z), x * 3f, 20f, V(lean, 0f, 0f));

            // what waits to be taken away: under the cable, for whoever lets go too early (and clear of the race track: its outer edge is at -149)
            foreach (var (model, x, z, yaw, size, lean) in new[] { ("Cardboard_Box_01", 1790f, -166f, 20f, 1f, 0f), ("Cardboard_Box_04", 1816f, -158f, 70f, 1f, 0f), ("TSP_Pillow_01A", 1801f, -162f, 10f, 36f, 82f), ("TSP_Pillow_01B", 1821f, -174f, 100f, 36f, 80f), ("TSP_Pillow_01C", 1779f, -161f, 60f, 36f, 84f), ("SM_Gen_Env_Leaves_Pile_02", 1804f, -177f, 0f, 14f, 0f) }) Lay(things, model, V(x, Asphalt, z), yaw, size, V(lean, 0f, 0f));
            Soft(p, V(1800f, Level + 6f, -164f), V(58f, 13f, 42f));
            // the bins stand out in front of every house; one has been knocked over
            foreach (var (i, right, out_, yaw) in new[] { (0, 34f, 151f, 8f), (1, -112f, 150f, -14f), (2, -112f, 152f, 11f), (3, -112f, 151f, -6f) }) { Vector3 at = By(i, right, out_ + More(i), Paved); Lay(things, i == 2 ? "TSP_Trash_Container_01B" : "TSP_Trash_Container_01A", at, Homes[i].yaw + 90f + yaw, 34f); }
            Lay(things, "TSP_Trash_Can_01A", V(1684f, Paved, -96f), 40f, 34f); Lay(things, "TSP_Trash_Can_01A", V(1690f, Paved, -128f), 60f, 34f, V(86f, 0f, 0f)); foreach (var (m, x, z, l) in new[] { ("TSP_Can_01A", 1702f, -118f, 84f), ("TSP_Carton_Juice_01B", 1709f, -128f, 88f), ("TSP_Can_02B", 1699f, -134f, 0f), ("TSP_Paper_Cup_02A", 1712f, -112f, 86f) }) Lay(things, m, V(x, Asphalt, z), z * 7f, 34f, V(l, 0f, 0f));
            things.Make(p, "Boxes, bins and cones", "Street/BinDay", V(1800f, Level, LorryZ), true);
            GameObject oil = Trap(p, "OilSpill", V(1770f, Asphalt + 0.02f, LorryZ + 6f), 20f, 1.5f); oil.name = "Oil under the lorry";

            // the cable over the road, and what somebody threw over it
            Vector3 a = V(1668f, Level + 176f, WireZ), b = V(1932f, Level + 176f, WireZ); foreach (Vector3 q in new[] { a, b }) Pole(p, q.x, q.z, Level + 204f, 0f); Vector3 low = V(1800f, Level + 162f, WireZ); Vector3? was = null;
            for (int i = 0; i <= 12; i++) { float k = i / 12f; Vector3 q = Vector3.Lerp(a, b, k) + Vector3.down * (14f * 4f * k * (1f - k)); if (was != null) Rod(p, "Cable", was.Value, q, 0.9f, _iron); was = q; }
            GameObject shoes = Model(p, "Shoe_Sneakers_009", low, V(62f, 24f, 0f), 34f, false); Bounds s = Seen(shoes); shoes.transform.position += low + Vector3.down * 4.5f - V(s.center.x, s.max.y, s.center.z); foreach (Renderer r in shoes.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_k.Worn).ToArray(); s = Seen(shoes);
            foreach (float x in new[] { -3f, 3.4f }) Rod(p, "Lace", low + V(x * 0.2f, 0f, 0f), V(s.center.x + x, s.max.y - 1.5f, s.center.z), 0.35f, _cord); HookSpot swing = Spot(p, "Trainers on the wire", V(s.center.x, s.min.y + 1f, s.center.z), 172f, 26f); swing.name = "Trainers on the wire";

            // the roof, and the wasps that like what is in it
            float roof = lorry.max.y; Physics.SyncTransforms(); Vector3 stand = OnRoof(V(1794f, roof, LorryZ - 14f)); /* between two ribs: the next bay takes the spring shoes */ Goal(p, "street-roof", stand + Vector3.up * 2.6f, 2f); foreach (float x in new[] { 1776f, 1788f, 1800f }) Coins(p, OnRoof(V(x, roof, LorryZ + 6f)) + Vector3.up * 1.4f);
            GameObject wasps = Trap(p, "Bees", OnRoof(V(1840f, roof, LorryZ - 8f)) + Vector3.up * 9f, 0f); wasps.name = "Wasps over the lorry"; Back(p, "lorry", V(1756f, Level + 5f, -140f), V(70f, 12f, 40f), V(1756f, Asphalt + 0.4f, -138f), 130f);
            _l.Say($"the lorry: {lorry.min:F0}..{lorry.max:F0}, trainers at {swing.transform.position:F0}, star at {stand:F0}");
        }

        /// <summary>The top of whatever lies under a point near the lorry's roof.</summary>
        private static Vector3 OnRoof(Vector3 at) => Physics.Raycast(at + Vector3.up * 12f, Vector3.down, out RaycastHit h, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? h.point : at;

        /// <summary>A pole for cables: its foot in the pavement, a cross-beam near the top, turned.</summary>
        private static void Pole(Transform p, float x, float z, float top, float yaw)
        {
            float foot = Physics.Raycast(V(x, Level + 30f, z), Vector3.down, out RaycastHit h, 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? h.point.y : GroundAt(x, z); Material wood = Plain("Pole", 0.35f, 0.27f, 0.2f, 0.1f);
            Rod(p, "Pole", V(x, foot - 2f, z), V(x, top, z), 6.4f, wood); Solid(p, V(x, (foot + top) * 0.5f, z), V(5.4f, top - foot, 5.4f), Quaternion.identity, "Pole to bump into"); Quaternion t = Quaternion.Euler(0f, yaw, 0f); Shape(PrimitiveType.Cube, p, "Cross-beam", V(x, top - 9f, z), t, V(5f, 4f, 46f), wood, true);
            foreach (float s in new[] { -19f, -9f, 9f, 19f }) Shape(PrimitiveType.Cylinder, p, "Insulator", V(x, top - 5.4f, z) + t * V(0f, 0f, s), Quaternion.identity, V(2.4f, 1.8f, 2.4f), Plain("Insulator", 0.62f, 0.78f, 0.74f, 0.85f), false);
        }

        // ---------- the kids' race track ----------

        private static readonly Vector2 Track = new Vector2(1800f, -68f);

        private static void Chalk(Transform p)
        {
            Drawn(p, "Chalk_Track", At(Track, Asphalt), 0f, 210f, 180f); Transform race = Child(p, "Race", At(Track, Asphalt)), gates = Child(race, "Gates", At(Track, Asphalt));
            GameObject Piece(string path, Transform on, Vector2 at, float yaw, float size) { var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Pieces/" + path + ".prefab"); if (pf == null) throw new Exception("no piece " + path); var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, on); g.transform.SetPositionAndRotation(At(at, Asphalt), Quaternion.Euler(0f, yaw, 0f)); g.transform.localScale = pf.transform.localScale * size; return g; }
            GameObject line = Piece("Traversal/RaceFinish", race, Track + new Vector2(-87f, 0f), 0f, 1f);
            Piece("Traversal/RaceGate_1", gates, Track + new Vector2(0f, 71f), 90f, 1.4f); Piece("Traversal/RaceGate_2", gates, Track + new Vector2(87f, 0f), 180f, 1.4f); Piece("Traversal/RaceGate_3", gates, Track + new Vector2(0f, -71f), 270f, 1.4f);
            var loop = line.GetComponentInChildren<RaceLoop>(); if (loop == null) throw new Exception("no line"); _l.Set(loop, ("laps", 2), ("gateRoot", gates), ("objectiveScene", Room));
            Piece("Vehicles/ToyRacer02", race, Track + new Vector2(-83.5f, -19f), 0f, 1f); Piece("Vehicles/ToyRacer01", race, Track + new Vector2(-91f, -21f), 0f, 1f);

            // what the lorry leaks runs into the last bend; the army holds the middle
            GameObject oil = Trap(p, "OilSpill", V(1862f, Asphalt + 0.02f, -122f), -35f, 1.1f); oil.name = "Oil on the bend";
            var pile = new MeshPile(Wears); foreach (var (m, x, z, yaw, size, lean) in new[] { ("Cardboard_Box_01", 1822f, -60f, 24f, 0.8f, 0f), ("Cardboard_Box_04", 1838f, -78f, 100f, 0.8f, 90f), ("Cone_1A", 1770f, -92f, 10f, 9f, 0f), ("Cone_1A", 1790f, -36f, 50f, 9f, 0f), ("Cone_1A", 1846f, -42f, 70f, 9f, 88f), ("Chalk_01", 1757f, -60f, 30f, 1.6f, 0f), ("Chalk_02", 1762f, -66f, 120f, 1.6f, 0f), ("Chalk_03", 1790f, -100f, 75f, 1.6f, 0f), ("Skateboard_01", 1742f, 26f, 60f, 0.95f, 0f) }) Lay(pile, m, V(x, Asphalt, z), yaw, size, V(lean, 0f, 0f));
            pile.Make(p, "The army's boxes, chalk", "Street/Chalk", At(Track, Level), true);
            Guards(p, V(1812f, Asphalt, -78f), new[] { V(1808f, Asphalt, -86f), V(1826f, Asphalt, -92f), V(1846f, Asphalt, -64f) }); Guards(p, V(1804f, Asphalt, -52f), new[] { V(1800f, Asphalt, -46f), V(1780f, Asphalt, -64f), V(1786f, Asphalt, -82f) });
            var crate = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Pieces/Weapons/SupplyCrate.prefab"); if (crate != null) { var g = (GameObject)PrefabUtility.InstantiatePrefab(crate, p); g.transform.SetPositionAndRotation(V(1836f, Asphalt, -62f), Quaternion.Euler(0f, 205f, 0f)); }
            Back(p, "race", V(1728f, Level + 5f, -96f), V(24f, 12f, 24f), V(1728f, Asphalt + 0.4f, -98f), 320f);
            foreach (var (x, z) in new[] { (1720f, -34f), (1748f, -4f), (1852f, -4f), (1884f, -32f), (1886f, -104f), (1768f, -138f) }) Coins(p, V(x, Asphalt + 1.4f, z));

            // and on the round place, before the lemonade
            Drawn(p, "Chalk_Hopscotch", Round(47f, 196f, Asphalt), 47f, 44f, 118f); Drawn(p, "Chalk_Kids", Round(20f, 205f, Asphalt), 200f, 60f, 40f);
        }

        /// <summary>A toy soldier at his post, walking his round.</summary>
        private static void Guards(Transform p, Vector3 post, Vector3[] round)
        {
            GameObject g = Trap(p, "TanGuard", post, Quaternion.LookRotation(Vector3.ProjectOnPlane(round[0] - post, Vector3.up) + Vector3.forward * 0.01f).eulerAngles.y); Transform way = Child(p, "His round", post); Transform[] at = round.Select((q, i) => Child(way, "Point " + (i + 1), q)).ToArray(); _l.Set(g.GetComponentInChildren<ToySoldier>(), ("route", at));
        }

        // ---------- the way home ----------

        private static void PhoneLine(Transform p)
        {
            // the pole by the lane's end, two poles in the garden, and a post by the fair; the wire hangs from arms, so that a pulley gets past
            Vector3 a = V(1550f, 9f, 262f), b = V(882.5f, -146.6f, 118f); Vector3[] over = { V(1322f, -42f, 256f), V(1095f, -76f, 262f) }; const float stand = 0.4f; Material grey = Plain("Cabinet", 0.55f, 0.6f, 0.6f, 0.4f);
            Pole(p, 1556f, 262f, 26f, 0f); Shape(PrimitiveType.Cube, p, "Fitter's platform", V(1549.5f, stand - 0.7f, 262f), Quaternion.identity, V(13f, 1.4f, 22f), _wood, true); foreach (float z in new[] { -9f, 9f }) Rod(p, "Strut", V(1545f, stand - 1.2f, 262f + z), V(1554f, stand - 14f, 262f), 1f, _iron);
            Vector3 box = V(1563.6f, -74f, 262f); Shape(PrimitiveType.Cube, p, "Junction box", box + Vector3.down * 9f, Quaternion.identity, V(10f, 18f, 15f), grey, true); Shape(PrimitiveType.Cube, p, "Its lid", box + Vector3.down * 0.4f, Quaternion.identity, V(12f, 0.8f, 17f), grey, true);
            // the street lamp on its long arm: the rest halfway up, as nobody can look straight up the pole from the box
            Vector3 lamp = V(1592f, -36f, 262f); Rod(p, "Lamp's arm", V(1557f, -39.4f, 262f), V(1591f, -39.4f, 262f), 1.7f, _iron); Rod(p, "Lamp's stay", V(1558f, -58f, 262f), V(1575f, -40f, 262f), 1f, _iron);
            Shape(PrimitiveType.Cylinder, p, "Lamp's hood", lamp + Vector3.down * 0.8f, Quaternion.identity, V(18f, 0.8f, 18f), _iron, false); Shape(PrimitiveType.Cylinder, p, "Lamp's neck", lamp + Vector3.down * 3.4f, Quaternion.identity, V(9f, 1.9f, 9f), _iron, false); Solid(p, lamp + Vector3.down * 0.8f, V(15.4f, 1.6f, 15.4f), Quaternion.identity, "Lamp's hood to stand on");
            Material warm = Plain("Lamp", 1f, 0.86f, 0.6f, 0.6f); warm.SetColor("_EmissionColor", new Color(1f, 0.74f, 0.36f) * 2.2f); warm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; warm.EnableKeyword("_EMISSION"); EditorUtility.SetDirty(warm); Shape(PrimitiveType.Sphere, p, "Lamp's bulb", lamp + Vector3.down * 6.4f, Quaternion.identity, V(7.4f, 6f, 7.4f), warm, false);
            Physics.SyncTransforms(); Up(p, "Junction box", V(1569f, -73.4f, 262f), V(1564.4f, -73.6f, 262f), 92f); Up(p, "Street lamp", lamp + V(0f, -0.6f, 9.2f), lamp, 92f, true); Up(p, "Fitter's platform", V(1553f, stand + 0.4f, 274.7f), V(1551f, stand, 268f), 96f, true); /* far enough out to be seen from the lamp */
            foreach (Vector3 q in over)
            {
                float foot = _k.GroundAt(q.x, q.z + 9f); Rod(p, "Post", V(q.x, foot - 2f, q.z + 9f), V(q.x, q.y + 9f, q.z + 9f), 4.4f, _wood); Solid(p, V(q.x, (foot + q.y + 9f) * 0.5f, q.z + 9f), V(3.8f, q.y + 9f - foot, 3.8f), Quaternion.identity, "Post to bump into");
                Rod(p, "Arm", V(q.x, q.y + 6f, q.z + 10f), V(q.x, q.y + 6f, q.z - 1f), 1.5f, _wood); Rod(p, "Brace", V(q.x, q.y - 1f, q.z + 7.4f), V(q.x, q.y + 5.6f, q.z + 2.6f), 0.9f, _wood); Rod(p, "Hanger", V(q.x, q.y + 5.6f, q.z), V(q.x, q.y, q.z), 0.35f, _iron);
            }
            float ground = _k.GroundAt(b.x, b.z); Rod(p, "End post", V(b.x - 1.2f, ground - 1.5f, b.z), V(b.x - 1.2f, b.y + 2f, b.z), 2.2f, _wood); Solid(p, V(b.x - 1.2f, (ground + b.y) * 0.5f, b.z), V(1.8f, b.y - ground, 1.8f), Quaternion.identity, "End post to bump into");
            HandLine line = Zip(_l, p, "Phone line (toy)", a, b, true, 5.5f, 40f, 70f, 9f, V(1549f, stand + 2.6f, 262f), V(10f, 5.4f, 12f), "Take the wire home", "It hums. Not for my size.", 0.22f, over); _l.Say($"the phone line is {line.Length:F0} long");
            CrowAt(_l, p, "Crow on the wire's post", V(over[0].x, over[0].y + 9f, over[0].z + 9f), 90f, 112f);

            // coins to lean for, the star far out before the end; and nothing in the way
            Vector3 On(float x, float lean) { Vector3[] all = { a, over[0], over[1], b }; int i = x > over[0].x ? 0 : x > over[1].x ? 1 : 2; Vector3 w = Vector3.Lerp(all[i], all[i + 1], Mathf.InverseLerp(all[i].x, all[i + 1].x, x)), d = (all[i + 1] - all[i]).normalized; return w + Quaternion.AngleAxis(lean, d) * Vector3.down * 6.6f; }
            foreach (var (x, lean) in new[] { (1490f, 0f), (1430f, 40f), (1385f, -40f), (1255f, 42f), (1190f, -36f), (1040f, 0f), (1000f, 42f) }) for (int i = 0; i < 3; i++) Coins(p, On(x - i * 9f, lean)); Goal(p, "street-line", On(944f, -50f), 1.9f);
            Physics.SyncTransforms(); var hit = new HashSet<string>(); for (float x = 1540f; x > 896f; x -= 5f) foreach (Collider c in Physics.OverlapCapsule(On(x, 0f) + Vector3.down * 1.2f, On(x, 0f) + Vector3.up * 4f, 2.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) if (!c.transform.IsChildOf(p)) hit.Add($"{c.name} at {x:F0}"); _l.Say(hit.Count == 0 ? "nothing in the phone line's way" : "IN THE PHONE LINE'S WAY: " + string.Join(", ", hit));
        }
    }
}
#endif
