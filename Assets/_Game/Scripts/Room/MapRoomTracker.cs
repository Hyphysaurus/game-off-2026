using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Marks the map rooms (MapRoom, D-0394) the solo player walks into, for the save slot, a few times a second. Made by
    /// itself at the first scene and kept; costs nothing in a scene with no map rooms.
    /// </summary>
    internal sealed class MapRoomTracker : MonoBehaviour
    {
        private const string PlayerName = "Player";
        private const float SampleSeconds = 0.25f;
        private Transform _player;
        private MapRoom _last;
        private float _next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Application.isBatchMode) return;
            var runner = new GameObject("Map Room Tracker");
            DontDestroyOnLoad(runner);
            runner.AddComponent<MapRoomTracker>();
        }

        /// <summary>Where the solo player's body is: the first-person rig when it walks apart from the player, else the player.</summary>
        internal static bool PlayerPosition(ref Transform player, out Vector3 position)
        {
            position = default;
            if (player == null)
            {
                GameObject found = GameObject.Find(PlayerName);
                if (found == null) return false;
                player = found.transform;
            }
            FirstPersonMode mode = FirstPersonMode.Active;
            FirstPersonBody body = mode != null ? mode.Body : null;
            position = body != null && body.isActiveAndEnabled && !body.Riding && body.Owner == player ? body.transform.position : player.position;
            return true;
        }

        private void OnEnable() => SaveGame.Changed += Forget;
        private void OnDisable() => SaveGame.Changed -= Forget;
        // Another slot or a New Game: the room the player stands in is to be marked again.
        private void Forget() => _last = null;

        private void LateUpdate()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + SampleSeconds;
            if (MapRoom.All.Count == 0 || !HouseMapState.ActiveGameplay || HouseCarry.Arriving || !HouseAtlasDiscovery.SoloSession ||
                Time.captureFramerate > 0) return;
            if (!PlayerPosition(ref _player, out Vector3 position)) return;
            MapRoom room = MapRoom.At(position);
            if (room == null || room == _last) return;
            _last = room;
            room.MarkVisited();
        }
    }
}
