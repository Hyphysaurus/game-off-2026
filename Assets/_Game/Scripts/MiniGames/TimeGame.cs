using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Set the clock (D-0486), at either size: turn a clock's hands to the time given in words. The rules are <see cref="TimeRun"/>.
    /// Numbers, words, sounds: Resources/TimeSettings. Lander: Shift Jam > Mini Games > Land Set the Clock (D-0486).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class TimeGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("They point up at twelve; turning about +z goes clockwise.")] private Transform big, small;

        private TimeSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private TimeRun _run;
        private Interactor _asked;
        private float _bigAt, _smallAt;
        private bool _told;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake() { _s = TimeSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _run = new TimeRun(_s, 1, 122); Hands(1f); }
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
                if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) { Begin(); if (!Objectives.HasStar(_s.star)) Toasts.ShowFor(who, string.Format(_s.how, _s.times, Mathf.RoundToInt(_s.seconds))); }
            }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } Hands(1f - Mathf.Exp(-18f * Time.deltaTime)); if (_told) { if (k.Confirm) Begin(); return; }
            _run.Tick(Time.deltaTime); _hud.Seconds(Mathf.Max(0, Mathf.CeilToInt(_run.Left)), "{0}"); if (_run.Over) { Finish(); return; }
            int steps = k.Step.x + k.Step.y * TimeRun.Hour; if (steps != 0) { _run.Turn(steps); _voice.At(big).Play(_s.tick); }
            if (!k.Confirm) return; bool right = _run.Set(); _voice.At(big).Judge(right, _s.right, _s.wrong); if (_run.Over) Finish(); else if (right) Title();
        }

        private void Begin() { _run = new TimeRun(_s, System.Environment.TickCount, _run.Shown); _told = false; Title(); }
        private void Title() => _hud.Show(string.Format(_s.title, TimeRun.Say(_s, _run.Wanted)), _s.keys);
        private void Hands(float go) { _bigAt = Mathf.LerpAngle(_bigAt, _run.Shown % TimeRun.Hour * 30f, go); _smallAt = Mathf.LerpAngle(_smallAt, _run.Shown * 2.5f, go); big.localRotation = Quaternion.Euler(0f, 0f, _bigAt); small.localRotation = Quaternion.Euler(0f, 0f, _smallAt); }

        private void Finish()
        {
            _told = true; bool won = _run.Won; int left = Mathf.Max(0, Mathf.FloorToInt(_run.Left)); _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("clock", _run.Done * 100 + left);
            _hud.Show(won ? string.Format(_s.won, _run.Done, left) : string.Format(_s.late, _run.Done, _s.times), _s.againKeys); PlayLog.Tell("set the clock: " + _run.Done + " times, " + left + " s left");
        }
        private void Stop() { _hud.Hide(); _told = false; }
    }
}
