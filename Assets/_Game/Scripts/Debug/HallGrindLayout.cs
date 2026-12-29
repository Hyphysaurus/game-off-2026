#if UNITY_EDITOR
using UnityEngine;

namespace ShiftJam
{
    /// <summary>Where the flat hallway's rails are (D-0647): world units. The hall is x -60 to 232, z -160 to -140, its floor at 0; the side-on part
    /// (x -23 to 81) has its lane at z -150, and the big gap is x 172 to 206. Change a number and run Shift Jam > House > Hall Grind: Land.</summary>
    [CreateAssetMenu(menuName = "Shift Jam/Hall Grind Layout")]
    public sealed class HallGrindLayout : ScriptableObject
    {
        public const string Path = "Assets/_Game/Data/House/HallGrindLayout.asset";

        public float thick = 0.2f, coin = 1.5f;
        [Header("Side-on: down from the last rope, over the slime")]
        public Vector3[] flat = { new Vector3(43.5f, 8.2f, -150f), new Vector3(48f, 6.8f, -150f), new Vector3(53f, 5.6f, -150f), new Vector3(57f, 3.4f, -150f), new Vector3(60.5f, 1.6f, -150f) };
        [Header("Two rails over the floor and its slimes: hop from the first to the second")]
        public Vector3[] first = { new Vector3(99f, 0.9f, -151.5f), new Vector3(105f, 2.8f, -152.5f), new Vector3(112f, 5.2f, -153f), new Vector3(122f, 5.6f, -153f), new Vector3(133f, 5.4f, -153f) };
        public Vector3[] second = { new Vector3(120f, 5.4f, -146.5f), new Vector3(130f, 5.6f, -146.5f), new Vector3(139f, 5.4f, -146.5f), new Vector3(147f, 3.2f, -148f), new Vector3(154f, 1.2f, -149.5f) };
        [Header("The same hop in the dark, over the big gap")]
        public Vector3[] third = { new Vector3(168.8f, 0.9f, -150f), new Vector3(174f, 2f, -149f), new Vector3(182f, 3.5f, -147f), new Vector3(192f, 3.7f, -146.5f) };
        public Vector3[] fourth = { new Vector3(182f, 3.7f, -153.5f), new Vector3(192f, 3.5f, -153.5f), new Vector3(200f, 2.3f, -152f), new Vector3(207f, 1f, -150.5f) };
        [Header("The net under the gap")]
        public Rect gap = Rect.MinMaxRect(172f, -160f, 206f, -140f); public float net = -3.5f; public float mesh = 1.7f;
        [Tooltip("The net is there until this room has been visited; after that the gap is the way down it always was.")] public string openedBy = "living-room";
        [TextArea] public string shutWords = "A net. The way down opens once you have been in the living room.";
        [Header("The slimes (they walk about their own patch): x, z; half as big a patch")]
        public Vector2[] slimes = { new Vector2(109f, -150f), new Vector2(136f, -150f) }; public Vector3 patch = new Vector3(5f, 6f, 5f);
        [Header("The sign by the first rail")]
        public Vector3 sign = new Vector3(112f, 3.2f, -140.2f); [TextArea] public string signWords = "Jump on to ride.\nHold a side and jump\nto hop to the next rail.";

        [Header("What moved to the playroom's fort")]
        public Vector3[] skittles = { new Vector3(593f, 0f, -78f), new Vector3(598f, 0f, -84f), new Vector3(603f, 0f, -90f) };
        public Vector3 rifle = new Vector3(610f, 0f, -88f), cover = new Vector3(652f, 0.1f, -58f), soldier = new Vector3(656f, 0.02f, -36f); public float soldierYaw = 180f;
        public Vector3 dartSign = new Vector3(607f, 1.75f, -81f); public float dartSignYaw = 90f; [TextArea] public string dartWords = "Click shoot   Right click aim\nR reload";
        [Header("What moved to the basement")]
        public Vector3 belt = new Vector3(140f, -272f, -62f); public string beltWhat = "a sorting belt on the basement floor";
    }
}
#endif
