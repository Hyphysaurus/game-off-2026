using System.Collections.Generic;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The domino line (D-0445), at either size: steer a line of dominoes past every pawn, then it all falls. Boards go on until
    /// a pawn is left standing. The rules are <see cref="DominoRun"/>. Numbers, words, sounds: Resources/DominoSettings.
    /// Lander: Shift Jam > Mini Games > Land Dominoes (D-0445).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class DominoGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the board's surface.")] private Transform middle;
        [SerializeField, Tooltip("One domino, its pivot at its foot's front edge, falling over its z; copied as needed.")] private Transform domino;
        [SerializeField, Tooltip("Each stands on its pivot.")] private Transform[] pawns = new Transform[0];
        [SerializeField, Tooltip("Shows where the line begins and which way.")] private Transform head;
        [SerializeField] private Material[] paints = new Material[0];

        private DominoSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly List<Transform> _pool = new List<Transform>();
        private DominoRun _run;
        private Interactor _asked;
        private int _boards, _heard;
        private bool[] _down;
        private bool _finished;

        private bool Playable => _s.on && pawns.Length >= _s.pawns && (!NetSession.InParty || _s.online);

        private void Awake() { _s = DominoSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _down = new bool[pawns.Length]; domino.gameObject.SetActive(false); head.gameObject.SetActive(false); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;
        private Vector3 On(Vector2 p) => middle.position + middle.rotation * new Vector3(p.x, 0f, p.y);   // the mat may lie at any angle (D-0568)

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) { _boards = 0; Board(); }
            }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_finished) { if (k.Confirm) { _boards = 0; Board(); } return; }
            if (k.Confirm) { if (_run.Now == DominoRun.Phase.Ready) _run.Begin(); else if (_run.Now == DominoRun.Phase.Laying) _run.Drop(); }
            int what = _run.Tick(Time.deltaTime, k.Stick.x);
            if (what > 0) { _voice.At(what == 2 ? null : head).Play(what == 2 ? _s.pass : _s.lay); Title(); }
            Show();
            if (_run.Now != DominoRun.Phase.Over) return;
            if (_run.Won)
            {
                _boards++; MiniGameScores.Keep("domino", _boards);
                if (_boards >= _s.starBoards) Objectives.AwardStar(_s.star);
                _voice.Good(_s.done); Board();
            }
            else Finish();
        }

        private void Board()
        {
            _finished = false; _heard = 0; _run = new DominoRun(_s, _boards, System.Environment.TickCount);
            for (int i = 0; i < pawns.Length; i++) { _down[i] = false; pawns[i].gameObject.SetActive(i < _run.Pawns.Length); if (i < _run.Pawns.Length) pawns[i].SetPositionAndRotation(On(_run.Pawns[i]), middle.rotation); }
            foreach (Transform d in _pool) d.gameObject.SetActive(false);
            Title(); Show();
        }
        private void Title() => _hud.Show(string.Format(_s.title, _boards + 1, _run.Left, _run.Passed, _run.Pawns.Length), _s.keys);

        private void Show()
        {
            bool steering = _run.Now <= DominoRun.Phase.Laying;
            if (head.gameObject.activeSelf != steering) head.gameObject.SetActive(steering);
            head.SetPositionAndRotation(On(_run.Head), middle.rotation * Quaternion.Euler(0f, _run.Way, 0f));
            for (int i = 0; i < _run.Pieces.Count; i++)
            {
                if (i == _pool.Count)
                {
                    Transform made = Instantiate(domino, domino.parent); _pool.Add(made);
                    if (paints.Length > 0) foreach (Renderer r in made.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = paints[i / 4 % paints.Length];
                }
                Transform d = _pool[i]; DominoRun.Piece p = _run.Pieces[i]; float over = _run.Fallen(i);
                if (!d.gameObject.activeSelf) d.gameObject.SetActive(true);
                // it comes to lie on the next one's foot; the last lies flat
                d.SetPositionAndRotation(On(p.At), middle.rotation * Quaternion.Euler(0f, p.Way, 0f) * Quaternion.Euler((i == _run.Pieces.Count - 1 ? 90f : 68f) * over * over, 0f, 0f));
                if (over > 0f && i >= _heard) { _heard = i + 1; if (i % 3 == 0) _voice.Bad(_s.fall, 1f, 1f + i * 0.004f); }
            }
            for (int i = 0; i < _run.Pawns.Length; i++)
            {
                int by = _run.PassedAt(i); float over = by < 0 ? 0f : _run.Fallen(by); if (over <= 0f) continue;
                if (!_down[i]) { _down[i] = true; _voice.Play(_s.pawn); }
                pawns[i].rotation = middle.rotation * Quaternion.Euler(0f, _run.Pieces[by].Way, 0f) * Quaternion.Euler(88f * over * over, 0f, 0f);
            }
        }

        private void Finish()
        {
            _finished = true; _voice.Bad(_s.lost);
            string words = Objectives.HasStar(_s.star) ? string.Format(_s.over, _boards, MiniGameScores.Best("domino")) : string.Format(_s.starHint, _boards, _s.starBoards);
            if (session.User != null) Toasts.ShowFor(session.User, words);
            _hud.Show(string.Format(_s.title, _boards + 1, _run.Left, _run.Passed, _run.Pawns.Length), _s.againKeys);
            PlayLog.Tell("dominoes: " + _boards + " boards");
        }

        /// <summary>The line stays lying there; only the pointer goes.</summary>
        private void Stop() { _hud.Hide(); _run = null; _finished = false; if (head != null) head.gameObject.SetActive(false); }
    }
}
