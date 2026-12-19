using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Dots and boxes laid with matches against the computer (D-0477), at either size. The rules are <see cref="DotRun"/>. Numbers,
    /// words, sounds: Resources/DotSettings. Lander: Shift Jam > Mini Games > Land Matchstick Boxes (D-0477).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class DotGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The lower left dot; x and z run along the board, y is up.")] private Transform corner;
        [SerializeField] private float step = 3f;
        [SerializeField, Tooltip("In the order of DotRun's lines.")] private Transform[] matches = new Transform[0];
        [SerializeField, Tooltip("In the order of DotRun's boxes.")] private MeshRenderer[] boxes = new MeshRenderer[0];
        [SerializeField] private Material yours, its;
        [SerializeField, Tooltip("Along its +x.")] private Transform cursor;

        private DotSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly System.Random _dice = new System.Random();
        private DotRun _run = new DotRun();
        private Interactor _asked;
        private Vector3[] _home;
        private int _at = 12, _falls = -1;
        private float _think, _high;
        private bool _told;

        private bool Playable => _s.on && matches.Length == DotRun.Lines && boxes.Length == DotRun.Boxes && (!NetSession.InParty || _s.online);

        private void Awake() { _s = DotSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); _home = new Vector3[matches.Length]; for (int i = 0; i < matches.Length; i++) _home[i] = matches[i].localPosition; Clear(); cursor.gameObject.SetActive(false); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { if (_told) Clear(); Title(); if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, _s.how); }
            }
            if (_falls >= 0) { _high = Mathf.MoveTowards(_high, 0f, 14f * Time.deltaTime); matches[_falls].localPosition = _home[_falls] + Vector3.up * _high; if (_high > 0f) return; Transform laid = matches[_falls]; _falls = -1; _voice.At(laid).Play(_s.lay); }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; }
            if (_told) { if (k.Confirm) { Clear(); Title(); } return; } if (_run.Over) { Finish(); return; }
            bool mine = _run.Turn == 0; if (cursor.gameObject.activeSelf != mine) cursor.gameObject.SetActive(mine);
            if (!mine) { if ((_think -= Time.deltaTime) <= 0f) Lay(_run.Computer(_s.careless, _dice)); return; }
            if (_run.Laid[_at]) _at = Near(DotRun.Middle(_at), Vector2.zero); if (k.Step != Vector2Int.zero) _at = Near(DotRun.Middle(_at), k.Step);
            bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int line = Pointed(k.Pointer); on = line >= 0; if (on) _at = line; }
            Vector2 m = DotRun.Middle(_at) * step; cursor.localPosition = new Vector3(m.x, cursor.localPosition.y, m.y); cursor.localRotation = Quaternion.Euler(0f, _at < DotRun.Across ? 0f : 90f, 0f); if (k.Confirm || (k.Click && on)) Lay(_at);
        }

        /// <summary>The nearest open line from a place, only those that way if there is a way.</summary>
        private int Near(Vector2 from, Vector2 way)
        {
            int best = _at; float near = float.MaxValue; for (int i = 0; i < DotRun.Lines; i++) { if (_run.Laid[i]) continue; Vector2 d = DotRun.Middle(i) - from; float far = d.magnitude; if (way != Vector2.zero) { float along = Vector2.Dot(d, way.normalized); if (along < 0.2f || along < far * 0.5f) continue; far += (far - along) * 2f; } if (far < near) { near = far; best = i; } } return best;
        }
        private int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(corner.up, corner.position).Raycast(ray, out float far)) return -1; Vector3 p = corner.InverseTransformPoint(ray.GetPoint(far)) / step; var at = new Vector2(p.x, p.z); int line = -1; float near = 0.6f; for (int i = 0; i < DotRun.Lines; i++) if (!_run.Laid[i]) { float d = (DotRun.Middle(i) - at).magnitude; if (d < near) { near = d; line = i; } } return line;
        }

        private void Lay(int line)
        {
            if (!_run.Lay(line, out bool closed)) return; _think = _s.thinks; _falls = line; _high = 3f; matches[line].gameObject.SetActive(true); matches[line].localPosition = _home[line] + Vector3.up * _high; cursor.gameObject.SetActive(false);
            if (closed) { _voice.Play(_s.box); Boxes(); } Title();
        }
        private void Boxes() { for (int i = 0; i < boxes.Length; i++) { bool on = _run.Owner[i] >= 0; if (boxes[i].gameObject.activeSelf != on) boxes[i].gameObject.SetActive(on); if (on) boxes[i].sharedMaterial = _run.Owner[i] == 0 ? yours : its; } }
        private void Clear() { _run = new DotRun(); _told = false; _falls = -1; _think = _s.thinks; foreach (Transform m in matches) m.gameObject.SetActive(false); Boxes(); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Count(0), _run.Count(1)), _told ? _s.againKeys : _run.Turn == 0 ? _s.keys : _s.waitKeys);

        private void Finish()
        {
            _told = true; int you = _run.Count(0), it = _run.Count(1); bool won = you > it; if (won) Objectives.AwardStar(_s.star); _voice.End(won, _s.win, _s.lose); MiniGameScores.Keep("matchboxes", you); cursor.gameObject.SetActive(false); Title();
            if (session.User != null) Toasts.ShowFor(session.User, string.Format(won ? _s.won : _s.lost, you, it)); PlayLog.Tell("matchstick boxes: " + you + " to " + it);
        }
        /// <summary>Walking away keeps the game as it is.</summary>
        private void Stop() { _hud.Hide(); if (cursor != null) cursor.gameObject.SetActive(false); if (_falls >= 0 && matches[_falls] != null) matches[_falls].localPosition = _home[_falls]; _falls = -1; }
    }
}
