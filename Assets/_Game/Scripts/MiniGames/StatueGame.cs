using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Statues (D-0452), for the toy: E on the line starts it; creep up on the big bear while he looks away, stand still when he
    /// looks. Nothing is taken over, the toy walks by itself. The rules are <see cref="StatueRun"/>. Numbers, words, sounds:
    /// Resources/StatueSettings. Lander: Shift Jam > Mini Games > Land Statues (D-0452).
    /// </summary>
    public sealed class StatueGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("He faces the line along his +z.")] private Transform bear;
        [SerializeField, Tooltip("Lit while he looks away.")] private GameObject green;
        [SerializeField, Tooltip("Lit while he turns and looks.")] private GameObject red;

        private StatueSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private Interactor _asked, _player;
        private StatueRun _run;
        private StatueRun.Phase _was;
        private Quaternion _front;
        private int _wins;
        private float _facing, _tick;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake() { _s = StatueSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _front = bear.rotation; Lamp(false); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new StatueRun(_s, _wins, System.Environment.TickCount); _was = StatueRun.Phase.Away; _tick = 0f; Lamp(false); Words(); }
            }
            float to = _run != null ? _run.Facing : 1f; _facing = _run != null ? to : Mathf.MoveTowards(_facing, to, Time.deltaTime * 2f);
            bear.rotation = _front * Quaternion.Euler(0f, 180f * (1f - Mathf.SmoothStep(0f, 1f, _facing)), 0f);
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 at = _player.transform.position - bear.position;
            if (at.magnitude > (transform.position - bear.position).magnitude + 30f) { Close(); return; }
            _run.Tick(Time.deltaTime, at); _hud.Seconds(Mathf.Max(0, Mathf.CeilToInt(_run.Left)), "{0}");
            if (_run.Now == StatueRun.Phase.Away && (_tick -= Time.deltaTime) <= 0f) { _tick = 0.4f; _voice.Play(_s.tick); }
            if (_run.Now == _was) return;
            _was = _run.Now; if (_run.Over) { Finish(); return; }
            Lamp(_was != StatueRun.Phase.Away); if (_was == StatueRun.Phase.Turning) _voice.Play(_s.turnSound); Words();
        }

        private void Lamp(bool stop) { green.SetActive(!stop); red.SetActive(stop); }
        private void Words() => _hud.Show(string.Format(_s.title, _wins), _run.Now == StatueRun.Phase.Away ? _s.go : _s.freeze);

        private void Finish()
        {
            bool won = _run.Now == StatueRun.Phase.Won; string words = won ? _s.won : _run.Now == StatueRun.Phase.Seen ? _s.seen : _s.late; _voice.Play(won ? _s.win : _s.caught);
            if (won) { _wins++; MiniGameScores.Keep("statues", _wins); if (_wins >= _s.starWins) Objectives.AwardStar(_s.star); }
            if (!Objectives.HasStar(_s.star)) words += "\n" + string.Format(_s.starHint, _s.starWins);
            Toasts.ShowFor(_player, words); PlayLog.Tell("statues: " + _run.Now + ", reached " + _wins); Close();
        }

        private void Close() { _run = null; _player = null; _hud.Hide(); if (green != null && red != null) Lamp(false); }
    }
}
