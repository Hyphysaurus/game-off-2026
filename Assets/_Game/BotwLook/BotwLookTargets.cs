using UnityEngine;

/// SHIFTBOX: every animated body (the player, the neighbours, the toys that move). Rooms keep their own shaders.
static class BotwLookTargets
{
    public static bool Wants(SkinnedMeshRenderer body) => true;
}
