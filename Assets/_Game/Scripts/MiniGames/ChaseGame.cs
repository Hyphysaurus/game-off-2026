using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Catch the toy rabbit (D-0471), for the toy, on foot: it runs when the toy comes near and gets out of breath now and then.
    /// Nothing is taken over. The rules are <see cref="ChaseRun"/>. Numbers, words, sounds: Resources/ChaseSettings.
    /// Lander: Shift Jam > Mini Games > Land Catch the Rabbit (D-0471).
    /// </summary>
    public sealed class ChaseGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("Where it can run, found by the lander.")] private Vector3[] places = new Vector3[0];
        [SerializeField] private float step = 2f;
        [SerializeField, Tooltip("Its feet are at its pivot, it looks along its +z.")] private Transform rabbit;
        [SerializeField, Tooltip("Over the rabbit, so that it is found.")] private Transform pointer;

        private ChaseSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private ChaseGround _ground;
        private ChaseRun _run;
        private Interactor _asked, _player;
        private Vector3 _home;
        private Quaternion _homeTurn;
        private float _hop, _far;

        private bool Playable => _s.on && places.Length >= 60 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = ChaseSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _home = rabbit.position; _homeTurn = rabbit.rotation; foreach (Vector3 p in places) _far = Mathf.Max(_far, (p - transform.position).magnitude + 25f); pointer.gameObject.SetActive(false); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0)
                {
                    _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); if (_ground == null) _ground = new ChaseGround(places, step);
                    _run = new ChaseRun(_s, _ground, who.transform.position, System.Environment.TickCount); pointer.gameObject.SetActive(true); _voice.Play(_s.start); Words(); Show(true);
                }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy || (_player.transform.position - transform.position).magnitude > _far) { Close(); return; }
            bool caught = _run.Tick(Time.deltaTime, _player.transform.position); _hud.Seconds(Mathf.Max(0, Mathf.CeilToInt(_run.Left)), "{0}");
            if (caught && !_run.Won) { _voice.At(rabbit).Good(_s.caught); Words(); } Show(caught); if (_run.Over) Finish();
        }

        private void Show(bool atOnce)
        {
            float was = _hop; _hop = _run.Runs ? _hop + Time.deltaTime * (_run.Tired ? 2.2f : 4.5f) : 0f; if (_run.Runs && (int)_hop != (int)was) _voice.Play(_s.hop);
            Vector3 at = _run.At; rabbit.position = at + Vector3.up * (Mathf.Abs(Mathf.Sin(_hop * Mathf.PI)) * (_run.Tired ? 0.25f : 0.8f)); pointer.position = at + Vector3.up * (4.4f + Mathf.Sin(Time.time * 4f) * 0.3f);
            Vector3 ahead = _run.Ahead; ahead.y = 0f; if (ahead.sqrMagnitude > 0.01f) rabbit.rotation = atOnce ? Quaternion.LookRotation(ahead) : Quaternion.Slerp(rabbit.rotation, Quaternion.LookRotation(ahead), 1f - Mathf.Exp(-14f * Time.deltaTime));
        }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Caught, _s.catches), _s.keys);

        private void Finish()
        {
            int left = Mathf.Max(0, Mathf.FloorToInt(_run.Left)); bool won = _run.Won; _voice.End(won, _s.win, _s.lose); MiniGameScores.Keep("rabbit", _run.Caught * 1000 + left); if (won) Objectives.AwardStar(_s.star);
            Toasts.ShowFor(_player, won ? string.Format(_s.won, _run.Caught, left) : string.Format(_s.late, _run.Caught, _s.catches)); PlayLog.Tell("catch the rabbit: " + _run.Caught + " of " + _s.catches + ", " + left + " s left"); Close();
        }
        private void Close() { _run = null; _player = null; _hud.Hide(); if (rabbit != null) rabbit.SetPositionAndRotation(_home, _homeTurn); if (pointer != null) pointer.gameObject.SetActive(false); }
    }
}
