using UnityEngine;

namespace ShiftJam
{
    /// <summary>The two sizes the player can be, and how the change between them plays out.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Shift Settings", fileName = "ShiftSettings")]
    public sealed class ShiftSettings : ScriptableObject
    {
        [Tooltip("Scale of the player at toy size. 0.125 = one eighth of kid size, an action figure.")]
        public float toyScale = 0.125f;
        [Tooltip("Scale of the player at kid size; the room is built at this scale.")]
        public float kidScale = 1f;
        [Tooltip("Seconds the grow or shrink takes.")]
        public float duration = 0.35f;
        [Tooltip("Shape of the change over time, 0 to 1.")]
        public AnimationCurve ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("The carried shift (D-0045)")]
        [Tooltip("Charges the player can hold for the Shift key (F, pad RB). Cores, fall resets and loaded saves refill to this. 0 = the key does nothing; a big number = shift any time.")]
        public int maxCharges = 1;
        [Tooltip("Seconds after a shift ends before the Shift key works again.")]
        public float freeShiftWait = 0.5f;

        [Header("Cores and the charge (D-0261, his pick \"A\")")]
        [Tooltip("A core once woken stays awake for good: taking the light away no longer puts it back to sleep, and it shifts back and forth as often as wanted. Off = the old rule (a core tied to a flashlight or a light sensor sleeps again when the light goes).")]
        public bool coresStayAwake = true;
        [Tooltip("Waking a core fills the carried charge of the player played on this PC (as using a woken core does).")]
        public bool wakingRefills = true;
        [Tooltip("A gold star also fills the carried charge. Off (D-0261): the charge comes from cores and fall resets only, so a shift away from a core is a choice.")]
        public bool starsRefillCharge = false;

        [Header("Online (D-0267)")]
        [Tooltip("His 26 Nov: \"no shifting in multiplayer YET\". Off: in an online party nobody shifts: the Shift key and every core say Not Online words and do nothing. On = shifting online as before.")]
        public bool shiftOnline = false;
        [Tooltip("What a refused shift says online.")]
        public string notOnlineWords = "No shifting online yet";
        [Tooltip("D-0366, his \"pressing F also shifts me, even in the hallway and in places i shouldnt be able to shift\": growing is refused in these rooms (ObjectiveSet > Zones ids) and anywhere a Flat Zone holds the toy. Shrinking is always allowed, so nobody is stuck big.")]
        public string[] noGrowZones = { "hallway" };
        [Tooltip("D-0366: said when growing is refused in a toy-sized place. PLACEHOLDER words, his to rewrite.")]
        public string noGrowWords = "Too small a place to grow here";

        [Header("Growing (D-0570, the jam page: \"growing is unclear\", \"at the orb on the bed I could shrink but not grow\")")]
        [Tooltip("Every core works both ways: a toy grows at it, a kid shrinks. Off = each core keeps to its own Mode (Grow Only, Shrink Only) as in the jam version. A core with One Way ticked keeps to its Mode either way, and none grows a toy in a toy-sized place (No Grow Zones).")]
        public bool coresWorkBothWays = true;
        [Min(0f), Tooltip("No room for a kid where the toy stands: growing takes the feet to the nearest clear spot this near (world units; a toy walks 7.75 a second), never through a wall. 0 = the old rule: \"No room to grow\".")]
        public float roomReach = 30f;
        [Min(0f), Tooltip("That spot's floor may be this far below the toy's feet (off a bed, a shelf). A kid is 63 tall.")]
        public float roomDrop = 45f;
        [Tooltip("At a core, for a toy. PLACEHOLDER words, his to rewrite.")] public string growWords = "Grow to life size";
        [Tooltip("At a core, for a kid. PLACEHOLDER words, his to rewrite.")] public string shrinkWords = "Shrink to toy size";
        [Tooltip("Beside the charge on the status panel: what the Shift key does now. Empty = the old label.")] public string growTag = "GROW", shrinkTag = "SHRINK";

        /// <summary>Shifting is held back now: in an online party with Shift Online off.</summary>
        public bool HeldOnline => !shiftOnline && NetSession.InParty;
    }
}
