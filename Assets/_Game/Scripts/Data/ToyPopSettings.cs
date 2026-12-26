using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0303, his "monsters and the tan soldiers should break up and disappear when knocked out, like toys popping": how a
    /// knocked-out monster or toy soldier pops (ToyPop, ToyBreak) and whether it stays gone. Read from Resources/ToyPop
    /// (Shift Jam > Combat > Land Combat Juice (D-0303..D-0306) makes it and fills its sounds; without it the defaults
    /// below are used, silent). Sizes are shares of the body that pops, so a kid-sized soldier and a toy-sized slime both
    /// pop in proportion. OFF SWITCH: On (off = they fall over and get up as before D-0303).
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Toy Pop Settings", fileName = "ToyPop")]
    public sealed class ToyPopSettings : ScriptableObject
    {
        public const string ResourceName = "ToyPop";

        [Header("Master (D-0303)")]
        [Tooltip("Off: nothing pops; monsters and soldiers fall over and get up as before D-0303.")]
        public bool on = true;
        [Tooltip("The cave and hallway monsters (DarkMonster) pop.")] public bool monsters = true;
        [Tooltip("The toy soldiers (ToySoldier: the tan soldiers, the playroom's army) pop. Never in a team match, never online.")] public bool soldiers = true;
        [Tooltip("The Colour Corner's soldiers (MischiefSoldier) pop too. They always build themselves back (they are the corner's game).")] public bool colourCornerSoldiers = true;

        [Header("Flung by a blast (D-0346)")]
        [Tooltip("A knock-out by a grenade's blast (thrown or launched) goes floppy first: the body's bones get a ragdoll, it is flung from the blast, tumbles and lands, and pops where it settles. Off: it pops at once, as for darts.")]
        public bool blastRagdoll = true;
        [Min(0.2f), Tooltip("The longest a flung body flies and tumbles before it pops anyway, seconds.")]
        public float ragdollMostSeconds = 2.5f;
        [Min(0f), Tooltip("Shortest time flung before it may pop once it has stopped, seconds.")]
        public float ragdollLeastSeconds = 0.8f;
        [Min(0f), Tooltip("How hard the blast flings it, times the blast's own shove.")]
        public float ragdollFling = 1.2f;

        [Min(0f), Tooltip("Any other knock-out flings it too when the hit shoves at least this hard, units a second at its size (a pistol 8, a sniper 20, a pillow 22). 0: only a blast does.")]
        public float ragdollHardKnock = 12f;

        [Header("Staying gone (D-0306)")]
        [Tooltip("A popped monster stays gone for good, unless a rule still needs it (the bedroom gate counts only a dart's knockout: a monster knocked out another way, while the gate is shut, builds itself back after its Down Seconds). Off: monsters build themselves back after MonsterSettings > Down Seconds, as the hallway's always did.")]
        public bool monstersStayGone = true;
        [Tooltip("A popped toy soldier stays gone for good (its squad counts it as fallen). Off: it builds itself back at its post after its own Down Time.")]
        public bool soldiersStayGone = true;
        [Tooltip("Gone for good is remembered per save slot: Continue finds them gone (their gates count them), New Game brings every one back. Off: gone for this visit only (a reload brings them back).")]
        public bool rememberPerSave = true;

        [Header("The squash before the pop")]
        [Min(0f), Tooltip("Seconds it squashes flat and wide before it pops (game time, after the knock-down's own blink and hit-stop). 0 = it pops at once.")]
        public float squashSeconds = 0.14f;
        [Range(0f, 0.6f), Tooltip("How flat it gets: a share of its height (and as much wider).")] public float squashAmount = 0.32f;
        [Min(0f), Tooltip("A monster knocked down while dizzy waits this much longer before it squashes (its stars go first).")] public float dizzyExtra = 0f;

        [Header("The pop")]
        [Min(0f), Tooltip("A freeze of the whole game as it pops, real seconds (offline only, never over a menu or another slow-down). 0 = none.")]
        public float hitStop = 0.05f;
        [Range(2, 24), Tooltip("About how many pieces a body breaks into (spread over its parts by how much of it each part is).")]
        public int pieces = 9;
        [Tooltip("How fast the pieces fly out, least and most, in body heights a second.")] public Vector2 burst = new Vector2(2.2f, 4.2f);
        [Min(0f), Tooltip("How much of the knock-out hit's own shove the pieces carry.")] public float carryKnock = 0.12f;
        [Range(0f, 2f), Tooltip("How much upward the pieces are thrown, on top of outward.")] public float upward = 0.7f;
        [Min(0f), Tooltip("Spin, radians a second at most.")] public float spin = 14f;
        [Range(0f, 1f), Tooltip("How bouncy the pieces are on the floor.")] public float bounce = 0.55f;
        [Min(0f), Tooltip("Seconds a piece lies about before it shrinks away.")] public float pieceLife = 0.9f;
        [Min(0.02f), Tooltip("Seconds a piece takes to shrink away.")] public float fadeSeconds = 0.35f;
        [Range(0f, 1f), Tooltip("The smallest a piece's box is, a share of the body's height (very thin pieces would fall through the floor).")]
        public float leastPieceSize = 0.12f;
        [Min(8), Tooltip("Most popped pieces in the scene at once: past it, the oldest shrink away early.")] public int mostPieces = 90;

        [Header("The puff and the sound")]
        [Min(0), Tooltip("Bits of puff thrown up where it popped (the paint keeper's puff, as a knock-down's). 0 = none.")] public int puffBits = 14;
        [Tooltip("The puff's colour when the body's own colour cannot be read.")] public Color puffColour = new Color(1f, 0.95f, 0.85f);
        [Min(0f), Tooltip("Puff speed, body heights a second.")] public float puffSpeed = 2.5f;
        [Min(0f), Tooltip("Puff bit size, a share of the body's height.")] public float puffSize = 0.08f;
        [Min(0f), Tooltip("Seconds the puff lasts.")] public float puffSeconds = 0.45f;
        [Tooltip("One of these plays where it pops (GameBurp's POP Brust takes, filled by the lander). Empty = silent.")] public AudioClip[] popSounds = new AudioClip[0];
        [Range(0f, 1f)] public float popVolume = 0.65f;
        [Range(0f, 0.4f), Tooltip("Each pop's pitch is picked within this much of 1, so a row of pops never sounds the same.")] public float popPitchSpread = 0.12f;
        [Min(0f), Tooltip("The sound carries this far (its full volume within a tenth of it).")] public float popReach = 60f;

        [Header("Building back (a monster or soldier a rule still needs)")]
        [Min(0.02f), Tooltip("Seconds it takes to grow back from small, springing at the end.")] public float growSeconds = 0.35f;
        [Range(0.05f, 1f), Tooltip("Its size as it starts to grow back, a share of its own.")] public float growFrom = 0.25f;

        private static ToyPopSettings _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => _loaded = null;

        /// <summary>Resources/ToyPop, or these defaults when there is no such asset. Loaded once and kept.</summary>
        public static ToyPopSettings Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<ToyPopSettings>(ResourceName);
            if (_loaded == null)
            {
                _loaded = CreateInstance<ToyPopSettings>();
                _loaded.name = ResourceName + " (defaults)";
                _loaded.hideFlags = HideFlags.DontSave;
            }
            return _loaded;
        }
    }
}
