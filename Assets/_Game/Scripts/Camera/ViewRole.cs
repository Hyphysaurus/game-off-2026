using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A kind of view (D-0276): how it ranks against the other views and whether it hides them while it shows. One asset a
    /// kind under Data/Views (Gameplay, Title; Shift Jam > Views > Make View Roles makes the missing ones and never touches
    /// one that is there). A ViewSource names its role; GameView ranks the switched-on sources by it.
    /// </summary>
    [CreateAssetMenu(menuName = "Shift Jam/View Role", fileName = "ViewRole")]
    public sealed class ViewRole : ScriptableObject
    {
        [SerializeField, Tooltip("Higher shows over lower: the title (100) over the game (0).")]
        private int priority;

        [SerializeField, Tooltip("While a view of this role shows, the cameras of lower roles are switched off (their scripts run on; they come back on when it goes). Off: they keep drawing and this view's camera draws as well.")]
        private bool exclusive = true;

        public int Priority => priority;
        public bool Exclusive => exclusive;

#if UNITY_EDITOR
        /// <summary>The maker's first values for a role it makes (never called on a role that exists).</summary>
        public void SetUp(int newPriority, bool newExclusive) { priority = newPriority; exclusive = newExclusive; }
#endif
    }
}
