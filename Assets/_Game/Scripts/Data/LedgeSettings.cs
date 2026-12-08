using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The ledge grip (D-0416): how a player catches a marked edge (a GripEdge), hangs from it, shimmies along it, climbs
    /// up over it, lets go or jumps off it. Distances are in the player's own units (the toy is 1.8 tall at scale 1; the
    /// life-size adult is the same body at 35); the grip multiplies them by the size in play. The two sizes have their
    /// own feel block: the toy is quick and nimble, the adult heavier. One asset for every scene, Resources/Ledge (made
    /// by Shift Jam > Traversal > Land Grip Edges); without it these defaults play.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Ledge Settings", fileName = "Ledge")]
    public sealed class LedgeSettings : ScriptableObject
    {
        [System.Serializable]
        public sealed class SizeFeel
        {
            [Min(0f), Tooltip("Speed along the edge while hanging, own units a second. 0 = no shimmy at this size.")]
            public float shimmySpeed = 2.2f;
            [Min(0.05f), Tooltip("Seconds the climb up over the edge takes, from the hang to standing on top.")]
            public float climbSeconds = 0.45f;
            [Tooltip("Jump with the stick pushed away from the wall kicks off backward (into a wall kick, a rope, the glider).")]
            public bool jumpOff = true;
            [Tooltip("Flying the paper plane into a marked edge catches it (the plane folds).")]
            public bool catchFromGlide = true;
        }

        [Header("Catching")]
        [Tooltip("How far out from the edge (away from the wall) the hands may be and still catch it.")]
        public float catchOut = 0.9f;
        [Tooltip("How far in over the top the hands may be and still catch it (a hand already over the lip).")]
        public float catchIn = 0.35f;
        [Tooltip("How far above the edge's top the hands may be.")]
        public float catchAbove = 0.45f;
        [Tooltip("How far below the edge's top the hands may be (they reach up for it).")]
        public float catchBelow = 0.7f;
        [Tooltip("Least air time before a catch, seconds: a jump's take-off beside a wall is not a catch.")]
        public float catchAirSeconds = 0.08f;
        [Tooltip("Rising faster than this (own units a second), the hands are not ready to catch yet. Near the top of a jump or falling, they are.")]
        public float catchRiseMost = 3f;
        [Tooltip("Feet that last stood on an edge's own top (within this height of it) came from the top: walking or jumping off an edge does not catch it on the way past. Gliding down from somewhere higher onto another edge does.")]
        public float fromTopBelow = 0.6f;
        [Tooltip("Seconds after letting go before the same edge can be caught again (the hands must also have left its reach, or the feet landed).")]
        public float regrabSeconds = 0.35f;

        [Header("Hanging")]
        [Tooltip("The hands' height above the feet in the hang pose (the rope's hang: arms up), own units.")]
        public float handsHigh = 1.42f;
        [Tooltip("The body's front this far out from the wall, own units (on top of the capsule's radius).")]
        public float hangOut = 0.04f;
        [Tooltip("The hands this far apart along the edge, own units.")]
        public float handsApart = 0.34f;
        [Tooltip("Seconds the body eases from where it caught to the hang.")]
        public float settleSeconds = 0.12f;
        [Tooltip("The hands keep this far from the edge's ends, as a share of the body's width (the body fits on the edge).")]
        public float endMargin = 0.5f;
        [Tooltip("Holding the stick toward the wall this long climbs up, as Jump does. 0 = only Jump climbs.")]
        public float pushClimbSeconds = 0.25f;
        [Range(0f, 1f), Tooltip("How far the stick must point toward or away from the wall to count as that, not as along the edge.")]
        public float stickInto = 0.6f;
        [Tooltip("Most speed the hang moves the body at, own units a second (getting onto the edge and the climb).")]
        public float maxPullSpeed = 40f;
        [Tooltip("Seconds the hands take to settle on the edge, and to come off it.")]
        public float handsFade = 0.12f;

        [Tooltip("The palms this far in front of the feet in the hang pose, own units (measured by Land Ledge Animations). The body hangs at least this far out from the edge. 0 = Hang Out only.")]
        public float handsForward = 0f;

        [Header("The ledge clips (D-0418; Land Ledge Animations measures these)")]
        [Tooltip("How fast the shimmy clips move the body along, own units a second at 1x: the clip plays at the shimmy's speed over this. 0 = at 1x.")]
        public float shimmyClipSpeed = 0f;
        [Tooltip("The climb clip's length, seconds: it plays at this over the size's Climb Seconds. 0 = at 1x.")]
        public float climbClipSeconds = 0f;
        [Range(0f, 1f), Tooltip("While shimmying, this share of the hands' pin on the edge is let go, so the clip's reaching hands show.")]
        public float shimmyHandsLoose = 0.6f;
        [Tooltip("Seconds the shimmy keeps playing after the stick lets go of the edge's way (no flicker at the end of a move).")]
        public float shimmyHold = 0.1f;
        [Tooltip("The shimmy clip's playback is kept between these.")]
        public Vector2 shimmyPlayback = new Vector2(0.4f, 2.5f);

        [Header("Jumping off (stick away from the wall + Jump)")]
        [Tooltip("Height of the jump off, own units.")]
        public float jumpOffHeight = 1.4f;
        [Tooltip("Speed away from the wall, own units a second.")]
        public float jumpOffOut = 6f;
        [Tooltip("How much the stick may bend that flight, own units a second per second.")]
        public float jumpOffSteer = 6f;
        [Tooltip("How fast its sideways speed wears off, per second.")]
        public float jumpOffDrag = 0.4f;

        [Header("Climbing up")]
        [Tooltip("The feet end this far in from the edge on the top, as a share of the body's width.")]
        public float climbInShare = 1.2f;
        [Range(0.1f, 0.9f), Tooltip("Share of the climb spent going up; the rest steps in over the top.")]
        public float climbUpShare = 0.6f;

        [Header("Each size")]
        public SizeFeel toy = new SizeFeel { climbSeconds = 0.9f };
        public SizeFeel lifeSize = new SizeFeel { shimmySpeed = 1.1f, climbSeconds = 1.3f, jumpOff = false, catchFromGlide = false };

        [Header("The glow paint (D-0416): every grip edge paints a stripe along its lip and a short drip down its face")]
        [Tooltip("Off: no paint on any edge.")]
        public bool glowOn = true;
        [ColorUsage(false, true), Tooltip("The paint's colour. Above 1 (HDR) it blooms in the house's grade.")]
        public Color glowColour = new Color(1.6f, 1.05f, 0.45f, 1f);
        [Range(0f, 1f), Tooltip("How strong the paint is at its brightest.")]
        public float glowStrength = 0.55f;
        [Tooltip("The stripe's width on the top, world units, on a toy's edge...")]
        public float glowWidthToy = 0.14f;
        [Tooltip("...and on a life-size edge.")]
        public float glowWidthLife = 3.5f;
        [Tooltip("How far the drip runs down the face, as a share of the stripe's width.")]
        public float dripShare = 2.5f;
        [Range(0f, 1f), Tooltip("How much the paint breathes: 0 = steady, 1 = fades right out and back.")]
        public float pulseAmount = 0.3f;
        [Tooltip("Breaths a second.")]
        public float pulseSpeed = 0.6f;
        [Range(0f, 1f), Tooltip("An edge the size in play cannot catch shows this share of the paint (as the map dims what you cannot use).")]
        public float faintShare = 0.2f;
        [Tooltip("How long the paint takes to brighten or dim after a shift, seconds.")]
        public float faintSeconds = 0.4f;

        [Header("Words (his to change)")]
        public string keysTitle = "On a ledge";
        public string keysHint = "<b>Move</b> along  <b>Space</b> climb up  <b>Back + Space</b> jump off  <b>C</b> let go";

        public SizeFeel For(ShiftSize size) => size == ShiftSize.Toy ? toy : lifeSize;

        private static LedgeSettings _defaults;

        /// <summary>Resources/Ledge, or the defaults above when the asset is missing.</summary>
        public static LedgeSettings Load()
        {
            var asset = Resources.Load<LedgeSettings>("Ledge");
            if (asset != null) return asset;
            if (_defaults == null) { _defaults = CreateInstance<LedgeSettings>(); _defaults.hideFlags = HideFlags.HideAndDontSave; }
            return _defaults;
        }
    }
}
