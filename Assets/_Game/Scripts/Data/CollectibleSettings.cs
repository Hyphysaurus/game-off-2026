using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0293, the breadcrumb coins (Mario Odyssey's coins, DK Bananza's bananas): how a coin looks, moves, is pulled in
    /// and sounds, and how the counter on the HUD shows. Loaded from Resources/CollectibleSettings; Shift Jam >
    /// Collectibles > Land Coins makes the asset when it is missing and only fills an empty model or sound, never what he
    /// set. Without the asset these defaults are used (no model: a plain gold disc; no sound: the UI's Select click).
    /// Every distance has a toy number and a kid number: in between (during a shift) it slides from one to the other.
    /// Where the coins go is Data/CollectibleTrails (the trails), not here.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Collectible Settings", fileName = "CollectibleSettings")]
    public sealed class CollectibleSettings : ScriptableObject
    {
        public const string ResourceName = "CollectibleSettings";
        /// <summary>Where Land Coins puts the asset (a Resources folder, so the game can load it).</summary>
        public const string AssetPath = "Assets/_Game/Resources/CollectibleSettings.asset";
        /// <summary>The coin Land Coins puts in Model when it is empty (ithappy Battle Stadium, already credited).</summary>
        public const string ModelPath = "Assets/_Imports/ithappy/Battle_Stadium/Prefabs/Props/coin_001.prefab";
        /// <summary>The pick-up sound Land Coins puts in Pickup Sound when it is empty (GameBurp, already credited).</summary>
        public const string SoundPath = "Assets/_Imports/ShiftJamMix/stadium_pickup (GameBurp Collect Beep 13).wav";

        [Header("The coin")]
        [Tooltip("The coin's look. Its own scripts and colliders are taken off; it is sized to each coin's Size (its widest side).")]
        public GameObject model;
        [Tooltip("A coin lying flat in its file is stood up on its edge, so the spin shows its face.")]
        public bool autoStand = true;
        [Tooltip("An extra turn for the model, degrees (after standing it up). Use it if the face points the wrong way.")]
        public Vector3 modelTurn = Vector3.zero;
        [Tooltip("Spin speed, degrees a second.")]
        public float spinDegrees = 180f;
        [Min(0f), Tooltip("How high it bobs, as a share of the coin's size.")]
        public float bobShare = 0.12f;
        [Min(0.1f), Tooltip("Seconds for one bob up and down.")]
        public float bobSeconds = 1.6f;
        [Min(0f), Tooltip("Seconds of delay from one coin to the next along a trail, so the bob runs down the line like a wave.")]
        public float waveStep = 0.12f;

        [Header("The coin's finish (D-0302)")]
        [Tooltip("On: the model wears toned copies of its materials (the numbers below), so it sits with the toon look. Off: the pack's own material (a bright glow that blooms).")]
        public bool toneDown = true;
        [Tooltip("Multiplies the material's colour, and is the colour of what glow is left: a warm gold.")]
        public Color coinTint = new Color(1f, 0.8f, 0.45f, 1f);
        [Min(0f), Tooltip("How much it glows (the pack's is 3, in white: a bloom ball). Around 0.2 keeps a coin readable in a dark room without blooming. 0 = no glow.")]
        public float coinGlow = 0.2f;
        [Range(0f, 1f), Tooltip("How glossy it is (the pack's is 1: a mirror whose highlights bloom).")]
        public float coinShine = 0.3f;

        [Header("Pulled in (distances in world units, from the player's body)")]
        [Min(0f), Tooltip("As the toy: a coin this close starts flying to the player.")]
        public float toyMagnet = 3f;
        [Min(0f), Tooltip("As the toy: a coin this close is collected at once.")]
        public float toyPickup = 0.6f;
        [Min(0f), Tooltip("As the kid: a coin this close starts flying to the player (the kid sweeps up toy coins).")]
        public float kidMagnet = 40f;
        [Min(0f), Tooltip("D-0616: an unseen coin this much further away than the magnet reaches looks round only four times a second. More than anything drives in a quarter of a second.")]
        public float restBeyond = 150f;
        [Min(0f), Tooltip("As the kid: a coin this close is collected at once.")]
        public float kidPickup = 8f;
        [Min(0.02f), Tooltip("Seconds a pulled coin takes to reach the player.")]
        public float flySeconds = 0.22f;
        [Range(0.1f, 1f), Tooltip("How small a pulled coin has shrunk when it arrives, a share of its size.")]
        public float flyShrink = 0.6f;

        [Header("Sound")]
        [Tooltip("Played on each coin. Empty = Fallback Sound (one of the UI's sounds).")]
        public CourseSounds.Cue pickupSound = new CourseSounds.Cue(null, 0.6f, 0.02f);
        [Tooltip("D-0364, his \"blue and yellow coins, each should have their own unique\" sound: played on each life-size gem (the blue). Empty = Pickup Sound.")]
        public CourseSounds.Cue gemSound = new CourseSounds.Cue(null, 0.55f, 0.02f);
        [Tooltip("The UI sound used when Pickup Sound has no clip.")]
        public UiAudio.Kind fallbackSound = UiAudio.Kind.Select;
        [Min(0f), Tooltip("Coins picked up within this many seconds of each other count as a streak: each one plays a little higher.")]
        public float streakGap = 0.6f;
        [Range(0f, 0.2f), Tooltip("How much higher each coin of a streak plays (0.05 = 5% higher).")]
        public float streakPitch = 0.05f;
        [Range(0, 20), Tooltip("A streak stops climbing after this many coins.")]
        public int streakMax = 10;

        [Header("Pop (a small puff of gold sparks)")]
        [Range(0, 40), Tooltip("Sparks per coin. 0 = no puff.")]
        public int burstCount = 10;
        [Tooltip("The sparks' colour.")]
        public Color burstColour = new Color(1f, 0.85f, 0.3f, 1f);
        [Min(0f), Tooltip("How fast the sparks fall, per unit of the coin's size.")]
        public float burstGravityPerSize = 0.08f;

        [Header("Counter on the HUD (top right)")]
        [Tooltip("Ticked: the counter shows the whole time there are coins in the scene. Unticked: it slides in for Show Seconds after a coin.")]
        public bool hudAlways = true;
        [Min(0.5f), Tooltip("Unticked Hud Always: seconds the counter stays after a coin.")]
        public float hudShowSeconds = 4f;
        [Tooltip("The counter's words: {0} the coins collected, {1} all the coins in the scene, {2} the coins in the purse (collected + bonus - spent, D-0317).")]
        public string counterFormat = "{0} / {1}";

        [Header("Toy coins and life-size gems (D-0341)")]
        [Tooltip("His \"we should have SEPARATE breadcrumbs for LIFE SIZE MODE and TOY MODE\": on, a trail at Life Size From or bigger is GEMS, collected only at kid size; smaller trails are COINS, collected only at toy size (mid-shift, neither). The other size's pieces show still, smaller and without their glow. Off: one kind, any size collects.")]
        public bool splitBySize = true;
        [Min(0.1f), Tooltip("A trail whose pieces are at least this big (world units) is a life-size gem trail (the kid's trails are 8 and 12, the toy's 1.2 and 1.5).")]
        public float lifeSizeFrom = 4f;
        [Tooltip("The gem's model (Battle Stadium's diamond). Empty: the coin's model, turned to stand on a corner.")]
        public GameObject gemModel;
        [Tooltip("The gem's colour.")]
        public Color gemTint = new Color(0.35f, 0.75f, 1f, 1f);
        [Min(0f), Tooltip("How much a gem glows (its colour times this).")]
        public float gemGlow = 0.6f;
        [Min(0), Tooltip("What one gem is worth in the purse (the claw machine's tries cost coins).")]
        public int gemValue = 5;
        [Range(0.2f, 1f), Tooltip("The other size's pieces shrink to this share of their size (they stay where they are, still, without glow).")]
        public float ghostScale = 0.7f;

        [Header("Coins from broken toys (D-0317)")]
        [Tooltip("A toy broken for the first time on a save slot gives coins: they burst out, then fly to the player. Off = none.")]
        public bool breakCoins = true;
        [Min(0)] public int coinsPerBreak = 3;
        [Min(0.01f), Tooltip("A bonus coin's size as a share of the broken toy's own size (its drawn box), kept between Min and Max world size.")]
        public float bonusShare = 0.25f;
        public float bonusMinSize = 0.4f, bonusMaxSize = 12f;
        [Min(0.05f), Tooltip("Seconds a bonus coin bounces where it burst before it flies to the player.")]
        public float bonusHangSeconds = 0.6f;

        private static CollectibleSettings _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => _loaded = null;

        /// <summary>Resources/CollectibleSettings, or these defaults when there is no such asset. Loaded once and kept.</summary>
        public static CollectibleSettings Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<CollectibleSettings>(ResourceName);
            if (_loaded == null)
            {
                Debug.LogWarning("COINS no Resources/" + ResourceName + ": run Shift Jam > Collectibles > Land Coins. Using defaults.");
                _loaded = CreateInstance<CollectibleSettings>();
                _loaded.name = ResourceName + " (defaults)";
            }
            return _loaded;
        }
    }
}
