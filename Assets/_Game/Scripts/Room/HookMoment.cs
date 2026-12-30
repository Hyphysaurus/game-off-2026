using UnityEngine;

namespace ShiftJam
{
    /// <summary>D-0664, act one's hook moment: the hook comes out of the knights' chest on top of their castle. Once the card is shut the crane winds, and a short
    /// look round shows where it leads: the crane's ring, the loop on the shelf, the fan, Saturn. Once per save (RoomReveal's own id).</summary>
    public sealed class HookMoment : MonoBehaviour
    {
        [SerializeField, Tooltip("The hook has to be taken this near to here.")] private float near = 14f;
        [SerializeField] private RoomReveal look; [SerializeField, Min(0f)] private float waits = 0.5f;
        [SerializeField] private AudioSource crane;
        private bool _known, _had, _due; private float _free;

        private void Update()
        {
            Grapple hook = Grapple.Local; if (hook == null) return; if (!_known) { _known = true; _had = hook.Owned; return; }
            if (hook.Owned != _had) { _had = hook.Owned; if (_had && (hook.transform.position - transform.position).sqrMagnitude < near * near) { _due = true; _free = 0f; } }
            if (!_due) return; if (TreasureGet.Playing || NetSession.InParty || !hook.TryGetComponent(out PlayerMotor motor) || !motor.Grounded) { _free = 0f; return; }
            _free += Time.deltaTime; if (_free < waits) return; _due = false; if (crane != null) crane.Play(); if (look != null) look.Play();
        }
    }
}
