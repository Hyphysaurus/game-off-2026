using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// D-0552, his "the scene starts out dark, it might be best to gate a majority of these new puzzles": mini games that are
    /// not there until their room's lights are on (<see cref="RoomLights"/>). They come when the switch is pressed, are there at
    /// once on a Continue, and go again on a New Game. In a party they are always there. The game book lists only what is there.
    /// OFF SWITCH: untick this component and all of them stand there from the start.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class LightsOnGames : MonoBehaviour
    {
        [SerializeField, Tooltip("The room whose lights bring them.")] private RoomLights room;
        [SerializeField, Tooltip("The roots of the mini games that wait for the lights.")] private GameObject[] games = new GameObject[0];
        private int _shown = -1;

        private void Awake() => Show(false);
        private void OnDisable() => Show(true);
        private void Update() => Show(room == null || room.On || NetSession.InParty);

        private void Show(bool on)
        {
            if (_shown == (on ? 1 : 0)) return;
            _shown = on ? 1 : 0;
            foreach (GameObject g in games) if (g != null) g.SetActive(on);
        }
    }
}
