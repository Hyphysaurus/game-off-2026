using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// D-0576: the inside of the toy box, the inventory's screen, after the drawing he approved on 24 December ("this looks
    /// cool, i like it. we still need to keep our 3D map as well"). Since D-0612 it is the one menu of the game: the player
    /// stands in the box and turns it round, five sides, each a page in a material of its own. Gold is what one is on.
    ///   PAUSED    the lid: resume, options, keys, I am stuck, title, quit, and a card of the save (ToyBoxView.Lid)
    ///   GEAR      eight hollows: the flashlight, parachute, plane, hook, map, charge, grenades; what is not found yet
    ///             is a dark shape and says where to look
    ///   WEAPONS   a board of 10 by 5 squares (ToyBox), its right half out of a toy's reach; the bar's four slots beside it
    ///   MAP       his 3D map itself, live on the wall; it opens in full from here
    ///   STARS     every room with its count, and that room's stars (ToyBoxView.Stars)
    /// Which sides there are just now its host says (Here): in a party only the lid. The box has four faces and five sides:
    /// a side is hung on the face that comes to the front (Hang).
    /// Built in code on a stage of 1280 x 720: world-space canvases far under the house, one camera, one picture over the
    /// paused game. Its host (PauseMenu's toy box part) opens and shuts it and asks it to read the hands every frame.
    /// The pictures are the real models as pixels (PixelStage). Words and squares: Resources/ToyBox.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed partial class ToyBoxView : MonoBehaviour
    {
        internal enum Ask { Nothing, Close, Map, Shift, Keys, Recover, Title, Quit }
        internal enum Side { Paused, Gear, Weapons, Map, Stars }
        private const int Sides = 5;

        /// <summary>How things stand for the box, as its host sees them each frame.</summary>
        internal struct Here
        {
            public bool Lid, Gear, Stars;              // which sides there are (weapons and map go with gear)
            public bool Online, Browser, Car, Recover;
        }

        /// <summary>What the hands did this frame, whatever they hold.</summary>
        internal struct Hands
        {
            public bool Left, Right, Ok, Back, Look, Carry, Shift, Drop, Pad;
            public Side? Go;                             // a side's own key: I, M, Tab
            public int X, Y, Slot;                       // a step of the pick; 1 to 4 = a slot of the bar
            public Vector2 Stick;                        // turns the map, or what is on the table
            public bool MouseMoved, Pressed, Held, Released;
            public Vector2 Mouse, Drag;                  // on the stage, from its top left
            public float Wheel;
        }

        private const int Layer = 31;
        private const float StageWide = 1280f, StageHigh = 720f, WallWide = 860f, WallHigh = 440f, WallX = 210f, WallY = 102f, Away = 900f, Half = WallWide * 0.5f;
        private const float Lens = 38f;                  // the box's middle stands this far over the stage's
        private static readonly Vector3 Home = new Vector3(0f, -20000f, 0f);
        internal static readonly Color Ink = Hex(0x0A0812), Fill = Hex(0x37125C), Deep = Hex(0x492393), Purple = Hex(0xB24DFF), Pink = Hex(0xFF72CC), Cyan = Hex(0x73F1FF), Gold = Hex(0xF5C84C),
            Cream = Hex(0xFFF0FC), Soft = Hex(0xD9C4F2), Dark = Hex(0x2A0B4A), Darker = Hex(0x1D0833), Paper = Hex(0xFFE9C4), No = Hex(0xFF5470),
            Card = Hex(0xFFF3DC), Tan = Hex(0xD9BF95), Brown = Hex(0x4A2410), Teal = Hex(0x0F5266), TealDark = Hex(0x062A37), TealLit = Hex(0x1D8296), Rose = Hex(0xFFC9D6), Berry = Hex(0x6F1838), BerryDark = Hex(0x5C1230),
            Mist = Hex(0x7FC4D0), NightDark = Hex(0x0B1A40), NightLit = Hex(0x2F5FC0), Sky = Hex(0xBCD0F8), Dim = Hex(0x4A4458);
        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private ToyBoxSettings _s;
        private Transform _root, _cube;
        private Camera _eye;
        private RenderTexture _picture;
        private RawImage _screen;
        private readonly RectTransform[] _walls = new RectTransform[Sides];
        private readonly int[] _faces = { -1, -1, -1, -1 };   // which side hangs on each face of the box
        private readonly List<Side> _live = new List<Side>();
        private Here _here;
        private RectTransform _front, _lid;
        private PixelStage _pixels;
        private static Sprite _cut, _star, _hatch;

        private Side _side;
        private int _turns;                              // quarter turns so far; its rest by 4 is the face in front
        private float _turnFrom, _turnAt = -1f, _lidAt = -1f, _time;
        private bool _pad, _fresh;
        private float _scale = 1f;

        // the player
        private GameObject _player;
        private ToyBox _box;
        private Inventory _bar;
        private Shifter _shifter;

        // the front: heading, turn buttons, the words
        private TextMeshProUGUI _heading, _leftName, _rightName, _leftKey, _rightKey, _what, _words, _keys;
        private Image _panel, _mainButton, _lookButton;
        private TextMeshProUGUI _mainWords, _lookWords;
        private RectTransform _left, _right;
        private readonly Image[] _dots = new Image[8];
        private bool _mainShifts, _mainPressed;
        private readonly List<(Func<Rect> at, Action act)> _buttons = new List<(Func<Rect>, Action)>();

        // Look Closer
        private RectTransform _closer;
        private TextMeshProUGUI _closerWhat, _closerKeys;
        private Image _note;
        private TextMeshProUGUI _noteWords;
        private string _clue;
        private Vector2 _turned, _turnTo;
        private bool _close;

        internal Side Showing => _side;
        internal bool Closer => _close;
        internal RenderTexture Picture => _picture;
        internal PixelStage Pixels => _pixels;

        // ------------------------------------------------------------------ opening

        /// <summary>Opens on <paramref name="at"/> (or the first side there is). <paramref name="shoot"/> takes the picture for the save's card.</summary>
        internal bool Open(GameObject player, Func<HouseDollhouse> map, Func<RenderTexture, bool> shoot, bool pad, Side at, bool lid, Here here)
        {
            _s = ToyBoxSettings.Get();
            if (_s == null || player == null) return false;
            player.TryGetComponent(out _box);
            _here = here; if (_box == null) _here.Gear = false;
            ListSides();
            if (_live.Count == 0) return false;
            _player = player; _shoot = shoot; _shot = false; _optPage = -1; _sure = false; _lidPick = 0; _bar = player.GetComponent<Inventory>(); _shifter = player.GetComponent<Shifter>(); _map = map; _pad = pad;
            if (_root == null) Build();
            gameObject.SetActive(true);
            _root.gameObject.SetActive(true);
            FitPicture();
            _eye.enabled = true;
            _pixels.Run(_here.Gear);
            if (_box != null) { _box.Changed -= OnBox; _box.Changed += OnBox; }
            _side = _live.Contains(at) ? at : _live[0];
            for (int i = 0; i < 4; i++) _faces[i] = -1;
            _turns = 0; Dress();
            _turnAt = -1f; _fresh = true; _close = false; _carried = null; _closer.gameObject.SetActive(false);
            _lidAt = lid ? 0f : -1f;
            if (_here.Gear) { Models(); EnterMap(); }
            if (_here.Stars) EnterStars();
            EnterSide();
            FillAll();
            Place(0f);
            return true;
        }

        internal void Close()
        {
            if (_box != null) _box.Changed -= OnBox;
            LeaveMap();
            if (_eye != null) _eye.enabled = false;
            if (_pixels != null) { _pixels.Clear(); _pixels.Run(false); }
            _gearModels.Clear(); _weaponModels.Clear(); _dartModels.Clear();
            if (_root != null) _root.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        private void OnBox() { if (!_here.Gear) return; Models(); FillAll(); }

        private void ListSides()
        {
            _live.Clear();
            if (_here.Lid) _live.Add(Side.Paused);
            if (_here.Gear) { _live.Add(Side.Gear); _live.Add(Side.Weapons); _live.Add(Side.Map); }
            if (_here.Stars) _live.Add(Side.Stars);
        }

        /// <summary>How things stand now. A side that is gone (a party began) gives way to the lid. False: no side is left.</summary>
        internal bool Now(Here here)
        {
            if (_box == null) here.Gear = false;
            if (here.Equals(_here)) return true;
            _here = here;
            ListSides();
            if (_live.Count == 0) return false;
            if (!_live.Contains(_side))
            {
                if (_close) { _close = false; _closer.gameObject.SetActive(false); }
                _carried = null; _side = _live[0]; _turnAt = -1f; EnterSide();
            }
            Dress();
            FillAll();
            return true;
        }

        /// <summary>The side looked at on the face in front, and the ones a turn away beside it. The face behind keeps what it has: it is
        /// on its way out of sight.</summary>
        private void Dress()
        {
            for (int i = 0; i < 4; i++) if (_faces[i] >= 0 && !_live.Contains((Side)_faces[i])) _faces[i] = -1;
            int at = _live.IndexOf(_side);
            Hang(_side, 0);
            if (_live.Count > 1) Hang(_live[(at + 1) % _live.Count], 1);
            if (_live.Count > 2) Hang(_live[(at + _live.Count - 1) % _live.Count], 3);
        }

        private void Hang(Side side, int beside)
        {
            int face = ((_turns + beside) % 4 + 4) % 4;
            for (int i = 0; i < 4; i++) if (_faces[i] == (int)side) _faces[i] = -1;
            _faces[face] = (int)side;
            RectTransform wall = _walls[(int)side];
            wall.localRotation = Quaternion.Euler(0f, 90f * face, 0f);
            wall.localPosition = wall.localRotation * new Vector3(0f, 0f, Half);
        }

        // ------------------------------------------------------------------ the hands

        private float _stepNext; private Vector2Int _stepWas;

        internal Ask Read(Keyboard k, Mouse m, Gamepad p)
        {
            var h = new Hands { Pad = _pad };
            Vector2Int step = Vector2Int.zero;
            if (k != null)
            {
                h.Left = k.qKey.wasPressedThisFrame; h.Right = k.eKey.wasPressedThisFrame;
                h.Ok = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
                h.Back = k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame;
                if (k.iKey.wasPressedThisFrame) h.Go = Side.Gear; else if (k.mKey.wasPressedThisFrame) h.Go = Side.Map; else if (k.tabKey.wasPressedThisFrame) h.Go = Side.Stars;
                h.Look = k.rKey.wasPressedThisFrame; h.Carry = k.xKey.wasPressedThisFrame; h.Shift = k.fKey.wasPressedThisFrame; h.Drop = k.zKey.wasPressedThisFrame;
                h.Slot = k.digit1Key.wasPressedThisFrame ? 1 : k.digit2Key.wasPressedThisFrame ? 2 : k.digit3Key.wasPressedThisFrame ? 3 : k.digit4Key.wasPressedThisFrame ? 4 : 0;
                step.x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
                step.y = (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0) - (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0);
                if (k.anyKey.wasPressedThisFrame) h.Pad = false;
            }
            if (p != null)
            {
                h.Left |= p.leftShoulder.wasPressedThisFrame; h.Right |= p.rightShoulder.wasPressedThisFrame; h.Ok |= p.buttonSouth.wasPressedThisFrame;
                h.Back |= p.buttonEast.wasPressedThisFrame || p.startButton.wasPressedThisFrame || p.selectButton.wasPressedThisFrame;
                h.Look |= p.buttonNorth.wasPressedThisFrame; h.Carry |= p.buttonWest.wasPressedThisFrame; h.Shift |= p.rightTrigger.wasPressedThisFrame;
                Vector2 stick = p.leftStick.ReadValue(), cross = p.dpad.ReadValue();
                if (step == Vector2Int.zero)
                {
                    Vector2 lean = cross.sqrMagnitude > 0.2f ? cross : stick;
                    if (Mathf.Abs(lean.x) > 0.55f && Mathf.Abs(lean.x) >= Mathf.Abs(lean.y)) step.x = (int)Mathf.Sign(lean.x);
                    else if (Mathf.Abs(lean.y) > 0.55f) step.y = -(int)Mathf.Sign(lean.y);
                }
                h.Stick = p.rightStick.ReadValue();
                if (h.Stick.sqrMagnitude < 0.04f) h.Stick = Vector2.zero;
                if (step != Vector2Int.zero && cross.sqrMagnitude + stick.sqrMagnitude > 0.2f || h.Stick != Vector2.zero || h.Ok && p.buttonSouth.wasPressedThisFrame || p.leftShoulder.wasPressedThisFrame || p.rightShoulder.wasPressedThisFrame || p.buttonNorth.wasPressedThisFrame || p.buttonWest.wasPressedThisFrame) h.Pad = true;
            }
            if (step != _stepWas) { _stepWas = step; _stepNext = Time.unscaledTime + 0.34f; h.X = step.x; h.Y = step.y; }
            else if (step != Vector2Int.zero && Time.unscaledTime >= _stepNext) { _stepNext = Time.unscaledTime + 0.11f; h.X = step.x; h.Y = step.y; }
            if (m != null)
            {
                Vector2 at = m.position.ReadValue(), moved = m.delta.ReadValue();
                h.Mouse = OnStage(at); h.Drag = new Vector2(moved.x, -moved.y) / _scale; h.MouseMoved = moved.sqrMagnitude > 0.5f;
                h.Pressed = m.leftButton.wasPressedThisFrame; h.Held = m.leftButton.isPressed; h.Released = m.leftButton.wasReleasedThisFrame;
                h.Look |= m.rightButton.wasPressedThisFrame; float wheel = m.scroll.ReadValue().y; h.Wheel = wheel == 0f ? 0f : Mathf.Sign(wheel);
                if (h.Pressed || h.MouseMoved) h.Pad = false;
            }
            return Act(h, Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        }

        private Vector2 OnStage(Vector2 screen) => new Vector2((screen.x - Screen.width * 0.5f) / _scale + StageWide * 0.5f, (Screen.height * 0.5f - screen.y) / _scale + StageHigh * 0.5f);

        /// <summary>One frame of the box.</summary>
        internal Ask Act(Hands h, float dt)
        {
            _time += dt;
            if (_fresh) { _fresh = false; h = new Hands { Pad = h.Pad, Mouse = h.Mouse }; }   // the press that opened it
            if (h.Pad != _pad) { _pad = h.Pad; FillAll(); }
            Ask ask = _close ? ActCloser(h, dt) : ActSide(h, dt);
            Place(dt);
            return ask;
        }

        private Ask ActSide(Hands h, float dt)
        {
            if (h.Back && _carried != null) { PutBack(); return Ask.Nothing; }
            if (h.Back && _sure && _side == Side.Paused) { Unsure(); return Ask.Nothing; }
            if (h.Back && InOptions) { LeaveOptions(); return Ask.Nothing; }
            if (h.Back) return Ask.Close;
            if (h.Go.HasValue) return Go(h.Go.Value);
            if (h.Pressed && _carried == null)
                foreach ((Func<Rect> at, Action act) in _buttons)
                    if (at().Contains(h.Mouse))
                    {
                        _asked = Ask.Nothing; _mainPressed = false; act();
                        if (_mainPressed) { h.Ok = true; h.Pressed = false; break; }   // the pink button is Enter
                        Ask was = _asked; _asked = Ask.Nothing; return was;
                    }
            if (h.Left != h.Right) { Turn(h.Right ? 1 : -1); return Ask.Nothing; }
            switch (_side)
            {
                case Side.Paused: return InOptions ? ActOptions(h) : ActLid(h);
                case Side.Gear: return ActGear(h);
                case Side.Weapons: return ActWeapons(h);
                case Side.Map: return ActMap(h, dt);
                default: return ActStars(h);
            }
        }

        private Ask _asked;   // what a button on the front asked for

        private void Turn(int way)
        {
            if (InOptions) { TurnPage(way); return; }
            if (_live.Count < 2) return;
            TurnTo(_live[(_live.IndexOf(_side) + way + _live.Count) % _live.Count], way);
        }

        private void TurnTo(Side to, int way)
        {
            PutBack();
            _optPage = -1; _sure = false;
            _turnFrom = _live.Count < 4 ? _turns * 90f : Angle();   // with few sides one would have to hang on two faces: the last turn is done first
            _turnAt = 0f; _turns += way;
            _side = to; Dress();
            UiAudio.Play(UiAudio.Kind.Move);
            EnterSide();
            FillAll();
        }

        /// <summary>A side's own key: to that side, or, there already, shut (the map: open it in full).</summary>
        private Ask Go(Side to)
        {
            if (to == _side || (to == Side.Gear && _side == Side.Weapons)) { PutBack(); return to == Side.Map ? Ask.Map : Ask.Close; }
            if (!_live.Contains(to)) { UiAudio.Play(UiAudio.Kind.Denied); return Ask.Nothing; }
            TurnTo(to, (int)to > (int)_side ? 1 : -1);
            return Ask.Nothing;
        }

        private void EnterSide() { if (_side == Side.Paused) ShootCard(); if (_side == Side.Map) LookAtMap(); if (_side == Side.Stars) EnterStars(); }

        // In a few jumps, as the drawing has it: a picture of pixels does not glide.
        private float Angle()
        {
            float to = _turns * 90f;
            if (_turnAt < 0f) return to;
            float share = Mathf.Clamp01(_turnAt / _s.turnSeconds);
            return Mathf.Lerp(_turnFrom, to, Mathf.Floor(share * _s.turnJumps) / _s.turnJumps);
        }

        // ------------------------------------------------------------------ Look Closer

        private void LookCloser(Transform look, Vector3 turn, float bright, string what, string clue)
        {
            if (look == null || !_pixels.Lay(look, turn, bright)) { UiAudio.Play(UiAudio.Kind.Denied); return; }
            _close = true; _clue = clue; _turned = _turnTo = Vector2.zero;
            _closerWhat.text = what; _noteWords.text = clue;
            _closer.gameObject.SetActive(true);
            UiAudio.Play(UiAudio.Kind.Open);
        }

        private Ask ActCloser(Hands h, float dt)
        {
            if (h.Back || h.Look) { _close = false; _closer.gameObject.SetActive(false); _pixels.Lay(null, Vector3.zero, 1f); UiAudio.Play(UiAudio.Kind.Back); return Ask.Nothing; }
            bool half = h.Ok || (h.Pressed && TurnAt.Contains(h.Mouse));
            if (h.Pressed && BackAt.Contains(h.Mouse)) { h.Back = true; return ActCloser(h, dt); }
            if (half) { _turnTo.x = Mathf.Round(_turnTo.x / 180f + 1f) * 180f; _turnTo.y = 0f; UiAudio.Play(UiAudio.Kind.Select); }
            if (h.X != 0 || h.Y != 0) { _turnTo += new Vector2(h.X * 45f, h.Y * 30f); UiAudio.Play(UiAudio.Kind.Move); }
            _turnTo += h.Stick * (240f * dt);
            if (h.Held && !half) _turnTo += h.Drag * 0.6f;
            _turnTo.y = Mathf.Clamp(_turnTo.y, -80f, 80f);
            _turned = Vector2.Lerp(_turned, _turnTo, 1f - Mathf.Exp(-14f * dt));
            return Ask.Nothing;
        }

        // ------------------------------------------------------------------ every frame

        private void Place(float dt)
        {
            FitPicture();
            if (_turnAt >= 0f) { _turnAt += dt; if (_turnAt >= _s.turnSeconds) _turnAt = -1f; }
            _cube.localRotation = Quaternion.Euler(0f, -Angle(), 0f);
            for (int i = 0; i < Sides; i++)
            {
                bool shown = Array.IndexOf(_faces, i) >= 0 && Vector3.Dot(_walls[i].forward, _walls[i].position - _eye.transform.position) > 1f;   // its back is not drawn: the wall nearest the eye would cover the rest
                if (_walls[i].gameObject.activeSelf != shown) _walls[i].gameObject.SetActive(shown);
            }
            if (_lidAt >= 0f)
            {
                _lidAt += dt; float share = Mathf.Clamp01(_lidAt / 0.34f);
                _lid.gameObject.SetActive(share < 1f);
                _lid.anchoredPosition = new Vector2(0f, Mathf.Floor(share * share * 9f) / 9f * (StageHigh + 200f));
                if (share >= 1f) _lidAt = -1f;
            }
            else if (_lid.gameObject.activeSelf) _lid.gameObject.SetActive(false);
            PixelStage.Model lively = _side == Side.Gear && _gear.Length > 0 && Found(_gearPick) ? GearModel(_gearPick) : _side == Side.Weapons ? PickedModel() : null;
            _pixels.Ease(dt, _close ? null : lively, _time);
            if (_close)
            {
                _pixels.TurnTable(Quaternion.Euler(-_turned.y, 0f, 0f) * Quaternion.Euler(0f, -_turned.x, 0f));
                float back = Mathf.Abs(Mathf.DeltaAngle(_turned.x, 180f));
                bool note = !string.IsNullOrEmpty(_clue) && back < 62f && Mathf.Abs(_turned.y) < 55f;
                if (_note.gameObject.activeSelf != note) _note.gameObject.SetActive(note);
            }
            if (_here.Gear && _walls[(int)Side.Weapons].gameObject.activeSelf) PlaceWeapons(dt);
            PlaceMap(dt);
        }

        private void FitPicture()
        {
            int wide = Mathf.Max(16, Screen.width), high = Mathf.Max(16, Screen.height);
            if (Application.isBatchMode || !Application.isPlaying) { wide = 1920; high = 1080; }   // MenuCheck
            _scale = Mathf.Min(high / StageHigh, wide / StageWide);
            if (_picture != null && _picture.width == wide && _picture.height == high) return;
            if (_picture != null) { _eye.targetTexture = null; _picture.Release(); Destroy(_picture); }
            _picture = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "Toy box", hideFlags = HideFlags.HideAndDontSave };
            _eye.targetTexture = _picture;
            _screen.texture = _picture;
            // The wall in front is exactly one unit to a stage pixel, so its letters are whole. (No matrix of its own: something in
            // the project gives every camera its plain one back as it draws.)
            _eye.fieldOfView = Mathf.Atan(high * 0.5f / _scale / Away) * 2f * Mathf.Rad2Deg;
        }

        // ------------------------------------------------------------------ building

        private void Build()
        {
            _screen = BuildUiKit.Fill("Toy box picture", transform).gameObject.AddComponent<RawImage>();
            _screen.raycastTarget = true;     // nothing under the box takes a click
            _root = new GameObject("Toy box stage") { hideFlags = HideFlags.DontSave }.transform;
            _root.position = Home;
            if (Application.isPlaying) DontDestroyOnLoad(_root.gameObject);
            _pixels = PixelStage.Make(transform, _s.pixel);

            // The eye, before the middle of the stage.
            var holder = new GameObject("Toy box eye");
            holder.transform.SetParent(_root, false);
            holder.transform.localPosition = new Vector3(0f, -Lens, Half - Away);
            _eye = holder.AddComponent<Camera>();
            _eye.enabled = false; _eye.cullingMask = 1 << Layer; _eye.clearFlags = CameraClearFlags.SolidColor; _eye.backgroundColor = Ink;
            _eye.nearClipPlane = 8f; _eye.farClipPlane = 2600f; _eye.allowHDR = false; _eye.useOcclusionCulling = false;
            UniversalAdditionalCameraData data = _eye.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false; data.renderShadows = false; data.volumeLayerMask = 0; data.antialiasing = AntialiasingMode.None;
            data.requiresColorOption = CameraOverrideOption.Off; data.requiresDepthOption = CameraOverrideOption.Off;

            _cube = new GameObject("Box").transform;
            _cube.SetParent(_root, false);
            RectTransform floor = World("Floor", _cube, new Vector2(WallWide, WallWide), 0);
            floor.localPosition = new Vector3(0f, -WallHigh * 0.5f, 0f); floor.localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (float x = 0f; x < WallWide; x += 108f) { Flat(Box(floor, "Plank", x, 0f, Mathf.Min(104f, WallWide - x), WallWide), Hex(0x5A2C14)); if (x + 104f < WallWide) Flat(Box(floor, "Gap", x + 104f, 0f, 4f, WallWide), Hex(0x3F1D0C)); }
            for (int i = 0; i < Sides; i++)
            {
                RectTransform wall = _walls[i] = World(((Side)i).ToString(), _cube, new Vector2(WallWide, WallHigh), 1);
                ToyBoxSettings.SideLook look = Look(i);
                Flat(Box(wall, "Rim", 0f, 0f, WallWide, WallHigh), look.rim);
                Flat(Box(wall, "Wall", 8f, 8f, WallWide - 16f, WallHigh - 16f), look.wall);
                if (look.seam != look.wall) for (float x = 112f; x < WallWide - 16f; x += 108f) Flat(Box(wall, "Seam", x, 8f, 4f, WallHigh - 16f), look.seam);
            }
            BuildLid(_walls[(int)Side.Paused]); BuildGear(_walls[(int)Side.Gear]); BuildWeapons(_walls[(int)Side.Weapons]); BuildMap(_walls[(int)Side.Map]); BuildStars(_walls[(int)Side.Stars]);
            BuildFront();
        }

        private static readonly ToyBoxSettings.SideLook PlainLook = new ToyBoxSettings.SideLook();
        private ToyBoxSettings.SideLook Look(int side) => _s.looks != null && side < _s.looks.Length && _s.looks[side] != null ? _s.looks[side] : PlainLook;
        private string SideName(Side side) => _s.sides != null && (int)side < _s.sides.Length ? _s.sides[(int)side] : side.ToString().ToUpperInvariant();

        private void BuildFront()
        {
            _front = World("Front", _root, new Vector2(StageWide, StageHigh), 10);
            _front.localPosition = new Vector3(0f, -Lens, Half);
            // Over and under the box there is nothing to see (wide screens too).
            Flat(Box(_front, "Over", -1400f, -1200f, 4080f, 1292f), Ink); Flat(Box(_front, "Under", -1400f, 552f, 4080f, 1400f), Ink);

            RectTransform left = _left = Box(_front, "Left", 40f, 22f, 300f, 56f), right = _right = Box(_front, "Right", 940f, 22f, 300f, 56f);
            Cut(left, Deep); Cut(right, Deep);
            _leftKey = Cap(left, 18f, 12f); _leftName = Text(Box(left, "Name", 84f, 16f, 206f, 24f), 16, Cream);
            _rightKey = Cap(right, 234f, 12f); _rightName = Text(Box(right, "Name", 10f, 16f, 210f, 24f), 16, Cream, TextAlignmentOptions.MidlineRight);
            _buttons.Add((() => _left.gameObject.activeSelf ? new Rect(40f, 22f, 300f, 56f) : default, () => Turn(-1))); _buttons.Add((() => _right.gameObject.activeSelf ? new Rect(940f, 22f, 300f, 56f) : default, () => Turn(1)));
            _heading = Text(Box(_front, "Heading", 340f, 20f, 600f, 48f), 40, Cyan, TextAlignmentOptions.Center);
            for (int i = 0; i < _dots.Length; i++) _dots[i] = Flat(Box(_front, "Dot", 0f, 76f, 18f, 8f), Deep);

            _panel = Cut(Box(_front, "Words", 140f, 556f, 1000f, 108f), Cyan);
            RectTransform inner = Box(_panel.rectTransform, "Inner", 6f, 6f, 988f, 96f);
            Cut(inner, Card);
            _what = Text(Box(inner, "What", 24f, 8f, 620f, 30f), 24, Fill);
            _words = Text(Box(inner, "Says", 24f, 44f, 560f, 48f), 16, Ink, TextAlignmentOptions.TopLeft);
            _words.textWrappingMode = TextWrappingModes.Normal; _words.lineSpacing = 0f;
            _mainButton = Cut(Box(inner, "Main", 500f, 22f, 230f, 52f), Pink); _mainWords = Text(Box(_mainButton.rectTransform, "Words", 0f, 0f, 230f, 52f), 16, Ink, TextAlignmentOptions.Center);
            _lookButton = Cut(Box(inner, "Look", 744f, 22f, 220f, 52f), Cyan); _lookWords = Text(Box(_lookButton.rectTransform, "Words", 0f, 0f, 220f, 52f), 16, Ink, TextAlignmentOptions.Center);
            _buttons.Add((() => _mainButton.gameObject.activeSelf ? new Rect(146f + _mainButton.rectTransform.anchoredPosition.x, 584f, _mainButton.rectTransform.sizeDelta.x, 52f) : default, () => { if (_mainShifts) _asked = Ask.Shift; else _mainPressed = true; }));
            _buttons.Add((() => _lookButton.gameObject.activeSelf ? new Rect(890f, 584f, 220f, 52f) : default, LookAtPick));
            _keys = Text(Box(_front, "Keys", 0f, 676f, StageWide, 24f), 16, Soft, TextAlignmentOptions.Center);

            _closer = World("Closer", _root, new Vector2(StageWide, StageHigh), 20);
            _closer.localPosition = new Vector3(0f, -Lens, Half);
            Flat(Box(_closer, "Dim", -1400f, -1200f, 4080f, 3120f), new Color(Ink.r, Ink.g, Ink.b, 0.985f));
            _closerWhat = Text(Box(_closer, "What", 0f, 96f, StageWide, 40f), 32, Gold, TextAlignmentOptions.Center);
            RawImage table = Box(_closer, "Thing", 448f, 162f, 384f, 384f).gameObject.AddComponent<RawImage>();
            table.texture = _pixels.TablePicture; table.raycastTarget = false;
            _note = Cut(Box(_closer, "Note", 760f, 392f, 340f, 118f), Paper);
            _note.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 4f);
            _noteWords = Text(Box(_note.rectTransform, "Clue", 20f, 14f, 300f, 90f), 16, Dark, TextAlignmentOptions.TopLeft);
            _noteWords.textWrappingMode = TextWrappingModes.Normal;
            foreach ((string name, Rect at, Color colour) in new[] { ("Turn", TurnAt, Cyan), ("Back", BackAt, Deep) }) Cut(Box(_closer, name, at.x, at.y, at.width, at.height), colour);
            _closerKeys = Text(Box(_closer, "Turn words", TurnAt.x, TurnAt.y, TurnAt.width, TurnAt.height), 16, Ink, TextAlignmentOptions.Center);
            _closerBack = Text(Box(_closer, "Back words", BackAt.x, BackAt.y, BackAt.width, BackAt.height), 16, Cream, TextAlignmentOptions.Center);
            _closer.gameObject.SetActive(false);

            // The lid: it slides off as the box opens.
            RectTransform lids = World("Lid", _root, new Vector2(StageWide, StageHigh), 30);
            lids.localPosition = new Vector3(0f, -Lens, Half);
            _lid = Box(lids, "Lid", 0f, 0f, StageWide, StageHigh);
            Flat(Box(_lid, "Wood", -1400f, -200f, 4080f, StageHigh + 400f), Look(0).wall);
            for (int i = 0; i < 8; i++) Flat(Box(_lid, "Gap", -1400f, -200f + i * 140f, 4080f, 6f), Look(0).seam);
            Flat(Box(_lid, "Edge", -1400f, StageHigh + 180f, 4080f, 20f), Pink);
            Image star = Box(_lid, "Star", 568f, 288f, 144f, 144f).gameObject.AddComponent<Image>(); star.sprite = Star; star.color = Gold; star.raycastTarget = false;
            _lid.gameObject.SetActive(false);
        }
        private TextMeshProUGUI _closerBack;
        private static readonly Rect TurnAt = new Rect(366f, 590f, 292f, 56f), BackAt = new Rect(674f, 590f, 240f, 56f);

        private RectTransform World(string name, Transform parent, Vector2 size, int order)
        {
            var g = new GameObject(name, typeof(RectTransform)) { layer = Layer };
            g.transform.SetParent(parent, false);
            var canvas = g.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = _eye; canvas.sortingOrder = order;
            canvas.referencePixelsPerUnit = 1f;   // a sprite's pixel is a stage pixel (the notched corners)
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
            var rt = (RectTransform)g.transform; rt.sizeDelta = size;
            return rt;
        }

        // From the parent's top left corner, down and right, as the drawing counts.
        private static RectTransform Box(Transform parent, string name, float x, float y, float wide, float high)
        {
            RectTransform rt = BuildUiKit.Rect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(wide, high));
            rt.gameObject.layer = Layer;
            return rt;
        }

        private static Image Flat(RectTransform rt, Color colour) { var i = rt.gameObject.AddComponent<Image>(); i.color = colour; i.raycastTarget = false; return i; }
        private static Image Cut(RectTransform rt, Color colour) { Image i = Flat(rt, colour); i.sprite = CutSprite; i.type = Image.Type.Sliced; return i; }

        private static TextMeshProUGUI Text(RectTransform rt, int size, Color colour, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            TextMeshProUGUI t = PixelKit.Text(rt, size, colour, false, align);
            t.lineSpacing = 0f;
            return t;
        }

        private static TextMeshProUGUI Cap(RectTransform on, float x, float y) { RectTransform cap = Box(on, "Key", x, y, 52f, 32f); Cut(cap, Cream); return Text(Box(cap, "Letter", 0f, 0f, 52f, 32f), 16, Ink, TextAlignmentOptions.Center); }

        // ------------------------------------------------------------------ words

        private string Key(string keys, string pad) => _pad ? pad : keys;

        /// <summary>Everything on the front and on the side as it is now.</summary>
        private void FillAll()
        {
            Color tint = Look((int)_side).tint;
            int at = InOptions ? _optPage : Mathf.Max(0, _live.IndexOf(_side)), many = InOptions ? _s.options.Length : _live.Count;
            _heading.text = InOptions ? _s.optionsTitle : SideName(_side); _heading.color = tint; _panel.color = tint;
            _left.gameObject.SetActive(many > 1); _right.gameObject.SetActive(many > 1);
            if (many > 1)
            {
                int before = (at + many - 1) % many, after = (at + 1) % many;
                _leftName.text = InOptions ? _s.options[before].title : SideName(_live[before]); _rightName.text = InOptions ? _s.options[after].title : SideName(_live[after]);
            }
            for (int i = 0; i < _dots.Length; i++)
            {
                _dots[i].gameObject.SetActive(many > 1 && i < many);
                _dots[i].rectTransform.anchoredPosition = new Vector2(StageWide * 0.5f - many * 13f + 4f + i * 26f, -76f); _dots[i].color = i == at ? tint : Deep;
            }
            _leftKey.text = Key("Q", "LB"); _rightKey.text = Key("E", "RB");
            _closerKeys.text = Key("DRAG", "STICK") + "  " + _s.turnRound; _closerBack.text = Key("ESC", "B") + "  " + _s.putBack;
            _lookWords.text = Key("R", "Y") + "  " + _s.lookCloser;
            if (_here.Lid) FillLid();
            if (_here.Gear) { FillGear(); FillWeapons(); FillMap(); }
            if (_here.Stars) FillStars();
            WriteWords();
        }

        /// <summary>The words under the box. <paramref name="ok"/>: what Enter does, on the pink button (none: empty).</summary>
        private void Say(string what, string words, bool look, bool shift, string keys, string ok = "")
        {
            bool main = shift || ok.Length > 0;
            _what.text = what; _words.text = words;
            _lookButton.gameObject.SetActive(look); _mainButton.gameObject.SetActive(main);
            _mainShifts = shift;
            if (main) _mainWords.text = shift ? Key("F", "RT") + "  " + (_box.IsToy ? _s.beBig : _s.beToy) : Key("ENTER", "A") + "  " + ok;
            float wide = shift ? 230f : 276f, x = (look ? 730f : 964f) - wide;
            _mainButton.rectTransform.anchoredPosition = new Vector2(x, -22f); _mainButton.rectTransform.sizeDelta = _mainWords.rectTransform.sizeDelta = new Vector2(wide, 52f);
            float room = (main ? x : look ? 744f : 964f) - 40f;
            _words.rectTransform.sizeDelta = new Vector2(room, 48f); _what.rectTransform.sizeDelta = new Vector2(room, 30f);
            string turn = InOptions ? _s.nextPage : _live.Count > 1 ? _s.turnBox : "";
            _keys.text = (turn.Length > 0 ? Key("Q / E", "LB / RB") + "  " + turn + "   -   " : "") + keys + Key("ESC", "B") + "  " + (InOptions ? _s.backToLid : _s.closeLid);
        }

        private void WriteWords()
        {
            switch (_side)
            {
                case Side.Paused: if (InOptions) OptionWords(); else LidWords(); break;
                case Side.Gear: GearWords(); break;
                case Side.Weapons: WeaponWords(); break;
                case Side.Map: MapWords(); break;
                default: StarWords(); break;
            }
        }

        private void LookAtPick() { if (_side == Side.Gear) LookAtGear(); else if (_side == Side.Weapons) LookAtWeapon(); }

        // ------------------------------------------------------------------ small sprites, drawn once

        private static Sprite CutSprite => _cut != null ? _cut : _cut = Draw("Toy box cut", 24, 24, (x, y) => (x < 8 || x >= 16) && (y < 8 || y >= 16) ? Color.clear : Color.white, new Vector4(8, 8, 8, 8), false);
        private static Image Framed(RectTransform rt, Color edge, Color face, float rim, out Image inner)
        {
            Image i = Cut(rt, edge);
            inner = Cut(Box(rt, "Face", rim, rim, rt.sizeDelta.x - rim * 2f, rt.sizeDelta.y - rim * 2f), face);
            return i;
        }

        private static bool StarAt(int x, int y) => x >= 0 && y >= 0 && x < 12 && y < 12 && StarRows[11 - y][x] == '#';
        private static Sprite _starEdge;
        /// <summary>The star's dark edge, to lie behind it: 14 x 14 to its 12 x 12.</summary>
        private static Sprite StarEdge => _starEdge != null ? _starEdge : _starEdge = Draw("Toy box star edge", 14, 14, (x, y) => StarAt(x - 1, y - 1) || StarAt(x - 2, y - 1) || StarAt(x, y - 1) || StarAt(x - 1, y - 2) || StarAt(x - 1, y) ? Color.white : Color.clear, Vector4.zero, false);
        private static readonly string[] StarRows = { ".....##.....", ".....##.....", "....####....", "############", ".##########.", "..########..", "...######...", "..########..", "..###..###..", ".###....###.", ".##......##.", "............" };
        internal static Sprite Star => _star != null ? _star : _star = Draw("Toy box star", 12, 12, (x, y) => StarRows[11 - y][x] == '#' ? Color.white : Color.clear, Vector4.zero, false);
        private static Sprite Hatch => _hatch != null ? _hatch : _hatch = Draw("Toy box hatch", 32, 32, (x, y) => ((x + y) / 4 * 4 % 32) < 16 ? new Color(Ink.r, Ink.g, Ink.b, 0.9f) : new Color(BerryDark.r, BerryDark.g, BerryDark.b, 0.9f), Vector4.zero, true);

        private static Sprite Draw(string name, int wide, int high, Func<int, int, Color> at, Vector4 border, bool tile)
        {
            var t = new Texture2D(wide, high, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = tile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp, name = name, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++) t.SetPixel(x, y, at(x, y));
            t.Apply();
            Sprite s = Sprite.Create(t, new Rect(0, 0, wide, high), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect, border);
            s.hideFlags = HideFlags.HideAndDontSave;
            return s;
        }

        private static string With(string format, params object[] a) => string.Format(CultureInfo.InvariantCulture, format, a);

        private void OnDestroy()
        {
            if (_picture != null) { if (_eye != null) _eye.targetTexture = null; _picture.Release(); Destroy(_picture); }
            if (_shotOf != null) { _shotOf.Release(); Destroy(_shotOf); }
            if (_root != null) Destroy(_root.gameObject);
        }
    }
}
