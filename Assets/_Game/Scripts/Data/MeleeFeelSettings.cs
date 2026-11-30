using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0258, his "proceed with the combat polish": how punches, kicks and the melee weapons FEEL, never how far they reach
    /// or how much they take (PlayerMoves > Punch and kick, and each weapon's own MeleeWeapon numbers, do that). On
    /// Resources/MeleeFeel (Shift Jam > Combat > Land Melee Polish (D-0258) makes it when missing and never overwrites it;
    /// without it these defaults are used, with no bursts, trail or sounds). Feel On is the master switch: off, the moves
    /// play as before D-0258 (no buffering, no roll cancel, no aim pull, the weapons' own hit-stop). Each part below has its
    /// own switch too. Times are in real seconds; sizes are at toy size and grow with the player's shift.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Melee Feel Settings", fileName = "MeleeFeel")]
    public sealed class MeleeFeelSettings : ScriptableObject
    {
        public const string ResourceName = "MeleeFeel";

        /// <summary>A burst of bits where a hit lands: a particle prefab and how big it plays at toy size.</summary>
        [Serializable]
        public sealed class Burst
        {
            [Tooltip("The burst (a particle system prefab whose systems scale with their parent). Empty = none.")] public ParticleSystem prefab;
            [Min(0f), Tooltip("Its size at toy size (1 = the pack's own size). It grows with the player's shift.")] public float size = 0.5f;
        }

        [Header("Master (D-0258)")]
        [Tooltip("Off: punches, kicks and melee weapons play as they did before D-0258 (no buffering, no roll cancel, no aim pull, no bursts, trails, camera push, rumble or slow-motion, the weapon's own hit-stop).")]
        public bool feelOn = true;

        [Header("Hit-stop: the attacker's swing holds still for a moment when it lands (seconds)")]
        [Min(0f), Tooltip("A jab: a punch, the knife, the foam finger.")] public float jabStop = 0.04f;
        [Min(0f), Tooltip("A heavy hit: a kick, the pillow, a half-charged bat.")] public float heavyStop = 0.09f;
        [Min(0f), Tooltip("The last hit of a chain (see Finisher Every), and any hit on a monster dizzy in a light.")] public float finisherStop = 0.12f;
        [Min(0f), Tooltip("A fully charged bat: the home run.")] public float homeRunStop = 0.18f;

        [Header("Knockout slow-motion (offline only: online and in a party time is everyone's)")]
        [Tooltip("A hit that knocks something out slows the whole game for a moment, after its hit-stop. Needs Feel's MMTimeManager in the scene (Greybox has one, D-0248); without one nothing slows.")]
        public bool knockoutSlowOn = true;
        [Range(0.05f, 1f), Tooltip("How slow: a share of normal speed.")] public float knockoutSlowScale = 0.3f;
        [Min(0f), Tooltip("For how long, real seconds.")] public float knockoutSlowSeconds = 0.3f;

        [Header("Chains: a press during a move is kept and plays next")]
        [Min(0f), Tooltip("Seconds a punch, kick or swing pressed during another is remembered. 0 = a press during a move is dropped, as before.")]
        public float bufferSeconds = 0.3f;
        [Range(0.3f, 1f), Tooltip("A remembered punch or kick starts once the one under way is this far through its clip (it has landed by then), instead of waiting for its end.")]
        public float chainFrom = 0.7f;
        [Range(0f, 1f), Tooltip("A remembered melee swing starts this far into the swing's recovery.")]
        public float swingChainFrom = 0.35f;
        [Min(0), Tooltip("Every this-many-th hit in an unbroken chain is a finisher (more damage, more shove, the big hit-stop and camera kick). 0 = no finisher.")]
        public int finisherEvery = 3;
        [Min(1f), Tooltip("A finisher's damage, times the move's own.")] public float finisherDamage = 1.5f;
        [Min(1f), Tooltip("A finisher's shove, times the move's own.")] public float finisherShove = 1.6f;
        [Tooltip("A punch or kick finisher that knocks a monster out launches it: forward and up, times the strike's own shove (Knockback that reads > Launch On). Zero = it drops where it stood.")]
        public Vector2 finisherLaunch = new Vector2(1.4f, 1f);

        [Header("D-0304 the swing's shape: anticipation, snap, a combo of three")]
        [Tooltip("D-0304 (his \"melee combat still feels very stiff\"): the weapon rears back past its windup pose and settles (anticipation), snaps through the swing (fast at the start, easing into the follow-through), and a chain alternates its swings: forehand, backhand, then the finisher overhead with a longer wind-up. Off: every swing the same smooth arc, as D-0258.")]
        public bool swingShapeOn = true;
        [Range(0f, 0.6f), Tooltip("How far past its windup pose the weapon rears before it settles there: 0.18 peaks about a tenth of the pose past it, 0.4 about a quarter. 0 = no overshoot.")]
        public float windupOvershoot = 0.18f;
        [Tooltip("A chain alternates forehand and backhand (the backhand is the swing mirrored), and its finisher comes down overhead.")]
        public bool comboPoses = true;
        [Min(0.5f), Tooltip("The overhead finisher's wind-up: the weapon's own windup lift, times this (higher over the head).")]
        public float overheadLift = 1.4f;
        [Min(0.5f), Tooltip("The overhead finisher's follow-through: the weapon's own follow-through drop, times this.")]
        public float overheadDrop = 1.25f;
        [Min(1f), Tooltip("The finisher's wind-up lasts this many times the weapon's own (the big one is telegraphed).")]
        public float finisherWindup = 1.35f;

        [Header("D-0304 footwork: a step into the swing, moving cuts the recovery")]
        [Tooltip("A swing steps the player forward as it strikes (only on the ground). Off: the feet stay put.")]
        public bool lungeOn = true;
        [Min(0f), Tooltip("The step's push, own units a second at toy size (it fades with the player's usual slow-down, like a shove).")]
        public float lungeSpeed = 5f;
        [Min(0f), Tooltip("The finisher's and a charged swing's step, times Lunge Speed.")]
        public float finisherLunge = 1.5f;
        [Range(0f, 1f), Tooltip("Something to hit already in reach as the strike starts: the step is only this share (no running into it).")]
        public float lungeInReach = 0.25f;
        [Tooltip("Moving cuts a swing's recovery short once the hit is out (from Move Cancel From of the recovery), so the player is never stuck finishing a swing. A press kept for the next swing wins.")]
        public bool moveCancelOn = true;
        [Range(0f, 1f), Tooltip("How far through the recovery moving may cut it.")]
        public float moveCancelFrom = 0.25f;
        [Range(0.05f, 1f), Tooltip("How hard the move stick or keys must be pushed to cut it.")]
        public float moveCancelInput = 0.35f;

        [Header("D-0304 hit-stop by the hit")]
        [Min(0f), Tooltip("Each thing hit after the first adds this much hit-stop, seconds.")]
        public float stopPerExtraHit = 0.015f;
        [Min(0f), Tooltip("A hit that knocks something out adds this much, seconds.")]
        public float knockoutStop = 0.03f;
        [Min(0f), Tooltip("The most hit-stop any hit has, seconds.")]
        public float mostStop = 0.24f;
        [Range(0f, 0.5f), Tooltip("A melee hit squashes what it hits (a soldier, a target) by this share, when it has no squash of its own (the monsters have their own). 0 = none.")]
        public float victimSquash = 0.14f;
        [Min(0.05f), Tooltip("Seconds that squash takes to spring back.")]
        public float victimSquashSeconds = 0.25f;

        [Header("Roll cancel")]
        [Tooltip("The dodge roll may cut a punch, kick or swing short once it has landed (in its recovery). Pressed earlier, the roll is remembered and starts as soon as the hit is out. Off: a punch or kick cannot be rolled out of, and a swing keeps going through a roll, as before.")]
        public bool rollCancelOn = true;

        [Header("Aim pull: a swing turns a little toward the nearest monster in front")]
        [Tooltip("Off: every swing goes exactly where the body or camera faces.")] public bool assistOn = true;
        [Min(0f), Tooltip("How far a monster may be, body heights from the chest.")] public float assistReach = 2.2f;
        [Range(0f, 180f), Tooltip("How far round from straight ahead it may be, degrees.")] public float assistAngle = 55f;
        [Range(0f, 90f), Tooltip("The most the swing turns toward it, degrees.")] public float assistTurn = 35f;

        [Header("Knockback that reads")]
        [Min(0f), Tooltip("Spin given to a loose thing (a block, a target on a stand) knocked by a hit, turns a second at a jab; heavier hits spin it more.")]
        public float tumble = 1.2f;
        [Tooltip("A monster knocked out by a hit that launches (the pillow, a finisher, the bat) flies off along the hit, tumbling, instead of dropping where it stood.")]
        public bool launchOn = true;
        [Min(0.1f), Tooltip("The longest a launched monster flies, seconds.")] public float launchSeconds = 1.4f;
        [Min(0f), Tooltip("Gravity on a launched monster, own units a second per second at toy size (the toy falls at 25).")] public float launchGravity = 25f;
        [Min(0f), Tooltip("How fast a launched monster tumbles, degrees a second.")] public float launchSpin = 720f;
        [Tooltip("A launched monster that flies into another knocks it too (bowling).")] public bool bowlingOn = true;
        [Min(0f), Tooltip("What a bowled monster takes.")] public float bowlDamage = 20f;
        [Min(0f), Tooltip("Its shove, own units a second at toy size.")] public float bowlShove = 6f;

        [Header("Light first (D-0258): a monster dizzy in a light")]
        [Min(1f), Tooltip("A melee hit on a monster dizzy in a light takes this many times the damage (a monster's own Dizzy Hit Scale counts on top), and plays as a finisher with the Dazed burst and chime.")]
        public float dazedDamage = 2f;

        [Header("Camera: this player's own view (never Feel's shared camera shake)")]
        [Min(0f), Tooltip("Third person: the view jolts along the hit, player sizes, for a jab...")] public float pushJab = 0.03f;
        [Min(0f), Tooltip("...and for a heavy hit, a finisher or a home run.")] public float pushHeavy = 0.09f;
        [Min(0f), Tooltip("The view tips toward the hit with it, degrees, for a jab...")] public float tiltJab = 0.8f;
        [Min(0f), Tooltip("...and for a heavy hit.")] public float tiltHeavy = 2.4f;
        [Min(0.02f), Tooltip("Seconds the jolt takes to settle.")] public float pushSeconds = 0.22f;
        [Min(0f), Tooltip("A finisher also kicks the view wider, degrees...")] public float finisherFov = 4f;
        [Range(0f, 1f), Tooltip("...and shakes it (0..1 of the camera's strongest shake).")] public float finisherShake = 0.2f;
        [Min(0f), Tooltip("A home run kicks the view wider, degrees...")] public float homeRunFov = 9f;
        [Range(0f, 1f), Tooltip("...and shakes it.")] public float homeRunShake = 0.5f;
        [Min(0.02f), Tooltip("Seconds the kick and shake take.")] public float kickSeconds = 0.35f;
        [Tooltip("First person: the view's own punch for a jab, degrees (x up/down, y sideways).")] public Vector2 viewPunchJab = new Vector2(-1f, 0.8f);
        [Tooltip("First person: the same for a heavy hit; a home run doubles it.")] public Vector2 viewPunchHeavy = new Vector2(-3f, 2f);

        [Header("Pad rumble (a pad in hand only; shares LightRumble's one runner, the strongest ask wins)")]
        [Tooltip("Off: no rumble from melee.")] public bool rumbleOn = true;
        [Range(0f, 1f)] public float jabRumble = 0.25f;
        [Min(0.02f)] public float jabRumbleSeconds = 0.08f;
        [Range(0f, 1f)] public float heavyRumble = 0.55f;
        [Min(0.02f)] public float heavyRumbleSeconds = 0.16f;
        [Range(0f, 1f)] public float homeRunRumble = 1f;
        [Min(0.02f)] public float homeRunRumbleSeconds = 0.35f;
        [Range(0f, 1f), Tooltip("While the bat charges the pad hums up to this.")] public float chargeRumble = 0.15f;

        [Header("Squash (Feel) on the player's body")]
        [Range(0f, 0.5f), Tooltip("A heavy swing's release stretches the body this share, then it springs back. 0 = none.")] public float swingStretch = 0.08f;
        [Range(0f, 0.5f), Tooltip("A home run's release: the same, bigger.")] public float homeRunStretch = 0.16f;
        [Min(0.05f), Tooltip("Seconds the spring takes.")] public float stretchSeconds = 0.3f;

        [Header("Swing trails")]
        [Tooltip("Off: no trails.")] public bool trailsOn = true;
        [Tooltip("The trail's look (Polygon Arsenal's soft gradient, as the glider's wing trails). Empty = no trails.")] public Material trailMaterial;
        [Min(0.02f), Tooltip("How long a trail lingers, seconds.")] public float trailSeconds = 0.12f;
        [Min(0f), Tooltip("Its width at toy size, for a light swing, a punch or a kick...")] public float trailWidth = 0.12f;
        [Min(0f), Tooltip("...and for a heavy one.")] public float heavyTrailWidth = 0.26f;
        [Tooltip("Its colour at the head (the alpha is how strong).")] public Color trailColour = new Color(1f, 1f, 1f, 0.65f);
        [Tooltip("A home run's trail colour.")] public Color homeRunTrailColour = new Color(1f, 0.82f, 0.35f, 0.9f);

        [Header("Bursts where a hit lands (each weapon picks its stuff)")]
        public Burst fist = new Burst { size = 0.35f };
        public Burst plastic = new Burst { size = 0.4f };
        public Burst foam = new Burst { size = 0.35f };
        public Burst feather = new Burst { size = 0.6f };
        public Burst wood = new Burst { size = 0.5f };
        [Tooltip("Added on a heavy hit, a finisher and a home run.")] public Burst heavy = new Burst { size = 0.45f };
        [Tooltip("Added on a hit on a monster dizzy in a light.")] public Burst dazed = new Burst { size = 0.6f };
        [Tooltip("Added on a knockout.")] public Burst knockout = new Burst { size = 0.6f };

        [Header("Sounds (heard by this player only; the weapon's own Swing Clip is what other players hear)")]
        [Range(0f, 1f)] public float soundVolume = 0.7f;
        [Tooltip("A light swing, a punch.")] public AudioClip[] whooshLight;
        public Vector2 whooshLightPitch = new Vector2(1.15f, 1.35f);
        [Tooltip("A heavy swing, a kick, the pillow, the bat.")] public AudioClip[] whooshHeavy;
        public Vector2 whooshHeavyPitch = new Vector2(0.75f, 0.9f);
        [Tooltip("A fist or a foot landing.")] public AudioClip[] hitFist;
        [Tooltip("The toy knife landing.")] public AudioClip[] hitPlastic;
        [Tooltip("The foam finger landing.")] public AudioClip[] hitFoam;
        [Tooltip("The pillow landing.")] public AudioClip[] hitFeather;
        [Tooltip("The bat landing.")] public AudioClip[] hitWood;
        public Vector2 hitPitch = new Vector2(0.92f, 1.08f);
        [Tooltip("A low layer under a heavy hit, a finisher and a home run (weight).")] public AudioClip[] heavyLayer;
        [Range(0f, 1f)] public float heavyLayerVolume = 0.45f;
        [Tooltip("A home run: the launch.")] public AudioClip[] homeRun;
        [Tooltip("A hit on a monster dizzy in a light.")] public AudioClip[] dazedChime;

        [Header("Charging the bat (hold Fire)")]
        [Tooltip("The bat's colour at full charge (its own colour is pulled toward this as it charges).")] public Color chargeGlow = new Color(1f, 0.85f, 0.4f);
        [Range(0f, 1f), Tooltip("How far toward Charge Glow at full charge.")] public float chargeGlowShare = 0.65f;
        [Min(0f), Tooltip("How far the bat shakes at full charge, degrees.")] public float chargeShake = 4f;
        [Min(0f), Tooltip("How fast it shakes, a second.")] public float chargeShakeRate = 30f;
        [Tooltip("Sparkles at the bat's tip while it charges (a looping particle; Polygon Arsenal SparkleYellow).")] public Burst chargeSparkle = new Burst { size = 0.3f };
        [Tooltip("A pop at the tip when the charge is full (Polygon Arsenal SwordChargeUp).")] public Burst chargeReady = new Burst { size = 0.4f };
        [Tooltip("Played as charging starts (a rising whine).")] public AudioClip chargeRise;
        [Tooltip("Played when the charge is full.")] public AudioClip chargeFull;

        private static MeleeFeelSettings _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => _loaded = null;

        /// <summary>Resources/MeleeFeel, or these defaults when there is no such asset. Loaded once and kept.</summary>
        public static MeleeFeelSettings Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<MeleeFeelSettings>(ResourceName);
            if (_loaded == null)
            {
                _loaded = CreateInstance<MeleeFeelSettings>();
                _loaded.name = ResourceName + " (defaults)";
                _loaded.hideFlags = HideFlags.DontSave;
            }
            return _loaded;
        }

        /// <summary>True when the master switch is on.</summary>
        public static bool On { get { MeleeFeelSettings s = Load(); return s != null && s.feelOn; } }
    }
}
