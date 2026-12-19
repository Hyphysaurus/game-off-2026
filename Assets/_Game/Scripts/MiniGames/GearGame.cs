using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The gear table (D-0526), at either size: put the gears on the pegs so that the spinning top turns. The rules are
    /// <see cref="GearRun"/>. Rounds, words, sounds: Resources/GearSettings. Lander: Shift Jam > Mini Games > Land Gear Table (D-0526).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class GearGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The board's middle, on it; x to the right, z away.")] private Transform board;
        [SerializeField, Tooltip("The gear that turns by itself, and the one with the spinning top.")] private Transform motor, wheel;
        [SerializeField, Tooltip("So many gears of the first size, then of the second, and so on.")] private Transform[] gears = new Transform[0];
        [SerializeField] private Transform[] pegs = new Transform[0];
        [SerializeField] private Transform cursor;
        [SerializeField, Tooltip("The tray's first place and the step to the next, seen from the board's middle.")] private Vector2 tray = new Vector2(-6.5f, -7.2f);
        [SerializeField] private float trayStep = 3.2f, lift = 0.8f;

        private GearSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private GearRun _run;
        private Interactor _asked;
        private Transform[] _of = new Transform[0];
        private int _at;
        private float _angle, _wait;
        private bool _told;

        private int Copies => gears.Length / GearRun.Radius.Length;
        private bool Playable { get { if (!_s.on || _s.gears.Length == 0 || (NetSession.InParty && !_s.online)) return false; for (int i = 0; i < _s.gears.Length; i++) if (_s.gears[i] < 1 || _s.gears[i] > Copies || _s.gears[i] + (i < _s.spare.Length ? _s.spare[i] : 0) > pegs.Length) return false; return true; } }

        private void Awake() { _s = GearSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); cursor.gameObject.SetActive(false); if (Playable) { _run = new GearRun(_s, 3); Lay(); Show(); _run = null; } }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) Begin(); }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (!_run.Stuck) _angle = Mathf.Repeat(_angle + _s.turn * Time.deltaTime, 36000f); Show(); if (_told) { if (k.Confirm) Begin(); return; }
            if (_run.WheelSpin != 0f) { if ((_wait -= Time.deltaTime) > 0f) return; _run.Next(); if (_run.Won) { Finish(); return; } _voice.Good(_s.round); Lay(); Title(); return; }
            int was = _at; if (k.Step != Vector2Int.zero) Step(k.Step); bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int p = Pointed(k.Pointer); on = p >= 0; if (on) _at = p; } if (was != _at) Point(); if (!k.Confirm && !(k.Click && on)) return;
            switch (_run.Choose(_at)) { case GearRun.Event.Take: _voice.At(cursor).Play(_s.take); break; case GearRun.Event.Put: _voice.At(cursor).Play(_s.put); break; case GearRun.Event.Wrong: _voice.At(cursor).Bad(_s.wrong); break; case GearRun.Event.Turns: _voice.At(cursor).Play(_s.put); _voice.Good(_s.round); _wait = _s.show; break; }
        }

        private Vector2 Spot(int i) => i < _run.Pegs.Count ? _run.Pegs[i] : tray + Vector2.right * ((i - _run.Pegs.Count) * trayStep);
        private void Point() { Vector2 p = Spot(_at); cursor.localPosition = new Vector3(p.x, cursor.localPosition.y, p.y); }
        /// <summary>To the nearest spot that way.</summary>
        private void Step(Vector2Int way) { Vector2 from = Spot(_at), to = ((Vector2)way).normalized; float best = float.MaxValue; int next = _at; for (int i = 0; i < _run.Spots; i++) { Vector2 d = Spot(i) - from; float along = Vector2.Dot(d, to), side = Mathf.Abs(Vector2.Dot(d, new Vector2(to.y, -to.x))); if (i == _at || along < 0.1f || side > along * 2.5f) continue; float cost = along + side * 1.6f; if (cost < best) { best = cost; next = i; } } _at = next; }
        private int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(board.up, board.position).Raycast(ray, out float far)) return -1; Vector3 l = board.InverseTransformPoint(ray.GetPoint(far)); var p = new Vector2(l.x, l.z); int best = -1; float near = 1.7f;
            for (int i = 0; i < _run.Spots; i++) { float d = (Spot(i) - p).magnitude; if (d < near) { near = d; best = i; } } return best;
        }

        private void Begin() { _run = new GearRun(_s, System.Environment.TickCount); _told = false; cursor.gameObject.SetActive(true); Lay(); Title(); }
        private void Lay()
        {
            _of = new Transform[_run.Size.Count]; var used = new int[GearRun.Radius.Length]; foreach (Transform g in gears) g.gameObject.SetActive(false); for (int i = 0; i < _of.Length; i++) { int k = _run.Size[i]; _of[i] = gears[k * Copies + used[k]++]; _of[i].gameObject.SetActive(true); Vector2 p = Spot(_run.Pegs.Count + i); _of[i].localPosition = new Vector3(p.x, 0f, p.y); _of[i].localRotation = Quaternion.identity; }
            for (int i = 0; i < pegs.Length; i++) { bool on = i < _run.Pegs.Count; pegs[i].gameObject.SetActive(on); if (on) pegs[i].localPosition = new Vector3(_run.Pegs[i].x, pegs[i].localPosition.y, _run.Pegs[i].y); } motor.localPosition = new Vector3(_run.MotorAt.x, 0f, _run.MotorAt.y); wheel.localPosition = new Vector3(_run.WheelAt.x, 0f, _run.WheelAt.y); _at = _run.Pegs.Count; Point();
        }
        private void Show()
        {
            motor.localRotation = Turned(_angle); if (_run.WheelSpin != 0f) wheel.localRotation = Turned(_run.Angle(GearRun.Wheel, _angle)); float t = 1f - Mathf.Exp(-16f * Time.deltaTime);
            for (int i = 0; i < _of.Length; i++) { bool held = i == _run.Held; int peg = _run.On[i]; Vector2 p = held ? Spot(_at) : peg >= 0 ? _run.Pegs[peg] : Spot(_run.Pegs.Count + i); var to = new Vector3(p.x, held ? lift : 0f, p.y); _of[i].localPosition = (_of[i].localPosition - to).sqrMagnitude < 1e-5f ? to : Vector3.Lerp(_of[i].localPosition, to, t); if (_run.Spin[i] != 0f) _of[i].localRotation = Turned(_run.Angle(i, _angle)); }
        }
        /// <summary>Counted from x towards z, the other way round than Unity turns.</summary>
        public static Quaternion Turned(float degrees) => Quaternion.Euler(0f, -degrees, 0f);
        private void Title() => _hud.Show(string.Format(_s.title, _run.Round + 1, _s.gears.Length), _s.keys);

        private void Finish() { _told = true; cursor.gameObject.SetActive(false); _voice.End(true, _s.win, _s.win); Objectives.AwardStar(_s.star); MiniGameScores.Keep("gears", _run.Round); _hud.Show(string.Format(_s.won, _run.Round), _s.againKeys); PlayLog.Tell("gear table: all rounds"); }
        private void Stop() { _hud.Hide(); if (_run != null && !_told) PlayLog.Tell("gear table: " + _run.Round + " rounds"); _run = null; _told = false; if (cursor != null) cursor.gameObject.SetActive(false); }
    }
}
