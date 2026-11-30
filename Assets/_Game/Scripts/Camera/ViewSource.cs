using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Marks a camera as one that can show the game (D-0276): the gameplay rig of every scene and of the online hub
    /// camera, the title's stage. While switched on it is listed in GameView, which decides by its Role which listed
    /// cameras draw and whose Ears hear. A camera without one is not the game's view (Shift Jam > Views > Check Open
    /// Scenes lists such cameras: a tool's fly camera left on draws with the game).
    /// Switch the ViewSource (or its object) off to take a view out; leave the Camera's own switch to GameView.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public sealed class ViewSource : MonoBehaviour
    {
        [SerializeField, Tooltip("What kind of view this is (Data/Views): its rank against the other views and whether it hides them. Empty: it never shows over a view that has a role.")]
        private ViewRole role;

        [SerializeField, Tooltip("The listener that hears for the player while this is the current view. Optional (a party seat's copy has none).")]
        private AudioListener ears;

        private Camera _view;

        public ViewRole Role => role;
        public AudioListener Ears => ears;
        public Camera View => _view != null ? _view : (_view = GetComponent<Camera>());

        /// <summary>Its rank: the role's priority; with no role the lowest there is.</summary>
        public int Priority => role != null ? role.Priority : int.MinValue;

        /// <summary>While it shows, lower roles' cameras are off.</summary>
        public bool Exclusive => role != null && role.Exclusive;

        /// <summary>Sets the role and the ears (a maker, or code that makes a view at run time) and ranks the views again.</summary>
        public void Configure(ViewRole newRole, AudioListener newEars)
        {
            role = newRole;
            ears = newEars;
            if (isActiveAndEnabled) GameView.Rank();
        }

        private void OnEnable() => GameView.Add(this);
        private void OnDisable() => GameView.Remove(this);
    }
}
