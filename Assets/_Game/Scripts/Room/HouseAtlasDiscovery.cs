using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShiftJam
{
    /// <summary>Quietly records which atlas areas the solo player has actually entered, even before finding the map.</summary>
    internal sealed class HouseAtlasDiscovery : MonoBehaviour
    {
        private const string RunnerName = "House Atlas Discovery";
        private const string SoloPlayerName = "Player";
        private const string SeenPrefix = "atlas:";
        private const float SampleSeconds = 0.125f;
        private const float PlayerLookupSeconds = 0.5f;
        private const int UnreadVersion = -1;
        private const string BedroomId = "bedroom", PlayroomId = "playroom", TunnelId = "stairway-tunnel";
        private static bool _hasBedroomMap, _hasPlayroomReveal, _hasTunnelExit;

        private static readonly HashSet<string> Visited = new HashSet<string>(StringComparer.Ordinal);
        private static int _cachedSlot;
        private static int _cachedVersion = UnreadVersion;

        private Scene _scene;
        private string _sceneName;
        private PlayerInput _playerInput;
        private float _nextSample;
        private float _nextPlayerLookup;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Visited.Clear();
            _cachedVersion = UnreadVersion;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Application.isBatchMode) return;
            var runner = new GameObject(RunnerName);
            DontDestroyOnLoad(runner);
            runner.AddComponent<HouseAtlasDiscovery>();
        }

        // A join-capable playground with only its original player is still a solo visit.
        internal static bool SoloSession => !OnlineWorld.Active && !NetSession.Online && !NetSession.InParty &&
            (PartyJoin.Current == null || PartyJoin.Current.Count <= 1);

        /// <summary>Whether the active slot has visited this catalog ID. Safe to ask while the foldout is paused.</summary>
        internal static bool HasVisited(string areaId)
        {
            if (!Application.isPlaying || string.IsNullOrEmpty(areaId)) return false;
            RefreshVisits();
            return Visited.Contains(areaId) || (areaId == BedroomId && _hasBedroomMap) ||
                (areaId == PlayroomId && _hasPlayroomReveal) || (areaId == TunnelId && _hasTunnelExit);
        }

        private static void RefreshVisits()
        {
            int version = SaveGame.SeenVersion;
            if (_cachedVersion == version) return;
            _cachedSlot = SaveGame.Slot;
            SaveGame.CopySeenIds(_cachedSlot, SeenPrefix, Visited);
            // Pre-atlas slots have no travel log. Credit only the bedroom pickup, the playroom reveal and the
            // actual tunnel-exit trigger; having a later checkpoint is not proof of every possible route to it.
            _hasBedroomMap = HouseMapState.Owned;
            _hasPlayroomReveal = SaveGame.Seen(_cachedSlot, PlayroomId);
            _hasTunnelExit = SaveGame.Seen(_cachedSlot, StairwaySettings.Load().climbedKey);
            _cachedVersion = version;
        }

        private void LateUpdate()
        {
            float now = Time.unscaledTime;
            if (now < _nextSample) return;
            _nextSample = now + SampleSeconds;

            // Wait for a door's real arrival, not the destination scene's default spawn. The footage rig is not a playthrough.
            if (!HouseMapState.ActiveGameplay || HouseCarry.Arriving || !SoloSession ||
                PauseMenu.FoldoutOwnsInput || Garage.MenuOpen || Time.captureFramerate > 0) return;

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) return;
            if (scene != _scene)
            {
                _scene = scene;
                _sceneName = scene.name;
                _playerInput = null;
                _nextPlayerLookup = now;
            }
            if (!HouseAtlasCatalog.SupportsScene(_sceneName)) return;

            if (_playerInput == null)
            {
                if (now < _nextPlayerLookup) return;
                _nextPlayerLookup = now + PlayerLookupSeconds;
                // Use the authored solo player (also used by TitleMenu and HubDoor), never a camera or a bot.
                GameObject player = GameObject.Find(SoloPlayerName);
                if (player == null || player.scene != scene || !player.TryGetComponent(out _playerInput)) return;
            }
            if (!_playerInput.isActiveAndEnabled || _playerInput.gameObject.scene != scene) return;

            Transform playerRoot = _playerInput.transform;
            FirstPersonMode mode = FirstPersonMode.Active;
            FirstPersonBody body = mode != null ? mode.Body : null;
            // In the separate-body mode the rig moves; in riding mode (and when driving) the player root moves.
            Transform controlled = body != null && body.isActiveAndEnabled && !body.Riding && body.Owner == playerRoot
                ? body.transform : playerRoot;
            ObservePosition(_sceneName, controlled.position);
        }

        /// <summary>Records an observed solo position and returns its area. The map also samples at open, before the next tracking tick.</summary>
        internal static string ObservePosition(string sceneName, Vector3 position)
        {
            string areaId = HouseAtlasCatalog.Locate(sceneName, position);
            if (!string.IsNullOrEmpty(areaId) && Application.isPlaying && SoloSession && !HouseCarry.Arriving && Time.captureFramerate == 0)
            {
                RefreshVisits();
                if (!Visited.Contains(areaId)) SaveGame.MarkSeen(_cachedSlot, SeenPrefix + areaId);
            }
            return areaId;
        }
    }
}
