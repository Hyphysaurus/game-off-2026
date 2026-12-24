using UnityEngine;

namespace ShiftJam
{
    /// <summary>The backyard's two fights (D-0550): the woods nest asleep earns one star, the soldier camp routed another.</summary>
    public sealed class YardQuest : MonoBehaviour
    {
        [SerializeField] private MonsterNest nest;
        [SerializeField] private SquadGate camp;
        [SerializeField] private string nestStar = "yard-lanterns";
        [SerializeField] private string campStar = "yard-soldiers";
        private float _next;

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.5f;
            // AwardStar refuses a star already held, so asking again is harmless
            if (nest != null && nest.isActiveAndEnabled && !nest.Awake_ && !Objectives.HasStar(nestStar)) Objectives.AwardStar(nestStar);
            if (camp != null && camp.Routed && !Objectives.HasStar(campStar)) Objectives.AwardStar(campStar);
        }
    }
}
