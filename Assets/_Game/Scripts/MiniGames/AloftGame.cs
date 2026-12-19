using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Keep the ball up (D-0478), for the toy, on foot: be under it whenever it comes down. Nothing is taken over. The rules are
    /// <see cref="AloftRun"/>. Numbers, words, sounds: Resources/AloftSettings. Lander: Shift Jam > Mini Games > Land Keep It Up
    /// (D-0478).
    /// </summary>
    public sealed class AloftGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField] private Transform ball;
        [SerializeField, Tooltip("Where it comes down.")] private Transform mark;
        [SerializeField, Tooltip("Right under the ball.")] private Transform shadow;

        private AloftSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private AloftRun _run;
        private Interactor _asked, _player;
        private Vector3 _home;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake() { _s = AloftSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _home = ball.localPosition; Marks(false); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new AloftRun(_s, System.Environment.TickCount); Marks(true); _voice.Good(_s.hit); Words(); }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 toy = transform.InverseTransformPoint(_player.transform.position); if (new Vector2(toy.x, toy.z).magnitude > _s.half * 2.2f) { Close(); return; }
            AloftRun.Event what = _run.Tick(Mathf.Min(Time.deltaTime, 0.05f), toy); Show();
            if (what == AloftRun.Event.Hit) { _voice.At(ball).Good(_s.hit); Words(); if (_run.Hits == _s.starHits && !Objectives.HasStar(_s.star)) { _voice.End(true, _s.win, _s.win); Objectives.AwardStar(_s.star); } } else if (what == AloftRun.Event.Fell) Finish();
        }

        private void Show()
        {
            ball.localPosition = _run.At; ball.Rotate(140f * Time.deltaTime, 60f * Time.deltaTime, 0f, Space.World); mark.localPosition = new Vector3(_run.Mark.x, mark.localPosition.y, _run.Mark.y); shadow.localPosition = new Vector3(_run.At.x, shadow.localPosition.y, _run.At.z);
        }
        private void Marks(bool on) { if (mark != null) mark.gameObject.SetActive(on); if (shadow != null) shadow.gameObject.SetActive(on); }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Hits), _s.keys);

        private void Finish()
        {
            _voice.At(ball).Bad(_s.fell); MiniGameScores.Keep("aloft", _run.Hits); Toasts.ShowFor(_player, Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Hits, MiniGameScores.Best("aloft")) : string.Format(_s.starHint, _run.Hits, _s.starHits));
            PlayLog.Tell("keep it up: " + _run.Hits + " hits"); Close();
        }
        private void Close() { _run = null; _player = null; _hud.Hide(); Marks(false); if (ball != null) ball.localPosition = _home; }
    }
}
