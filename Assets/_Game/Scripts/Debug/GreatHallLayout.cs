#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Where the great hall's parts stand (D-0638): world units, x east, z north. Change a number and run Shift Jam > House > Great Hall: Land (D-0638).</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Great Hall Layout")]
    public sealed class GreatHallLayout : ScriptableObject
    {
        public const string Path = "Assets/_Game/Data/House/GreatHallLayout.asset";

        [System.Serializable] public struct Side { [Tooltip("From here to there (x, z), on the upper floor.")] public Vector2 from, to; public bool postFrom, postTo; }
        [System.Serializable] public struct Furniture { public string name; [Tooltip("Which one of that name, in the order they hang there.")] public int which; [Tooltip("Not from the room: a pack's piece of this name is put there.")] public string prefab; public Vector3 position, turn, scale; [Tooltip("Given away: there is no room for it any more.")] public bool gone; }
        [System.Serializable] public struct Game { public string game; [Tooltip("Why it is there, in a few words.")] public string what; public GameHomes.Player player; public Vector3 position, turn; }
        [System.Serializable] public struct Thing { [Tooltip("Its way in the scene from the root down.")] public string path; public string what; public Vector3 position; }
        [System.Serializable] public struct Group { [Tooltip("The piece the others go with, its way in the scene from the root down.")] public string anchor; public string[] with; [Tooltip("The anchor's middle on the floor (x, z) before and after.")] public Vector2 from, to; [Tooltip("How far it is turned on the way, degrees.")] public float turn; }

        [Header("The opening between the floors")]
        [Tooltip("Over the stairs, and beside them over the toy road (x from, z from, x to, z to).")] public Vector4 overStairs = new Vector4(136f, -30f, 244f, 20f); public Vector4 overRoad = new Vector4(172f, -54f, 244f, -30f);
        [Tooltip("The ground floor's ceiling is cut back this far west (x) of the opening, up to just under the bedroom's floor: head room on the lower steps.")] public float coveFrom = 116f;
        public float ceiling = -30f, coveTop = -2.6f;

        [Header("The stairs")]
        public float stairsFrom = 84f; public int steps = 16; public float rise = 10f, run = 10f;
        [Tooltip("How thick a step hangs that a body can pass under; lower ones are solid down to the floor.")] public float hang = 14f; public float bodyRoom = 65f;
        public Vector2 runner = new Vector2(-20f, 10f); public Color runnerColour = new Color(0.2f, 0.42f, 0.66f);
        [Tooltip("The two railings of the stairs (z).")] public float railSouth = -29f, railNorth = 19f;

        [Header("The gallery's railings")]
        public Side[] rails =
        {
            new Side { from = new Vector2(137.6f, 21.5f), to = new Vector2(246f, 21.5f), postFrom = true, postTo = true },
            new Side { from = new Vector2(137.6f, -31.5f), to = new Vector2(170.5f, -31.5f), postFrom = true, postTo = true },
            new Side { from = new Vector2(170.5f, -31.5f), to = new Vector2(170.5f, -55.5f), postTo = true },
            new Side { from = new Vector2(170.5f, -55.5f), to = new Vector2(246f, -55.5f), postTo = true },
            new Side { from = new Vector2(246f, -55.5f), to = new Vector2(246f, -29f) },
        };

        [Header("The toy bridge")]
        [Tooltip("The road's shell round it (z), its floor and its roof (y).")] public Vector2 road = new Vector2(-46.5f, -33.5f); public Vector2 roadHigh = new Vector2(-27.8f, -16f);
        [Tooltip("The bridge's closed sides end here; above them a toy's railing one sees through goes up to Guard. The road's own kerbs end at -24 and a toy jumps 2.")] public float parapet = -23.4f; public float guard = -20f;

        [Header("The long view, from the bedroom through the hall to the playroom")]
        public Vector2 view = new Vector2(-113f, -65f); public float viewHigh = 100f;
        [Tooltip("The lattice in it slides away once this room has been visited: the way out of the bedroom comes first.")] public string viewRoom = "playroom";
        public string viewWords = ShutWords;
        internal const string ShutWords = "Shut. It opens once you have been in the playroom.";

        [Header("Chandelier")]
        public Vector3 chandelier = new Vector3(208f, 92f, -30f); public float chandelierScale = 42f;

        [Header("What moves")]
        public Group[] groups =
        {
            new Group { anchor = "House Upstairs/Dressing/Couch_08", with = new[] { "High Finds (D-0600)/Games room couch" }, from = new Vector2(198f, -96.4f), to = new Vector2(236f, 139.2f), turn = 180f },
            new Group { anchor = "Environment/Zones/R1_Bedroom/Furniture/BedsideTable", with = new[] { "High Finds (D-0600)/Bedside table", "World Pass (D-0307)/Ground Fog (D-0309)/Fog: Under the bedside table" }, from = new Vector2(113f, -70.7f), to = new Vector2(97f, -112.4f), turn = 90f },
        };
        public Furniture[] furniture =
        {
            new Furniture { name = "Couch table", gone = true }, new Furniture { name = "Lamp", gone = true },
            new Furniture { name = "Twin Tiles table", prefab = "Coffee_Table_001", position = new Vector3(154.4f, 0f, -50.6f), scale = Vector3.one * 36f },
            new Furniture { name = "Mug", position = new Vector3(145f, 15.5f, -41.5f), turn = new Vector3(0f, 60f, 0f) },
            new Furniture { name = "Sideboard", position = new Vector3(135.22f, 0f, 41.5f), scale = new Vector3(32.19f, 32.19f, 14.8f) },
            new Furniture { name = "Shut the Box table", prefab = "TFP_Nightstand_01A", position = new Vector3(267f, 0f, 60.4f), turn = new Vector3(0f, 90f, 0f), scale = Vector3.one * 32.46f },
            new Furniture { name = "School desk", position = new Vector3(232f, 0f, -93.5f), turn = new Vector3(0f, 90f, 0f) },
            new Furniture { name = "Stool", position = new Vector3(298f, 0f, 41f), turn = new Vector3(0f, 20f, 0f) },
            new Furniture { name = "Pillow", which = 0, position = new Vector3(148.4f, 4.98f, 130f), turn = new Vector3(0f, 4f, 0f) },
            new Furniture { name = "Pillow", which = 1, position = new Vector3(165f, 3.54f, 129f), turn = new Vector3(0f, 4f, 0f) },
            new Furniture { name = "Pillow", which = 2, position = new Vector3(238.5f, 4.82f, 83f), turn = new Vector3(0f, 80f, 0f) },
            new Furniture { name = "Pillow", which = 3, position = new Vector3(286f, 3.75f, 83f), turn = new Vector3(0f, 100f, 0f) },
        };
        [Tooltip("The toy ramp off the Twin Tiles table: where it begins, which way it runs, its line (along, height), and its pieces' width and thickness.")] public Vector3 rampFrom = new Vector3(165.5f, 0f, -61.2f); public float rampTurn = 90f;
        public Vector2[] ramp = { new Vector2(-4.6f, 15.7f), new Vector2(0f, 15.7f), new Vector2(4.2f, 14.5f), new Vector2(10.2f, 11.6f), new Vector2(17.3f, 7.9f), new Vector2(24.4f, 4.2f), new Vector2(30.8f, 1.3f), new Vector2(35.4f, 0.25f), new Vector2(39.3f, 0.31f) }; public Vector2 rampSize = new Vector2(1.35f, 0.8f);
        public Vector3 carpet = new Vector3(264f, 0f, 81.5f);
        public Game[] games =
        {
            new Game { game = "Twin Tiles", what = "on the low table by the gallery's railing, half cleared", player = GameHomes.Player.Both, position = new Vector3(155.5f, 15.6f, -49f), turn = new Vector3(0f, 11f, 0f) },
            new Game { game = "Nine Mens Morris", what = "on the floor before the couch, a game somebody left", player = GameHomes.Player.Both, position = new Vector3(207f, 0.05f, 104f), turn = new Vector3(0f, 347f, 0f) },
            new Game { game = "Four in a Row", what = "on the sideboard, red and yellow in their holders", player = GameHomes.Player.LifeSize, position = new Vector3(147.21f, 25.79f, 41.4f), turn = new Vector3(0f, 274f, 0f) },
            new Game { game = "Shut The Box", what = "dice in their box on the little table in the gallery's corner", player = GameHomes.Player.LifeSize, position = new Vector3(267f, 26f, 50f), turn = new Vector3(0f, 8f, 0f) },
            new Game { game = "Guess The Word", what = "letters on the old school desk", player = GameHomes.Player.LifeSize, position = new Vector3(232.06f, 38.69f, -105.4f), turn = new Vector3(0f, 172f, 0f) },
            new Game { game = "Sum Run", what = "the little blackboard before the school desk, sums on the floor", player = GameHomes.Player.Toy, position = new Vector3(217f, 0f, -80f), turn = new Vector3(0f, 328f, 0f) },
            new Game { game = "Mancala", what = "before two cushions under the hall's first window", player = GameHomes.Player.Both, position = new Vector3(155.5f, 0f, 150f), turn = new Vector3(0f, 354f, 0f) },
            new Game { game = "Reversi", what = "on the hall's rug, two cushions beside it", player = GameHomes.Player.Both, position = new Vector3(264f, 0.8f, 82f), turn = new Vector3(0f, 9f, 0f) },
        };
        public Thing[] things =
        {
            new Thing { path = "Arcade (D-0424)/Disc: Number Merge", position = new Vector3(255.8f, 5.63f, -41.8f) },
            new Thing { path = "House Things/Games Room/Maths book", position = new Vector3(262f, 0f, -39f) },
            new Thing { path = "House Things/Games Room/Pencil", position = new Vector3(262f, 0.68f, -62f) },
            new Thing { path = "House Things/Games Room/Eraser", position = new Vector3(243f, 0.31f, -70f) },
            new Thing { path = "House Things/Games Room/Calculator", position = new Vector3(239f, 0.02f, -82f) },
            new Thing { path = "Hook Places (D-0575)/Living room: the Christmas tree/Present_004", position = new Vector3(151f, -160f, -96f) },
            new Thing { path = "Star Gates (D-0322)/Front Hall Star", position = new Vector3(104f, -158.4f, 38f) },
        };
        [Tooltip("The door from the garage: open, it stands turned as far as DoorSwing says, clear of the first step.")] public string hallDoor = "House Garage/Garage Door";
        [Tooltip("What stands in the way of all this and is switched off, its way in the scene from the root down.")] public string[] off =
        {
            "Environment/Zones/Downstairs/StairwayRun (D-0265)/Blockers/Gate_EntryE", "Environment/Zones/Downstairs/StairwayRun (D-0265)/Blockers/Gate_EntryS", "House Upstairs/Dressing/Picture 1",
        };
    }
}
#endif
