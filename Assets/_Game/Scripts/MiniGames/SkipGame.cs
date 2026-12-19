using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// A bar that turns round a post (D-0455), for the toy: E on the mat starts it; hop over it each time it comes, it gets faster
    /// and sometimes turns the other way. Nothing is taken over and the bar pushes nobody. The rules are <see cref="SkipRun"/>.
    /// Numbers, words, sounds: Resources/SkipSettings. Lander: Shift Jam > Mini Games > Land Skip Bar (D-0455).
    /// </summary>
    public sealed class SkipGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("Turns round its y; the bar lies along its z.")] private Transform arm;

        private SkipSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private Interactor _asked, _player;
        private SkipRun _run;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake() { _s = SkipSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy && Flat(who).magnitude <= _s.length ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;
        private Vector3 At(Interactor who) => transform.InverseTransformPoint(who.transform.position);
        private Vector2 Flat(Interactor who) { Vector3 p = At(who); return new Vector2(p.x, p.z); }

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new SkipRun(_s, System.Environment.TickCount, At(who)); Words(); }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            SkipRun.Event what = _run.Tick(Time.deltaTime, At(_player)); arm.localRotation = Quaternion.Euler(0f, _run.Angle, 0f);
            if (what == SkipRun.Event.Hop || what == SkipRun.Event.Turn)
            {
                _voice.Play(what == SkipRun.Event.Turn ? _s.turn : _s.hop); Words();
                if (_run.Hops == _s.starHops && !Objectives.HasStar(_s.star)) { _voice.End(true, _s.win, _s.win); Objectives.AwardStar(_s.star); }
            }
            else if (_run.Over) Finish(what == SkipRun.Event.Hit);
        }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Hops), _s.keys);

        private void Finish(bool hit)
        {
            if (hit) _voice.Bad(_s.hit); MiniGameScores.Keep("skip", _run.Hops);
            Toasts.ShowFor(_player, Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Hops, MiniGameScores.Best("skip")) : string.Format(_s.starHint, _run.Hops, _s.starHops));
            PlayLog.Tell("skip bar: " + _run.Hops + (hit ? " hops, hit" : " hops, walked off")); Close();
        }
        private void Close() { _run = null; _player = null; _hud.Hide(); }
    }
}
