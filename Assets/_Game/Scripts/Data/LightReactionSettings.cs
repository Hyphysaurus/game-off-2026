using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0254, his "whenever we shine a light on something to interact with it, such as the enemies or the sky lamp, i want
    /// visual, haptic, and tactile, and all kinds of feel and juice, it needs to be clear that its reacting in some way":
    /// the numbers and the pack pieces of LightReaction, the reaction every LightTarget gets by itself. On
    /// Resources/LightReaction; without that asset these defaults are used (in the editor the pack pieces below are then
    /// found at their usual paths; in a build without the asset there are no sparkles, pop or sounds, only the rest).
    /// OFF SWITCH: React On.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Light Reaction", fileName = "LightReaction")]
    public sealed class LightReactionSettings : ScriptableObject
    {
        public const string ResourceName = "LightReaction";

        // Where the defaults' pack pieces are (used only in the editor when the asset is missing, and by whoever makes it).
        public const string SparklePath = "Assets/Polygon Arsenal/Prefabs/Interactive/Sparkle/SparkleYellow.prefab";
        public const string PopPath = "Assets/Polygon Arsenal/Prefabs/Combat/Explosions/Mini/MiniExploHoly.prefab";
        public const string HumPath = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/Toys/Star_Light_Glow_Loop.wav";
        public const string PopSoundPath = "Assets/_Imports/ithappy/Playroom/Playroom_Sound_FX/Toys/Star_Light_Activate.wav";

        [Header("Switch")]
        [Tooltip("Every LightTarget reacts to a beam with the sparkles, wobble, hum, glow pulse, rumble and pop below. Off: lit things behave as before D-0254 (their own wired reactions only). Read as each LightTarget wakes, and checked live.")]
        public bool reactOn = true;
        [Tooltip("The cave monsters get the same reaction to a beam (they have no LightTarget of their own: one is added to each roaming monster as a scene loads, filling over the monster's own Dizzy After). Their pop plays when they actually go dizzy (a beam or the star lamp's sweep). Off: the monsters are left as they were.")]
        public bool monstersOn = true;

        [Header("While the beam is on it: sparkles")]
        [Tooltip("The sparkles where the beam lands (Polygon Arsenal's SparkleYellow: a soft warm glow with small sparks, looping). Empty = no sparkles.")]
        public GameObject sparkle;
        [Min(0f), Tooltip("How wide the sparkles are, as a share of the lit thing's size (its biggest side). Grows from 60% of this to all of it as it fills.")]
        public float sparkleSize = 0.5f;
        [Range(0f, 1f), Tooltip("How far the sparkles sit from the lit thing's light point toward the beam, as a share of its half size (0 = at the point, which may be inside it; 1 = at its near side).")]
        public float sparkleToBeam = 0.8f;

        [Header("While the beam is on it: wobble")]
        [Range(0f, 0.3f), Tooltip("How much it squashes and stretches as it wobbles, as a share of its height, when nearly full (a third of this when the light has just landed). Only its look moves, never what it collides with. 0 = no wobble.")]
        public float wobble = 0.05f;
        [Min(0f), Tooltip("Wobbles a second when the light has just landed.")]
        public float wobbleFrom = 3f;
        [Min(0f), Tooltip("Wobbles a second when nearly full (it shakes faster and faster as it fills).")]
        public float wobbleTo = 11f;
        [Range(0f, 0.6f), Tooltip("The flinch the moment a beam lands on it: a quick squash, as a share of its height (Feel's squash and stretch). 0 = none.")]
        public float litSquash = 0.12f;
        [Min(0.05f), Tooltip("Seconds the flinch takes to spring back.")]
        public float litSquashSeconds = 0.3f;

        [Header("While the beam is on it: hum")]
        [Tooltip("A looping hum while it fills, rising in pitch with the fill (the Playroom pack's Star_Light_Glow_Loop). Empty = silent.")]
        public AudioClip hum;
        [Range(0f, 1f), Tooltip("The hum's loudness when nearly full (half of it when the light has just landed).")]
        public float humVolume = 0.35f;
        [Range(0.1f, 3f), Tooltip("The hum's pitch when the light has just landed.")]
        public float humPitchFrom = 0.75f;
        [Range(0.1f, 3f), Tooltip("The hum's pitch when nearly full.")]
        public float humPitchTo = 1.7f;
        [Min(0.01f), Tooltip("Seconds the hum takes to fade in and out.")]
        public float humFade = 0.15f;
        [Range(0f, 1f), Tooltip("How much the hum and the pop sound come from the lit thing (1) rather than evenly from everywhere (0). Under 1 it is always heard a little, at any size.")]
        public float soundFromIt = 0.7f;
        [Min(0.01f), Tooltip("The hum and the pop are at full loudness within this many of the lit thing's sizes.")]
        public float soundNear = 2f;
        [Min(0.1f), Tooltip("And fade to nothing (the part that comes from the lit thing) at this many of its sizes.")]
        public float soundFar = 25f;

        [Header("While the beam is on it: its glow")]
        [Min(0f), Tooltip("When the lit thing has a LightGlow (wired to its On Fill, or on the same object), its glow pulses this many times a second when the light has just landed...")]
        public float glowPulseFrom = 1.5f;
        [Min(0f), Tooltip("...and this many when nearly full. Full, it glows steady.")]
        public float glowPulseTo = 9f;
        [Range(0f, 1f), Tooltip("How far each pulse dims the glow (0 = no pulse, the glow follows the fill as before).")]
        public float glowPulseDepth = 0.4f;

        [Header("Controller rumble (this PC's player only)")]
        [Tooltip("The pad rumbles while this PC's player's light fills something, more as it fills, and kicks once when it is full. Only while a pad is the device in hand (touched more lately than the keyboard), never on pause. Off = no rumble.")]
        public bool rumbleOn = true;
        [Range(0f, 1f), Tooltip("The light motor's buzz when the light has just landed.")]
        public float rumbleFrom = 0.05f;
        [Range(0f, 1f), Tooltip("The light motor's buzz when nearly full.")]
        public float rumbleTo = 0.35f;
        [Range(0f, 1f), Tooltip("The heavy motor's share of the buzz (it comes in with the square of the fill: a deep throb near the end).")]
        public float rumbleHeavy = 0.5f;
        [Range(0f, 1f), Tooltip("The kick on both motors when it is full (dies away over Pop Rumble Seconds).")]
        public float popRumble = 0.8f;
        [Min(0.02f), Tooltip("Seconds the full kick takes to die away.")]
        public float popRumbleSeconds = 0.2f;
        [Min(0f), Tooltip("A beam from a light nobody holds (one lying on the floor), or a stun with no beam (the star lamp's sweep), counts as this PC's player's when that player is within this many world units (the kid is 63 tall).")]
        public float nearPlayer = 80f;

        [Header("When it is full (the pop)")]
        [Tooltip("The burst when it is full (Polygon Arsenal's MiniExploHoly: a warm flash of light and sparks). Played by Feel. Empty = none.")]
        public GameObject pop;
        [Min(0f), Tooltip("How wide the burst is, as a share of the lit thing's size.")]
        public float popSize = 0.9f;
        [Tooltip("The pop's sound (the Playroom pack's Star_Light_Activate). Played by Feel. Empty = none.")]
        public AudioClip popSound;
        [Range(0f, 1f), Tooltip("The pop sound's loudness.")]
        public float popVolume = 0.6f;
        [Range(0f, 0.6f), Tooltip("The squash punch when it is full, as a share of its height (Feel's squash and stretch, springing back). 0 = none.")]
        public float popSquash = 0.28f;
        [Min(0.05f), Tooltip("Seconds the squash punch takes to spring back.")]
        public float popSquashSeconds = 0.45f;
        [Min(0f), Tooltip("A quick light flash where the beam lands (Feel's light feedback on a small point light): its peak brightness, as the light it gives at one of the lit thing's sizes away (so a big thing flashes as bright on its own sides as a small one). 0 = no flash.")]
        public float flashBrightness = 6f;
        [Min(0.05f), Tooltip("Seconds the flash takes to rise and fade.")]
        public float flashSeconds = 0.3f;
        [Min(0.1f), Tooltip("How far the flash's light reaches, in the lit thing's sizes.")]
        public float flashReach = 3f;
        [Tooltip("The flash's colour (the flashlight's warm white).")]
        public Color flashColour = new Color(1f, 0.92f, 0.7f);
        [Min(0f), Tooltip("This PC's player's own view kicks wider by this many degrees and eases back (ShoulderCamera's kick, never Feel's shared camera shake: in a party that would shake every view). 0 = none.")]
        public float popKick = 4f;
        [Min(0.05f), Tooltip("Seconds the view's kick takes to ease back.")]
        public float popKickSeconds = 0.35f;
        [Range(0f, 1f), Tooltip("And a short rattle of the same view (ShoulderCamera's shake, 0 to 1). 0 = none.")]
        public float popShake = 0.15f;
        [Min(0.02f), Tooltip("Seconds the rattle lasts.")]
        public float popShakeSeconds = 0.2f;
        [Range(0f, 0.6f), Tooltip("A cave monster's flinch as it goes dizzy (in place of Pop Squash: its model's root bone squashes, as its hits do).")]
        public float monsterFlinch = 0.35f;

        private static LightReactionSettings _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => _loaded = null;

        /// <summary>Resources/LightReaction, or these defaults when there is no such asset. Loaded once and kept.</summary>
        public static LightReactionSettings Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<LightReactionSettings>(ResourceName);
            if (_loaded == null)
            {
                _loaded = CreateInstance<LightReactionSettings>();
                _loaded.name = ResourceName + " (defaults)";
                _loaded.hideFlags = HideFlags.DontSave;
#if UNITY_EDITOR
                // No asset yet: the pack pieces from their usual places, so the reaction can be seen before it is made.
                _loaded.sparkle = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(SparklePath);
                _loaded.pop = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PopPath);
                _loaded.hum = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(HumPath);
                _loaded.popSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(PopSoundPath);
#endif
            }
            return _loaded;
        }
    }
}
