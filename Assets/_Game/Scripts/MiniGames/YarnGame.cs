using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Yarn (D-0534), at either size: move the balls until no yarn crosses. The rules are <see cref="YarnRun"/>. Rounds, words, sounds:
    /// Resources/YarnSettings. Lander: Shift Jam > Mini Games > Land Yarn (D-0534).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class YarnGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The board's middle, on it; x to the right, z away.")] private Transform board;
        [SerializeField] private Transform[] balls = new Transform[0];
        [SerializeField, Tooltip("Pieces along z, one long.")] private MeshRenderer[] yarn = new MeshRenderer[0];
        [SerializeField] private Material clear, crossed;
        [SerializeField] private Transform cursor;
        [SerializeField] private float lift = 0.5f, high = 0.35f;

        private YarnSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private YarnRun _run;
        private Interactor _asked;
        private int _at, _shown;
        private float _wait;
        private bool _told;

        private bool Playable { get { if (!_s.on || _s.balls.Length == 0 || yarn.Length < YarnRun.MostYarn || (NetSession.InParty && !_s.online)) return false; foreach (int n in _s.balls) if (n < 4 || n > balls.Length) return false; return true; } }

        private void Awake() { _s = YarnSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); cursor.gameObject.SetActive(false); if (Playable) Show(new YarnRun(_s, 2), balls, yarn, clear, crossed, lift, high); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) Begin(); }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) Begin(); return; }
            if (_run.Clear) { if ((_wait -= Time.deltaTime) > 0f) return; _run.Next(); if (_run.Won) { Finish(); return; } _voice.Good(_s.round); _at = 0; Show(); Title(); return; }
            bool on = true; Vector2 p = default; bool mouse = k.HasPointer && (k.PointerMoved || k.Click) && Pointed(k.Pointer, out p);
            if (_run.Held >= 0) { if (mouse) _run.Move(p); else if (k.Stick.sqrMagnitude > 0.01f) _run.Move(_run.At[_run.Held] + k.Stick * (_s.speed * Time.deltaTime)); }
            else { if (k.Step != Vector2Int.zero) Step(k.Step); if (k.HasPointer && (k.PointerMoved || k.Click)) { int b = mouse ? Near(p) : -1; on = b >= 0; if (on) _at = b; } }
            if (k.Confirm || (k.Click && on)) switch (_run.Choose(_at)) { case YarnRun.Event.Take: _voice.Play(_s.take); break; case YarnRun.Event.Put: _voice.Play(_s.put); break; case YarnRun.Event.Clear: _voice.Play(_s.put); _wait = _s.show; break; }
            Show(); if (_shown != _run.Crossed) Title();
        }

        private bool Pointed(Vector2 pixels, out Vector2 at) { at = default; Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(board.up, board.TransformPoint(Vector3.up * high)).Raycast(ray, out float far)) return false; Vector3 l = board.InverseTransformPoint(ray.GetPoint(far)); at = new Vector2(l.x, l.z); return true; }
        private int Near(Vector2 p) { int best = -1; float near = 0.95f; for (int i = 0; i < _run.At.Count; i++) { float d = (_run.At[i] - p).magnitude; if (d < near) { near = d; best = i; } } return best; }
        /// <summary>To the nearest ball that way.</summary>
        private void Step(Vector2Int way) { Vector2 from = _run.At[_at], to = ((Vector2)way).normalized; float best = float.MaxValue; int next = _at; for (int i = 0; i < _run.At.Count; i++) { Vector2 d = _run.At[i] - from; float along = Vector2.Dot(d, to), side = Mathf.Abs(Vector2.Dot(d, new Vector2(to.y, -to.x))); if (i == _at || along < 0.1f || side > along * 3f) continue; float cost = along + side * 1.6f; if (cost < best) { best = cost; next = i; } } _at = next; }

        private void Begin() { _run = new YarnRun(_s, System.Environment.TickCount); _told = false; _at = 0; cursor.gameObject.SetActive(true); Show(); Title(); }
        private void Show() { Show(_run, balls, yarn, clear, crossed, lift, high); Vector2 p = _run.At[_run.Held >= 0 ? _run.Held : _at]; cursor.localPosition = new Vector3(p.x, cursor.localPosition.y, p.y); }
        public static void Show(YarnRun r, Transform[] balls, MeshRenderer[] yarn, Material clear, Material crossed, float lift, float high)
        {
            Vector3 P(int i) => new Vector3(r.At[i].x, high + (i == r.Held ? lift : 0f), r.At[i].y); for (int i = 0; i < balls.Length; i++) { bool on = i < r.At.Count; if (balls[i].gameObject.activeSelf != on) balls[i].gameObject.SetActive(on); if (on) balls[i].localPosition = P(i); }
            for (int i = 0; i < yarn.Length; i++) { bool on = i < r.Yarn.Count; if (yarn[i].gameObject.activeSelf != on) yarn[i].gameObject.SetActive(on); if (!on) continue; Vector3 a = P(r.Yarn[i].x), d = P(r.Yarn[i].y) - a; float n = Mathf.Max(0.01f, d.magnitude); Transform t = yarn[i].transform; t.localPosition = a + d * 0.5f; if (n > 0.02f) t.localRotation = Quaternion.LookRotation(d); t.localScale = new Vector3(t.localScale.x, t.localScale.y, n); yarn[i].sharedMaterial = r.Bad[i] ? crossed : clear; }
        }
        private void Title() { _shown = _run.Crossed; _hud.Show(string.Format(_s.title, _run.Round + 1, _s.balls.Length, _run.Crossed), _s.keys); }

        private void Finish() { _told = true; cursor.gameObject.SetActive(false); _voice.End(true, _s.win, _s.win); Objectives.AwardStar(_s.star); MiniGameScores.Keep("yarn", Mathf.Max(1, 1000 - _run.Moves)); _hud.Show(string.Format(_s.won, _run.Round, _run.Moves), _s.againKeys); PlayLog.Tell("yarn: all rounds, " + _run.Moves + " moves"); }
        private void Stop() { _hud.Hide(); if (_run != null && !_told) PlayLog.Tell("yarn: " + _run.Round + " rounds"); _run = null; _told = false; if (cursor != null) cursor.gameObject.SetActive(false); }
    }
}
