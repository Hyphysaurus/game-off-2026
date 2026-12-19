using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Shut the box (D-0497), at either size. The rules are <see cref="ShutRun"/>. Numbers, words, sounds: Resources/ShutSettings.
    /// Lander: Shift Jam > Mini Games > Land Shut The Box (D-0497).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class ShutGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("One to nine, each turning about its foot.")] private Transform[] numbers = new Transform[0];
        [SerializeField, Tooltip("Their faces look as PigGame.Faces says.")] private Transform[] dice = new Transform[0];
        [SerializeField, Tooltip("Over the number that is chosen.")] private Transform pointer;

        private ShutSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private ShutRun _run;
        private Interactor _asked;
        private Vector3[] _rest;
        private Quaternion[] _from, _to;
        private float _roll = 1f;
        private int _at;
        private bool _told;

        private bool Playable => _s.on && numbers.Length == ShutRun.Numbers && dice.Length == 2 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = ShutSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _rest = new[] { dice[0].localPosition, dice[1].localPosition }; _from = new[] { dice[0].localRotation, dice[1].localRotation }; _to = new[] { _from[0], _from[1] }; pointer.gameObject.SetActive(false); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) Begin(); }
            if (_run == null) return; Show(); if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; }
            if (_roll < 1f) { _roll = Mathf.Min(1f, _roll + Time.deltaTime / _s.rollSeconds); if (_roll < 1f) return; if (_run.Over) Finish(); else { if (_run.Down[_at]) Go(1); Title(); } return; }
            if (_told) { if (k.Confirm) Begin(); return; }
            if (_run.Rolls) { if (k.Confirm) Roll(); return; }
            if (k.Step.x != 0) Go(k.Step.x); if (!k.Confirm) return;
            if (!_run.Pick(_at)) { _voice.Play(_s.no); return; } _voice.At(pointer).Play(_s.flip); if (_run.Over) Finish(); else Title();
        }

        private void Begin() { _run = new ShutRun(System.Environment.TickCount); _told = false; _roll = 1f; _at = 0; Title(); }
        /// <summary>To the next number that is not down for good.</summary>
        private void Go(int way) { for (int n = 0; n < numbers.Length; n++) { _at = (_at + way + numbers.Length) % numbers.Length; if (!_run.Down[_at]) return; } }
        private void Roll()
        {
            _run.Roll(); for (int i = 0; i < 2; i++) { int face = i == 0 ? _run.First : _run.Second; bool here = face > 0; if (dice[i].gameObject.activeSelf != here) dice[i].gameObject.SetActive(here); if (!here) continue; _from[i] = dice[i].localRotation; _to[i] = Quaternion.AngleAxis(Random.Range(-35f, 35f), Vector3.up) * Quaternion.FromToRotation(PigGame.Faces[face - 1], Vector3.up); }
            _roll = 0f; _voice.Play(_s.dice);
        }
        private void Title() => _hud.Show(_run.Rolls ? string.Format(_s.roll, _run.Left) : string.Format(_s.pick, _run.Rolled, _run.ToGo), _run.Rolls ? _s.rollKeys : _s.pickKeys);

        private void Show()
        {
            float go = 1f - Mathf.Exp(-12f * Time.deltaTime); for (int i = 0; i < numbers.Length; i++) numbers[i].localRotation = Quaternion.Slerp(numbers[i].localRotation, Quaternion.Euler(_run.Down[i] ? 86f : _run.Picked[i] ? 48f : 0f, 0f, 0f), go);
            if (_roll < 1f) for (int i = 0; i < 2; i++) { float left = 1f - _roll; dice[i].localPosition = _rest[i] + Vector3.up * (Mathf.Abs(Mathf.Sin(_roll * Mathf.PI * 2f + i * 0.5f)) * 2.2f * left); dice[i].localRotation = Quaternion.AngleAxis(left * left * (900f + i * 200f), new Vector3(1f, 0.4f, 0.7f - i).normalized) * Quaternion.Slerp(_from[i], _to[i], _roll); }
            else for (int i = 0; i < 2; i++) { dice[i].localPosition = _rest[i]; dice[i].localRotation = _to[i]; }
            bool points = session.Active && !_told && !_run.Rolls && _roll >= 1f; if (pointer.gameObject.activeSelf != points) pointer.gameObject.SetActive(points); if (points) { Vector3 p = pointer.localPosition; p.x = numbers[_at].localPosition.x; pointer.localPosition = p; }
        }

        private void Finish()
        {
            _told = true; int left = _run.Left; bool good = left <= _s.starLeft; _voice.End(good, _s.win, _s.lose); if (good) Objectives.AwardStar(_s.star); MiniGameScores.Keep("shut", 45 - left);
            _hud.Show(left == 0 ? _s.shut : string.Format(_s.over, _run.Rolled, left), string.Format(_s.againKeys, _s.starLeft)); PlayLog.Tell("shut the box: " + left + " left");
        }
        private void Stop() { _hud.Hide(); _told = false; _run = null; _roll = 1f; if (pointer != null) pointer.gameObject.SetActive(false); foreach (Transform n in numbers) if (n != null) n.localRotation = Quaternion.identity; if (_rest != null) for (int i = 0; i < 2; i++) if (dice[i] != null) { dice[i].gameObject.SetActive(true); dice[i].localPosition = _rest[i]; dice[i].localRotation = _to[i]; } }
    }
}
