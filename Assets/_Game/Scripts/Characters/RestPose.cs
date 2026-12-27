using UnityEngine;

namespace ShiftJam
{
    /// <summary>How a human body's bones are turned when it stands straight, facing ahead, by its avatar. Whatever is put on a bone or turns it by hand
    /// goes by this: a bone's own axes point anywhere, and a clip made for another body may twist it.</summary>
    public static class RestPose
    {
        /// <summary>The bone's turn in the space of the Animator's object. False when the avatar does not know the bone.</summary>
        public static bool Turn(Animator body, Transform bone, out Quaternion turn)
        {
            turn = Quaternion.identity; if (body == null || bone == null || body.avatar == null) return false; SkeletonBone[] rest = body.avatar.humanDescription.skeleton; if (rest == null) return false;
            for (Transform t = bone; t != null && t != body.transform; t = t.parent) { int i = System.Array.FindIndex(rest, r => r.name == t.name); if (i < 0 && t == bone) return false; turn = (i < 0 ? t.localRotation : rest[i].rotation) * turn; }
            return true;
        }
    }
}
