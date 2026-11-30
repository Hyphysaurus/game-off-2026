using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The house seen from outside (D-0279): its rooms were built to be seen from inside, so from the garden the upper
    /// rooms float over the ground floor with a gap between the floors, and every room is open to the sky. Shift Jam >
    /// House > Land House Shell makes a skin over it from this: under each upper room, along its outer edges, a skirt wall
    /// from the ground floor's roof (or the ground, where nothing is below) up to that room's floor; on top of each room a
    /// roof. Every face looks outward only (one-sided, no colliders): nothing changes inside the house, for the eye or for
    /// play. Rooms are measured from their own walls, floors and ceilings each run, so a moved room gets its skin back by
    /// running the maker again.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/House Shell Settings", fileName = "HouseShellSettings")]
    public sealed class HouseShellSettings : ScriptableObject
    {
        public const string AssetPath = "Assets/_Game/Data/House/HouseShellSettings.asset";

        [Tooltip("The house: every room is a child of this (a scene path).")] public string houseRoot = "Environment/Zones";
        [Tooltip("Children of the house root that are not rooms (the outside, the rides).")] public string[] notRooms = { "R0_Outside", "Rides" };
        [Tooltip("The room on the ground: the upper rooms' skirts start on its roof where they stand over it.")] public string groundFloor = "Downstairs";
        [Tooltip("Rooms that get no roof (their own tall parts would show through a flat one).")] public string[] noRoof = { "R2_FlatzoneHallway" };

        [Header("Look")]
        [Tooltip("The upper rooms' skirts: the brick of their own outer walls.")] public Material skirt;
        [Tooltip("The roofs. Empty: a plain slate made on the first run.")] public Material roof;
        [Tooltip("World units of one texture repeat on the skirts (the walls' own brick repeats every 130).")] public float textureTile = 130f;
        [Tooltip("Skirts are laid in pieces this long, each deciding on its own whether the ground floor's roof or the ground is under it.")] public float skirtStep = 16f;
        [Tooltip("The roofs' colour when the maker makes their material.")] public Color roofColour = new Color(0.33f, 0.35f, 0.4f);
        [Tooltip("How far a roof stands above its room's highest wall, so it never flickers with the wall tops.")] public float roofLift = 0.6f;
    }
}
