#if UNITY_EDITOR
using System.Linq;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0568 (his "focus on how each specific game and interactable interfaces within the environment itself"): every game has a home. Not "open floor,
    /// 35 from the next one", as MiniGamePlaces had it, which laid them out in rows, but a spot somebody would really play it at: chess on the round table by the
    /// window, the keyboard before its computer. This holds where each one stands and turns, and the furniture that was put there for it. Everything can be moved
    /// by hand in the scene; "Keep It As It Stands" then writes it down here. Data/GameHomes.asset.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Game Homes")]
    public sealed class GameHomes : ScriptableObject
    {
        public enum Player { Both, Toy, LifeSize }

        [System.Serializable]
        public struct Home
        {
            [Tooltip("The root's name up to its number: Ring Toss")] public string game;
            [Tooltip("The room its star is filed under.")] public string room;
            [Tooltip("Why it is there, in a few words: \"on the round table by the window, against the bear\". Without it the game has no home.")] public string what;
            [Tooltip("Who gets to it there. A game up on furniture without a way for a toy is for life size only.")] public Player player;
            [Tooltip("Where its Play spot is, and how the game is turned.")] public Vector3 position, turn;
        }

        [System.Serializable]
        public struct Piece
        {
            public string room, name;
            [Tooltip("None: a plain box.")] public GameObject prefab;
            public Vector3 position, turn, scale;
            [Tooltip("None: as the prefab is painted.")] public Material paint;
            [Tooltip("Off: only drawn, nothing to bump into.")] public bool solid;
        }

        public const string Path = "Assets/_Game/Data/GameHomes.asset";
        public Home[] homes = new Home[0];
        [Tooltip("The furniture and small things put there for the games, all under the scene's root \"House Homes\".")] public Piece[] pieces = new Piece[0];

        public static GameHomes Load() => UnityEditor.AssetDatabase.LoadAssetAtPath<GameHomes>(Path);
        public bool Of(string root, out Home home) { home = homes.FirstOrDefault(h => root.StartsWith(h.game + " (D-", System.StringComparison.OrdinalIgnoreCase)); return !string.IsNullOrEmpty(home.game); }
        /// <summary>The same, from the asset.</summary>
        public static bool Has(string root, out Home home) { home = default; GameHomes all = Load(); return all != null && all.Of(root, out home); }
    }
}
#endif
