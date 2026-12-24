using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Marbles in a ring against the computer (D-0449), at either size: go round the ring, aim, hold for strength, and knock more
    /// marbles out than it does. The rules are <see cref="MarbleRun"/>. Numbers, words, sounds: Resources/MarbleSettings.
    /// Lander: Shift Jam > Mini Games > Land Marble Ring (D-0449).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class MarbleGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The ring's middle on the ground.")] private Transform middle;
        [SerializeField, Tooltip("The shooter first, then the others.")] private Transform[] marbles = new Transform[0];
        [SerializeField, Tooltip("Points along its z from the shooter; its length shows the strength.")] private Transform arrow;

        private MarbleSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private MarbleRun _run;
        private System.Random _dice;
        private Interactor _asked;
        private float _where, _aim, _strength, _busy;
        private bool _pulling, _told;
        private int _first, _tried, _best;
        private Vector3 _idea;         // the computer's shot: where, aim, strength
        private bool[] _wasGone;

        private bool Playable => _s.on && marbles.Length == _s.marbles + 1 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = MarbleSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _dice = new System.Random(System.Environment.TickCount); _wasGone = new bool[marbles.Length]; arrow.gameObject.SetActive(false); }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) { if (_run == null || _run.Over) Begin(); else NextTurn(); }
            }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read;
            if (k.Back) { session.End(); return; }
            if (_told) { if (k.Confirm) Begin(); return; }
            if (_run.Rolling) Roll(Time.deltaTime);
            else if (_run.Turn == 0) Mine(k);
            else Theirs();
            if (_run != null && !_told) Show();
        }

        private void Mine(MiniGameInput k)
        {
            float slow = _pulling ? 0.4f : 1f;
            _aim = Mathf.Clamp(_aim + k.Stick.x * _s.turn * slow * Time.deltaTime, -_s.widest, _s.widest);
            if (!_pulling) _where = Mathf.Repeat(_where + k.Stick.y * _s.walk * Time.deltaTime, 360f);
            if (k.Confirm) { _pulling = true; _strength = 0f; }
            if (!_pulling) return;
            if (k.ConfirmHeld) _strength = Mathf.Min(1f, _strength + Time.deltaTime / _s.strengthSeconds);
            else Shoot(_where, _aim, _strength);
        }

        private void Theirs()
        {
            _busy -= Time.deltaTime;
            for (int i = 0; i < 2 && _tried < _s.tries; i++, _tried++)   // a few each frame
            {
                _run.Idea(_dice, out float w, out float a, out float p); int outs = _run.Would(w, a, p); if (outs > _best) { _best = outs; _idea = new Vector3(w, a, p); }
            }
            if (_tried < _s.tries) return;
            _where = Mathf.MoveTowardsAngle(_where, _idea.x, 160f * Time.deltaTime); _aim = Mathf.MoveTowards(_aim, _idea.y, 80f * Time.deltaTime);
            if (_busy > 0f || Mathf.Abs(Mathf.DeltaAngle(_where, _idea.x)) > 0.1f || Mathf.Abs(_aim - _idea.y) > 0.1f) return;
            Shoot(_idea.x, _idea.y + ((float)_dice.NextDouble() * 2f - 1f) * _s.shaky, _idea.z);
        }

        private void Shoot(float where, float aim, float strength) { _pulling = false; _voice.At(marbles[0]).Play(_s.shoot, 0.4f + 0.6f * strength); _run.Shoot(where, aim, strength); arrow.gameObject.SetActive(false); }

        private void Roll(float dt)
        {
            bool done = _run.Tick(dt); if (_run.Knock > 1.5f) _voice.Play(_s.click, Mathf.Clamp01(_run.Knock / 30f));
            for (int i = 1; i < _wasGone.Length; i++) if (_run.Gone[i] && !_wasGone[i]) { _wasGone[i] = true; _voice.At(marbles[i]).Good(_s.outside); }
            if (!done) return;
            if (_run.Over) { Finish(); return; }
            if (_run.Outs > 0 && _run.Turn == 0 && session.User != null) Toasts.ShowFor(session.User, string.Format(_s.again, _run.Outs));
            NextTurn();
        }

        private void Begin()
        {
            _run = new MarbleRun(_s, _first); _first = 1 - _first; _told = false; _where = 180f; System.Array.Clear(_wasGone, 0, _wasGone.Length);
            foreach (Transform m in marbles) m.gameObject.SetActive(true);
            NextTurn();
        }

        private void NextTurn()
        {
            if (_run.Rolling) return;
            _pulling = false; _strength = 0f; _aim = 0f; _busy = _s.thinkSeconds; _tried = 0; _best = -1; arrow.gameObject.SetActive(true);
            _hud.Show(string.Format(_s.title, _run.Score[0], _run.Score[1], _run.Needed), _run.Turn == 0 ? _s.yours : _s.theirs);
            Show();
        }

        private void Show()
        {
            if (!_run.Rolling) _run.At[0] = _run.Edge(_where);
            for (int i = 0; i < marbles.Length; i++)
            {
                Transform m = marbles[i]; float r = i == 0 ? _s.shooter : _s.small; Vector3 to = middle.TransformPoint(new Vector3(_run.At[i].x, r, _run.At[i].y)), by = to - m.position;
                // out of the ring: it lies where it left, sunk away from the next shots
                bool seen = !(_run.Gone[i] && (i > 0 || _run.Rolling)); if (m.gameObject.activeSelf != seen) m.gameObject.SetActive(seen);
                if (_run.Rolling && by.sqrMagnitude > 1e-8f) m.rotation = Quaternion.AngleAxis(by.magnitude / r * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, by).normalized) * m.rotation;
                m.position = to;
            }
            if (_run.Rolling) return;
            Vector2 way = MarbleRun.Way(_where, _aim); arrow.SetPositionAndRotation(middle.TransformPoint(new Vector3(_run.At[0].x, 0.12f, _run.At[0].y)), Quaternion.LookRotation(middle.TransformDirection(new Vector3(way.x, 0f, way.y))));
            arrow.localScale = new Vector3(1f, 1f, _pulling ? 0.5f + 1.5f * _strength : 0.5f);
        }

        private void Finish()
        {
            _told = true; bool won = _run.Score[0] > _run.Score[1]; arrow.gameObject.SetActive(false);
            if (won) { MiniGameScores.Keep("marbles", _run.Score[0] - _run.Score[1]); Objectives.AwardStar(_s.star); }
            _voice.End(won, _s.win, _s.lose);
            _hud.Show(string.Format(won ? _s.won : _s.lost, _run.Score[0], _run.Score[1]), _s.againKeys);
            PlayLog.Tell("marbles: " + (won ? "won " : "lost ") + _run.Score[0] + " to " + _run.Score[1]);
        }

        /// <summary>The match stays as it lies and goes on the next time.</summary>
        private void Stop()
        {
            _hud.Hide(); if (arrow != null) arrow.gameObject.SetActive(false); _pulling = false;
            if (_run != null && (_run.Over || _run.Rolling)) _run = null;
        }
    }
}
