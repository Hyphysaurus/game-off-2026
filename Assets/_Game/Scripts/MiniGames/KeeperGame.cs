using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The goalkeeper (D-0498), for the toy, on foot: get in the way of ten shots. Nothing is taken over. The rules are
    /// <see cref="KeeperRun"/>. Numbers, words, sounds: Resources/KeeperSettings. Lander: Shift Jam > Mini Games > Land Goalkeeper
    /// (D-0498).
    /// </summary>
    public sealed class KeeperGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The middle of the goal line, on the ground; its +z looks out to the spot.")] private Transform line;
        [SerializeField] private Transform ball, kicker;

        private KeeperSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private KeeperRun _run;
        private Interactor _asked, _player;
        private Vector3 _ballHome, _kickerHome, _off;
        private float _bounce;
        private bool _waited;

        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake() { _s = KeeperSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _ballHome = ball.localPosition; _kickerHome = kicker.localPosition; }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0 && who.TryGetComponent(out PlayerMotor motor)) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new KeeperRun(_s, System.Environment.TickCount); _bounce = 0f; _waited = false; motor.Warp(line.TransformPoint(new Vector3(0f, 0.15f, 0.8f)), line.rotation); _voice.Play(_s.start); Words(); }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = line.InverseTransformPoint(_player.transform.position); if (p.magnitude > 32f) { Close(); return; }
            KeeperRun.Event what = _run.Tick(Time.deltaTime, p); bool saved = what == KeeperRun.Event.Save || (what == KeeperRun.Event.Done && !_run.WentIn);
            if (what == KeeperRun.Event.Kick) _voice.At(ball).Play(_s.kick);
            else if (what != KeeperRun.Event.None) { _voice.At(ball).Judge(saved, _s.save, _s.goal); _bounce = 0.7f; Vector3 w = _run.Way; _off = saved ? new Vector3(Mathf.Sign(_run.At.x - p.x) * 5f, 3f, Mathf.Abs(w.z) * 0.5f) : new Vector3(w.x, 0f, w.z) * 0.12f; Words(); }
            Show(); if (what == KeeperRun.Event.Done) { Finish(); return; } if (_run.Waits != _waited) { _waited = _run.Waits; Words(); }
        }

        /// <summary>The ball in flight; after a save or a goal a moment on its way out, then back on its spot.</summary>
        private void Show()
        {
            float dt = Time.deltaTime; if (_run.Flies) { ball.localPosition = _run.At; ball.Rotate(line.right, -540f * dt, Space.World); }
            else if (_bounce > 0f) { _bounce -= dt; _off.y -= 14f * dt; Vector3 p = ball.localPosition + _off * dt; p.y = Mathf.Max(KeeperRun.Ball, p.y); ball.localPosition = p; }
            else { _run.PutBack(); ball.localPosition = _run.At; }
            float r = _run.Ready; Vector3 k = _kickerHome; k.z -= Mathf.SmoothStep(0f, 1f, (r - 0.55f) / 0.45f) * 1.6f; k.y += r > 0.55f ? Mathf.Abs(Mathf.Sin(r * 26f)) * 0.25f : 0f; kicker.localPosition = Vector3.Lerp(kicker.localPosition, _run.Flies ? _kickerHome + Vector3.back * 1.6f : k, 1f - Mathf.Exp(-18f * dt));
        }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Saved, _run.LetIn), _run.Waits ? _s.back : string.Format(_s.keys, Mathf.Min(_run.Shot + 1, _s.shots), _s.shots));

        private void Finish()
        {
            bool won = _run.Saved >= _s.starSaves; _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("keeper", _run.Saved);
            Toasts.ShowFor(_player, string.Format(won ? _s.won : _s.lost, _run.Saved, _s.shots, _s.starSaves)); PlayLog.Tell("goalkeeper: " + _run.Saved + " saved"); Close();
        }
        private void Close() { bool was = _run != null; _run = null; _player = null; _hud.Hide(); if (!was) return; if (ball != null) ball.localPosition = _ballHome; if (kicker != null) kicker.localPosition = _kickerHome; }
    }
}
