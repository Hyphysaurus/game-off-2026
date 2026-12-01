using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The start hub's new order (D-0241), his words: "small door still locked until monsters are first addressed, room
    /// lights cannot go on and claw machine cannot be used until this happens", and "the dart gun should be found under the
    /// bed". The bedroom gate (BedroomGate) holds the shelf switch, the wall switch and the claw machine shut until every
    /// monster under the bed has been knocked out once; the gun snatch (GunSnatch) shows a monster taking the dart gun under
    /// the bed the first time the player grows; the gun glints in a flashlight's beam. Every number and word of those is
    /// here. Every word is a PLACEHOLDER for him to rewrite (in-game text written by Claude counts for Steam's AI
    /// disclosure), apart from the goal line, which is his own. Read from Resources/BedroomGateSettings at run time; the
    /// maker (Shift Jam > House > Land Bedroom Gate (D-0241)) makes the asset and never overwrites what is on it.
    /// Sizes are toy units (the toy stands about 2 tall, the kid 63).
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Bedroom Gate Settings", fileName = "BedroomGateSettings")]
    public sealed class BedroomGateSettings : ScriptableObject
    {
        public const string ResourceName = "BedroomGateSettings";

        private static BedroomGateSettings _loaded;

        /// <summary>Resources/BedroomGateSettings, or the defaults (with a warning) when the maker has not made it.</summary>
        public static BedroomGateSettings Load()
        {
            if (_loaded == null) _loaded = Resources.Load<BedroomGateSettings>(ResourceName);
            if (_loaded == null)
            {
                Debug.LogWarning("BEDROOM GATE no Resources/" + ResourceName + ": run Shift Jam > House > Land Bedroom Gate (D-0241). Using the defaults.");
                _loaded = CreateInstance<BedroomGateSettings>();
            }
            return _loaded;
        }

        [Header("The lock: switch")]
        [Tooltip("OFF SWITCH for the lock: unticked, nothing is held shut (the shelf switch, the wall switch and the claw machine work as before D-0241). Online the lock is always open (a party is a sandbox).")]
        public bool on = true;
        [Tooltip("Saved per save slot under this name (SaveGame's seen list) once every monster has been knocked out: Continue finds the room open; New Game and the console's \"bedroom reset\" forget it.")]
        public string saveKey = "bedroom:monsters-cleared";
        [Tooltip("On: only a dart's knockout counts (the shot that finished it, heard the same moment as the knockout). Off: any knockout counts (a punch, a kick, a grenade).")]
        public bool dartsOnly = true;
        [Tooltip("The monsters' holder under the bedroom, found by this name when the gate's own Monsters field is empty (a run of Land Bedroom Monsters makes that holder new).")]
        public string monstersHolder = "BedMonsters";

        [Header("The lock: words while it is shut (placeholders)")]
        [Tooltip("Beside the E key on the shelf switch, the wall switch and the claw machine while the lock holds. Empty = their own words.")]
        public string shutPrompt = "Not yet";
        [Tooltip("The refusal toast at the shelf switch (E, or a dart that hits it).")]
        [TextArea(1, 3)] public string shelfLine = "Not yet: the monsters under the bed first.";
        [Tooltip("The refusal toast at the wall switch (the room's lights).")]
        [TextArea(1, 3)] public string lightsLine = "The lights stay off until the monsters under the bed are dealt with.";
        [Tooltip("The refusal toast at the claw machine.")]
        [TextArea(1, 3)] public string clawLine = "No games yet: the monsters under the bed first.";
        [Tooltip("Seconds before the same thing shows its refusal toast again (darts hit the shelf switch fast).")]
        [Min(0f)] public float refuseEvery = 2f;

        [Header("The lock: counting (placeholders)")]
        [Tooltip("A toast each time a monster is knocked out for the first time (not for the last one: the opening's toast says that). {0} = knocked out so far, {1} = how many there are. Empty = no toast.")]
        public string countFormat = "Monsters knocked out: {0} of {1}";
        [Tooltip("Darts Only: said once per save slot the first time a knockout that is not a dart's happens. Empty = nothing.")]
        [TextArea(1, 3)] public string notCountedLine = "Only the dart gun knocks them out for the count.";

        [Header("The lock: the moment it opens (placeholders)")]
        [Tooltip("The toast when the last monster is knocked out once (the gold star's own toast comes with it). Empty = no toast.")]
        [TextArea(1, 3)] public string openLine = "Every monster knocked out once: the little door, the lights and the claw machine work now.";
        [Tooltip("The small title over that toast. Empty = the toast's own label.")]
        public string openTitle = "";

        [Header("The gun snatch")]
        [Tooltip("OFF SWITCH for the snatch: unticked, no moment: the gun waits under the bed from the start (its glint still shows it).")]
        public bool snatchOn = true;
        [Tooltip("Saved per save slot under this name once the snatch has played: Continue finds the gun under the bed; New Game puts it back out by the bed.")]
        public string snatchKey = "bedroom:gun-snatched";
        [Tooltip("What the player says as the monster takes the gun (a speech sticker). Placeholder. Empty = nothing.")]
        public string snatchLine = "Hey! My dart gun!";
        [Tooltip("Uninterrupted, grounded play seconds after the first growth before the monster may interrupt. Menus, dialogue, shift teaching and celebrations do not count.")]
        [Min(0f)] public float startDelay = 12f;
        [Min(0f), Tooltip("D-0362: a player this near the gun (world units) sets the snatch off at once: no Start Delay, no waiting for a toast to clear, and (after Force After seconds with the view blocked) not even a clear view. Nobody is ever left standing at a gun that cannot be taken.")] public float grabRadius = 22f;
        [Min(0f), Tooltip("D-0362: seconds at the gun with the view blocked before the moment plays anyway.")] public float forceAfter = 1.2f;
        [Min(1f), Tooltip("After the settling time, approach within this distance of the bed entrance to see the snatch. Exploring elsewhere never steals the camera.")]
        public float approachRadius = 55f;
        [Tooltip("The moment plays only when the player is within this many toy units of the gun (the bedroom), so an old save that grows elsewhere never turns the view across the house.")]
        [Min(1f)] public float watchRadius = 170f;
        [Tooltip("The monster's run out to the gun, toy units a second (the toy walks 7, a chase is 4.5).")]
        [Min(0.5f)] public float runSpeed = 10f;
        [Tooltip("Its walk backwards dragging the gun from where it took it to the bed's mouth (in view), toy units a second.")]
        [Min(0.5f)] public float dragSpeed = 5f;
        [Tooltip("Its walk on under the bed to where it leaves the gun (out of view by then; the gun's stand appears when it gets there), toy units a second.")]
        [Min(0.5f)] public float carrySpeed = 9f;
        [Tooltip("Seconds it stands at the gun taking it (its attack clip and a squeak; the line is said).")]
        [Min(0f)] public float grabSeconds = 0.6f;
        [Tooltip("Seconds it waits where it leaves the gun before it walks home.")]
        [Min(0f)] public float dropSeconds = 0.4f;
        [Tooltip("How far in front of the monster's body the dragged gun rides (toy units).")]
        [Min(0f)] public float gripGap = 0.4f;

        [Tooltip("D-0305 (his play: the lamp stunned the monsters and he fought one before the snatch had shown them): the reveal comes first. Until the snatch has played, the snatch's monsters (BedMonsters) are held back unseen at their spots and the star lamp does not sweep; the monster that takes the gun is the first one seen. Off: they are out from the start, as before.")]
        public bool holdMonstersBack = true;
        [Min(0f), Tooltip("D-0305: seconds after the snatch ends before the other monsters come out (a puff and a pop each, under the bed). The snatcher is out at once.")]
        public float othersOutAfter = 3f;

        [Header("The gun snatch: the view (as the camera turns to a switch's door)")]
        [Tooltip("Seconds the view takes to turn to the gun. The monster starts its run once the turn is done.")]
        [Min(0.05f)] public float turnInSeconds = 0.45f;
        [Tooltip("Seconds the view stays on the bed's mouth after the gun has gone under it.")]
        [Min(0f)] public float holdAfterMouth = 0.7f;
        [Tooltip("Seconds the view takes to turn back. The player has the keys again at its end.")]
        [Min(0.05f)] public float turnOutSeconds = 0.45f;
        [Tooltip("The share of the view's height the gun's stretch of floor (gun to the bed's mouth) fills.")]
        [Range(0.1f, 1f)] public float frameShare = 0.6f;
        [Tooltip("The narrowest the view may zoom to, degrees (the switch's door turn stops at 18; the gun is toy-sized and the kid looks from far).")]
        [Range(2f, 60f)] public float minFov = 8f;
        [Tooltip("D-0259 (his 26 Nov: \"the camera MUST always show that monster while it sneaks the gun away, it was SLIGHTLY out of view due to the cardboard box\"): the view follows the monster as well as the gun's stretch of floor, widening if needed to keep it in frame, and when anything solid stands between the view and the monster or the gun, it rises until it sees both. Off = the old view (turns and zooms only, from where the camera is).")]
        public bool viewKeepsMonster = true;
        [Tooltip("How far the view leans from the gun's stretch toward the monster (0 = the stretch's middle, 1 = the monster).")]
        [Range(0f, 1f)] public float viewFollow = 0.5f;
        [Tooltip("The share of the view's width the monster may come to from the middle before the view widens to keep it in.")]
        [Range(0.3f, 0.95f)] public float viewKeepShare = 0.75f;
        [Tooltip("The most the view may rise to see past something in the way (world units; the kid is 63 tall).")]
        [Min(0f)] public float viewLiftMost = 40f;
        [Tooltip("The steps it tries rising by, each a look to see if the way is clear (world units).")]
        [Min(0.5f)] public float viewLiftStep = 4f;
        [Tooltip("Seconds it takes to rise or settle to the height it wants.")]
        [Min(0.01f)] public float viewLiftSeconds = 0.25f;
        [Tooltip("D-0268 (his 26 Nov: \"same with the zone on the monster grabbing the gun\", too jittery): the rise only ever goes up during the moment (the highest it has needed is held, settling back only on the turn out), and the aim point and the zoom ease toward where they want to be, in real seconds. Off = the old view (the rise re-picked every frame, aim and zoom snapped to the monster).")]
        public bool viewSteady = true;
        [Tooltip("Seconds the aim point takes to catch up with where it wants to look (Steady View).")]
        [Min(0.01f)] public float viewAimSeconds = 0.3f;
        [Tooltip("Seconds the zoom takes to catch up with the framing it wants (Steady View).")]
        [Min(0.01f)] public float viewFovSeconds = 0.35f;
        [Tooltip("Toy units added round the gun's stretch of floor when framing it.")]
        [Min(0f)] public float frameMargin = 2f;
        [Tooltip("A small light on the gun during the moment (from the view's turn to the drop), so it reads in the dark room: its colour.")]
        public Color gunLightColour = new Color(1f, 0.85f, 0.6f);
        [Tooltip("Its brightness (the toy's own glow in the dark room is 1.2).")]
        [Min(0f)] public float gunLightIntensity = 6f;
        [Tooltip("Its reach, toy units.")]
        [Min(0.1f)] public float gunLightRange = 8f;
        [Tooltip("The gun's glow during the moment, as a share of its full glint (0 = none).")]
        [Range(0f, 1f)] public float snatchGlow = 0.6f;

        [Header("The gun under the bed")]
        [Tooltip("On: the gun under the bed can be taken only by a toy-sized player (a kid's hand does not reach under the bed; a kid's E reaches about 46 along the floor from its feet, about 36 past its own body, and the bed is about 60 wide). Off: whoever reaches it.")]
        public bool toyOnly = true;
        [Tooltip("The glint when a flashlight's beam finds the gun (over 1 blooms).")]
        [ColorUsage(false, true)] public Color glintColour = new Color(2.4f, 2f, 1.2f, 1f);
        [Tooltip("Seconds of beam that bring the glint to full (any beam).")]
        [Min(0.01f)] public float glintFillSeconds = 0.25f;
        [Tooltip("Seconds it fades once the beam leaves.")]
        [Min(0f)] public float glintDrainSeconds = 1.2f;
        [Tooltip("D-0245: while it waits, the gun glints by itself every Glint Idle Every seconds, this share of its full glint, so it can be found in the dark with no beam on it. 0 = none (only a beam shows it).")]
        [Range(0f, 1f)] public float glintIdlePeak = 0.45f;
        [Tooltip("Seconds from one slow glint to the next.")]
        [Min(0.5f)] public float glintIdleEvery = 2.2f;
        [Tooltip("Seconds one slow glint lasts (it rises and falls).")]
        [Min(0.05f)] public float glintIdleSeconds = 0.7f;

        [Header("The star lamp under the bed (D-0247)")]
        [Tooltip("D-0247 (his idea, 26 Nov: stun them by shining the light on the lamp, under the bed): the maker moves the bedroom's night lamp off the bedside table onto the floor under the bed, near the monsters' way in, shrunk to fit, its stars' light kept short at rest so it never shines up through the bed. Done once: a lamp already under the bed stays where it is. Off = the lamp is left where it is.")]
        public bool lampUnderBed = true;
        [Tooltip("The lamp's size under the bed, as a share of its size on the table (there it is about 15 tall; the room under the bed is about 8.4).")]
        [Range(0.1f, 1f)] public float lampScale = 0.4f;
        [Tooltip("At least this many toy units past the bed's edge, straight in from the monsters' way in.")]
        [Min(0f)] public float lampMinIn = 6f;
        [Tooltip("At least this many toy units between the lamp's edge and the dart gun's place under the bed.")]
        [Min(0f)] public float lampGunClear = 6f;
        [Tooltip("Under the bed, how far each star's light reaches at rest (world units): the bed's underside round it, well short of the bed's top. Their brightness is set so the stars look as bright on the bed's underside as they did on the room's ceiling.")]
        [Min(1f)] public float lampStarRange = 30f;
        [Tooltip("Under the bed, how far the side stars reach during a sweep, and so the stun (world units): the whole room under the bed. Their shadows are on during a sweep, so the bed still stops the light.")]
        [Min(1f)] public float lampSweepRange = 130f;

        [Header("Under the bed, seen from the room (D-0251, Land Under Bed Dark)")]
        [Tooltip("D-0251 (his 26 Nov: \"make it pitch black except the glows of the monsters, the gun, a faint glow of the pre-activated sky lamp, and the ammo\"): a shade under the bed (CaveShade, a URP decal) turns every surface there black while the camera is outside; only what glows shows. It fades out as the camera goes under the bed, where the cave's own dark takes over, so a flashlight and the stars still light the floor in there. The player is never shaded. Off = the maker removes it.")]
        public bool shadeOn = true;
        [Tooltip("How black it goes with the camera outside (1 = only glows show).")]
        [Range(0f, 1f)] public float shadeStrength = 1f;
        [Tooltip("How high over the floor the shade reaches (world units): the bed's underside is 8.6 to 9.8 over the floor.")]
        [Min(1f)] public float shadeHeight = 10f;
        [Tooltip("Seconds it takes to fade out as the camera goes under the bed, and back.")]
        [Min(0.01f)] public float shadeFade = 0.35f;
        [Tooltip("A skirt of cloth (Magica Cloth, ClothSettings > Skirt) hangs from the bed's frame on each side not against a wall, so the room under the bed is hidden; the monsters' way in (and the gun's line from it) is left open. The toy, the kid and darts push it. Off = the maker removes it.")]
        public bool skirtOn = true;
        [Tooltip("The opening left at the monsters' way in: this far either side of it (world units; the cave is 8.5 high).")]
        [Min(0f)] public float skirtMouthHalf = 8f;
        [Tooltip("The opening also reaches this far past the dart gun's place along the bed's side, so its glint is seen from the room.")]
        [Min(0f)] public float skirtGunRoom = 4f;
        [Tooltip("How far outside the bed's edge the skirt hangs (world units).")]
        [Min(0f)] public float skirtOut = 0.4f;
        [Tooltip("The skirt's top over the floor (world units): just under the bed's frame.")]
        [Min(1f)] public float skirtTop = 10.5f;
        [Tooltip("The gap between the skirt's hem and the floor (world units).")]
        [Min(0f)] public float skirtHem = 0.4f;
        [Tooltip("The spacing of the skirt's cloth points (world units): smaller = smoother folds, more work for the cloth.")]
        [Min(0.5f)] public float skirtCell = 2.5f;
        [Tooltip("The skirt's colour over the bed's own fabric (white = the fabric as it is).")]
        public Color skirtTint = new Color(0.55f, 0.5f, 0.75f);
        [Tooltip("The ammo under the bed glints by itself now and then (LightGlow, as the gun), so it shows in the dark.")]
        public bool ammoGlint = true;
        [Tooltip("The ammo's glint at its brightest (over 1 blooms).")]
        [ColorUsage(false, true)] public Color ammoGlow = new Color(1.2f, 0.95f, 0.45f);
        [Tooltip("Its slow glint: this share of its full glow...")]
        [Range(0f, 1f)] public float ammoIdlePeak = 0.45f;
        [Tooltip("...every this many seconds...")]
        [Min(0.5f)] public float ammoIdleEvery = 2.6f;
        [Tooltip("...lasting this long.")]
        [Min(0.05f)] public float ammoIdleSeconds = 0.8f;
        [Tooltip("D-0251 (his \"paper airplane on the bed of course\"): a paper plane (GliderPickup, the glider) lies on the bed, glinting now and then so it is seen: the way down for a toy that shrinks up high. The playroom desk's plane stays too. Off = the maker removes it.")]
        public bool planeOnBed = true;
        [Tooltip("How far in from the bed's edge on the step's side (the books and the box the toy climbs) it lies (world units; the toy is 1.8 tall).")]
        [Min(0f)] public float planeIn = 10f;
        [Tooltip("The plane's glint at its brightest (over 1 blooms).")]
        [ColorUsage(false, true)] public Color planeGlow = new Color(0.9f, 1.1f, 1.4f);
        [Tooltip("Its slow glint: this share of its full glow, every Plane Idle Every seconds for Plane Idle Seconds.")]
        [Range(0f, 1f)] public float planeIdlePeak = 0.5f;
        [Min(0.5f)] public float planeIdleEvery = 3f;
        [Min(0.05f)] public float planeIdleSeconds = 0.9f;

        [Header("The maker's layout (Land Bedroom Gate)")]
        [Tooltip("How far out from the bed's mouth, toward the toy box, the gun lies before the snatch (toy units).")]
        [Min(1f)] public float gunOut = 10f;
        [Tooltip("Toy units between the grid points the maker tries for the gun's place under the bed.")]
        [Min(0.5f)] public float pickupGridStep = 3f;
        [Tooltip("The gun under the bed keeps at least this far from the monsters' kept way to the flashlight (its middle line), toy units.")]
        [Min(0f)] public float pickupLaneClear = 8f;
        [Tooltip("...and this far from each monster's spot (past its wander and its body).")]
        [Min(0f)] public float pickupMonsterClear = 4f;
        [Tooltip("...and this far from the bed's own flashlight, ammo, grenades and note.")]
        [Min(0f)] public float pickupThingsClear = 5f;
        [Tooltip("The least room over the gun's floor under the bed for a toy to reach it (the toy is 1.8 tall).")]
        [Min(0.5f)] public float pickupHeadroom = 3f;
        [Tooltip("D-0245 (his \"can't find the dart gun\", 26 Nov): the gun waits near the bed's edge, where the toy sees it from the monsters' way in. Off = the old rule, the cave spot a kid's E reaches least (it chose the far back corner, 55 in). The kid still cannot take it: Toy Only.")]
        public bool pickupNearMouth = true;
        [Tooltip("With Pickup Near Mouth: at least this many toy units past the bed's edge, straight in from the monsters' way in, so it lies under the bed, not at its edge.")]
        [Min(0f)] public float pickupMinIn = 10f;

        [Header("The steps, the star and the opening's line (the maker writes them once; his words are kept)")]
        [Tooltip("The new step after the box core's: its id (saved per slot as step:<id>).")]
        public string gunStepId = "under-bed";
        [Tooltip("Its words on the HUD. Placeholder.")]
        public string gunStepText = "Find what's under the bed";
        [Tooltip("The new step after that one: its id.")]
        public string gateStepId = "knock-out";
        [Tooltip("Its words on the HUD. Placeholder.")]
        public string gateStepText = "Knock out the monsters";
        [Tooltip("The box core's step (wake-box) gets these words when it still has its old placeholder. Placeholder.")]
        public string wakeBoxText = "Turn the light onto the core";
        [Tooltip("The gold star the gate's opening earns (D-0228's \"monsters\"): its id on Resources/ObjectiveSet.")]
        public string starId = "monsters";
        [Tooltip("The opening's second line (OpeningSettings > Goal Line): HIS words, written when that line still has an old placeholder.")]
        public string goalLine = "Am I in a box?";
    }
}
