using System.Collections.Generic;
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
        // D-0393, travel between raised warp flags: read once when the map opens (the game is paused under it).
        private const float NearFlag = 15f;
        private readonly List<WarpPoint> _flags = new List<WarpPoint>();
        private int _flag;
        private string _travelBlock, _travelWords;
        // D-0394, the dollhouse: a scene that has map rooms (MapRoom) shows it in place of the drawn sheets.
        private HouseDollhouseView _dollhouse;
        private bool _dollhouseOpen;

        // Also consume the dismissing frame: Esc must not simultaneously leave first person or open another overlay.
        internal static bool FoldoutOwnsInput => _foldoutOpen || _boxOpen || _foldoutClosedFrame == Time.frameCount;
        private static void ResetFoldoutFocus() { _foldoutOpen = false; _boxOpen = false; _foldoutClosedFrame = NoFoldoutFrame; }

        private bool CanReadFoldout()
        {
            if (!HouseAtlasDiscovery.SoloSession || HouseCarry.Arriving || (MapRoom.All.Count == 0 && !HouseAtlasCatalog.SupportsScene(SceneManager.GetActiveScene().name)) || !HouseMapState.Owned ||
                GameFlow.ShowingCard || Opening.Playing || StarGot.TakesScreen || StickerChart.IsOpen || KeyHelp.IsOpen || DebugConsole.IsOpen) return false;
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
                _foldoutView.BindTravelActions(PreviousFlag, NextFlag, TravelToFlag);
            }
            _foldoutView.gameObject.SetActive(true);
            var fps = FirstPersonMode.Active;
            var eyeBody = fps != null ? fps.Body : null;
            var body = eyeBody != null && !eyeBody.Riding ? eyeBody.transform : _input.transform;
            var camera = PlayerSlot.ViewFor(_input);
            _mapPosition = body.position;
            _mapFacing = body.forward;
            _mapView = camera == null ? body.forward : eyeBody != null ? Vector3.Cross(camera.transform.right, Vector3.up) : camera.transform.forward;
            _padHints = DrivingHud.UsingPad();
            if (OpenDollhouse()) { _foldoutView.gameObject.SetActive(false); UiAudio.Play(UiAudio.Kind.Open); return; }
            _currentAreaId = HouseAtlasDiscovery.ObservePosition(SceneManager.GetActiveScene().name, _mapPosition);
            int current = HouseAtlasCatalog.IndexOf(_currentAreaId);
            _atlasIndexOpen = current < 0;
            _selectedSheet = current >= 0 ? current : FirstChartedSheet();
            WarpTravel.Raised(_flags);
            _travelBlock = WarpTravel.CanLeave(out string why) ? null : why.ToUpperInvariant();
            _flag = 0;
            for (int i = 0; i < _flags.Count; i++)   // the first flag that is not the one the player stands by
                if ((_flags[i].transform.position - _mapPosition).sqrMagnitude > NearFlag * NearFlag) { _flag = i; break; }
            if (_flags.Count > 0) _atlasIndexOpen = false;   // the travel bar lives under a sheet
            WriteTravelWords();
            _foldoutView.RefreshDiscovery();
            DrawFoldout();
            UiAudio.Play(UiAudio.Kind.Open);
        }

        private void ReadFoldout(Keyboard keys, Gamepad pad, bool back)
        {
            if (_foldoutOpenedFrame == Time.frameCount) return;
            if (!HouseAtlasDiscovery.SoloSession || !HouseMapState.Owned || _input == null || back ||
                (keys != null && keys.mKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))
            {
                if (LidIsPause && keys != null && keys.mKey.wasPressedThisFrame) _mapFromBox = false;   // M a third time: out of the map and the box
                LeaveFoldout();
                return;
            }
            if (_dollhouseOpen)
            {
                if (_dollhouse.Read(keys, Mouse.current, pad) != HouseDollhouseView.Ask.Travel) return;
                WarpPoint to = _dollhouse.TravelTo;
                _returnToGame = true; _mapFromBox = false;
                LeaveFoldout();   // resumes the game: the cut and the put need its clock
                UiAudio.Play(UiAudio.Kind.Confirm);
                WarpTravel.Go(to);
                return;
            }
            bool up = pad != null && pad.dpad.up.wasPressedThisFrame;
            bool down = pad != null && pad.dpad.down.wasPressedThisFrame;
            bool toggleIndex = pad != null && pad.buttonSouth.wasPressedThisFrame;
            if (up || down || toggleIndex) _padHints = true;
            else if (keys != null && keys.anyKey.wasPressedThisFrame) _padHints = false;
            if (up || (keys != null && keys.upArrowKey.wasPressedThisFrame)) PreviousSheet();
            else if (down || (keys != null && keys.downArrowKey.wasPressedThisFrame)) NextSheet();
            if (toggleIndex || (keys != null && keys.spaceKey.wasPressedThisFrame)) ToggleAtlasIndex();
            bool left = pad != null && pad.dpad.left.wasPressedThisFrame, right = pad != null && pad.dpad.right.wasPressedThisFrame;
            bool travel = pad != null && pad.buttonWest.wasPressedThisFrame;
            if (left || right || travel) _padHints = true;
            if (left || (keys != null && keys.leftArrowKey.wasPressedThisFrame)) PreviousFlag();
            else if (right || (keys != null && keys.rightArrowKey.wasPressedThisFrame)) NextFlag();
            if (travel || (keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame))) TravelToFlag();
            if (!_foldoutOpen) return;   // travelled: the map is shut and the game is running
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

        private void DrawFoldout()
        {
            _foldoutView.Present(_selectedSheet, _atlasIndexOpen, _currentAreaId, _mapPosition, _mapFacing, _mapView, _padHints);
            bool bar = _flags.Count > 0 && !_atlasIndexOpen;
            _foldoutView.PresentTravel(bar, bar ? _travelWords : null, _travelBlock == null, _padHints);
        }

        private void PreviousFlag() => TurnFlag(-1);
        private void NextFlag() => TurnFlag(1);

        // The chosen flag's sheet comes up with it, when the atlas has drawn its room (a room the atlas does not hold yet,
        // the kitchen and the front hall today, keeps the sheet that is open).
        private void TurnFlag(int direction)
        {
            if (_flags.Count == 0) return;
            _flag = (_flag + direction + _flags.Count) % _flags.Count;
            _atlasIndexOpen = false;
            int sheet = HouseAtlasCatalog.IndexOf(HouseAtlasCatalog.Locate(SceneManager.GetActiveScene().name, _flags[_flag].transform.position));
            if (sheet >= 0) _selectedSheet = sheet;
            WriteTravelWords();
            UiAudio.Play(UiAudio.Kind.Select);
            DrawFoldout();
        }

        private void WriteTravelWords() => _travelWords = _flags.Count == 0 ? null
            : _travelBlock ?? $"TRAVEL TO {_flags[_flag].Title.ToUpperInvariant()}   {_flag + 1} / {_flags.Count}";

        private void TravelToFlag()
        {
            if (_flags.Count == 0 || _atlasIndexOpen) return;
            if (_travelBlock != null) { UiAudio.Play(UiAudio.Kind.Denied); return; }
            WarpPoint to = _flags[_flag];
            _returnToGame = true;
            LeaveFoldout();   // resumes the game: the cut and the put need its clock
            UiAudio.Play(UiAudio.Kind.Confirm);
            WarpTravel.Go(to);
        }

        // The dollhouse, when the open scene has map rooms and the model builds. False: the drawn sheets show, as before.
        private bool OpenDollhouse()
        {
            _dollhouseOpen = false;
            if (MapRoom.All.Count == 0) return false;
            MakeDollhouse();
            ShiftSize size = _input.TryGetComponent(out Shifter shifter) ? shifter.Size : ShiftSize.Toy;
            _dollhouseOpen = _dollhouse.Open(true, _mapPosition, _mapFacing, _padHints, _input.transform, size, FlatZone.Current);
            if (!_dollhouseOpen) _dollhouse.Close();
            return _dollhouseOpen;
        }

        private void MakeDollhouse()
        {
            if (_dollhouse == null)
            {
                var host = new GameObject("House Dollhouse", typeof(RectTransform));
                host.transform.SetParent(transform, false);
                var canvas = host.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = FoldoutSorting;
                var scaler = host.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = FoldoutResolution;
                scaler.matchWidthOrHeight = 0.5f;
                host.AddComponent<GraphicRaycaster>();
                _dollhouse = host.AddComponent<HouseDollhouseView>();
                _dollhouse.Initialize();
            }
        }

        private void HideFoldout()
        {
            if (_foldoutView != null) _foldoutView.gameObject.SetActive(false);
            if (_dollhouse != null) _dollhouse.Close();
            _dollhouseOpen = false;
            if (_foldoutEvents != null) _foldoutEvents.sendNavigationEvents = _navigationWasOn;
            _foldoutEvents = null;
            _foldoutOpen = false;
            _foldoutClosedFrame = Time.frameCount;
        }

        private void LeaveFoldout()
        {
            if (!_foldoutOpen) return;
            HideFoldout();
            if (_mapFromBox && IsOpen && _input != null) { _mapFromBox = false; UiAudio.Play(UiAudio.Kind.Back); if (!OpenBox(ToyBoxView.Side.Map, false)) Resume(); return; }   // it was opened from the toy box (D-0576)
            _mapFromBox = false;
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
