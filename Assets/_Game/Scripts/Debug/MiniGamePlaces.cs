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
        };

        public static MiniGamePlaces Load() => UnityEditor.AssetDatabase.LoadAssetAtPath<MiniGamePlaces>(Path);
        public bool Of(string root, out Place place) { place = places.FirstOrDefault(p => root.StartsWith(p.game + " (D-", System.StringComparison.OrdinalIgnoreCase)); return !string.IsNullOrEmpty(place.game); }
    }
}
#endif
