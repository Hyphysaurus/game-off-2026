using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0263, his "collecting stars should create a visual pop ... you got a star!": the numbers, sounds, his star and the
    /// zone colours of the gold star celebration (StarGot), on Resources/StarGot. Land Star Get (Shift Jam > Objectives)
    /// makes the asset when it is missing and only fills empty slots, never what he set. Without the asset these defaults
    /// are used, with no star model, bursts or sounds (those need the asset), so only the card, the camera and the
    /// slow-down play.
    /// OFF SWITCH: untick Celebrate On: a star shows the plain SHINY! toast again (D-0262), nothing else.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Star Get", fileName = "StarGot")]
    public sealed class StarGotSettings : ScriptableObject
    {
        public const string ResourceName = "StarGot";
        /// <summary>The body controllers' state for the cheer (Land Star Get and Build Player Port add it).</summary>
        public const string CheerState = "Cheer";
        /// <summary>The cheer's clip: the Funny Characters pack's Win (Humanoid; the player's jump arc already comes from
        /// that pack, D-0169, so its clips sit on this body).</summary>
        public const string CheerClipPath = "Assets/_Imports/ithappy/Funny_Characters/Animations/Animation_Clips/Win.anim";

        /// <summary>One of his title gradients: the rim, the fill from top to bottom, the dark outline.</summary>
        [Serializable]
        public sealed class Palette
        {
            [Tooltip("Its name, as the zone list below names it.")] public string name = "Candy";
            [Tooltip("The thin bright edge just outside the letters; also the star's glow and the sparkles.")] public Color rim = Color.cyan;
            [Tooltip("The letters' fill, top band first, bottom band last (four hard bands, pixel style).")]
            public Color[] fill = { Color.white, Color.magenta, Color.blue, Color.black };
            [Tooltip("The dark outline round everything, and the card's inside.")] public Color outline = Color.black;

            public Palette() { }

            public Palette(string name, int rim, int f0, int f1, int f2, int f3, int outline)
            {
                this.name = name; this.rim = Hex(rim); this.outline = Hex(outline);
                fill = new[] { Hex(f0), Hex(f1), Hex(f2), Hex(f3) };
            }

            private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

            public Color Fill(int band) => fill != null && fill.Length > 0 ? fill[Mathf.Clamp(band, 0, fill.Length - 1)] : Color.white;
        }

        /// <summary>Which palette and which of his star colours a zone gets.</summary>
        [Serializable]
        public sealed class ZoneLook
        {
            [Tooltip("The zone's id on Resources/ObjectiveSet > Zones (bedroom, hallway...). Capitals do not matter.")] public string zone = "";
            [Tooltip("The palette's name from the list above.")] public string palette = "";
            [Tooltip("His star's colour here: one of his Data/Stars materials. Empty = Fallback Star.")] public Material star;
        }

        [Header("Master (D-0263)")]
        [Tooltip("OFF SWITCH: unticked, a gold star shows the plain SHINY! toast (D-0262) and nothing else.")]
        public bool celebrateOn = true;
        [Tooltip("D-0331, his \"instead of interrupting play, whenever we collect a star, it appears above us as we progress through the world, we still see a quick toast that doesnt obscure much of the screen and hear an emote of joy\": on, play goes on: no slow-down, no camera swing, no cheer pose, no big card, the keys stay the player's; the star rises over the head and rides along for Hold Seconds, flares and bursts; the kid's joy voice and the chime play, and the small SHINY! toast with the star sound shows. Off: the D-0263 moment (everything below).")]
        public bool keepPlaying = true;

        [Header("Timing (real seconds, a pause does not count)")]
        [Min(0.5f), Tooltip("From the star to the start of the way back (camera, card and star going).")] public float holdSeconds = 3.4f;
        [Min(0.05f), Tooltip("The way back: the camera returns, the card and the star go. Control comes back at its end.")] public float outSeconds = 0.65f;
        [Min(0f), Tooltip("A fresh Enter, Space or gamepad south-button press skips after this many seconds. Movement never skips.")] public float skipAfter = 2.6f;

        [Header("Slow-down (offline only, never in a party, never over a menu or another slow-down)")]
        [Tooltip("The whole game slows for a moment as the star is won.")] public bool slowOn = true;
        [Range(0.05f, 1f), Tooltip("How slow: a share of normal speed.")] public float slowScale = 0.3f;
        [Min(0f), Tooltip("For how long, real seconds.")] public float slowSeconds = 0.5f;

        [Header("Camera (this player's own rig, on foot only)")]
        [Tooltip("The camera swings round in front of the player and pushes in, then goes back exactly where it was.")] public bool cameraOn = true;
        [Min(0.05f), Tooltip("Seconds the swing round takes.")] public float cameraInSeconds = 0.7f;
        [Min(0.3f), Tooltip("How far in front the camera starts, in the player's heights.")] public float shotFrom = 1.9f;
        [Min(0.3f), Tooltip("How far in front it has pushed in to by the way back, in the player's heights.")] public float shotTo = 1.9f;
        [Tooltip("The camera's height, in the player's heights from the feet.")] public float shotHeight = 0.75f;
        [Tooltip("Where it looks, in the player's heights from the feet (between the face and the star overhead).")] public float lookHeight = 0.95f;
        [Tooltip("D-0268: the shot is set once at the start (the feet then, not the cheering body), swings in from the camera's still start pose and eases back to the live camera. Off = the old way: it re-aims at the body every frame and blends against the moving camera.")]
        public bool steadyShot = true;

        [Header("The cheer (the body's own Animator)")]
        [Tooltip("The player plays the Cheer state (Funny Characters' Win: both arms up), on foot with empty hands. Needs Land Star Get to have added the state; without it the body is left alone.")]
        public bool cheerOn = true;
        [Min(0f), Tooltip("Seconds into the clip the cheer starts (the clip's own seconds): 1.35 is just before both arms go up.")] public float cheerFrom = 1.35f;
        [Range(0.2f, 2f), Tooltip("How fast the clip plays.")] public float cheerSpeed = 0.8f;

        [Header("His star (Art/Star/NitroStar.fbx, D-0068)")]
        [Tooltip("His star model. Land Star Get sets it. Empty = no star.")] public GameObject starModel;
        [Tooltip("His star colour for a zone not in the list (one of his Data/Stars materials). Empty = the model's own.")] public Material fallbackStar;
        [Min(0.05f), Tooltip("How wide the star is, in the player's heights.")] public float starSize = 0.42f;
        [Tooltip("Where it rises to over the player, in the player's heights from the feet.")] public float starHeight = 1.3f;
        [Min(0.05f), Tooltip("Seconds it takes to rise from the chest to over the head.")] public float starRise = 0.45f;
        [Min(0f), Tooltip("Turns a second while it shows.")] public float starSpin = 0.65f;
        [Min(0f), Tooltip("When it flares and bursts, seconds in.")] public float flareAt = 0.55f;
        [Min(0f), Tooltip("How much brighter its glow gets at the flare (times its own).")] public float flareGlow = 4f;
        [Min(0f), Tooltip("Its light's brightness (the palette's rim colour). 0 = no light.")] public float lightIntensity = 3f;

        [Header("Bursts at the flare (the D-0258 copies in Prefabs/FX/Melee)")]
        [Tooltip("The sparkles (MeleeStarsGold: Polygon Arsenal's star explosion), tinted toward the palette's rim. Empty = none.")] public ParticleSystem sparkle;
        [Min(0f), Tooltip("Its size at toy size; it grows with the player's shift.")] public float sparkleSize = 1f;
        [Range(0f, 1f), Tooltip("How far the sparkles are tinted toward the rim colour (0 = their own gold).")] public float sparkleTint = 0.6f;
        [Tooltip("The confetti (MeleeConfetti: Polygon Arsenal's confetti explosion), its own colours. Empty = none.")] public ParticleSystem confetti;
        [Min(0f), Tooltip("Its size at toy size.")] public float confettiSize = 0.9f;

        [Header("Sounds (heard flat, not placed)")]
        [Tooltip("The fanfare as the card pops (Case Portman's Level_Up_02).")] public AudioClip fanfare;
        [Range(0f, 1f)] public float fanfareVolume = 0.8f;
        [Tooltip("The chime at the flare (the Playroom pack's Star_Light_Activate).")] public AudioClip chime;
        [Range(0f, 1f)] public float chimeVolume = 0.6f;
        [Tooltip("The kid's cheer, by body (PlayerBody's list order: Male, Female; the Playroom voice pack's Celebration). Empty = none.")] public AudioClip[] voices = new AudioClip[0];
        [Range(0f, 1f)] public float voiceVolume = 0.7f;
        [Range(0f, 1f), Tooltip("The music dips to this share while it plays. 1 = no dip.")] public float musicDuck = 0.35f;

        [Header("The star toast (D-0406: while play goes on, Keep Playing)")]
        [Tooltip("The gold star's toast: the big word in block letters, the star's name, its room's stars as pips and the count. Off (or no pixel look, or block letters not baked): the plain gold toast.")]
        public bool starToastOn = true;
        [Tooltip("The star toast's big word, in block letters.")] public string starToastWord = "SHINY!";

        [Header("The card (his pixel kit; the words are ObjectiveSet's Star Toast)")]
        [Tooltip("Shows STAR COLLECTED!, the earned star title, and the star count.")]
        public bool cardOn = true;
        [Range(32, 160), Tooltip("The big word's size. The pixel font is sharp at whole multiples of 8.")] public int wordSize = 48;
        [Tooltip("Vertical caption offset from screen center (negative = below, in reference canvas pixels).")] public float cardRise = -350f;
        [Min(0.05f), Tooltip("Seconds the card's pop takes.")] public float cardPop = 0.2f;
        [Min(0f), Tooltip("When the card pops, seconds in.")] public float cardAt = 0.55f;

        [Header("Zone colours (his title gradients: Candy, Set1..Set4)")]
        public Palette[] palettes =
        {
            new Palette("Candy", 0x73F1FF, 0xFFF0FC, 0xFF72CC, 0xB24DFF, 0x492393, 0x0A0812),
            new Palette("Set1", 0x9873FF, 0xFFF6F0, 0xFFBC72, 0xFF4D7C, 0x93235A, 0x12080E),
            new Palette("Set2", 0xFF73AB, 0xF5FFF0, 0x86FF72, 0xF3FF4D, 0x938123, 0x120F08),
            new Palette("Set3", 0xFFD373, 0xF0FFFC, 0x72FFF7, 0x4DFF68, 0x2C9323, 0x0A1208),
            new Palette("Set4", 0x7CFF73, 0xF1F0FF, 0x8E72FF, 0x4DB8FF, 0x238093, 0x081212),
        };
        [Tooltip("The zone the player is in (Objectives' current zone) picks a palette and a star colour. A zone not listed: Fallback Palette and Fallback Star.")]
        public ZoneLook[] zones =
        {
            new ZoneLook { zone = "bedroom", palette = "Candy" },
            new ZoneLook { zone = "hallway", palette = "Set1" },
            new ZoneLook { zone = "playroom", palette = "Set2" },
            new ZoneLook { zone = "garden", palette = "Set3" },
            new ZoneLook { zone = "backyard", palette = "Set3" },
            new ZoneLook { zone = "downstairs", palette = "Set4" },
        };
        [Tooltip("The palette for a zone not listed, or no zone.")] public string fallbackPalette = "Candy";

        /// <summary>His star colour Land Star Get puts on each default zone (the nearest of his seven to the zone's palette).</summary>
        public static string DefaultStarFor(string zone)
        {
            switch ((zone ?? "").ToLowerInvariant())
            {
                case "bedroom": return "StarPink";
                case "hallway": return "StarOrange";
                case "playroom": return "StarLime";
                case "garden": case "backyard": return "StarGold";
                case "downstairs": return "StarCyan";
                default: return "";
            }
        }

        /// <summary>The palette and star colour for zone <paramref name="zoneId"/> (null or unknown: the fallbacks).</summary>
        public void LookFor(string zoneId, out Palette palette, out Material star)
        {
            ZoneLook look = null;
            if (!string.IsNullOrEmpty(zoneId) && zones != null)
                foreach (ZoneLook z in zones)
                    if (z != null && string.Equals(z.zone, zoneId, StringComparison.OrdinalIgnoreCase)) { look = z; break; }
            palette = Named(look != null ? look.palette : fallbackPalette) ?? Named(fallbackPalette) ?? new Palette("Candy", 0x73F1FF, 0xFFF0FC, 0xFF72CC, 0xB24DFF, 0x492393, 0x0A0812);
            star = look != null && look.star != null ? look.star : fallbackStar;
        }

        private Palette Named(string name)
        {
            if (palettes == null || string.IsNullOrEmpty(name)) return null;
            foreach (Palette p in palettes) if (p != null && string.Equals(p.name, name, StringComparison.OrdinalIgnoreCase)) return p;
            return null;
        }

        private static StarGotSettings _loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => _loaded = null;

        /// <summary>Resources/StarGot, or these defaults when there is no such asset. Loaded once and kept.</summary>
        public static StarGotSettings Load()
        {
            if (_loaded != null) return _loaded;
            _loaded = Resources.Load<StarGotSettings>(ResourceName);
            if (_loaded == null)
            {
                _loaded = CreateInstance<StarGotSettings>();
                _loaded.name = ResourceName + " (defaults)";
                _loaded.hideFlags = HideFlags.DontSave;
            }
            return _loaded;
        }
    }
}
