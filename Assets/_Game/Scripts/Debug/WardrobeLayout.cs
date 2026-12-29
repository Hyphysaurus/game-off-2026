#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Where everything in the wardrobe's climb is (D-0646): world units. The inside is x 280 to 475, z -489 to -369, 170 high; its old shelves
    /// have their tops at 40 and 80. Change a number and run Shift Jam > House > Wardrobe Climb: Land.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Wardrobe Layout")]
    public sealed class WardrobeLayout : ScriptableObject
    {
        public const string Path = "Assets/_Game/Data/House/WardrobeLayout.asset";

        /// <summary>A run between shoe boxes, towards +x.</summary>
        [System.Serializable] public sealed class Lane
        {
            public float z, floor, deck; [Tooltip("The deck it starts from and the one it ends on (x from, x to).")] public Vector2 from, to;
            [Tooltip("The first box begins here; one more every so many, on the other side each time; so long; so many.")] public float first; public float every = 15f, length = 18f; public int boxes = 4;
            [Tooltip("The decks' half width.")] public float half = 10f; [Tooltip("The boxes, under and over the deck.")] public float under = 3.5f, over = 15.3f;
        }

        [Header("The floor to the first shelf: a scarf")]
        public float scarfWide = 7.2f, scarfCell = 0.6f, scarfThick = 0.06f;
        [Tooltip("Its foot, just off the shelf's edge; its height.")] public Vector3 scarf = new Vector3(318f, 1.2f, -429.35f); public float scarfHigh = 38.65f;
        [Tooltip("Worn holes: x up from the foot, y to the right of the middle.")] public TrellisShape.Hole[] scarfHoles =
        { new TrellisShape.Hole { at = new Vector2(11f, 1.5f), size = new Vector2(3.6f, 3f) }, new TrellisShape.Hole { at = new Vector2(20.5f, -1.5f), size = new Vector2(3.6f, 3f) }, new TrellisShape.Hole { at = new Vector2(30f, 1.5f), size = new Vector2(4.2f, 3f) } };

        [Header("On the first shelf: shoe boxes")]
        [Tooltip("Half as wide as the gap between them.")] public float gap = 2.75f; public float boxDeep = 9f;
        public Lane shoes = new Lane { z = -414f, floor = 40f, deck = 47f, from = new Vector2(320f, 334f), to = new Vector2(410f, 436f), first = 335f, boxes = 5 };
        [Tooltip("Folded shirts up to the first deck, west of it.")] public int shirts = 4;
        [Tooltip("Hat boxes up to the coat rail (x of the climbed face, x to, top).")] public Vector3 hatA = new Vector3(436f, 446f, 57.5f), hatB = new Vector3(446f, 474f, 68f);

        [Header("The coat rail")]
        [Tooltip("The shelf of jumpers under it (x from, x to; top).")] public Vector2 front = new Vector2(322f, 475f); public float frontTop = 57f;
        public float railZ = -450f, barHigh = 2.6f, barWide = 14f, rod = 79f;
        [Tooltip("The hat in the middle, to get one's breath back, and the hat at the end (x from, x to).")] public Vector2 middle = new Vector2(390f, 401f), end = new Vector2(322f, 345f);
        [Tooltip("From hanger to hanger. The first hangs just off the ledge.")] public float even = 1.9f;
        [Tooltip("The second half has wider gaps in it: over 2.5 they need speed, or a jump at the front of a swing (a plain jump reaches 3.3).")] public float[] gaps = { 1.9f, 1.9f, 2.6f, 1.9f, 1.9f, 3.1f, 1.9f, 1.9f, 1.9f, 3.2f, 1.9f, 1.9f, 1.9f, 1.9f, 1.9f, 1.9f, 3.1f, 1.9f, 1.9f, 1.9f };
        [Tooltip("A hat beside the dark half, with a star on it.")] public Rect starHat = Rect.MinMaxRect(362f, -463.5f, 374f, -454.6f); public float starHatTop = 66.5f;

        [Header("All three once more")]
        [Tooltip("A second scarf, up the end and on overhead: its wall (x), foot, where it bends, how far it goes back.")] public float up = 331.3f; public float upFoot = 69.2f, upBend = 90.4f, bend = 3f, back = 13.2f;
        public TrellisShape.Hole[] upHoles = { new TrellisShape.Hole { at = new Vector2(9f, -1.5f), size = new Vector2(3f, 3f) }, new TrellisShape.Hole { at = new Vector2(16f, 1.5f), size = new Vector2(3f, 3f) } };
        [Tooltip("The upper shelf (x from, x to; top).")] public Vector2 upper = new Vector2(351f, 475f); public float upperTop = 84f;
        public Lane hats = new Lane { z = -450f, floor = 84f, deck = 91f, from = new Vector2(351f, 365f), to = new Vector2(424f, 452f), first = 366f, boxes = 4 };
        [Tooltip("Hangers from the second deck back to the old top shelf: their line (x), and z from, z to.")] public float acrossX = 432f; public Vector2 across = new Vector2(-438.8f, -397.4f); public float acrossRod = 102f;
        public float[] acrossGaps = { 1.9f, 1.9f, 1.9f, 2.6f, 1.9f, 1.9f, 3.1f, 1.9f, 1.9f, 1.9f, 3.1f, 1.9f, 1.9f, 1.9f, 2.6f, 1.9f, 1.9f, 1.9f, 1.9f, 1.5f };
        [Tooltip("The towel that catches a miss there (x, z), its top.")] public Rect towel = Rect.MinMaxRect(417f, -432.5f, 447f, -398.8f); public float towelTop = 83f;
        [Tooltip("The last boxes: x from, x to; where their faces are (z) and their tops.")] public Vector2 lastWide = new Vector2(424f, 440f); public Vector3 lastZ = new Vector3(-396f, -384f, -377f), lastTop = new Vector3(91f, 101f, 111f);

        [Header("Out on top, and down the lights to the window")]
        [Tooltip("Where he comes out, and the way he looks.")] public Vector3 exit = new Vector3(655f, 112.76f, -266f); public float exitYaw = -40f;
        public float cable = 0.35f;
        public Vector3[] lights = { new Vector3(648f, 112.6f, -262f), new Vector3(638f, 112.55f, -253.5f), new Vector3(627f, 109.5f, -238f), new Vector3(612f, 101f, -204f), new Vector3(597f, 89f, -158f), new Vector3(581f, 75f, -106f), new Vector3(563f, 61.5f, -56f), new Vector3(546f, 51.5f, -18f), new Vector3(529f, 45.8f, 5f), new Vector3(515f, 43.7f, 14.4f), new Vector3(505f, 43.5f, 16.6f) };
        [Tooltip("A bulb hangs from it every so many.")] public float bulbs = 9f; public float bulb = 5f;
        [Tooltip("So much of it must be ridden for the window to open.")] public float ridden = 0.7f; public string key = "window-lights";
        [TextArea] public string shut = "The window is stuck. A string of lights leads to it from the top of the wardrobe.";
        public float coin = 1.5f;
    }
}
#endif
