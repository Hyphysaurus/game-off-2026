using DG.Tweening;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Four in a row against the computer (D-0442), at either size, on a standing board. The rules are <see cref="FourRun"/>.
    /// Whoever lost starts the next game. Numbers, words, sounds: Resources/FourSettings.
    /// Lander: Shift Jam > Mini Games > Land Four (D-0442).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class FourGame : MonoBehaviour, IInteractable
    {
        private const int Me = 1, Computer = -1, Each = FourRun.Cells / 2;
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The middle of the lowest left hole; its x and y run along the holes.")] private Transform corner;
        [SerializeField] private float step = 3f;
        [SerializeField, Tooltip("21 of the player's, then 21 of the computer's, where they wait.")] private Transform[] discs = new Transform[0];

        private FourSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly System.Random _dice = new System.Random();
        private FourRun _run;
        private Interactor _asked;
        private Vector3[] _home; private Quaternion[] _homeTurn;
        private int _turn = Me, _mine, _theirs, _at = FourRun.Wide / 2, _streak;
        private float _busy;
        private bool _told;

        private bool Playable => _s.on && discs.Length == FourRun.Cells && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = FourSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f);
            _home = new Vector3[discs.Length]; _homeTurn = new Quaternion[discs.Length];
            for (int i = 0; i < discs.Length; i++) { _home[i] = discs[i].position; _homeTurn[i] = discs[i].rotation; }
        }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private Vector3 Hole(int column, float row) => corner.TransformPoint(new Vector3(column * step, row * step, 0f));

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) { if (_run == null || _run.Over) Begin(); else Title(); }
            }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read;
            if (k.Back) { if (_run.Over && !_told) Finish(); session.End(); return; }
            _busy -= Time.deltaTime;
            if (_run.Over) { if (_busy <= 0f && !_told) Finish(); if (_told && k.Confirm) Begin(); return; }
            if (_turn == Me)
            {
                _at = Mathf.Clamp(_at + k.Step.x, 0, FourRun.Wide - 1);
                if (k.HasPointer && (k.PointerMoved || k.Click)) _at = Pointed(k.Pointer);
                if (_busy > 0f) return;
                Transform next = discs[_mine];
                next.SetPositionAndRotation(Vector3.Lerp(next.position, Hole(_at, FourRun.High + 0.1f), 1f - Mathf.Exp(-22f * Time.deltaTime)), corner.rotation * Quaternion.Euler(90f, 0f, 0f));
                if (!k.Confirm && !k.Click) return;
                if (_run.CanDrop(_at)) Drop(_at, Me); else _voice.Play(_s.refused);
            }
            else if (_busy <= 0f) Drop(_run.Choose(Computer, _dice.NextDouble() < _s.careless ? 1 : _s.looksAhead, _dice), Computer);
        }

        private int Pointed(Vector2 pixels)
        {
            int best = _at; float near = float.MaxValue;
            for (int c = 0; c < FourRun.Wide; c++)
            {
                float d = Mathf.Abs(session.View.WorldToScreenPoint(Hole(c, 3f)).x - pixels.x);
                if (d < near) { near = d; best = c; }
            }
            return best;
        }

        private void Drop(int column, int side)
        {
            int cell = _run.Drop(column, side); if (cell < 0) return;
            Transform d = discs[side == Me ? _mine++ : Each + _theirs++];
            Vector3 top = Hole(column, FourRun.High + 0.1f), end = Hole(column, cell / FourRun.Wide);
            float fall = Mathf.Sqrt(2f * (top - end).magnitude / _s.pull);
            d.SetPositionAndRotation(top, corner.rotation * Quaternion.Euler(90f, 0f, 0f));
            d.DOMove(end, fall).SetEase(Ease.InQuad).SetLink(d.gameObject).OnComplete(() => _voice.At(d).Play(_s.drop));
            _turn = -side; _busy = fall + (side == Me ? _s.thinkSeconds : 0.1f);
            if (!_run.Over) Title();
        }

        private void Begin()
        {
            if (_run != null && _run.Winner != 0) _turn = -_run.Winner;
            Back(); _run = new FourRun(); _mine = _theirs = 0; _told = false; _busy = 0.4f;
            Title();
        }
        private void Title() => _hud.Show(_turn == Me ? _s.yours : _s.theirs, _s.keys);

        private void Finish()
        {
            _told = true; bool won = _run.Winner == Me;
            if (_run.Line != null)
                foreach (int cell in _run.Line)
                    foreach (Transform d in discs)
                        if ((d.position - Hole(cell % FourRun.Wide, cell / FourRun.Wide)).sqrMagnitude < 0.1f) d.DOPunchScale(d.localScale * 0.25f, 0.9f, 4).SetLink(d.gameObject);
            _streak = won ? _streak + 1 : 0;
            if (won) { MiniGameScores.Keep("four", _streak); Objectives.AwardStar(_s.star); }
            _voice.At(discs[_run.Winner == Computer ? Each + _theirs - 1 : Mathf.Max(0, _mine - 1)]).End(won, _s.win, _s.lose);
            _hud.Show(won ? _s.won : _run.Winner == Computer ? _s.lost : _s.drawn, _s.againKeys);
            PlayLog.Tell("four in a row: " + (won ? "won" : _run.Winner == Computer ? "lost" : "drawn") + " in " + _run.Count);
        }

        private void Back()
        {
            if (_home == null) return;
            for (int i = 0; i < discs.Length; i++) if (discs[i] != null) { discs[i].DOKill(true); discs[i].SetPositionAndRotation(_home[i], _homeTurn[i]); }
        }

        /// <summary>Walking away keeps the game: only the disc in the hand goes back to its pile.</summary>
        private void Stop()
        {
            _hud.Hide();
            if (_run != null && !_run.Over && _mine < Each && discs.Length > _mine && discs[_mine] != null) discs[_mine].SetPositionAndRotation(_home[_mine], _homeTurn[_mine]);
        }
    }
}
