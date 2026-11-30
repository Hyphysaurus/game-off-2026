using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShiftJam
{
    public sealed partial class PauseMenu
    {
        private const string FoldoutSlab = "Pause_HouseMap", FoldoutTitle = "House Map";
        private const float FoldoutSlabY = -0.40f;
        private const int FoldoutSorting = 1000, NoFoldoutFrame = -1;
        private static readonly Vector2 FoldoutResolution = new Vector2(1920f, 1080f);
        private static bool _foldoutOpen;
        private static int _foldoutClosedFrame = NoFoldoutFrame;
        private int _foldoutOpenedFrame;
        private bool _mapOnModel, _returnToGame, _atlasIndexOpen, _padHints, _navigationWasOn;
        private int _selectedSheet;
        private string _currentAreaId;
        private bool _cursorWasVisible, _audioWasPaused;
        private CursorLockMode _cursorBeforePause;
        private EventSystem _foldoutEvents;
        private Button _mapButton;
        private HouseFoldoutView _foldoutView;
        private Vector3 _mapPosition, _mapFacing, _mapView;

        // Also consume the dismissing frame: Esc must not simultaneously leave first person or open another overlay.
        internal static bool FoldoutOwnsInput => _foldoutOpen || _foldoutClosedFrame == Time.frameCount;
        private static void ResetFoldoutFocus() { _foldoutOpen = false; _foldoutClosedFrame = NoFoldoutFrame; }

        private bool CanReadFoldout()
        {
            if (!HouseAtlasDiscovery.SoloSession || HouseCarry.Arriving || !HouseAtlasCatalog.SupportsScene(SceneManager.GetActiveScene().name) || !HouseMapState.Owned ||
                GameFlow.ShowingCard || Opening.Playing || StarGot.Playing || StickerChart.IsOpen || KeyHelp.IsOpen || DebugConsole.IsOpen) return false;
            if (IsOpen) return _input != null && _inputWasOn;
            var player = GameObject.Find("Player");
            return player != null && player.TryGetComponent(out PlayerInput input) && input.isActiveAndEnabled;
        }

        private void OpenFoldout(bool returnToGame)
        {
            _returnToGame = returnToGame;
            _foldoutOpen = true;
            _foldoutOpenedFrame = Time.frameCount;
            _root.SetActive(false);
            HideModel();
            if (_prompts != null) _prompts.Hide();
            _foldoutEvents = EventSystem.current;
            if (_foldoutEvents != null)
            {
                _navigationWasOn = _foldoutEvents.sendNavigationEvents;
                _foldoutEvents.SetSelectedGameObject(null);
                _foldoutEvents.sendNavigationEvents = false;
            }
            if (_foldoutView == null)
            {
                var host = new GameObject("House Foldout", typeof(RectTransform));
                host.transform.SetParent(transform, false);
                var canvas = host.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = FoldoutSorting;
                var scaler = host.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = FoldoutResolution;
                scaler.matchWidthOrHeight = 0.5f;
                host.AddComponent<GraphicRaycaster>();
                _foldoutView = host.AddComponent<HouseFoldoutView>();
                _foldoutView.Initialize();
                _foldoutView.BindPointerActions(OpenSheet, PreviousSheet, NextSheet, ToggleAtlasIndex, LeaveFoldout);
            }
            _foldoutView.gameObject.SetActive(true);
            var fps = FirstPersonMode.Active;
            var eyeBody = fps != null ? fps.Body : null;
            var body = eyeBody != null && !eyeBody.Riding ? eyeBody.transform : _input.transform;
            var camera = PlayerSlot.ViewFor(_input);
            _mapPosition = body.position;
            _mapFacing = body.forward;
            _mapView = camera == null ? body.forward : eyeBody != null ? Vector3.Cross(camera.transform.right, Vector3.up) : camera.transform.forward;
            _currentAreaId = HouseAtlasDiscovery.ObservePosition(SceneManager.GetActiveScene().name, _mapPosition);
            int current = HouseAtlasCatalog.IndexOf(_currentAreaId);
            _atlasIndexOpen = current < 0;
            _selectedSheet = current >= 0 ? current : FirstChartedSheet();
            _foldoutView.RefreshDiscovery();
            _padHints = DrivingHud.UsingPad();
            DrawFoldout();
            UiAudio.Play(UiAudio.Kind.Open);
        }

        private void ReadFoldout(Keyboard keys, Gamepad pad, bool back)
        {
            if (_foldoutOpenedFrame == Time.frameCount) return;
            if (!HouseAtlasDiscovery.SoloSession || !HouseMapState.Owned || _input == null || back ||
                (keys != null && keys.mKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))
            { LeaveFoldout(); return; }
            bool up = pad != null && pad.dpad.up.wasPressedThisFrame;
            bool down = pad != null && pad.dpad.down.wasPressedThisFrame;
            bool toggleIndex = pad != null && pad.buttonSouth.wasPressedThisFrame;
            if (up || down || toggleIndex) _padHints = true;
            else if (keys != null && keys.anyKey.wasPressedThisFrame) _padHints = false;
            if (up || (keys != null && keys.upArrowKey.wasPressedThisFrame)) PreviousSheet();
            else if (down || (keys != null && keys.downArrowKey.wasPressedThisFrame)) NextSheet();
            if (toggleIndex || (keys != null && keys.spaceKey.wasPressedThisFrame)) ToggleAtlasIndex();
            DrawFoldout();
        }

        private static int FirstChartedSheet()
        {
            for (int i = 0; i < HouseAtlasCatalog.Areas.Length; i++)
                if (HouseAtlasDiscovery.HasVisited(HouseAtlasCatalog.Areas[i].Id)) return i;
            return 0;
        }

        private void OpenSheet(int index)
        {
            _selectedSheet = index;
            _atlasIndexOpen = false;
            UiAudio.Play(UiAudio.Kind.Click);
            DrawFoldout();
        }

        private void PreviousSheet() => TurnSheet(-1);
        private void NextSheet() => TurnSheet(1);

        private void TurnSheet(int direction)
        {
            int count = HouseAtlasCatalog.Areas.Length;
            _selectedSheet = (_selectedSheet + direction + count) % count;
            UiAudio.Play(UiAudio.Kind.Select);
            DrawFoldout();
        }

        private void ToggleAtlasIndex()
        {
            _atlasIndexOpen = !_atlasIndexOpen;
            UiAudio.Play(UiAudio.Kind.Click);
            DrawFoldout();
        }

        private void DrawFoldout() => _foldoutView.Present(_selectedSheet, _atlasIndexOpen, _currentAreaId,
            _mapPosition, _mapFacing, _mapView, _padHints);

        private void HideFoldout()
        {
            if (_foldoutView != null) _foldoutView.gameObject.SetActive(false);
            if (_foldoutEvents != null) _foldoutEvents.sendNavigationEvents = _navigationWasOn;
            _foldoutEvents = null;
            _foldoutOpen = false;
            _foldoutClosedFrame = Time.frameCount;
        }

        private void LeaveFoldout()
        {
            if (!_foldoutOpen) return;
            HideFoldout();
            if (_returnToGame) { Resume(); return; }
            UiAudio.Play(UiAudio.Kind.Back);
            UiAudio.Hush();
            if (_onModel && _model != null) { ShowModel(CanReadFoldout() ? FoldoutSlab : Resume_); return; }
            ChartButton();
            ShowOld();
            EventSystem.current?.SetSelectedGameObject(_mapButton.gameObject.activeSelf ? _mapButton.gameObject : _resume.gameObject);
        }
    }
}
