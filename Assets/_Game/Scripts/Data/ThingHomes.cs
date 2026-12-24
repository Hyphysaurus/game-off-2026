#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0569 (his "bespoke locations that make logical sense in relation to the interactables and the environment, along with risk factors such as
    /// monsters, soldiers, or traps"): what <see cref="GameHomes"/> is for the games, this is for what the player picks up and uses: discs, guns, ammo, cores.
    /// Each has a place somebody would find it at and, mostly, somebody or something that makes it a risk to get it. The rules: the danger lies on the way,
    /// never at a checkpoint; it is made of what the place would have (a cat in the kitchen, bees at a hive); it shows itself before it strikes.
    /// "Keep It As It Stands" writes the scene down here. Data/ThingHomes.asset.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Thing Homes")]
    public sealed class ThingHomes : ScriptableObject
    {
        [System.Serializable]
        public struct Thing
        {
            [Tooltip("Its way in the scene from the root down: Arcade (D-0424)/Disc: Road Hop. A second one of the same name: ...#1.")] public string path;
            public string room;
            [Tooltip("Why it is there, in a few words.")] public string what;
            [Tooltip("What makes it a risk. Empty: it is a safe place, on purpose.")] public string danger;
            public Vector3 position, turn;
            [Tooltip("Its own scale there. 0 = as it is in the scene.")] public float size;
            [Tooltip("Out of the scene: a stand it does not need any more.")] public bool off;
        }

        [System.Serializable]
        public struct Piece
        {
            public string room, name;
            [Tooltip("None: a plain box.")] public GameObject prefab;
            public Vector3 position, turn, scale;
            [Tooltip("None: as the prefab is painted.")] public Material paint;
            [Tooltip("Off: only drawn, nothing to bump into.")] public bool solid;
            [Tooltip("How far a monster may go from here, or a soldier walks about. 0 = as its prefab has it.")] public float reach;
        }

        public const string Path = "Assets/_Game/Data/ThingHomes.asset";
        public Thing[] things = new Thing[0];
        [Tooltip("What was put there for them: furniture, traps, monsters, soldiers, new pickups. All under the scene's root \"House Things\".")] public Piece[] pieces = new Piece[0];

        public static ThingHomes Load() => UnityEditor.AssetDatabase.LoadAssetAtPath<ThingHomes>(Path);
    }
}
#endif
