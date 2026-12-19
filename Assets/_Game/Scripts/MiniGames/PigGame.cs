using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Push your luck (D-0485), at either size: one big die against the computer. The rules are <see cref="PigRun"/>. Numbers, words,
    /// sounds: Resources/PigSettings. Lander: Shift Jam > Mini Games > Land Push Your Luck (D-0485).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class PigGame : MonoBehaviour, IInteractable
    {
        /// <summary>Which way each face looks on the die at rest, one to six.</summary>
        public static readonly Vector3[] Faces = { Vector3.up, Vector3.forward, Vector3.right, Vector3.left, Vector3.back, Vector3.down };
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view, die;
        [SerializeField, Tooltip("Player, computer: the points kept, and those of this turn on top; their z grows.")] private Transform[] bars = new Transform[0], pots = new Transform[0];
        [SerializeField] private float barLong = 8f;

        private PigSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private PigRun _run;
        private Interactor _asked;
        private Vector3 _rest;
        private Quaternion _from, _to;
        private float _roll = 1f, _think;
        private int _face, _turn, _was;
        private bool _told;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake() { _s = PigSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _rest = die.localPosition; _run = new PigRun(_s, 1); Bars(1f); }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) { Begin(); if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, string.Format(_s.how, _s.goal)); }
            }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } Bars(1f - Mathf.Exp(-10f * Time.deltaTime));
            if (_roll < 1f)
            {
                _roll = Mathf.Min(1f, _roll + Time.deltaTime / _s.rollSeconds); float left = 1f - _roll; die.localPosition = _rest + Vector3.up * (Mathf.Abs(Mathf.Sin(_roll * Mathf.PI * 2f)) * 2.6f * left); die.localRotation = Quaternion.AngleAxis(left * left * 900f, new Vector3(1f, 0.4f, 0.7f).normalized) * Quaternion.Slerp(_from, _to, _roll);
                if (_roll < 1f) return; if (_face == 1) { _voice.At(die).Bad(_s.bad); if (session.User != null) Toasts.ShowFor(session.User, _s.one); } _think = _s.thinks; Title(); return;
            }
            if (_told) { if (k.Confirm) Begin(); return; }
            if (_run.Turn == 0) { if (k.Confirm) Roll(); else if (k.Alt && _run.Pot > 0) Keep(); return; }
            if ((_think -= Time.deltaTime) > 0f) return; if (_run.Pot > 0 && _run.Keeps(1)) Keep(); else Roll();
        }

        private void Begin() { _run = new PigRun(_s, System.Environment.TickCount); _told = false; _roll = 1f; Title(); }
        private void Roll()
        {
            _turn = _run.Turn; _was = _run.Pot; _face = _run.Roll(); _from = die.localRotation; _to = Quaternion.AngleAxis(Random.Range(-35f, 35f), Vector3.up) * Quaternion.FromToRotation(Faces[_face - 1], Vector3.up); _roll = 0f; _voice.At(die).Play(_s.roll);
        }
        private void Keep() { _run.Keep(); _voice.Play(_s.keep); _think = _s.thinks; if (_run.Over) Finish(); else Title(); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Points[0], _run.Points[1], _run.Pot), _run.Turn == 0 ? _s.keys : _s.others);

        /// <summary>The bars do not give away a roll before the die lies still.</summary>
        private void Bars(float go)
        {
            for (int i = 0; i < bars.Length; i++)
            {
                int pot = _roll < 1f ? (i == _turn ? _was : 0) : i == _run.Turn ? _run.Pot : 0; float one = barLong / _s.goal, kept = Mathf.Min(_s.goal, _run.Points[i]) * one, more = Mathf.Min(barLong - kept, pot * one);
                Long(bars[i], Mathf.Lerp(bars[i].localScale.z, Mathf.Max(0.02f, kept), go)); Long(pots[i], Mathf.Lerp(pots[i].localScale.z, Mathf.Max(0.01f, more), go)); Vector3 p = pots[i].localPosition; p.z = bars[i].localPosition.z + bars[i].localScale.z; pots[i].localPosition = p;
            }
        }
        private static void Long(Transform t, float z) { Vector3 s = t.localScale; s.z = z; t.localScale = s; }

        private void Finish()
        {
            _told = true; bool won = _run.Winner == 0; _voice.End(won, _s.win, _s.lose); if (won) { Objectives.AwardStar(_s.star); MiniGameScores.Keep("luck", 100 - _run.Points[1]); } _hud.Show(string.Format(won ? _s.won : _s.lost, _run.Points[0], _run.Points[1]), _s.againKeys); PlayLog.Tell("push your luck: " + _run.Points[0] + " to " + _run.Points[1]);
        }
        private void Stop() { _hud.Hide(); _told = false; }
    }
}
