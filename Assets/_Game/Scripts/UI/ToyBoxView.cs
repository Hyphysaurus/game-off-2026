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
    /// cool, i like it. we still need to keep our 3D map as well"). The player stands in the box and turns it round: four
    /// walls, each a page.
    ///   GEAR      eight hollows: the flashlight, parachute, plane, hook, map, charge, grenades; what is not found yet
    ///             is a dark shape and says where to look
    ///   WEAPONS   a board of 10 by 5 squares (ToyBox), its right half out of a toy's reach; the bar's four slots beside it
    ///   HOUSE MAP his 3D map itself, live on the wall; it opens in full from here (and with M, as ever)
    ///   STICKERS  the gold stars, room by room
    /// Built in code on a stage of 1280 x 720: world-space canvases far under the house, one camera, one picture over the
    /// paused game. Its host (PauseMenu's toy box part) opens and shuts it and asks it to read the hands every frame.
    /// The pictures are the real models as pixels (PixelStage). Words and squares: Resources/ToyBox.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed partial class ToyBoxView : MonoBehaviour
    {
        internal enum Ask { Nothing, Close, Map, Shift }
        internal enum Side { Gear, Weapons, Map, Stickers }

        /// <summary>What the hands did this frame, whatever they hold.</summary>
        internal struct Hands
        {
            public bool Left, Right, Ok, Back, Look, Carry, Shift, Drop, Pad;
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
            Cream = Hex(0xFFF0FC), Soft = Hex(0xD9C4F2), Dark = Hex(0x2A0B4A), Darker = Hex(0x1D0833), Paper = Hex(0xFFE9C4), Lit = Hex(0x8A35DB), Plate = Hex(0x6A3FBF), Violet = Hex(0xC98AFF), No = Hex(0xFF5470);
        private static readonly Color[] Tints = { Cyan, Pink, Gold, Violet }, Rims = { Cyan, Pink, Gold, Purple };
        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private ToyBoxSettings _s;
        private Transform _root, _cube;
        private Camera _eye;
        private RenderTexture _picture;
        private RawImage _screen;
        private readonly RectTransform[] _walls = new RectTransform[4];
        private RectTransform _front, _lid;
        private PixelStage _pixels;
        private static Sprite _cut, _star, _hatch;

        private Side _side;
        private int _turns;                              // quarter turns so far; its rest by 4 is the side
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
        private Image _panel, _shiftButton, _lookButton;
        private TextMeshProUGUI _shiftWords, _lookWords;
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

        internal bool Open(GameObject player, Func<HouseDollhouse> map, bool pad, Side? at = null)
        {
            _s = ToyBoxSettings.Get();
            if (_s == null || player == null || !player.TryGetComponent(out _box)) return false;
            _player = player; _bar = player.GetComponent<Inventory>(); _shifter = player.GetComponent<Shifter>(); _map = map; _pad = pad;
            if (_root == null) Build();
            gameObject.SetActive(true);
            _root.gameObject.SetActive(true);
            FitPicture();
            _eye.enabled = true;
            _pixels.Run(true);
            _box.Changed -= OnBox; _box.Changed += OnBox;
            if (at.HasValue) _side = at.Value;
            _turns = (int)_side; _turnAt = -1f; _fresh = true; _close = false; _carried = null; _closer.gameObject.SetActive(false);
            _lidAt = at.HasValue ? -1f : 0f;
            Models();
            EnterMap();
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

        private void OnBox() { Models(); FillAll(); }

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
                h.Back = k.escapeKey.wasPressedThisFrame || k.iKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame;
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
            if (h.Back) return Ask.Close;
            if (h.Pressed && _carried == null) foreach ((Func<Rect> at, Action act) in _buttons) if (at().Contains(h.Mouse)) { _asked = Ask.Nothing; act(); Ask was = _asked; _asked = Ask.Nothing; return was; }
            if (h.Left != h.Right) { Turn(h.Right ? 1 : -1); return Ask.Nothing; }
            switch (_side)
            {
                case Side.Gear: return ActGear(h);
                case Side.Weapons: return ActWeapons(h);
                case Side.Map: return ActMap(h, dt);
                default: return ActStickers(h);
            }
        }

        private Ask _asked;   // what a button on the front asked for

        private void Turn(int way)
        {
            PutBack();
            _turnFrom = Angle(); _turnAt = 0f; _turns += way;
            _side = (Side)((_turns % 4 + 4) % 4);
            UiAudio.Play(UiAudio.Kind.Move);
            EnterSide();
            FillAll();
        }

        private void EnterSide() { if (_side == Side.Map) LookAtMap(); if (_side == Side.Stickers) EnterStickers(); }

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
            for (int i = 0; i < 4; i++)
            {
                bool shown = Vector3.Dot(_walls[i].forward, _walls[i].position - _eye.transform.position) > 1f;   // its back is not drawn: the wall nearest the eye would cover the rest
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
            if (_side == Side.Weapons) PlaceWeapons(dt);
            PlaceMap(dt);
        }

        private void FitPicture()
        {
            int wide = Mathf.Max(16, Screen.width), high = Mathf.Max(16, Screen.height);
            if (Application.isBatchMode) { wide = 1920; high = 1080; }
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
            DontDestroyOnLoad(_root.gameObject);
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
            for (float x = 0f; x < WallWide; x += 108f) { Flat(Box(floor, "Plank", x, 0f, Mathf.Min(104f, WallWide - x), WallWide), Dark); if (x + 104f < WallWide) Flat(Box(floor, "Gap", x + 104f, 0f, 4f, WallWide), Darker); }
            for (int i = 0; i < 4; i++)
            {
                RectTransform wall = _walls[i] = World(_s.sides[i], _cube, new Vector2(WallWide, WallHigh), 1);
                wall.localRotation = Quaternion.Euler(0f, 90f * i, 0f);
                wall.localPosition = wall.localRotation * new Vector3(0f, 0f, Half);
                Flat(Box(wall, "Rim", 0f, 0f, WallWide, WallHigh), Rims[i]);
                Flat(Box(wall, "Wall", 8f, 8f, WallWide - 16f, WallHigh - 16f), i == 2 ? Paper : Fill);
            }
            BuildGear(_walls[0]); BuildWeapons(_walls[1]); BuildMap(_walls[2]); BuildStickers(_walls[3]);
            BuildFront();
        }

        private void BuildFront()
        {
            _front = World("Front", _root, new Vector2(StageWide, StageHigh), 10);
            _front.localPosition = new Vector3(0f, -Lens, Half);
            // Over and under the box there is nothing to see (wide screens too).
            Flat(Box(_front, "Over", -1400f, -1200f, 4080f, 1292f), Ink); Flat(Box(_front, "Under", -1400f, 552f, 4080f, 1400f), Ink);

            RectTransform left = Box(_front, "Left", 40f, 22f, 300f, 56f), right = Box(_front, "Right", 940f, 22f, 300f, 56f);
            Cut(left, Deep); Cut(right, Deep);
            _leftKey = Cap(left, 18f, 12f); _leftName = Text(Box(left, "Name", 84f, 16f, 206f, 24f), 16, Cream);
            _rightKey = Cap(right, 234f, 12f); _rightName = Text(Box(right, "Name", 10f, 16f, 210f, 24f), 16, Cream, TextAlignmentOptions.MidlineRight);
            _buttons.Add((() => new Rect(40f, 22f, 300f, 56f), () => Turn(-1))); _buttons.Add((() => new Rect(940f, 22f, 300f, 56f), () => Turn(1)));
            _heading = Text(Box(_front, "Heading", 340f, 26f, 600f, 48f), 40, Cyan, TextAlignmentOptions.Center);

            _panel = Cut(Box(_front, "Words", 140f, 556f, 1000f, 108f), Cyan);
            RectTransform inner = Box(_panel.rectTransform, "Inner", 6f, 6f, 988f, 96f);
            Cut(inner, Darker);
            _what = Text(Box(inner, "What", 24f, 6f, 620f, 32f), 24, Gold);
            _words = Text(Box(inner, "Says", 24f, 40f, 560f, 50f), 16, Cream, TextAlignmentOptions.TopLeft);
            _words.textWrappingMode = TextWrappingModes.Normal; _words.lineSpacing = 0f;
            _shiftButton = Cut(Box(inner, "Shift", 500f, 22f, 230f, 52f), Pink); _shiftWords = Text(Box(_shiftButton.rectTransform, "Words", 0f, 0f, 230f, 52f), 16, Ink, TextAlignmentOptions.Center);
            _lookButton = Cut(Box(inner, "Look", 744f, 22f, 220f, 52f), Cyan); _lookWords = Text(Box(_lookButton.rectTransform, "Words", 0f, 0f, 220f, 52f), 16, Ink, TextAlignmentOptions.Center);
            _buttons.Add((() => _shiftButton.gameObject.activeSelf ? new Rect(146f + _shiftButton.rectTransform.anchoredPosition.x, 584f, 230f, 52f) : default, () => _asked = Ask.Shift));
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
            Flat(Box(_lid, "Wood", -1400f, -200f, 4080f, StageHigh + 400f), Dark);
            for (int i = 0; i < 8; i++) Flat(Box(_lid, "Gap", -1400f, -200f + i * 140f, 4080f, 6f), Darker);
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
            int i = (int)_side;
            _heading.text = _s.sides[i]; _heading.color = Tints[i]; _panel.color = Tints[i];
            _leftName.text = _s.sides[(i + 3) % 4]; _rightName.text = _s.sides[(i + 1) % 4];
            _leftKey.text = Key("Q", "LB"); _rightKey.text = Key("E", "RB");
            _closerKeys.text = Key("DRAG", "STICK") + "  " + _s.turnRound; _closerBack.text = Key("ESC", "B") + "  " + _s.putBack;
            _lookWords.text = Key("R", "Y") + "  " + _s.lookCloser;
            _shiftWords.text = Key("F", "RT") + "  " + (_box.IsToy ? _s.beBig : _s.beToy);
            FillGear(); FillWeapons(); FillMap(); FillStickers();
            WriteWords();
        }

        private void Say(string what, string words, bool look, bool shift, string keys)
        {
            _what.text = what; _words.text = words;
            _lookButton.gameObject.SetActive(look); _shiftButton.gameObject.SetActive(shift);
            _shiftButton.rectTransform.anchoredPosition = new Vector2(look ? 500f : 734f, -22f);
            _words.rectTransform.sizeDelta = new Vector2(shift && look ? 460f : look || shift ? 690f : 940f, 50f);
            _what.rectTransform.sizeDelta = new Vector2(shift && look ? 460f : 690f, 32f);
            _keys.text = Key("Q / E", "LB / RB") + "  " + _s.turnBox + "   -   " + keys + Key("ESC", "B") + "  " + _s.closeLid;
        }

        private void WriteWords()
        {
            switch (_side)
            {
                case Side.Gear: GearWords(); break;
                case Side.Weapons: WeaponWords(); break;
                case Side.Map: MapWords(); break;
                default: StickerWords(); break;
            }
        }

        private void LookAtPick() { if (_side == Side.Gear) LookAtGear(); else if (_side == Side.Weapons) LookAtWeapon(); }

        // ------------------------------------------------------------------ small sprites, drawn once

        private static Sprite CutSprite => _cut != null ? _cut : _cut = Draw("Toy box cut", 24, 24, (x, y) => (x < 8 || x >= 16) && (y < 8 || y >= 16) ? Color.clear : Color.white, new Vector4(8, 8, 8, 8), false);
        private static readonly string[] StarRows = { ".....##.....", ".....##.....", "....####....", "############", ".##########.", "..########..", "...######...", "..########..", "..###..###..", ".###....###.", ".##......##.", "............" };
        internal static Sprite Star => _star != null ? _star : _star = Draw("Toy box star", 12, 12, (x, y) => StarRows[11 - y][x] == '#' ? Color.white : Color.clear, Vector4.zero, false);
        private static Sprite Hatch => _hatch != null ? _hatch : _hatch = Draw("Toy box hatch", 32, 32, (x, y) => ((x + y) / 4 * 4 % 32) < 16 ? new Color(Ink.r, Ink.g, Ink.b, 0.9f) : new Color(Dark.r, Dark.g, Dark.b, 0.9f), Vector4.zero, true);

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
            if (_root != null) Destroy(_root.gameObject);
        }
    }
}
