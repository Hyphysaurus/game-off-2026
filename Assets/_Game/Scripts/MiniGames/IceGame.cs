using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The ice slide (D-0504), at either size, on a low board: a figure slides until something stops it, and has to get into the hole.
    /// Walking away keeps the board. The rules are <see cref="IceRun"/>. Boards, words, sounds: Resources/IceSettings. Lander: Shift
    /// Jam > Mini Games > Land Ice Slide (D-0504).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class IceGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the near left square; x and z run along the squares, y is up.")] private Transform corner;
        [SerializeField] private float step = 1.5f;
        [SerializeField] private Transform figure, hole;
        [SerializeField, Tooltip("As many as the fullest board has.")] private Transform[] blocks = new Transform[0];

        private IceSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private IceRun _run;
        private Interactor _asked;
        private int _board;
        private float _wait;
        private bool _told;

        private bool Playable => _s.on && _s.boards.Length > 0 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = IceSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); if (Playable) Lay(); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) Words(); }
            if (_run == null) return; Vector3 to = Square(_run.At); bool slides = (figure.localPosition - to).sqrMagnitude > 0.0001f; if (slides) figure.localPosition = Vector3.MoveTowards(figure.localPosition, to, _s.pace * step * Time.deltaTime);
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (slides) return;
            if (_run.Done) { if (!_told) In(); else if ((_wait -= Time.deltaTime) <= 0f) Next(); return; }
            if (k.Alt) { if (_run.Slides > 0) { _run.Again(); figure.localPosition = Square(_run.At); _voice.Play(_s.again); Words(); } return; }
            Vector2Int way = k.Step.x != 0 ? new Vector2Int(k.Step.x, 0) : new Vector2Int(0, k.Step.y); if (way == Vector2Int.zero && k.Click && k.HasPointer) way = Pointed(k.Pointer);
            if (way == Vector2Int.zero || !_run.Slide(way)) return; figure.localRotation = Quaternion.LookRotation(new Vector3(way.x, 0f, way.y)); _voice.At(figure).Play(_s.slide); Words();
        }

        private Vector3 Square(Vector2Int at) => new Vector3(at.x * step, 0f, at.y * step);
        /// <summary>Which side of the figure the click is on.</summary>
        private Vector2Int Pointed(Vector2 pixels)
        {
            Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(corner.up, corner.position).Raycast(ray, out float far)) return Vector2Int.zero;
            Vector3 d = corner.InverseTransformPoint(ray.GetPoint(far)) - figure.localPosition; if (Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.z)) < step * 0.5f) return Vector2Int.zero;
            return Mathf.Abs(d.x) > Mathf.Abs(d.z) ? new Vector2Int(d.x > 0f ? 1 : -1, 0) : new Vector2Int(0, d.z > 0f ? 1 : -1);
        }

        private void Lay()
        {
            _run = new IceRun(_s.boards[_board]); _told = false; int n = 0; foreach (Vector2Int b in _run.Blocks) if (n < blocks.Length) { blocks[n].gameObject.SetActive(true); blocks[n++].localPosition = Square(b); } for (; n < blocks.Length; n++) blocks[n].gameObject.SetActive(false);
            hole.localPosition = new Vector3(_run.Hole.x * step, hole.localPosition.y, _run.Hole.y * step); figure.gameObject.SetActive(true); figure.localPosition = Square(_run.At);
        }
        private void Words() => _hud.Show(string.Format(_s.title, _board + 1, _s.boards.Length, _run.Slides), _s.keys);

        private void In()
        {
            _told = true; _wait = 1.2f; figure.gameObject.SetActive(false); bool last = _board + 1 >= _s.boards.Length; _voice.Next(last, _s.win, _s.board); MiniGameScores.Keep("ice", _board + 1); PlayLog.Tell("ice slide: board " + (_board + 1) + " with " + _run.Slides + " slides");
            Toasts.ShowFor(session.User, last ? string.Format(_s.all, _s.boards.Length) : string.Format(_s.cleared, _run.Slides)); if (last) Objectives.AwardStar(_s.star);
        }
        private void Next() { _board = (_board + 1) % _s.boards.Length; Lay(); Words(); }
        private void Stop() { _hud.Hide(); if (_run != null && _run.Done && Playable) { if (_told) { _board = (_board + 1) % _s.boards.Length; Lay(); } } }
    }
}
