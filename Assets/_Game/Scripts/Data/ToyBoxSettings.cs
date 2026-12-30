using System;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The inside of the toy box (D-0576): how many squares each weapon takes, what the gear says, and every word on the
    /// screen. Resources/ToyBox. All words are placeholders: his to rewrite.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Toy Box")]
    public sealed class ToyBoxSettings : ScriptableObject
    {
        public const string ResourcePath = "ToyBox";
        /// <summary>The weapons' side: squares across and down, and how many of the columns are the toy's half.</summary>
        public const int Wide = 10, High = 5, ToyWide = 5;

        /// <summary>One kind of weapon as it lies in the box.</summary>
        [Serializable]
        public sealed class Arm
        {
            [Tooltip("Saved with the box: never rename.")] public string id = "";
            public Weapon prefab;
            [Range(1, ToyWide), Tooltip("Squares across.")] public int wide = 2;
            [Range(1, High), Tooltip("Squares down.")] public int high = 1;
            [Tooltip("Extra turn of its picture, degrees.")] public Vector3 turn;
            [Range(0.5f, 3f), Tooltip("How much lighter its picture is than the model (the guns are dark).")] public float bright = 1.3f;
            [TextArea, Tooltip("What is on its back, under Look Closer.")] public string clue = "";
        }

        public enum GearKind { Flashlight, Parachute, Plane, Hook, Map, Charge, Grenades, Later, Springs, Skates }

        /// <summary>One hollow of the gear side.</summary>
        [Serializable]
        public sealed class Gear
        {
            public GearKind kind;
            public string title = "";
            [Tooltip("Its key, on the keyboard and on a pad.")] public string key = "", padKey = "";
            [TextArea, Tooltip("What it does.")] public string words = "";
            [TextArea, Tooltip("Shown while it has not been found: where to look.")] public string missing = "";
            [TextArea, Tooltip("What is on its back, under Look Closer. Empty: nothing.")] public string clue = "";
            [Tooltip("The model its picture is taken of.")] public GameObject model;
            [Tooltip("Extra turn of its picture, degrees.")] public Vector3 turn;
            [Range(0.5f, 3f)] public float bright = 1.2f;
        }

        /// <summary>One side of the box: what it is made of (D-0612).</summary>
        [Serializable]
        public sealed class SideLook
        {
            [Tooltip("The wall, and the gaps between its planks (the same colour: no planks).")] public Color wall = Color.black, seam = Color.black;
            [Tooltip("The edge of the wall, and the heading with the words' frame.")] public Color rim = Color.white, tint = Color.white;
            public SideLook() { }
            public SideLook(int wall, int seam, int rim, int tint) { this.wall = Hex(wall); this.seam = Hex(seam); this.rim = Hex(rim); this.tint = Hex(tint); }
            private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        public enum LidItem { Resume, Options, Keys, Stuck, Title, Quit }

        /// <summary>One slab of the lid.</summary>
        [Serializable]
        public sealed class LidRow
        {
            public LidItem what;
            public string title = "";
            [TextArea] public string words = "";
            [TextArea, Tooltip("Asked once more before it is done, with these words. Empty: done at once.")] public string sure = "";
            public LidRow() { }
            public LidRow(LidItem what, string title, string words, string sure = "") { this.what = what; this.title = title; this.words = words; this.sure = sure; }
        }

        public enum Option { Volume, Fullscreen, Graphics, LookSpeed, InvertY, Shots, Outlines, Body, Credits }

        /// <summary>One row of the options; what it does is in PlayerOptionRows.</summary>
        [Serializable]
        public sealed class OptionRow
        {
            public Option what;
            public string title = "";
            [TextArea] public string words = "";
            [Tooltip("The words for its choices, in order. A bar and Body have none.")] public string[] values = new string[0];
            public OptionRow() { }
            public OptionRow(Option what, string title, string words, params string[] values) { this.what = what; this.title = title; this.words = words; this.values = values; }
        }

        [Serializable]
        public sealed class OptionPage
        {
            public string title = "";
            public OptionRow[] rows = new OptionRow[0];
            public OptionPage() { }
            public OptionPage(string title, params OptionRow[] rows) { this.title = title; this.rows = rows; }
        }

        [Tooltip("OFF SWITCH (D-0612): unticked, Esc opens the pause menu of slabs as before, M the map in full, and the box has no lid side.")] public bool lidIsPause = true;
        [Tooltip("OFF SWITCH: unticked, weapons are swapped and dropped as before and the box does not open.")] public bool on = true;
        [Tooltip("What is in the box is kept in the save slot (only in the house itself).")] public bool keepInSave = true;
        [Tooltip("Magazines a second gun of a kind gives instead of itself.")] [Min(0)] public int spareMagazines = 2;
        public Arm[] arms = new Arm[0];
        public Gear[] gear = new Gear[0];
        [Tooltip("The model of the spare darts' boxes.")] public GameObject dartModel;

        [Header("Drawing")]
        [Tooltip("Makes the models' pictures into pixels with an outline (shader ShiftJam/PixelToy).")] public Material pixel;
        [Tooltip("Seconds a turn of the box takes, and in how many jumps.")] [Min(0.05f)] public float turnSeconds = 0.5f;
        [Min(1)] public int turnJumps = 9;
        [Tooltip("Tab let go sooner than this opens the stars; held longer it is the quick look at the goal. Seconds.")] [Range(0.1f, 0.6f)] public float tabTap = 0.25f;

        [Tooltip("The five sides in order: the lid, gear, weapons, map, stars.")]
        public SideLook[] looks =
        {
            new SideLook(0xB8642F, 0x8F4820, 0xFFE9C4, 0xFF9B4A), new SideLook(0x0F5266, 0x0F5266, 0x73F1FF, 0x73F1FF), new SideLook(0x8A2247, 0x8A2247, 0xFF72CC, 0xFF72CC),
            new SideLook(0xFFE9C4, 0xFFE9C4, 0xF5C84C, 0xF5C84C), new SideLook(0x17357A, 0x17357A, 0xC98AFF, 0xC98AFF),
        };

        [Header("The lid (D-0612)")]
        public LidRow[] lid =
        {
            new LidRow(LidItem.Resume, "RESUME", "Close the lid and go on."),
            new LidRow(LidItem.Options, "OPTIONS", "Sound, picture, controls and comfort."),
            new LidRow(LidItem.Keys, "KEYS", "Every key and button, on one page."),
            new LidRow(LidItem.Stuck, "I AM STUCK", "Back to your last checkpoint. You keep everything."),
            new LidRow(LidItem.Title, "TITLE SCREEN", "Back to the title. You carry on from your last flag.", "You carry on from your last flag. Stars and finds are kept."),
            new LidRow(LidItem.Quit, "QUIT", "Closes the game. You carry on from your last flag.", "You carry on from your last flag. Stars and finds are kept."),
        };
        public OptionPage[] options =
        {
            new OptionPage("SOUND", new OptionRow(Option.Volume, "EVERYTHING", "All sound together.")),
            new OptionPage("PICTURE", new OptionRow(Option.Fullscreen, "WINDOW", "Fill the screen, or a window you can move.", "WINDOWED", "FULL SCREEN"), new OptionRow(Option.Graphics, "GRAPHICS", "Low runs faster: softer shadows, no extra glow.", "LOW", "HIGH")),
            new OptionPage("CONTROLS", new OptionRow(Option.LookSpeed, "LOOK SPEED", "Mouse and stick."), new OptionRow(Option.InvertY, "INVERT UP AND DOWN", "Pull back to look up.", "OFF", "ON"), new OptionRow(Option.Shots, "DARTS", "Foam darts fly and drop. Instant ones hit at once.", "INSTANT", "FOAM")),
            new OptionPage("COMFORT", new OptionRow(Option.Outlines, "GOLD OUTLINES", "The edge round what you can use.", "THIN", "THICK"), new OptionRow(Option.Body, "BODY", "Who you are. It changes the next time a place loads."), new OptionRow(Option.Credits, "CREDITS", "Everybody whose work is in here.")),
        };
        public string optionsTitle = "OPTIONS", nextPage = "ANOTHER PAGE", backToLid = "BACK TO THE LID", choose = "CHOOSE", yes = "YES", change = "CHANGE", show = "SHOW";
        [Tooltip("Added to an option that does nothing in the editor.")] public string builtOnly = " (Only in the built game.)";
        [Tooltip("I Am Stuck, when it cannot be done.")] public string stuckCar = "Get out of the car first.", stuckNot = "Not just now.";
        [Tooltip("Title Screen, in a party.")] public string leaveParty = "LEAVE PARTY", leavePartyWords = "Leave the others and go back to the title.", leavePartySure = "The others play on without you.";
        [Tooltip("{0} = the slot's number.")] public string slot = "SLOT {0}";
        [Tooltip("{0} = the room, {1} = the size.")] public string slotNow = "{0}, {1}";
        public string asToy = "as a toy", asKid = "life size", inParty = "PLAYING TOGETHER", inPartyWords = "The game goes on while this is open.";
        [Tooltip("{0} of {1}.")] public string slotStars = "{0} / {1} stars";
        [Tooltip("{0} = when.")] public string slotSaved = "Last flag: {0}", slotEmpty = "No flag reached yet.";

        [Header("Words")]
        [Tooltip("The five sides in order: the lid, gear, weapons, map, stars.")] public string[] sides = { "PAUSED", "GEAR", "WEAPONS", "MAP", "STARS" };
        public string unknown = "???";
        [Tooltip("The item slot (D-0610).")] public string putInSlot = "PUT IN THE SLOT", inSlot = "IN SLOT";
        public string putInHand = "PUT IN HAND", putAway = "PUT AWAY", lookCloser = "LOOK CLOSER", move = "MOVE", setDown = "SET DOWN", openMap = "OPEN THE MAP", turnBox = "TURN THE BOX", closeLid = "CLOSE THE LID",
            putBack = "PUT IT BACK", turnRound = "TURN IT ROUND", beBig = "BE LIFE SIZE", beToy = "BE A TOY", inHand = "IN HAND", bigOnly = "LIFE SIZE ONLY";
        [Tooltip("{0} x {1} = squares.")] public string squares = "{0} x {1} squares. ";
        [Tooltip("{0} = rounds in it, {1} = spare ones.")] public string rounds = "{0} darts in it, {1} spare. ";
        public string toyCan = "A toy can carry it.", toyCannot = "In the life-size half: grow to reach it.", onlyBig = "In the life-size half: out of a toy's reach.";
        public string noWeapons = "Nothing in here yet. Every weapon you take lands in the box.";
        [Tooltip("{0} = spare darts of all the guns.")] public string dartBox = "{0} spare darts, for every gun together.";
        public string full = "The toy box is full: leave something behind first (Z drops what is in your hand)";
        [Tooltip("{0} = the weapon.")] public string takeDarts = "Take the darts from the {0}";
        [Tooltip("{0} = the weapon.")] public string gotDarts = "More darts for the {0}";
        [Tooltip("{0} = the weapon.")] public string wentInBox = "{0} is in the toy box";
        [Tooltip("{0} = the weapon that stays on the floor.")] public string leftBehind = "No room in the toy box: the {0} stays here";
        public string howToOpen = "<b>{0}</b>  the toy box: all you have found";
        [Tooltip("{0} = the room, {1} = stars held, {2} = stars there.")] public string starsIn = "{0}: {1} of {2}";
        public string mapWords = "Your map, as it is now. It opens in full from here, and with M.", mapElsewhere = "The map is of the house, and you are somewhere else just now.", otherFloor = "ANOTHER FLOOR", otherRoom = "ANOTHER ROOM";
        public string starGot = "Got it.", starOut = "Still out there.", starHidden = "You have not been there yet.";
        [Tooltip("{0} of {1}.")] public string starsAll = "{0} of {1} gold stars", starsHere = "{0} of {1} found here.";
        public string itsStars = "ITS STARS", backToRooms = "THE ROOMS", more = "MORE";

        private static ToyBoxSettings _asked;
        /// <summary>The asset, or null (no box: everything as it was before D-0576).</summary>
        public static ToyBoxSettings Get() { if (_asked == null) _asked = Resources.Load<ToyBoxSettings>(ResourcePath); return _asked; }

        /// <summary>The kind <paramref name="weapon"/> is of (a copy, the prefab itself or one lying about), or null.</summary>
        public Arm For(Weapon weapon)
        {
            if (weapon == null) return null;
            foreach (Arm arm in arms) if (arm != null && arm.prefab != null && arm.prefab.DisplayName == weapon.DisplayName) return arm;
            return null;
        }

        public Arm ById(string id) { foreach (Arm arm in arms) if (arm != null && arm.id == id) return arm; return null; }
    }
}
