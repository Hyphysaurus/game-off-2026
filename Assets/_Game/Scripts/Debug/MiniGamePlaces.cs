#if UNITY_EDITOR
using System.Linq;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Where mini games should go when their landers run again (D-0541): a room and a wished place that take the place of the
    /// lander's own. A game that is not listed keeps its lander's wish. Data/MiniGamePlaces.asset.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Mini Game Places")]
    public sealed class MiniGamePlaces : ScriptableObject
    {
        [System.Serializable]
        public struct Place
        {
            [Tooltip("The root's name up to its number: Ring Toss")] public string game;
            [Tooltip("The room its star is filed under.")] public string room;
            [Tooltip("On the floor of that room.")] public Vector3 wish;
            public float within;
            [Tooltip("A stall of the garden's fairground: gets a booth behind it and a sign with its name.")] public bool fair;
        }
        public const string Path = "Assets/_Game/Data/MiniGamePlaces.asset";
        [Tooltip("Two games' E spots should stand at least so far apart. When a room has no such place left, the next number counts.")] public float[] apart = { 35f, 30f, 25f };
        public Place[] places =
        {
            new Place { game = "Twin Tiles", room = "Games Room", wish = new Vector3(158f, 0f, -70f), within = 70f },
            new Place { game = "Shut The Box", room = "Games Room", wish = new Vector3(194f, 0f, -70f), within = 70f },
            new Place { game = "Mirror Picture", room = "Games Room", wish = new Vector3(230f, 0f, -70f), within = 70f },
            new Place { game = "Ring Sorting", room = "Games Room", wish = new Vector3(264f, 0f, -70f), within = 70f },
            new Place { game = "Gear Table", room = "Games Room", wish = new Vector3(158f, 0f, -34f), within = 70f },
            new Place { game = "Spot The Difference", room = "Games Room", wish = new Vector3(194f, 0f, -34f), within = 70f },
            new Place { game = "Nine Mens Morris", room = "Games Room", wish = new Vector3(230f, 0f, -34f), within = 70f },
            new Place { game = "Dress Alike", room = "Games Room", wish = new Vector3(150f, 0f, 2f), within = 70f },
            new Place { game = "Sliding Picture", room = "Games Room", wish = new Vector3(183f, 0f, 2f), within = 70f },
            new Place { game = "Sum Run", room = "Games Room", wish = new Vector3(230f, 0f, 38f), within = 70f },
            new Place { game = "Yarn", room = "Games Room", wish = new Vector3(158f, 0f, 38f), within = 70f },
            new Place { game = "Guess The Word", room = "Games Room", wish = new Vector3(264f, 0f, 18f), within = 70f },
            new Place { game = "Ring Toss", room = "Garden", wish = new Vector3(690f, -160f, 110f), within = 60f, fair = true },
            new Place { game = "Can Throw", room = "Garden", wish = new Vector3(735f, -160f, 110f), within = 60f, fair = true },
            new Place { game = "Bell Duel", room = "Garden", wish = new Vector3(780f, -160f, 110f), within = 60f, fair = true },
            new Place { game = "Tug Of War", room = "Garden", wish = new Vector3(825f, -160f, 110f), within = 60f, fair = true },
            new Place { game = "Sandwich Stand", room = "Garden", wish = new Vector3(690f, -160f, 196f), within = 60f, fair = true },
            new Place { game = "Waiter", room = "Garden", wish = new Vector3(735f, -160f, 196f), within = 60f, fair = true },
            new Place { game = "Balloon Bounce", room = "Garden", wish = new Vector3(780f, -160f, 196f), within = 60f, fair = true },
            // D-0552: out of the crowded bedroom and living room: the upstairs hall, the east lawn, the pond lawn
            new Place { game = "Odd Ball", room = "Games Room", wish = new Vector3(168f, 0f, 108f), within = 60f },
            new Place { game = "Push Your Luck", room = "Games Room", wish = new Vector3(203f, 0f, 108f), within = 60f },
            new Place { game = "Reversi", room = "Games Room", wish = new Vector3(240f, 0f, 107f), within = 60f },
            new Place { game = "Pinball", room = "Games Room", wish = new Vector3(279f, 0f, 96f), within = 60f },
            new Place { game = "Rail Puzzle", room = "Games Room", wish = new Vector3(317f, 0f, 107f), within = 60f },
            new Place { game = "Dance Mat", room = "Garden", wish = new Vector3(244f, -160f, 150f), within = 60f },
            new Place { game = "Ring Tower", room = "Garden", wish = new Vector3(280f, -160f, 205f), within = 60f },
            new Place { game = "Domino Line", room = "Garden", wish = new Vector3(160f, -160f, 240f), within = 60f },
            new Place { game = "Goalkeeper", room = "Garden", wish = new Vector3(868f, -160f, 80f), within = 60f },
            new Place { game = "Crane", room = "Garden", wish = new Vector3(840f, -160f, 40f), within = 60f },
            new Place { game = "Balloon Landing", room = "Garden", wish = new Vector3(840f, -160f, -40f), within = 60f },
            new Place { game = "Marble Ring", room = "Garden", wish = new Vector3(796f, -160f, -80f), within = 60f },
            new Place { game = "Marble Maze", room = "Garden", wish = new Vector3(930f, -160f, 242f), within = 60f },
            new Place { game = "Catch the Rabbit", room = "Garden", wish = new Vector3(-200f, -160f, 160f), within = 60f },
            // D-0555: the garage, from the playroom and the downstairs
            new Place { game = "Parking Jam", room = "Garage", wish = new Vector3(-112f, -160f, -60f), within = 40f },
            new Place { game = "Car Jump", room = "Garage", wish = new Vector3(-24f, -160f, 20f), within = 40f },
            new Place { game = "Cross The Traffic", room = "Garage", wish = new Vector3(-76f, -160f, -66f), within = 40f },
            new Place { game = "Hurdle Race", room = "Garage", wish = new Vector3(-112f, -160f, 56f), within = 40f },
            new Place { game = "Block Shower", room = "Garage", wish = new Vector3(-40f, -160f, 52f), within = 40f },
            new Place { game = "Sliding Walls", room = "Garage", wish = new Vector3(8f, -160f, 16f), within = 40f },
            new Place { game = "Slot Race", room = "Garage", wish = new Vector3(-32f, -160f, 86f), within = 40f },
            new Place { game = "Cannon Forts", room = "Garage", wish = new Vector3(-78f, -160f, 72f), within = 40f },
            new Place { game = "Crumbling Floor", room = "Garage", wish = new Vector3(-76f, -160f, 34f), within = 40f },
            new Place { game = "Bull Ring", room = "Garage", wish = new Vector3(-40f, -160f, -58f), within = 40f },
            new Place { game = "Box Pushing", room = "Garage", wish = new Vector3(-4f, -160f, -62f), within = 40f },
            new Place { game = "Skip Bar", room = "Garage", wish = new Vector3(-112f, -160f, -96f), within = 40f },
        };

        public static MiniGamePlaces Load() => UnityEditor.AssetDatabase.LoadAssetAtPath<MiniGamePlaces>(Path);
        public bool Of(string root, out Place place) { place = places.FirstOrDefault(p => root.StartsWith(p.game + " (D-", System.StringComparison.OrdinalIgnoreCase)); return !string.IsNullOrEmpty(place.game); }
    }
}
#endif
