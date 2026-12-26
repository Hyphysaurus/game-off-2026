#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static ShiftJam.HookPlacesLander;
using static ShiftJam.LineKit;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>
    /// D-0583, the neighbours' gardens. Number 11 sells what it does not need any more: the spring shoes stand at the far end of the table, behind the
    /// mouse traps and a chest that is not one, and the first thing to do with them is the jump over to the dresser. Number 9's children sell
    /// lemonade: up the plank against the lemons that roll down it. Number 13 has a dog; it sleeps before its kennel, on a chain, and hears well.
    /// Around them what lies about in front of houses.
    /// </summary>
    public static partial class StreetLander
    {
        // ---------- Number 11: the yard sale ----------

        private static void YardSale(Transform p)
        {
            const int i = 2; float yaw = Homes[i].yaw, nearer = More(i) * 0.42f; const float top = Level + 0.1f, table = top + 35f; Vector3 At(float right, float out_, float up = 0f) => StreetLander.By(i, right, out_ + nearer, top + up); Vector3 On(int i_, float right, float out_) => StreetLander.On(i_, right, out_ + nearer); Vector3 By(int i_, float right, float out_, float y) => StreetLander.By(i_, right, out_ + nearer, y); Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Shape(PrimitiveType.Cube, p, "Driveway", StreetLander.By(i, 63f, 76f + More(i) * 0.5f, top - 1.5f), turn, V(146f, 3f, 168f + More(i)), _concrete, true);

            var pile = new MeshPile(Wears); Bounds t = Lay(pile, "TSP_Table_01A", At(30f, 100f), yaw, 35f), d = Lay(pile, "TSP_Dresser_01A", At(106f, 100f), yaw + 180f, 35f);
            // on the table, from where the toy comes up to the far end
            Lay(pile, "TSP_Books_01A", At(11f, 87f, 35f), yaw + 8f, 35f); Lay(pile, "TSP_Lamp_01A", At(27f, 89f, 35f), yaw + 40f, 33f); Lay(pile, "TSP_Jar_01B", At(37f, 113f, 35f), yaw, 35f); Lay(pile, "TSP_Jar_01C", At(44f, 114f, 35f), yaw + 30f, 35f); Lay(pile, "TSP_Coffee_Pot_01A", At(-1f, 114f, 35f), yaw + 200f, 34f); Lay(pile, "TSP_Book_02A", At(58.5f, 109.5f, 35f), yaw + 14f, 35f);
            // around it
            foreach (var (m, right, out_, turned, size, lean) in new[]
            {
                ("TSP_Couch_02B", -74f, 112f, 196f, 35f, 0f), ("TSP_TV_Stand_01A", -62f, 44f, 172f, 35f, 0f), ("TSP_Standing_Mirror_01A", 150f, 62f, 205f, 35f, 0f), ("TSP_Shelves_01A", 158f, 104f, 160f, 35f, 0f), ("TSP_Nightstand_02A", -30f, 32f, 190f, 35f, 0f), ("TSP_Rug_04D", -56f, 80f, 100f, 17f, 0f), ("TSP_Scooter_01A", -104f, 70f, 230f, 35f, 0f),
                ("Toy_Bear_01", -70f, 80f, 200f, 1.25f, 0f), ("Toy_Rabbit_01", -52f, 88f, 160f, 1.2f, 0f), ("Toy_Pyramid_01", -44f, 72f, 20f, 1.15f, 0f), ("Cardboard_Box_04", -34f, 124f, 215f, 0.95f, 0f), ("Skateboard_01", 24f, 146f, 74f, 1f, 0f), ("TSP_Box_01A", 142f, 128f, 200f, 38f, 0f), ("TSP_Box_02A", 146f, 126f, 170f, 36f, 0f),
            }) { Vector3 q = On(i, right, out_); if (right > -8f && right < 134f) q.y = top; Bounds b = Lay(pile, m, q, yaw + turned, size, V(lean, 0f, 0f)); if (m == "TSP_TV_Stand_01A") Lay(pile, "TSP_TV_01A", V(b.center.x, b.max.y, b.center.z), yaw + 176f, 30f); if (m == "TSP_Nightstand_02A") Lay(pile, "TSP_Microwave_01A", V(b.center.x, b.max.y, b.center.z), yaw + 200f, 33f); }
            foreach (var (m, right, out_, turned) in new[] { ("TSP_Pillow_01C", 71f, 100f, 0f), ("TSP_Pillow_01D", 66f, 84f, 60f), ("TSP_Pillow_01E", 76f, 117f, 30f) }) Lay(pile, m, At(right, out_), yaw + turned, 36f, V(83f, 0f, 0f));
            pile.Make(p, "What is for sale", "Street/YardSale", By(i, 40f, 90f, top), true); Soft(p, At(71f, 100f, 6f), V(48f, 13f, 14f), yaw + 90f);

            // the way on: a trampoline as high as the table, the traps nobody wants, a chest that bites, the shoes
            var tramp = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Pieces/Traversal/ToyTrampoline.prefab"), p); tramp.transform.position = On(i, -14.5f, 103f); LaunchPad pad = tramp.GetComponentInChildren<LaunchPad>(); _l.Set(pad, ("height", 40f), ("softLanding", true));
            Trap(p, "MouseTrap", At(12f, 101f, 35f), yaw + 70f); Trap(p, "MouseTrap", At(24f, 109f, 35f), yaw + 118f); GameObject chest = Trap(p, "Mimic", At(43f, 98f, 35f), Quaternion.LookRotation(At(0f, 100f) - At(43f, 98f)).eulerAngles.y); chest.name = "Jewellery box"; Coins(p, At(5f, 108f, 36.4f), At(18f, 113f, 36.4f), At(33f, 104f, 36.4f));
            var shoes = AssetDatabase.LoadAssetAtPath<GameObject>(SpringShoesLander.Pickup); if (shoes == null) throw new Exception("no spring shoes"); var pair = (GameObject)PrefabUtility.InstantiatePrefab(shoes, p); pair.transform.SetPositionAndRotation(At(57f, 100f, 35f), Quaternion.Euler(0f, yaw + 200f, 0f));

            // what they are for: over to the dresser, and up the games on it
            foreach (var (right, up) in new[] { (67.4f, 38f), (71f, 39.6f), (74.6f, 38.8f) }) Coins(p, At(right, 100f, up)); var rng = new System.Random(12); float R(float a) => ((float)rng.NextDouble() * 2f - 1f) * a;
            Material[] lids = { Plain("Game_Red", 0.8f, 0.2f, 0.17f), Plain("Game_Blue", 0.16f, 0.36f, 0.72f), Plain("Game_Yellow", 0.95f, 0.73f, 0.2f), Plain("Game_Green", 0.2f, 0.56f, 0.32f), Plain("Game_Violet", 0.47f, 0.27f, 0.6f) }; Material card = Plain("Game_Card", 0.9f, 0.87f, 0.8f, 0.08f); int lid = 0;
            foreach (var (right, high) in new[] { (91f, 4), (105.5f, 8), (120.5f, 12) })
            {
                for (int n = 0; n < high; n++) { Vector3 mid = At(right + R(0.35f), 100f + R(0.5f), 35f + 1.08f * (n + 0.5f)); Quaternion q = Quaternion.Euler(0f, yaw + R(4f), 0f); Shape(PrimitiveType.Cube, p, "Game", mid, q, V(12.6f, 1.04f, 15.6f), lids[(lid + n * 2) % lids.Length], false); Shape(PrimitiveType.Cube, p, "Game (its box)", mid + Vector3.down * 0.36f, q, V(12.72f, 0.36f, 15.72f), card, false); }
                Solid(p, At(right, 100f, 35f + 0.54f * high), V(12.4f, 1.08f * high, 15.4f), turn, "Games"); lid++; if (high < 12) Coins(p, At(right, 100f, 36.5f + 1.08f * high));
            }
            Goal(p, "street-spring", At(120.5f, 100f, 35f + 1.08f * 12f + 2.6f));

            // prices, the sign, and what came out of the box marked soldiers
            Card(p, "5$", At(63.4f, 103f, 36.6f), yaw + 190f, 5.6f, 2.8f, Price(1), 0f, -12f); Card(p, "FREE", At(43f, 103.5f, 36.6f), yaw + 170f, 5.6f, 2.8f, Price(2), 0f, -12f); Card(p, "1$", At(17f, 116.5f, 36.6f), yaw + 184f, 5.6f, 2.8f, Price(0), 0f, -12f); Card(p, "50c", By(i, -44f, 91f, Lawn + 3.2f), yaw + 170f, 11f, 5.5f, Price(3), 0f, -14f); Card(p, "1$", By(i, 150f, 73f, Level + 9f), yaw + 205f, 12f, 6f, Price(0), 0f, 0f);
            Material big = Paper("Sign_Yard_Sale", "Sign_Yard_Sale", false); Card(p, "Yard sale", StreetLander.By(i, -26f, 157f + More(i), Level + 40f), yaw + 180f, 40f, 28f, big, 40f, 0f); Card(p, "Yard sale", V(1536f, Level + 34f, 262f), 270f, 32f, 22.5f, big, 36f, 0f);
            Guards(p, On(i, -30f, 108f), new[] { On(i, -26f, 96f), On(i, -20f, 82f), On(i, -38f, 100f) }); Guards(p, On(i, -8f, 128f), new[] { On(i, -14f, 122f), On(i, -28f, 142f), On(i, -6f, 140f) });
            Back(p, "yard sale", By(i, -20f, 118f, Level + 4f), V(44f, 12f, 44f), On(i, -20f, 116f) + Vector3.up * 0.4f, yaw);
            _l.Say($"yard sale: table {t.min:F0}..{t.max:F0}, dresser {d.min:F0}..{d.max:F0}, the gap is {Vector3.Distance(At(30f, 100f), At(106f, 100f)) - (2.01f + 1.62f) * 17.5f:F1}");
        }

        // ---------- Number 9: the lemonade ----------

        private static void Lemonade(Transform p)
        {
            const int i = 1; const float size = 35f, top = 1.2f * size; float yaw = Homes[i].yaw, nearer = More(i) * 0.55f; Vector3 foot = On(i, -6f, 92f + nearer), dir = Toward(yaw); Quaternion q = Quaternion.LookRotation(Vector3.Cross(-dir, Vector3.up)); float ground = foot.y;   // its counter to the street
            Vector3 At(float x, float z, float up) => foot + q * V(x * size, 0f, z * size) + Vector3.up * up;
            GameObject pf = MeshPile.Prefab("TSP_Lemonade_Stand_01A"); var pile = new MeshPile(Wears); pile.Add(pf, Matrix4x4.TRS(foot + Vector3.down * 0.3f, q, Vector3.one * size)); float edge = 0.97f, x0 = 0.47f, run = 118f;

            // up the plank, against the lemons
            Vector3 high = At(x0, edge, top), low = At(x0, edge + run / size, 0f); low.y = GroundAt(low.x, low.z) + 0.2f; Vector3 along = (low - high).normalized; Quaternion lies = Quaternion.LookRotation(along); Vector3 up = lies * Vector3.up; float len = Vector3.Distance(high, low) + 1.5f;
            Material board = Plain("Board", 0.74f, 0.54f, 0.33f, 0.12f), lath = Plain("Lath", 0.5f, 0.34f, 0.2f, 0.1f); Shape(PrimitiveType.Cube, p, "Plank", (high + low) * 0.5f - up * 0.9f, lies, V(15.4f, 1.8f, len), board, true); for (float at = 9f; at < len - 4f; at += 12.6f) Shape(PrimitiveType.Cube, p, "Lath", high + along * at + up * 0.12f, lies, V(14.2f, 0.42f, 1.5f), lath, false); Lay(pile, "TSP_Box_02A", V((high.x + low.x) * 0.5f, ground, (high.z + low.z) * 0.5f), yaw + 12f, 50f);
            Material yellow = Plain("Lemon", 0.98f, 0.82f, 0.16f, 0.45f); Material green = Plain("Lemon_Tip", 0.55f, 0.65f, 0.2f); Vector3 In(Vector3 w) => p.InverseTransformPoint(w);
            void Fruit(Transform on, Vector3 at, Quaternion turn) { Shape(PrimitiveType.Sphere, on, "Lemon", at, turn, V(4.5f, 4.5f, 5.8f), yellow, false); Shape(PrimitiveType.Sphere, on, "Tip", at + turn * V(0f, 0f, 2.8f), turn, V(1.4f, 1.4f, 1.2f), yellow, false); Shape(PrimitiveType.Sphere, on, "Stalk", at + turn * V(0f, 0f, -2.8f), turn, V(0.9f, 0.9f, 0.6f), green, false); }
            foreach (var (side, phase) in new[] { (-3.6f, 0f), (3.2f, 0.37f), (0.4f, 0.7f) })
            {
                Vector3 off = q * V(side, 0f, 0f), a = At(0.9f, 0.62f, top + 2.3f) + off * 0.3f, b = high + off + Vector3.up * 2.5f, c = low + off + Vector3.up * 2.6f, e = low + off + Vector3.ProjectOnPlane(along, Vector3.up).normalized * 17f; e.y = GroundAt(e.x, e.z) + 2.4f;
                Transform l = Child(p, "Rolling lemon", a); l.gameObject.layer = 2; Fruit(l, a, q * Quaternion.Euler(0f, 90f + side * 5f, 0f)); foreach (Transform part in l.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = false; var ball = l.gameObject.AddComponent<SphereCollider>(); ball.isTrigger = true; ball.radius = 2.5f;
                _l.Set(l.gameObject.AddComponent<Patroller>(), ("way", new[] { In(a), In(b), In(c), In(e) }), ("end", Patroller.End.StartsOver), ("speed", 15f), ("wait", 0.5f), ("phase", phase), ("rolls", 2.3f), ("stops", false), ("damage", 7f), ("push", 11f), ("lift", 5f), ("again", 0.8f), ("hit", new Object[] { Sound("Hook_Thud_02") }), ("words", "Lemons! Somebody tipped the crate. Jump them, or keep to the side."));
            }
            // where they come from and where they end
            Lay(pile, "Cardboard_Box_04", At(x0, edge + (run + 34f) / size, 0f), q.eulerAngles.y + 180f, 0.92f, V(90f, 0f, 0f)); Bounds crate = Lay(pile, "TSP_Store_Box_02A", At(1.0f, 0.5f, top), q.eulerAngles.y + 4f, 30f); Transform lies2 = Child(p, "Lemons lying about", foot);
            foreach (var (x, z, h, t) in new[] { (0.98f, 0.56f, top + 7.2f, 20f), (1.02f, 0.4f, top + 7.4f, 110f), (0.33f, 0.86f, top + 2.2f, 60f), (0.95f, -0.2f, top + 2.2f, 150f), (0.05f, 1.6f, 2.4f, 80f), (1.35f, 0.4f, 2.4f, 10f) }) Fruit(lies2, At(x, z, h), Quaternion.Euler(0f, t, 0f));

            // on the counter: what was spilled, the jar with its wasps, the last cup
            Physics.SyncTransforms(); GameObject spill = Trap(p, "SodaSpill", At(x0, 0.16f, top + 0.05f), q.eulerAngles.y, 0.82f); spill.name = "Spilled lemonade"; Material juice = Plain("Lemonade", 1f, 0.86f, 0.3f, 0.92f); foreach (Renderer r in spill.GetComponentsInChildren<Renderer>()) if (!(r is ParticleSystemRenderer)) r.sharedMaterials = r.sharedMaterials.Select(_ => juice).ToArray();
            foreach (var (m, x, z, t, k) in new[] { ("TSP_Jar_01D", 0.55f, -0.36f, 30f, 40f), ("TSP_Paper_Cup_01A", 0.33f, -0.46f, 0f, 30f), ("TSP_Paper_Cup_01B", 0.92f, -0.5f, 0f, 30f), ("TSP_Paper_Cup_01C", 0.3f, -0.66f, 0f, 30f), ("TSP_Paper_Cup_02A", 0.95f, -0.72f, 0f, 30f), ("TSP_Paper_Cup_01A", 0.95f, 0.75f, 0f, 30f) }) Lay(pile, m, At(x, z, top), yaw + t, k);
            GameObject bees = Trap(p, "Bees", At(0.5f, -0.34f, top + 13f), 0f); bees.name = "Wasps at the jar"; Goal(p, "street-lemon", At(x0, -0.8f, top + 2.6f)); Coins(p, At(x0, 0.4f, top + 1.5f), At(0.38f, -0.1f, top + 1.5f), At(x0, -0.6f, top + 1.5f));
            Card(p, "50c", At(1.08f, -0.35f, top - 9f), yaw + 180f, 15f, 7.5f, Price(3)); Lay(pile, "TSP_Lounge_Chair_01A", On(i, -26f, 66f + nearer), yaw + 190f, 34f); Lay(pile, "TSP_Lounge_Chair_01B", On(i, 18f, 62f + nearer), yaw + 160f, 34f); Lay(pile, "TSP_Umbrella_01A", On(i, -4f, 58f + nearer) + Vector3.down * 3f, yaw, 34f);
            pile.Make(p, "The stand", "Street/Lemonade", foot, true); Back(p, "lemonade", low + V(0f, 5f, 0f) + dir * -16f, V(40f, 12f, 40f), low + dir * -18f + Vector3.up * 0.4f, Quaternion.LookRotation(-Vector3.ProjectOnPlane(along, Vector3.up)).eulerAngles.y);
            _l.Say($"lemonade: counter at {high.y:F0} over {ground:F0}, the plank is {len:F0} long and rises {Mathf.Asin((high.y - low.y) / Vector3.Distance(high, low)) * Mathf.Rad2Deg:F0} degrees");
        }

        // ---------- Number 13: the dog ----------

        internal const string DogPath = "Assets/_Game/Prefabs/Dangers/Dog.prefab";

        /// <summary>The dog as a BigAnimal: the pack's husky, 27 high (the cat is 14), moved by the cat's own body script.</summary>
        internal static GameObject MakeDog(MiniGameLanding l)
        {
            const float tall = 27f; var g = new GameObject("Dog"); var c = g.AddComponent<CharacterController>(); c.height = 23f; c.radius = 7.4f; c.center = new Vector3(0f, 11.8f, 0f); c.stepOffset = 4f; c.slopeLimit = 50f; c.skinWidth = 0.4f; Transform look = new GameObject("Look").transform; look.SetParent(g.transform, false);
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ithappy/Animals_FREE/Prefabs/Dog_001.prefab"); var m = (GameObject)PrefabUtility.InstantiatePrefab(pf, look); PrefabUtility.UnpackPrefabInstance(m, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            for (int round = 0; round < 4; round++) foreach (MonoBehaviour b in m.GetComponentsInChildren<MonoBehaviour>(true)) if (b != null) Object.DestroyImmediate(b);   // the pack's own mover
            foreach (Collider q in m.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(q); foreach (Rigidbody q in m.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(q);
            m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; m.transform.localScale *= tall / Seen(m).size.y; Bounds z = Seen(m); m.transform.position += Vector3.up * -z.min.y; Animator an = m.GetComponentInChildren<Animator>(); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var zs = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Dangers/Cat.prefab").GetComponentsInChildren<ParticleSystem>(true).Select(s => PrefabUtility.GetCorrespondingObjectFromOriginalSource(s.gameObject)).FirstOrDefault(); GameObject zzz = null; if (zs != null) { zzz = (GameObject)PrefabUtility.InstantiatePrefab(zs, g.transform); zzz.name = "Zzz"; zzz.transform.localPosition = new Vector3(0f, 21f, 13f); zzz.transform.localScale = Vector3.one * 14f; }
            var a = g.AddComponent<BigAnimal>();
            l.Set(a, ("animator", an), ("look", look), ("zzz", zzz), ("sleepsLow", 9f), ("hearsRun", 84f), ("hearsWalk", 44f), ("hearsSneak", 14f), ("leash", 86f), ("walk", 11f), ("run", 12.6f), ("turn", 240f), ("walkStride", 15.6f), ("runStride", 66f), ("leastStep", 0.45f), ("ears", 0.8f), ("loses", 3f), ("leapsFrom", 21f), ("crouch", 0.6f), ("leapSeconds", 0.45f), ("high", 6f), ("reach", 8f), ("rests", 1.7f),
                ("damage", 22f), ("push", 18f), ("lift", 9f), ("again", 1.6f), ("words", "A DOG! Ten times my size. Its chain is long, but not that long!"), ("prompt", "Stroke the dog"), ("calmWords", "Good dog! It will let toys be for a while."), ("calmSeconds", 90f), ("light", true),
                ("notices", Own("Dog_Growl")), ("chases", Own("Dog_Bark")), ("leaps", Own("Dog_Bark")), ("calm", Own("Dog_Pant")), ("hit", Own("Dog_Bark")));
            var body = g.AddComponent<AnimalBody>(); l.Set(body, ("kind", AnimalBody.Kind.Dog), ("look", look), ("sleepsLow", 4.7f), ("crouchesLow", 3f), ("size", 1.92f), ("side", -1f));
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(g, DogPath); Object.DestroyImmediate(g); l.Say($"the dog: {z.size:F1} at this size"); return saved;
        }

        private static void Dog(Transform p)
        {
            const int i = 3; float yaw = Homes[i].yaw; GameObject dogs = MakeDog(_l); if (dogs == null) throw new Exception("no dog");
            float Floor(float right, float out_) { Vector3 q = On(i, right, out_); return Physics.Raycast(q + Vector3.up * 40f, Vector3.down, out RaycastHit h, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? h.point.y : q.y; }
            Vector3 On2(float right, float out_, float up = 0f) => By(i, right, out_, Floor(right, out_) + up);

            // the kennel in the corner by the house, its door to the street: found by looking into it from all four sides
            const float size = 42f; GameObject pf = MeshPile.Prefab("TFP_Dog_House_01A"); Vector3 foot = On2(74f, -58f); var try_ = new MeshPile(_k.Worn); try_.Add(pf, Matrix4x4.Scale(Vector3.one * size)); GameObject test = try_.Make(p, "Kennel (looked into)", "Street/KennelTest", Vector3.zero, true); Physics.SyncTransforms(); float open = 0f, deep = 0f;
            for (int side = 0; side < 4; side++) { Vector3 way = Dir(side * 90f); if (test.GetComponent<MeshCollider>().Raycast(new Ray(Vector3.up * (size * 0.32f) + way * size * 1.5f, -way), out RaycastHit h, size * 3f) && h.distance > deep) { deep = h.distance; open = side * 90f; } }
            Object.DestroyImmediate(test); AssetDatabase.DeleteAsset(MeshPile.Folder + "Street/KennelTest.asset"); deep -= size * 0.85f; _l.Say($"the kennel's door is at {open:F0} degrees, it goes {deep:F0} in");
            var pile = new MeshPile(Wears); Bounds k = Lay(pile, "TFP_Dog_House_01A", foot, yaw + 180f - open, size);

            // its things
            Vector3 home = On2(66f, 4f), door = foot - Toward(yaw) * (k.extents.magnitude * 0.42f); Lay(pile, "TFP_Kitchen_Bowl_01A", On2(98f, -26f), 0f, 70f); Lay(pile, "TFP_Kitchen_Bowl_01B", On2(103f, -8f), 40f, 66f); Lay(pile, "TSP_Rug_02B", On2(66f, 4f), yaw + 84f, 26f); Material bone = Plain("Bone", 0.93f, 0.9f, 0.8f); foreach (var (right, out_, t) in new[] { (34f, 24f, 30f), (18f, 62f, 130f) }) { Vector3 a = On2(right, out_, 1.6f), b = Dir(t); Rod(p, "Bone", a - b * 5f, a + b * 5f, 1.8f, bone); foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) Ball(p, "Knuckle", a + b * (5.2f * s) + Vector3.Cross(Vector3.up, b) * (1.1f * e), 2.9f, bone); }
            Ball(p, "Its ball", On2(6f, 38f, 3.4f), 6.8f, Plain("Ball", 0.75f, 0.9f, 0.2f, 0.1f)); pile.Make(p, "The kennel", "Street/Kennel", foot, true); Card(p, "Good dog", On2(18f, 104f, 26f), yaw + 180f, 30f, 21f, Paper("Sign_Dog", "Sign_Dog", false), 28f);

            // its floor lies as high as a toy jumps, and a jump is loud: an old board leads up to the door
            Vector3 sill = foot - Toward(yaw) * 21.4f, lawn = foot - Toward(yaw) * 33f; sill.y = foot.y + 1.95f; lawn.y = GroundAt(lawn.x, lawn.z) - 0.05f; Quaternion leans = Quaternion.LookRotation(lawn - sill); float along = Vector3.Distance(sill, lawn); Material plank = Plain("Board", 0.74f, 0.54f, 0.33f, 0.12f), bar = Plain("Lath", 0.5f, 0.34f, 0.2f, 0.1f);
            Shape(PrimitiveType.Cube, p, "Board to the door", (sill + lawn) * 0.5f - leans * Vector3.up * 0.4f, leans, V(10.4f, 0.8f, along + 0.8f), plank, true); foreach (float at in new[] { 0.2f, 0.5f, 0.8f }) Shape(PrimitiveType.Cube, p, "Bar", Vector3.Lerp(sill, lawn, at) + leans * Vector3.up * 0.06f, leans, V(9.4f, 0.24f, 0.7f), bar, false);

            // the dog on its chain
            var dog = (GameObject)PrefabUtility.InstantiatePrefab(dogs, p); dog.name = "The dog"; dog.transform.SetPositionAndRotation(home + Vector3.up * 0.4f, Quaternion.Euler(0f, yaw + 214f, 0f)); Transform ring = Child(p, "Ring on the kennel", foot - Toward(yaw) * (k.extents.z * 0.96f) + Vector3.up * 5f + Vector3.Cross(Vector3.up, Toward(yaw)) * 14f), neck = dog.GetComponentsInChildren<Transform>().First(q => q.name == "spine.007"); Ring(p, ring.position, 2.4f, Toward(yaw), _iron); Cord(p, "Chain", ring, neck, 0.8f, _iron);

            // past it, into its own house
            Vector3 inside = foot + Toward(yaw) * Mathf.Clamp(deep * 0.12f, 0f, 6f); inside.y = foot.y + 3f; Goal(p, "street-dog", deep > size * 0.35f ? inside : foot + Toward(yaw) * (k.extents.z + 9f) + Vector3.up * 2.8f); Coins(p, On2(40f, -34f, 1.4f), On2(48f, -46f, 1.4f), On2(56f, -36f, 1.4f));
            Back(p, "dog", On2(20f, 128f, 5f), V(50f, 12f, 50f), On2(20f, 130f, 0.4f), yaw);
        }

        // ---------- what stands about in front of houses ----------

        private static void About(Transform p)
        {
            var pile = new MeshPile(Wears); void Put(string m, Vector3 at, float yaw, float size) => Lay(pile, m, at, yaw, size); float Y(int i) => Homes[i].yaw; void By2(int i, string m, float right, float out_, float yaw, float size = 34f) => Lay(pile, m, On(i, right, out_), Y(i) + yaw, size);
            foreach (float y in new[] { 9f, 58f, 104f, 148f }) Put("TSP_Streetlight_02A", Round(y, 252f, Paved), y, 33f); Put("TSP_Hydrant_01A", Round(61f, 251f, Paved), 20f, 32f); Put("TSP_Streetsign_12A", V(1682f, Paved, 22f), 0f, 34f); Put("TSP_Manhole_Cover_01A", Round(296f, 78f, Asphalt - 1.6f), 15f, 20f);
            foreach (var (i, right, yaw) in new[] { (0, -98f, 6f), (1, -96f, -5f), (2, -84f, 4f), (3, -88f, 8f) }) Put("TSP_Mailbox_01A", By(i, right, 149f + More(i), Paved), Y(i) + 180f + yaw, 33f);
            By2(0, "TSP_Minivan_01A", 128f, 78f, 172f); By2(0, "TSP_Grill_01A", 20f, 70f, 200f); By2(0, "TSP_Lounge_Chair_02A", 52f, 84f, 160f); By2(0, "TSP_Umbrella_01B", 40f, 60f, 0f); By2(1, "TSP_Wheelbarow_01A", 118f, 34f, 70f); By2(1, "TSP_Lawnmower_01A", -128f, 86f, 130f); By2(3, "TSP_Motorcycle_01A", -122f, 40f, 100f); By2(3, "TSP_Bench_01A", -20f, 2f, 90f);
            foreach (var (i, right, front) in new[] { (0, -75f, -2f), (1, -70f, -12f), (2, -66f, -70f), (3, -66f, -38f) })   // stepping stones to every door, a mat before it
            {
                var rng = new System.Random(i * 7 + 3); float R(float a) => ((float)rng.NextDouble() * 2f - 1f) * a; Quaternion d = Quaternion.Euler(0f, Y(i), 0f); Lay(pile, "TSP_Welcome_Rug_01A", On(i, right, front + 14f) + Vector3.up * 0.7f, Y(i) + 180f, 34f);
                for (float o = front + 12f; o < 154f + More(i); o += 24f) { Vector3 q = On(i, right + R(3f), o); Shape(PrimitiveType.Cube, p, "Stepping stone", q + Vector3.up * -0.2f, d * Quaternion.Euler(0f, R(7f), 0f), V(30f + R(3f), 1.8f, 18f + R(2f)), _concrete, true); }
            }
            foreach (var (i, right, out_, m) in new[] { (0, -122f, 22f, "TSP_Flower_Cluster_01A"), (0, -24f, 18f, "TSP_Flower_Cluster_04A"), (1, -122f, 8f, "TSP_Flower_Cluster_03A"), (1, 60f, 6f, "TSP_Flower_Cluster_02A"), (2, -110f, -44f, "TSP_Flower_Cluster_05A"), (3, -112f, -20f, "TSP_Flower_Cluster_06A") }) By2(i, m, right, out_, right, 30f);
            foreach (var (i, right, out_) in new[] { (0, 8f, 12f), (1, -108f, -2f), (3, 24f, -14f) }) By2(i, "TSP_Exterior_Flower_Pot_01A", right, out_, right * 3f, 17f);
            // D-0595: what looks north-west here stood black against the sky (the sun is behind it, and the shade is as dark as the house wants it): a lamp
            // of the garden's kind over the round place, without shadows. The windows show no highlight, or it would stand in every one of them.
            Transform day = Child(p, "Day on the houses", V(M.x + 40f, Level + 230f, M.y + 40f)); var sky = day.gameObject.AddComponent<Light>(); sky.type = LightType.Point; sky.range = 900f; sky.intensity = 60000f; sky.color = new Color(1f, 0.95f, 0.86f); sky.shadows = LightShadows.None;
            pile.Make(p, "Lamps, letterboxes, a car", "Street/About", At(M, Level), true); _l.Say($"things about: {pile.Pieces} pieces");
        }
    }
}
#endif
