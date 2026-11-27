using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Pictures painted on the house's walls as URP decals (D-0268; first: his graffiti SHIFT over the bed, D-0260).
    /// Read by the maker Shift Jam > House > Land Wall Art (D-0268), which places one decal per row under Room/WallArt
    /// and replaces them on every run. Resources/WallArt (the maker makes it with his graffiti row when missing).
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/Wall Art", fileName = "WallArt")]
    public sealed class WallArtSettings : ScriptableObject
    {
        public const string ResourceName = "WallArt";

        [System.Serializable]
        public sealed class Piece
        {
            [Tooltip("Its object's name under Room/WallArt.")] public string id = "";
            [Tooltip("Placed. Off = left out on the next run.")] public bool on = true;
            [Tooltip("The picture (its alpha cuts it out).")] public Texture2D picture;
            [Tooltip("Its middle on the wall, world units.")] public Vector3 at;
            [Tooltip("The way the wall faces INTO the room (the decal points the other way, onto the wall).")] public Vector3 wallFaces = Vector3.left;
            [Min(1f), Tooltip("Its width (world units); the height follows the picture.")] public float width = 90f;
            [Min(0.5f), Tooltip("How deep the decal reaches into the wall (world units).")] public float depth = 8f;
        }

        [Tooltip("Every piece of wall art.")] public Piece[] pieces = new Piece[0];
    }
}
