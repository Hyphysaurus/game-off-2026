#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShiftJam
{
    /// <summary>The places themselves (see HookPlacesLander.cs). Star titles are PLACEHOLDERS, his to rewrite in Resources/ObjectiveSet.</summary>
    public static partial class HookPlacesLander
    {
        private static Place[] Places() => new[]
        {
            new Place { id = "castle", name = "Playroom: the castle's crane", star = "hook-castle", title = "Storm the shelf", room = "Playroom", build = Castle },
            new Place { id = "fan", name = "Playroom: from the fan to Saturn", star = "hook-saturn", title = "A walk round Saturn", room = "Playroom", build = Fan },
            new Place { id = "study", name = "Study: over the books", star = "hook-books", title = "Over the books", room = "Study", build = Study },
            new Place { id = "ship", name = "Attic: the flying ship", star = "hook-ship", title = "All aboard", room = "Attic", build = Ship },
            new Place { id = "lift", name = "Balcony: the basket rope", star = "hook-lift", title = "Going up", room = "Garden", build = Lift },
            new Place { id = "hats", name = "Front hall: the coat stand", star = "hook-hats", title = "Hats off", room = "Downstairs", build = Hats },
            new Place { id = "tree", name = "Living room: the Christmas tree", star = "hook-tree", title = "Star on top", room = "Downstairs", build = Tree },
            new Place { id = "stove", name = "Kitchen: over the stove", star = "hook-stove", title = "Out of the frying pan", room = "Downstairs", build = Stove },
            new Place { id = "trolley", name = "Garage: the trolley", star = "hook-trolley", title = "End of the line", room = "Garage", build = Trolley },
            new Place { id = "washing", name = "Garden: washing day", star = "hook-washing", title = "Washing day", room = "Garden", build = Washing },
            new Place { id = "dunk", name = "Driveway: slam dunk", star = "hook-dunk", title = "Slam dunk", room = "Garden", build = Dunk },
            new Place { id = "balloon", name = "Fair: the balloon", star = "hook-balloon", title = "Hitch a ride", room = "Garden", build = Balloon },
            new Place { id = "lanterns", name = "Garden: up the lanterns", build = Lanterns },
            new Place { id = "pier", name = "Garden: the sailors' pier", build = Pier },
        };

        internal static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        internal static Vector3 Dir(float yaw) => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        // ---------- where a hook is to be found in the garden (D-0577) ----------

        /// <summary>His "i wasnt sure where to find the hookshot": his save sets out in the garden, and both hooks lay in the house. The toy sailors
        /// whose yacht swims in the pond have one: it lies at the end of their pier, ahead of the garden's checkpoint, among their
        /// barrels and nets. Koi leap over the pier (the water bubbles first). Over it nods a cattail, for the first swing.</summary>
        private static void Pier(Transform p)
        {
            // from the lawn out over the water, laid by hand: never quite straight
            Vector3[] way = { V(455.6f, 0f, 175.6f), V(454.8f, 0f, 182.9f), V(453.4f, 0f, 190.1f), V(452.5f, 0f, 197.4f), V(452.4f, 0f, 204.7f), V(453.1f, 0f, 212f), V(454.3f, 0f, 219.2f) };
            float deck = OnTop(V(way[0].x, -159f, way[0].z)).y + 0.18f;
            float TopOf(GameObject board) { Physics.SyncTransforms(); return board.GetComponentsInChildren<Collider>().Max(c => c.bounds.max.y); }
            GameObject Board(Vector3 at, float yaw, float low)
            {
                GameObject b = Model(p, "Wooden_Pier_1A", V(at.x, deck, at.z), V(0f, yaw, 0f), 1.86f);
                b.transform.position += Vector3.up * (deck - low - TopOf(b)); return b;
            }
            for (int i = 0; i + 1 < way.Length; i++) { Vector3 d = way[i + 1] - way[i]; Board((way[i] + way[i + 1]) * 0.5f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, i % 2 * 0.05f); }
            Board(V(453.6f, 0f, 221.1f), 91f, 0.03f); Board(V(460.9f, 0f, 221.3f), 87f, 0.08f);
            Physics.SyncTransforms();

            // the sailors' things, where they would be: the mooring post by the water, what comes off the boat stacked behind it
            Vector3 OnDeck(float x, float z) => V(x, deck, z);
            Model(p, "TAI_Pier_Bollard_02A", OnDeck(451.4f, 222.3f), V(0f, 20f, 0f), 1.15f);
            Model(p, "TAI_Wood_Barrel_01A", OnDeck(463.4f, 222.5f), V(0f, 35f, 0f), 1.45f);
            Model(p, "TAI_Wood_Barrel_03A", OnDeck(462f, 222.9f), V(0f, 110f, 0f), 1.3f);
            Model(p, "TAI_Wood_Bucket_02A", OnDeck(461.6f, 221.1f), V(0f, -30f, 0f), 1.35f);
            Model(p, "TAI_Fishing_Net_03A", OnDeck(462.9f, 220.3f), V(0f, 64f, 0f), 0.75f, false);
            // a net hung up to dry between two posts, at the back
            Rod(p, "Net post", OnDeck(454.6f, 223.2f) + Vector3.down * 0.4f, OnDeck(454.6f, 223.2f) + Vector3.up * 4.6f, 0.26f, _wood); Rod(p, "Net post", OnDeck(459f, 223.3f) + Vector3.down * 0.4f, OnDeck(459f, 223.3f) + Vector3.up * 4.9f, 0.26f, _wood);
            Model(p, "TAI_Fishing_Net_01A", OnDeck(456.8f, 223.2f) + Vector3.down * 0.35f, V(0f, 0f, 0f), 1.02f, false);

            // their pennant, to be seen over the reeds from the garden's checkpoint
            Vector3 mast = OnDeck(450.5f, 220.6f); Rod(p, "Mast", mast + Vector3.down * 3.5f, mast + Vector3.up * 11f, 0.3f, _wood); Ball(p, "Mast top", mast + Vector3.up * 11.1f, 0.6f, _brass);
            GameObject cloth = Object.Instantiate(Thing("House Homes/Garden/Corner flag").gameObject, p); cloth.name = "Pennant"; cloth.transform.rotation = Quaternion.Euler(0f, 90f, 0f) * cloth.transform.rotation; cloth.transform.localScale *= 2.1f;
            Bounds sail = Seen(cloth); cloth.transform.position += mast + Vector3.up * 10.8f - new Vector3(sail.min.x, sail.max.y, sail.center.z);

            var hook = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/HookPickup.prefab"), p);
            hook.name = "Sailors' grappling hook"; hook.transform.SetPositionAndRotation(OnDeck(456.9f, 221.0f), Quaternion.Euler(0f, 150f, 0f)); hook.transform.localScale = Vector3.one * 1.2f;

            // three koi, each with its own time
            const float water = -163.05f;
            void Koi(float x, float z, float yaw, float every, float phase) { GameObject k = Trap(p, "LeapingKoi", V(x, water, z), yaw); _l.Set(k.GetComponent<LeapingFish>(), ("every", every), ("phase", phase)); }
            Koi(453f, 193.6f, 88f, 4.1f, 0.05f); Koi(452.4f, 202.6f, 96f, 3.5f, 0.55f); Koi(453f, 211.6f, 84f, 4.6f, 0.3f);

            // the cattail that leans over the end of the pier: the first thing to swing from
            Transform reed = Thing("Environment/Zones/R0_Outside/Grounds (D-0280)/Pond").Cast<Transform>().Where(t => t.name.Contains("Reed")).OrderBy(t => (Seen(t.gameObject).center - V(476f, -140f, 203f)).sqrMagnitude).First();
            GameObjectUtility.SetStaticEditorFlags(reed.gameObject, 0);
            MeshFilter leaf = reed.GetComponentInChildren<MeshFilter>(); Vector3 tip = leaf.sharedMesh.vertices.Select(v => leaf.transform.TransformPoint(v)).OrderByDescending(v => v.y).First();
            HookSpot swing = Spot(On(reed, "pier", tip + Vector3.down * 3.2f), "The cattail", tip + Vector3.down * 3.2f, 82f, 33f);   // a long rope: the toy hangs low, letting go hurts nobody
            _l.Set(swing, ("leans", reed), ("lean", 7f));
            _l.Say($"pier: deck at {deck:F2}, cattail {reed.name} at {reed.position:F0}, its head {tip:F0}");
        }

        // ---------- the house ----------

        /// <summary>Where the knights left the hook: their crane on the keep swings the toy over the wall, a loop on the shelf's top board
        /// hauls it up. A Tan Splinter soldier holds the keep, another the shelf in front of the star.</summary>
        private static void Castle(Transform p)
        {
            GameObject crane = Model(p, "crane_001", OnTop(V(515f, 8.3f, -250f)), V(0f, 0f, 0f), 7.5f);   // its hook hangs outside the wall, over where the hook lies
            Bounds hook = Seen(crane.GetComponentsInChildren<Transform>().First(t => t.name.StartsWith("crane_hook")).gameObject);
            var at = V(hook.center.x, hook.min.y, hook.center.z);
            Ring(p, at + Vector3.down, 1.15f, Vector3.forward);
            Spot(p, "The crane's hook", at + Vector3.down * 1.9f, 72f, 5f);

            Vector3 edge = V(562f, 40.4f, -279.5f), land = V(562f, 40.9f, -286.5f);
            Box(p, "Plate", edge + V(0f, 0f, 0.3f), V(2.6f, 1.5f, 0.5f), _brass);
            Ring(p, edge + V(0f, -1.7f, 0.7f), 1.35f, Vector3.forward);
            Model(p, "TAI_Rope_07A", edge + V(0f, -2.6f, 0.8f), V(0f, 25f, 0f), 3.2f, false);
            Up(p, "The loop on the shelf", edge + V(0f, -1.7f, 0.8f), land, 86f);

            Trap(p, "TanGuard", OnTop(V(526.8f, 8.3f, -256.8f)), 250f);
            Trap(p, "TanGuard", OnTop(V(589f, 41f, -287f)), 270f);
            Star(p, "hook-castle", V(601f, 43.4f, -290f));
            for (int i = 1; i <= 4; i++) { float t = i / 5f; Coins(p, Vector3.Lerp(at + Vector3.down * 6f, land + Vector3.up * 1.5f, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 4f)); }
        }

        /// <summary>From the top of the raceway onto a blade of the ceiling fan, a merry-go-round when it runs (it slows down under the toy);
        /// from there across to the planet lamp, onto Saturn's ring, and round it. Nothing under it but ninety units of air.</summary>
        private static void Fan(Transform p)
        {
            Transform blades = Thing("Environment/Zones/R3_Playroom/CeilingFan/Fan_01_Propeller");
            Transform on = On(blades, "fan", blades.position);
            var holds = new HookSpot[3];
            for (int i = 0; i < 3; i++)
            {
                Vector3 way = Dir(i * 120f), at = V(blades.position.x, 91.4f, blades.position.z) + way * 35f;
                Rod(on, "Cord", at, at + Vector3.down * 3f, 0.3f, _cord);
                Ring(on, at + Vector3.down * 4.3f, 1.35f, way);
                holds[i] = Spot(on, "Blade " + (i + 1), at + Vector3.down * 5.4f, 90f, 12f);
            }
            var turns = on.gameObject.AddComponent<HookFan>();
            _l.Set(turns, ("fan", blades.GetComponentInParent<Reactor>()), ("blades", holds));

            Rod(p, "Cord", V(387.6f, 89.4f, -40f), V(389.2f, 87.6f, -40f), 0.3f, _cord);
            Ring(p, V(389.3f, 86.3f, -40f), 1.35f, Vector3.forward);
            Up(p, "Saturn's ring", V(389.3f, 86.3f, -40f), V(385.3f, 89.8f, -40f), 114f);
            Star(p, "hook-saturn", V(353.4f, 97.3f, -40f));
            foreach (float a in new[] { 30f, 58f, 86f, 114f, 142f }) Coins(p, OnTop(V(370f + 15.6f * Mathf.Cos(a * Mathf.Deg2Rad), 94f, -40f - 15.6f * Mathf.Sin(a * Mathf.Deg2Rad))) + Vector3.up * 1.2f);
        }

        /// <summary>The lamps' pull cords, one after the other above the desk and the rug, then up onto the bookcases. A maths book lies open up
        /// there and shuts on whoever walks across it; past the globe there is just room to squeeze by.</summary>
        private static void Study(Transform p)
        {
            foreach (float x in new[] { -78f, 26f, 128f, 226f })
            {
                Rod(p, "Pull cord", V(x, 89.4f, -262f), V(x, 84.8f, -262f), 0.26f, _cord);
                Ring(p, V(x, 83.5f, -262f), 1.35f, Vector3.right);
                Spot(p, "Lamp cord", V(x, 82.4f, -262f), 112f, 22f);
            }
            Box(p, "Bookmark", V(131f, 89.6f, -225.3f), V(2.2f, 5.2f, 0.25f), Mat("BaubleRed"));
            Ring(p, V(131f, 85.9f, -225.5f), 1.35f, Vector3.forward);
            Up(p, "The bookmark on the bookcase", V(131f, 85.9f, -225.8f), V(131f, 92f, -217f), 88f);
            Trap(p, "MathsBook", OnTop(V(107f, 92f, -214f)), 0f, 0.62f);
            Star(p, "hook-books", V(60.5f, 94.6f, -213.5f));
            Coins(p, V(126f, 93.3f, -214f), V(121f, 93.3f, -214f), V(92f, 93.3f, -204.4f), V(87f, 93.3f, -204.4f), V(82f, 93.3f, -204.4f), V(70f, 93.3f, -213f));
        }

        /// <summary>A pirates' ship on threads from the rafters, too high for anything but the hook: up by its anchor onto the deck, then the crow's
        /// nest. Bats live round the mast.</summary>
        private static void Ship(Transform p)
        {
            GameObject ship = Model(p, "TAI_Shipwreck_01B", V(150f, 157f, -262f), V(0f, 90f, 0f), 2f);
            Bounds b = Seen(ship);
            foreach (float x in new[] { b.min.x + 5f, b.max.x - 6f }) foreach (float z in new[] { -5f, 5f }) Rod(p, "Thread", V(x, b.min.y + 8f, b.center.z + z), V(x, 219f - Mathf.Abs(b.center.z + z + 266f) * 0.72f, b.center.z + z), 0.22f, _cord);
            // the anchor over the bow, and the way up it
            Vector3 bow = V(b.max.x + 2.6f, b.min.y + 0.4f, -262f);
            Rod(p, "Anchor chain", V(b.max.x - 1.2f, b.min.y + 12f, -262f), bow, 0.4f, _iron);
            Model(p, "TAI_Anchor_01A", bow + Vector3.down * 6.8f, V(0f, 0f, 0f), 2f, false);
            Ring(p, bow + Vector3.down * 0.6f, 1.25f, Vector3.forward);
            Up(p, "The anchor", bow + Vector3.down * 0.8f, V(b.max.x - 5.5f, b.min.y + 12f, -262f), 84f);
            // the crow's nest
            Vector3 nest = OnTop(V(146.6f, 186.2f, -262f)); Rod(p, "Nest cord", nest + V(2.6f, 0f, 0f), nest + V(4.4f, -1.6f, 0f), 0.3f, _cord);
            Ring(p, nest + V(4.5f, -2.9f, 0f), 1.25f, Vector3.forward);
            Up(p, "The crow's nest", nest + V(4.6f, -3f, 0f), nest, 70f);
            Star(p, "hook-ship", nest + V(0f, 2.6f, 0f));
            Coins(p, V(163f, 165.2f, -262f), V(159f, 165.2f, -261f), V(155f, 165.2f, -264.5f), V(151f, 165.2f, -265f), V(141f, 165.2f, -262f));
            Trap(p, "Bats", V(b.center.x - 6f, b.max.y - 3f, b.center.z), 0f);
        }

        /// <summary>The kid's basket rope on the balcony: hold on to the ring down on the lawn and the bucket of sand hauls you up the front of the
        /// house, past the wasps' nest under the balcony; at the top it swings in and lets go.</summary>
        private static void Lift(Transform p)
        {
            const float x = 96f, z = 211f, side = 3.2f; var nest = Tint("WaspNest", new Color(0.72f, 0.62f, 0.45f));
            Box(p, "Post", V(x, 18.5f, 200.5f), V(2.4f, 33f, 2.4f), _wood, true);
            Box(p, "Arm", V(x, 34.6f, 206f), V(2.2f, 2.2f, 14f), _wood);
            Rod(p, "Brace", V(x, 23f, 201.5f), V(x, 34f, 209.5f), 1.3f, _wood);
            GameObject wheel = Shape(PrimitiveType.Cylinder, p, "Pulley", V(x, 31f, z), Quaternion.Euler(90f, 0f, 0f), V(side * 2f, 0.55f, side * 2f), _iron, false);
            Rod(p, "Axle", V(x, 31f, z - 1.6f), V(x, 31f, z + 1.2f), 0.7f, _brass); Box(p, "Strap", V(x, 33f, z - 1.2f), V(0.9f, 4.4f, 0.4f), _iron);

            var top = Child(p, "Rope from", V(x + side, 31f, z)); var over = Child(p, "Bucket from", V(x - side, 31f, z));
            var ring = Child(p, "Basket ring", V(x + side, -146f, z));
            Rod(ring, "Handle", V(x + side - 1.9f, -146f, z), V(x + side + 1.9f, -146f, z), 0.6f, _wood);
            Ring(ring, V(x + side, -147.6f, z), 1.5f, Vector3.forward);
            HookSpot spot = Spot(ring, "The basket ring", V(x + side, -148.8f, z), 74f, 6f);
            Cord(p, "Rope", top, ring, 0.34f, _cord);
            var bucket = Child(p, "Bucket", V(x - side, 21f, z));
            Model(bucket, "TAI_Wood_Bucket_01A", V(x - side, 15.6f, z), V(0f, 0f, 0f), 7.4f, false);
            Ball(bucket, "Sand", V(x - side, 18.4f, z), 4.2f, Tint("Sand", new Color(0.86f, 0.73f, 0.45f)));
            Cord(p, "Bucket rope", over, bucket, 0.34f, _cord);
            var ride = Child(p, "Ride", Vector3.zero).gameObject.AddComponent<HookRide>();
            Way(ride, V(x + side, -146f, z), V(x + side, 15f, z), V(x, 15f, 201f));
            _l.Set(ride, ("spot", spot), ("carriage", ring), ("speed", 28f), ("after", 0.4f), ("gathers", 1f), ("brakes", 12f), ("freesAtEnd", true), ("throws", V(0f, 7f, -11f)), ("backAfter", 2f), ("backSpeed", 34f),
                ("counter", bucket), ("wheels", new Object[] { wheel.transform }), ("wheelRadius", side), ("wheelAxle", Vector3.up), ("runs", Sound("Hook_Winch_Loop")), ("loud", 0.45f));

            GameObject home = Ball(p, "Wasps' nest", V(114f, -11.5f, 199f), 9f, nest); home.transform.localScale = V(8f, 12f, 8f);
            Ball(p, "Way in", V(113f, -16f, 201.4f), 1.8f, _iron);
            Trap(p, "Bees", V(113f, -20f, 203f), 0f);
            Star(p, "hook-lift", V(x + side + 3.6f, -62f, z));
            for (int i = 0; i < 6; i++) Coins(p, V(x + side, -126f + i * 14f + (i > 3 ? 18f : 0f), z));
        }

        /// <summary>From peg to peg up the coat stand, which bends under the toy, to the pirates' hat on top. The beret's peg is loose. Mouse traps wait at its foot.</summary>
        private static void Hats(Transform p)
        {
            Transform stand = Thing("Environment/Zones/Downstairs/Furniture/Hanger_001");
            Vector3 foot = V(50f, 0f, 40f); Transform on = On(stand, "hats", stand.position);
            Vector3 peg = foot + Dir(135f) * 11.8f + Vector3.up * -84f;
            Ring(on, peg + V(0f, -2.4f, 0f), 1.5f, Dir(45f));
            HookSpot low = Spot(on, "The lower peg", peg + V(0f, -3.7f, 0f), 106f, 14f); _l.Set(low, ("leans", stand), ("lean", 3.2f));

            Transform beret = Child(on, "Beret", foot + Dir(45f) * 18f + Vector3.up * -65f);
            Wear(beret, "Hat_002", beret.position + Vector3.down * 0.5f, V(0f, 30f, 14f), 19f);
            Ring(beret, beret.position + V(0f, -6.6f, 0f), 1.3f, Dir(45f));
            HookSpot loose = Spot(beret, "The loose peg", beret.position + V(0f, -7.8f, 0f), 84f, 9f); GivesWay(loose, beret, 1.7f, 4f);
            Wear(on, "Hat_029", foot + Dir(225f) * 13f + Vector3.up * -84f, V(0f, 200f, 16f), 19f);

            GameObject hat = Model(on, "TAI_Hat_01A", foot + Vector3.up * -69.5f, V(0f, 135f, 0f), 58f);
            Bounds b = Seen(hat); Vector3 brim = foot + Dir(90f) * 12f + Vector3.up * (b.min.y + 1f);   // the side the loose peg looks at
            Ring(on, brim + Vector3.down * 1.6f, 1.35f, Dir(0f));
            HookSpot up = Up(on, "The pirates' hat", brim + Vector3.down * 1.8f, V(50f, b.max.y + 0.3f, 40f), 84f); _l.Set(up, ("leans", stand), ("lean", 2.2f));
            Star(p, "hook-hats", V(50f, b.max.y + 3f, 40f));
            Trap(p, "MouseTrap", OnTop(V(38f, -159f, 13f)), 60f); Trap(p, "MouseTrap", OnTop(V(80f, -159f, 30f)), -30f);
        }

        /// <summary>The tree gets its decorations, and they are the way up: candy canes hold, glass baubles come off after two seconds. Round and up, to the
        /// star on top.</summary>
        private static void Tree(Transform p)
        {
            Transform tree = Thing("Environment/Zones/Downstairs/Furniture/Christmass_tree_indoor_001");
            if (tree.localScale.x * 1f > 0f && tree.lossyScale.x > 45f) tree.localScale *= 43.3f / tree.lossyScale.x;   // a tenth smaller: with its star it would not fit under the ceiling
            Physics.SyncTransforms();
            Model(p, "Christmass_tree_indoor_001_toys", tree.position, tree.eulerAngles, 43.3f, false);
            Vector3 mid = V(75f, 0f, -100.4f);
            void Cane(float yaw, float out_, float y, float rope = 9f)
            {
                Vector3 at = mid + Dir(yaw) * out_ + Vector3.up * y;
                Rod(p, "Twig", mid + Dir(yaw) * (out_ - 5.5f) + Vector3.up * (y + 0.2f), at + Dir(yaw) * 2.2f + Vector3.up * 0.4f, 0.6f, _wood);
                Model(p, "Shugar_cane_002", at + Dir(yaw) * 2.2f + Vector3.down * 11.4f, V(0f, yaw + 180f, 0f), 4.2f, false);
                Spot(p, "Candy cane", at + Dir(yaw) * 2.4f + Vector3.up * 1.2f, 80f, rope);
            }
            void Bauble(float yaw, float out_, float y, string colour)
            {
                Vector3 at = mid + Dir(yaw) * (out_ + 2.6f) + Vector3.up * y; Transform t = Child(p, "Bauble", at);
                Rod(t, "Twig", mid + Dir(yaw) * (out_ - 5f) + Vector3.up * (y + 0.6f), at + Dir(yaw) * 0.6f, 0.55f, _wood);
                Transform glass = Child(t, "Glass", at);
                Rod(glass, "Thread", at, at + Vector3.down * 1.8f, 0.16f, _brass);
                Ball(glass, "Ball", at + Vector3.down * 5f, 5.6f, Mat(colour)); Shape(PrimitiveType.Cylinder, glass, "Cap", at + Vector3.down * 2.1f, Quaternion.identity, V(1.7f, 0.45f, 1.7f), _brass, false);
                Ring(glass, at + Vector3.down * 8.9f, 1.15f, Dir(yaw));
                GivesWay(Spot(glass, "Bauble", at + Vector3.down * 9.8f, 80f, 5f), glass, 2.1f, 3.5f);
            }
            // round the lower branches, out to a cane on a ribbon from the ceiling (from under the upper branches nothing on them can be seen), and back in above them
            Cane(150f, 29f, -112f); Bauble(107f, 29f, -112f, "BaubleRed"); Cane(62f, 29f, -112f);
            Vector3 out1 = mid + Dir(45f) * 38f + Vector3.up * -92f;
            Rod(p, "Ribbon", out1 + Vector3.down * 0.4f, V(out1.x, -30.4f, out1.z), 0.3f, Mat("BaubleRed")); Model(p, "Shugar_cane_002", out1 + Vector3.down * 11.8f, V(0f, 135f, 0f), 4.2f, false); Spot(p, "Candy cane on a ribbon", out1 + Vector3.up * 0.8f, 80f, 9f);
            Bauble(95f, 20.5f, -83.5f, "BaubleGold"); Cane(140f, 20.5f, -83.5f, 6f); Bauble(20f, 29f, -112f, "BaubleBlue");
            Spot(p, "The star", V(79.5f, -46.5f, -99f), 70f, 2.5f);
            var goal = new GameObject("Goal").transform; goal.SetParent(p, false);
            Star(goal, "hook-tree", V(76f, -46f, -100f)); Wide(goal, 8f, false);
            foreach (var (name, at, yaw, size) in new[] { ("Present_002", V(121f, -160f, -112f), 20f, 7.5f), ("Present_005", V(113f, -160f, -141f), -30f, 13f), ("Present_004", V(151f, -160f, -96f), 60f, 11f), ("Present_006", V(84f, -160f, -152f), 10f, 12f) })
            {
                Vector3 on = OnTop(at + Vector3.up); if (Physics.CheckBox(on + Vector3.up * 6f, V(6f, 5f, 6f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) { _l.Say("no room for " + name + " at " + at.ToString("F0")); continue; }
                Model(p, name, on, V(0f, yaw, 0f), size);
            }
        }

        /// <summary>Along the kitchen counter by the cupboards' knobs: over the sink, over the hot plates and the kettle, which whistles and blows, to the top of the fridge.</summary>
        private static void Stove(Transform p)
        {
            Spot(p, "First cupboard's knob", V(652.4f, -70.2f, -61.3f), 86f, 14f);
            Chained(p, V(655f, -30.6f, -110f), -66f, "The bucket over the sink");
            Model(p, "bucket_001", V(655f, -64.5f, -110f), Vector3.zero, 16f, false); Model(p, "Plants_05", V(655f, -61f, -110f), V(0f, -90f, 0f), 62f, false);
            Spot(p, "Second cupboard's knob", V(652.4f, -70.2f, -157f), 86f, 14f); Spot(p, "Second cupboard's other knob", V(652.4f, -70.2f, -167f), 86f, 14f);
            Chained(p, V(657.5f, -30.6f, -212f), -64f, "The chain over the stove");
            Model(p, "Utensils_001", V(679.4f, -79f, -212f), V(0f, -90f, 0f), 74f, false);
            Spot(p, "Third cupboard's knob", V(652.4f, -70.2f, -257f), 86f, 14f);
            // on the side that looks along the counter: the doors stick out further than a ring on the front would
            Box(p, "Magnet", V(664f, -86.6f, -291.3f), V(4.4f, 4.4f, 0.7f), Mat("BaubleRed")); Ring(p, V(664f, -90f, -290.5f), 1.35f, Vector3.forward);
            Up(p, "The magnet on the fridge", V(664f, -90f, -290f), V(664f, -83f, -299f), 86f);
            Star(p, "hook-stove", V(668f, -80.4f, -319f));

            Underfoot fire = AssetDatabase.LoadAssetAtPath<GameObject>(Dangers + "Fire.prefab").GetComponentInChildren<Underfoot>(true);
            foreach (float z in new[] { -204f, -220f })
            {
                GameObject plate = Shape(PrimitiveType.Cylinder, p, "Hot plate", V(657.5f, -112.5f, z), Quaternion.identity, V(9f, 0.12f, 9f), Mat("HotPlate"), false);
                var glow = plate.AddComponent<Light>(); glow.type = LightType.Point; glow.color = new Color(1f, 0.35f, 0.1f); glow.range = 26f; glow.intensity = 14f; glow.shadows = LightShadows.None;
                var hot = Child(p, "Hot", V(657.5f, -110.6f, z)).gameObject; hot.layer = 2; var box = hot.AddComponent<BoxCollider>(); box.isTrigger = true; box.size = V(11f, 3f, 11f);
                EditorUtility.CopySerialized(fire, hot.AddComponent<Underfoot>());
            }
            // the kettle: it whistles, then blows straight up
            var steam = Child(p, "Kettle steam", V(660.5f, -96f, -219f)).gameObject; steam.layer = 2; var up = steam.AddComponent<BoxCollider>(); up.isTrigger = true; up.size = V(10f, 28f, 11f); up.center = V(0f, 14f, 0f);
            var trap = steam.AddComponent<SnapTrap>(); EditorUtility.CopySerialized(AssetDatabase.LoadAssetAtPath<GameObject>(Dangers + "MathsBook.prefab").GetComponentInChildren<SnapTrap>(true), trap);
            _l.Set(trap, ("arm", null), ("heap", null), ("damage", 8f), ("push", 9f), ("lift", 11f), ("words", "The kettle! It is boiling!"), ("warn", 0.9f), ("strikeSeconds", 0.15f), ("hold", 1.1f), ("back", 0.6f), ("byItself", 3.4f), ("throws", V(-1f, 0f, 0f)),
                ("dust", Steam(steam.transform)), ("warning", new Object[0]), ("clap", Sounds("Hook_Fire_Whoosh")));
        }

        /// <summary>A chain hoist runs along a beam under the garage's ceiling, all the way over cars, oil and concrete. Two paint pots swing across its way.
        /// At the end, over to the big hook of the tool rack.</summary>
        private static void Trolley(Transform p)
        {
            const float x = -10f;
            Box(p, "Beam", V(x, -45.6f, -4f), V(2.8f, 3.4f, 216f), _iron, true);
            foreach (float z in new[] { -100f, -36f, 28f, 92f }) { Rod(p, "Hanger", V(x, -44f, z), V(x, -30.8f, z), 0.8f, _iron); Box(p, "Clamp", V(x, -43.6f, z), V(4f, 0.7f, 2.6f), _iron); }
            var car = Child(p, "Trolley", V(x, -49f, -102f));
            Box(car, "Body", V(x, -49f, -102f), V(3.4f, 2f, 6f), Mat("BaubleGold"));
            var wheels = new List<Object>();
            foreach (float dz in new[] { -1.9f, 1.9f }) foreach (float dx in new[] { -2f, 2f }) wheels.Add(Shape(PrimitiveType.Cylinder, car, "Wheel", V(x + dx, -46.9f, -102f + dz), Quaternion.Euler(0f, 0f, 90f), V(2.2f, 0.35f, 2.2f), _brass, false).transform);
            Model(car, "SM_Gen_Prop_Chain_01", V(x, -50f, -102f), Vector3.zero, 3.4f, false);
            Ring(car, V(x, -59f, -102f), 1.6f, Vector3.right);
            HookSpot spot = Spot(car, "The trolley's hook", V(x, -60.3f, -102f), 88f, 13f);
            var ride = Child(p, "Ride", Vector3.zero).gameObject.AddComponent<HookRide>(); Way(ride, V(x, -49f, -102f), V(x, -49f, 70f));
            _l.Set(ride, ("spot", spot), ("carriage", car), ("speed", 34f), ("after", 0.45f), ("gathers", 1.2f), ("brakes", 22f), ("backAfter", 1.8f), ("backSpeed", 26f), ("wheels", wheels.ToArray()), ("wheelRadius", 1.1f), ("wheelAxle", Vector3.up), ("runs", Sound("Hook_Winch_Loop")), ("loud", 0.5f));

            foreach (var (px, z, phase) in new[] { (6f, -34f, 0f), (-26f, 22f, 0.45f) })
            {
                GameObject can = Trap(p, "PaintCanOnRope", V(px, -60f, z), 0f, 1.36f); float top = Seen(can).max.y; can.transform.position += Vector3.up * (-31f - top);
                _l.Set(can.GetComponentInChildren<Swinger>(true), ("degrees", 38f), ("seconds", 3.4f), ("phase", phase));
            }
            Model(p, "SM_Gen_Prop_Hook_01", V(-40f, -59.5f, 120.6f), V(0f, 180f, 0f), 15f, false);
            Ring(p, V(-40f, -61.6f, 117.4f), 1.35f, Vector3.right);
            Up(p, "The big hook on the rack", V(-40f, -61.8f, 117.2f), V(-40f, -56f, 124.6f), 92f);
            Star(p, "hook-trolley", V(-27f, -53.4f, 124.6f));
        }

        // ---------- the garden ----------

        /// <summary>A clothes peg on a third line between the two, from pole to pole through a lane of sheets; two of them flap into the way in the wind, one from each side: the toy leans away on its rope.</summary>
        private static void Washing(Transform p)
        {
            var rope = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Garden/Materials/Garden_Rope.mat"); var pegs = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Garden/Materials/Garden_Peg.mat");
            Rod(p, "Crossbar", V(298.5f, -69.5f, -704f), V(293f, -69.5f, -744f), 2.2f, _wood); Rod(p, "Crossbar", V(650.5f, -69.5f, -704f), V(646.5f, -69.5f, -744f), 2.2f, _wood);
            const int n = 12; var line = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) { float t = i / (float)n; line[i] = V(Mathf.Lerp(296f, 648.5f, t), -70.5f - 6f * Mathf.Sin(t * Mathf.PI), -724f); if (i > 0) Rod(p, "Line", line[i - 1], line[i], 0.42f, rope != null ? rope : _cord); }
            Vector3 from = V(308f, -71.2f, -724f); var peg = Child(p, "Peg", from);
            foreach (float side in new[] { -0.55f, 0.55f }) Box(peg, "Slat", from + V(0f, -1.7f, side), V(1.2f, 6.4f, 0.8f), pegs != null ? pegs : _wood);
            Rod(peg, "Spring", from + V(0f, -0.6f, -1.2f), from + V(0f, -0.6f, 1.2f), 1f, _iron);
            Ring(peg, from + V(0f, -6.2f, 0f), 1.5f, Vector3.forward);
            HookSpot spot = Spot(peg, "The clothes peg", from + V(0f, -7.4f, 0f), 120f, 8f);
            var ride = Child(p, "Ride", Vector3.zero).gameObject.AddComponent<HookRide>();
            var way = new List<Vector3> { from }; for (int i = 1; i < n; i++) way.Add(line[i] + Vector3.down * 0.2f); way.Add(V(636f, -71.4f, -724f)); Way(ride, way.ToArray());
            _l.Set(ride, ("spot", spot), ("carriage", peg), ("speed", 36f), ("after", 0.5f), ("gathers", 1.6f), ("brakes", 30f), ("freesAtEnd", true), ("backAfter", 2f), ("backSpeed", 60f), ("runs", Sound("Hook_Winch_Loop")), ("loud", 0.35f));

            Swinger can = AssetDatabase.LoadAssetAtPath<GameObject>(Dangers + "PaintCanOnRope.prefab").GetComponentInChildren<Swinger>(true); int k = 0;
            foreach (var (x, z) in new[] { (440f, -707.5f), (560f, -740.5f) })
            {
                var sheet = Child(p, "Sheet in the wind", V(x, -71.6f, z)); sheet.gameObject.layer = 2; var arm = Child(sheet, "Arm", sheet.position); arm.gameObject.layer = 2;
                Box(arm, "Cloth", sheet.position + V(0f, -13.5f, 0f), V(23f, 27f, 0.35f), AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Game/Art/Garden/Materials/Garden_Laundry_{1 + k * 2 % 5}.mat"));
                var tip = Child(arm, "Tip", sheet.position + V(0f, -24f, 0f)); tip.gameObject.layer = 2;
                var hit = arm.gameObject.AddComponent<BoxCollider>(); hit.isTrigger = true; hit.center = V(0f, -14f, 0f); hit.size = V(22f, 25f, 2.6f);
                var rb = arm.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
                var s = arm.gameObject.AddComponent<Swinger>(); EditorUtility.CopySerialized(can, s);
                _l.Set(s, ("arm", arm), ("tip", tip), ("axis", Vector3.right), ("degrees", 50f), ("seconds", 4.2f), ("phase", k * 0.37f), ("damage", 4f), ("push", 9f), ("lift", 3f), ("words", "Mind the washing!"));
                k++;
            }
            var goal = Child(p, "Goal", V(628f, -88.5f, -724f)); Star(goal, "hook-washing", V(628f, -88.5f, -724f)); Wide(goal, 6f, true);
            for (int i = 2; i < 11; i++) Coins(p, line[i] + Vector3.down * 17.5f);
        }

        /// <summary>Up onto the backboard by a ring, a step forward, and down through the hoop: the star hangs in the net and a pillow lies below. The ball rolls up and down in front of it.</summary>
        private static void Dunk(Transform p)
        {
            Rod(p, "Cord", V(-133.6f, -99.6f, 90f), V(-135f, -101.4f, 90f), 0.3f, _cord);
            Ring(p, V(-135.2f, -102.8f, 90f), 1.4f, Vector3.forward);
            Up(p, "The ring on the backboard", V(-135.4f, -102.9f, 90f), V(-131.3f, -99.6f, 90f), 84f);
            var goal = Child(p, "Goal", V(-146f, -126.5f, 90f)); Star(goal, "hook-dunk", V(-146f, -126.5f, 90f)); Wide(goal, 4.6f, true);
            Coins(p, V(-146f, -108f, 90f), V(-146f, -114f, 90f));
            var pillow = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Pieces/Traversal/PillowPad.prefab");
            if (pillow != null) { var go = (GameObject)PrefabUtility.InstantiatePrefab(pillow, p); go.transform.position = V(-146f, -160.1f, 90f); go.transform.localScale *= 0.85f; foreach (LaunchPad pad in go.GetComponentsInChildren<LaunchPad>(true)) if (!pad.Side) _l.Set(pad, ("height", 9f), ("softLanding", true)); }

            var soft = Child(p, "Falls softly", V(-146f, -140f, 90f)).gameObject; soft.layer = 2; var air = soft.AddComponent<BoxCollider>(); air.isTrigger = true; air.size = V(17f, 18f, 17f); soft.AddComponent<SoftFall>();

            Transform ball = Thing("Driveway Court/Basketball_Ball_01"); MeshFilter mesh = ball.GetComponentInChildren<MeshFilter>(); float r = Seen(ball.gameObject).extents.y;
            var roll = Child(p, "The ball that rolls", V(-178f, -160.1f + r, 90f)).gameObject; roll.layer = 2;
            var look = Object.Instantiate(mesh.gameObject, roll.transform); look.name = "Ball"; foreach (Component c in look.GetComponentsInChildren<Component>()) if (!(c is Transform) && !(c is MeshFilter) && !(c is MeshRenderer)) Object.DestroyImmediate(c);
            look.transform.localScale = Vector3.one; look.transform.localPosition = Vector3.zero; Bounds seen = Seen(look); look.transform.localScale = Vector3.one * (r / Mathf.Max(0.001f, seen.extents.y)); look.transform.position += roll.transform.position - Seen(look).center;
            var touch = roll.AddComponent<SphereCollider>(); touch.isTrigger = true; touch.radius = r * 0.98f; var rb = roll.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var way = roll.AddComponent<Patroller>(); EditorUtility.CopySerialized(AssetDatabase.LoadAssetAtPath<GameObject>(Dangers + "RockSlide.prefab").GetComponentInChildren<Patroller>(true), way);
            Way(way, V(-178f, -160.1f + r, 60f), V(-181f, -160.1f + r, 92f), V(-178f, -160.1f + r, 126f));
            _l.Set(way, ("end", Patroller.End.TurnsBack), ("speed", 17f), ("wait", 1.1f), ("phase", 0.2f), ("rolls", r), ("damage", 12f), ("push", 12f), ("words", "That ball is as big as a house!"));
        }

        /// <summary>The balloon of the fair goes round now, low over the stalls and high over the flowers: catch the rope under its basket as it comes by. Bees where it is highest.</summary>
        private static void Balloon(Transform p)
        {
            Transform balloon = Thing("Fairground/air_balloon_001"); if (balloon.TryGetComponent(out GentleMotion rests)) rests.enabled = false;
            var way = new[] { V(762f, -74f, 84f), V(792f, -66f, 110f), V(822f, -56f, 84f), V(840f, -46f, 36f), V(864f, -40f, -14f), V(846f, -38f, -64f), V(800f, -40f, -88f), V(756f, -46f, -58f), V(736f, -56f, 4f), V(742f, -66f, 56f) };
            balloon.position = way[0];
            Transform on = On(balloon, "balloon", way[0]);
            Rod(on, "Rope", way[0] + Vector3.up * 1f, way[0] + Vector3.down * 8f, 0.4f, _cord); Ring(on, way[0] + Vector3.down * 9.6f, 1.6f, Vector3.forward);
            HookSpot spot = Spot(on, "The balloon's rope", way[0] + Vector3.down * 10.9f, 116f, 7f);
            var ride = Child(p, "Ride", Vector3.zero).gameObject.AddComponent<HookRide>(); Way(ride, way);
            _l.Set(ride, ("spot", spot), ("carriage", balloon), ("always", true), ("speed", 13f));
            var goal = Child(p, "Goal", V(846f, -58f, -64f)); Star(goal, "hook-balloon", V(846f, -58f, -64f)); Wide(goal, 4.5f, true);
            Trap(p, "Bees", V(852f, -70f, -78f), 0f);
            foreach (int i in new[] { 2, 3, 4, 7, 8 }) Coins(p, way[i] + Vector3.down * 20f);
        }

        /// <summary>Every lantern of the garden has a ring at the top of its post: up there to look round and to glide from.</summary>
        private static void Lanterns(Transform p)
        {
            foreach (Transform hook in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(t => t.name == "Hook" && t.parent != null && t.parent.name.StartsWith("Lantern ")).OrderBy(t => t.parent.name))
            {
                Transform cap = hook.parent.Find("Post Cap"); if (cap == null) continue;
                Vector3 back = cap.position - hook.position; back.y = 0f; back.Normalize(); Vector3 at = cap.position + back * 7f + Vector3.down * 3.2f;   // on the post's other side: the lamp would be in the way of the hook
                Rod(p, "Eye", cap.position + Vector3.down * 3.2f, at, 0.8f, _iron); Ring(p, at + Vector3.down * 1.5f, 1.45f, Vector3.Cross(Vector3.up, back));
                Up(p, hook.parent.name.Replace("Lantern CoreY_", "Lantern: "), at + Vector3.down * 1.6f, cap.position + Vector3.up * 1f, 136f, true);
                Coins(p, cap.position + Vector3.up * 2.4f);
            }
        }

        // ---------- small helpers of the places ----------

        internal static Transform Child(Transform on, string name, Vector3 at)
        {
            var t = new GameObject(name).transform; t.SetParent(on, true); t.SetPositionAndRotation(at, Quaternion.identity); Unscale(t);
            return t;
        }

        internal static void Way(Component on, params Vector3[] way)
        {
            var so = new SerializedObject(on); SerializedProperty p = so.FindProperty("way"); p.arraySize = way.Length;
            Transform t = on is Patroller ? on.transform.parent : on.transform;
            for (int i = 0; i < way.Length; i++) p.GetArrayElementAtIndex(i).vector3Value = t != null ? t.InverseTransformPoint(way[i]) : way[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A star with a wider reach; without its look where something else already is the star.</summary>
        internal static void Wide(Transform goal, float radius, bool seen)
        {
            goal.GetComponentInChildren<SphereCollider>().radius = radius;
            if (!seen) foreach (Renderer r in goal.GetComponentsInChildren<Renderer>()) r.enabled = false;
        }

        /// <summary>A hat from the characters' wardrobe (they are made round a head, not round themselves), its middle at <paramref name="at"/>.</summary>
        internal static void Wear(Transform on, string hat, Vector3 at, Vector3 turn, float size)
        {
            string path = "Assets/_Imports/ithappy/Funny_Characters/Meshes/Hats/" + hat + ".fbx"; var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) { _l.Say("no " + path); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, on); go.transform.SetPositionAndRotation(at, Quaternion.Euler(turn) * asset.transform.rotation); Unscale(go.transform); go.transform.localScale = Vector3.Scale(go.transform.localScale, asset.transform.localScale) * size;
            go.transform.position += at - Seen(go).center;
        }

        /// <summary>A chain down from the ceiling with a ring on its end.</summary>
        internal static void Chained(Transform p, Vector3 top, float ringY, string name)
        {
            float tall = top.y - ringY - 1.4f;
            Model(p, "SM_Gen_Prop_Chain_01", top, Vector3.zero, tall / 2.29f, false);
            Ring(p, V(top.x, ringY - (name.Contains("bucket") ? 1.6f : 0f), top.z), 1.4f, Vector3.right);
            Spot(p, name, V(top.x, ringY - (name.Contains("bucket") ? 2.8f : 1.2f), top.z), 88f, 8f);
        }

        internal static Material Tint(string name, Color c)
        {
            string path = Art + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.12f); AssetDatabase.CreateAsset(m, path); return m;
        }

        internal static Object[] Sounds(string stem) => AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Game/Audio/Hookshot" }).Select(AssetDatabase.GUIDToAssetPath).Where(q => System.IO.Path.GetFileName(q).StartsWith(stem)).OrderBy(q => q).Select(q => (Object)AssetDatabase.LoadAssetAtPath<AudioClip>(q)).ToArray();

        private static ParticleSystem Steam(Transform on)
        {
            var go = new GameObject("Steam") { layer = 2 }; go.transform.SetParent(on, false); go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.playOnAwake = false; main.loop = false; main.duration = 1f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.3f); main.startSpeed = new ParticleSystem.MinMaxCurve(20f, 30f); main.startSize = new ParticleSystem.MinMaxCurve(3f, 5.5f); main.startColor = new Color(1f, 1f, 1f, 0.5f); main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 90; main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var e = ps.emission; e.rateOverTime = 55f; var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 9f; shape.radius = 0.7f;
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.45f, 1f, 1.7f));
            var fade = ps.colorOverLifetime; fade.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.8f, 0.15f), new GradientAlphaKey(0f, 1f) }); fade.color = g;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>("FX/BoxDust");
            return ps;
        }
    }
}
#endif
