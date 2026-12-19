using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The bull ring (D-0490), for the toy, on foot: let the bull run past. Nothing is taken over; a caught toy is put across the ring.
    /// The rules are <see cref="BullRun"/>. Numbers, words, sounds: Resources/BullSettings. Lander: Shift Jam > Mini Games > Land Bull
    /// Ring (D-0490).
    /// </summary>
    public sealed class BullGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The ring's middle on the ground.")] private Transform middle;
        [SerializeField, Tooltip("Its pivot under its feet; it looks along +z.")] private Transform bull;
        [SerializeField, Tooltip("On the floor before it while it takes aim: where it will run.")] private Transform aim;

        private BullSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private BullRun _run;
        private Interactor _asked, _player;
        private Vector3 _home;
        private Quaternion _homeTurn;
        private float _step;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake() { _s = BullSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _home = bull.localPosition; _homeTurn = bull.localRotation; aim.gameObject.SetActive(false); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new BullRun(_s); Put(new Vector2(0f, -BullRun.Ring * 0.5f)); _voice.Play(_s.start); Words(); }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = middle.InverseTransformPoint(_player.transform.position); if (new Vector2(p.x, p.z).magnitude > BullRun.Ring + 12f || Mathf.Abs(p.y) > 20f) { Close(); return; }
            BullRun.Event what = _run.Tick(Time.deltaTime, new Vector2(p.x, p.z)); Show();
            switch (what)
            {
                case BullRun.Event.Charge: _voice.At(bull).Play(_s.charge); break;
                case BullRun.Event.Crash: _voice.At(bull).Bad(_s.crash); Words(); break;
                case BullRun.Event.Hit: case BullRun.Event.Off: _voice.At(bull).Bad(_s.caught); Toasts.ShowFor(_player, what == BullRun.Event.Hit ? _s.hit : _s.off); Put(_run.Again); Words(); break;
                case BullRun.Event.Won: case BullRun.Event.Lost: Finish(); break;
            }
        }

        private void Put(Vector2 at) { if (!_player.TryGetComponent(out PlayerMotor motor)) return; Vector3 to = middle.TransformPoint(new Vector3(at.x, 0.2f, at.y)), look = bull.position - to; look.y = 0f; motor.Warp(to, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : middle.rotation); }
        private void Show()
        {
            bool charges = _run.Now == BullRun.Phase.Charge, dizzy = _run.Now == BullRun.Phase.Dizzy; _step += Time.deltaTime * (charges ? 16f : _run.Now == BullRun.Phase.Aim ? 9f : 0f);
            bull.localPosition = new Vector3(_run.At.x, Mathf.Abs(Mathf.Sin(_step)) * (charges ? 0.35f : 0.12f), _run.At.y); Quaternion to = Quaternion.LookRotation(new Vector3(_run.Way.x, 0f, _run.Way.y)) * Quaternion.Euler(charges ? 24f : dizzy ? -14f : 6f, 0f, dizzy ? Mathf.Sin(Time.time * 9f) * 12f : 0f); bull.localRotation = Quaternion.Slerp(bull.localRotation, to, 1f - Mathf.Exp(-14f * Time.deltaTime));
            bool aims = _run.Now == BullRun.Phase.Aim; if (aim.gameObject.activeSelf != aims) aim.gameObject.SetActive(aims); if (aims) { aim.localPosition = new Vector3(_run.At.x, 0.07f, _run.At.y); aim.localRotation = Quaternion.LookRotation(new Vector3(_run.Way.x, 0f, _run.Way.y)); }
        }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Dodged, _s.charges, _run.Lives), _s.keys);

        private void Finish()
        {
            bool won = _run.Won; _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("bull", _run.Dodged * 10 + _run.Lives);
            Toasts.ShowFor(_player, won ? string.Format(_s.won, _run.Dodged, _run.Lives) : string.Format(_s.lost, _run.Dodged, _s.charges)); PlayLog.Tell("bull ring: " + _run.Dodged + " dodged, " + _run.Lives + " lives left"); Close();
        }
        private void Close() { _run = null; _player = null; _hud.Hide(); if (aim != null) aim.gameObject.SetActive(false); if (bull != null) { bull.localPosition = _home; bull.localRotation = _homeTurn; } }
    }
}
