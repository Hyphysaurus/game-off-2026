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

        public enum GearKind { Flashlight, Parachute, Plane, Hook, Map, Charge, Grenades, Later, Springs }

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

        [Header("Words")]
        public string[] sides = { "GEAR", "WEAPONS", "HOUSE MAP", "STICKERS" };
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
        [Tooltip("{0} of {1}.")] public string starsAll = "{0} of {1} gold stars";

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
