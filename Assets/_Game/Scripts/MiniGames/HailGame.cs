using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The block shower (D-0503), for the toy, on foot: toy blocks fall on the mat where their shadows are. Nothing is taken over. The
    /// rules are <see cref="HailRun"/>. Numbers, words, sounds: Resources/HailSettings. Lander: Shift Jam > Mini Games > Land Block
    /// Shower (D-0503).
    /// </summary>
    public sealed class HailGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The mat's middle on the ground.")] private Transform middle;
        [SerializeField] private Transform[] blocks = new Transform[0], shadows = new Transform[0];
        [SerializeField] private float from = 16f, blockHalf = 0.9f, shadowWide = 2.3f;

        private HailSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private HailRun _run;
        private Interactor _asked, _player;

        private bool Playable => _s.on && blocks.Length == HailRun.Most && shadows.Length == HailRun.Most && (!NetSession.InParty || _s.online);

        private void Awake() { _s = HailSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); Clear(); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new HailRun(_s, System.Environment.TickCount); Put(); _voice.Play(_s.start); Words(); }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = middle.InverseTransformPoint(_player.transform.position); if (new Vector2(p.x, p.z).magnitude > 24f || Mathf.Abs(p.y) > 20f) { Close(); return; }
            HailRun.Event what = _run.Tick(Time.deltaTime, new Vector2(p.x, p.z)); Show(); _hud.Seconds(Mathf.FloorToInt(_run.Time), "{0}");
            switch (what)
            {
                case HailRun.Event.Landed: _voice.Play(_s.land); break;
                case HailRun.Event.Hit: _voice.Play(_s.bump); Toasts.ShowFor(_player, _s.hit); Words(); break;
                case HailRun.Event.Off: _voice.Play(_s.bump); Toasts.ShowFor(_player, _s.off); Put(); Words(); break;
                case HailRun.Event.Won: case HailRun.Event.Lost: Finish(); break;
            }
        }

        private void Put() { if (_player.TryGetComponent(out PlayerMotor motor)) motor.Warp(middle.TransformPoint(Vector3.up * 0.15f), middle.rotation); }

        /// <summary>The shadow grows as its block comes down; the block lies a moment and is gone.</summary>
        private void Show()
        {
            for (int i = 0; i < HailRun.Most; i++)
            {
                HailRun.Block b = _run.Blocks[i]; if (blocks[i].gameObject.activeSelf != b.Falls) blocks[i].gameObject.SetActive(b.Falls); if (shadows[i].gameObject.activeSelf != b.Falls) shadows[i].gameObject.SetActive(b.Falls); if (!b.Falls) continue;
                float left = Mathf.Max(0f, b.Left), p = 1f - left / b.Warns, high = from * (1f - p * p); blocks[i].localPosition = new Vector3(b.At.x, blockHalf + high, b.At.y); blocks[i].localRotation = Quaternion.Euler(left * 140f, i * 40f + left * 200f, 0f);
                shadows[i].localPosition = new Vector3(b.At.x, 0.07f, b.At.y); float wide = shadowWide * Mathf.Lerp(0.45f, 1f, p); shadows[i].localScale = new Vector3(wide, shadows[i].localScale.y, wide);
            }
        }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Lives), string.Format(_s.keys, Mathf.RoundToInt(_s.starSeconds)));

        private void Finish()
        {
            bool won = _run.Won; int time = Mathf.FloorToInt(_run.Time); _voice.Play(won ? _s.win : _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("shower", time * 10 + _run.Lives);
            Toasts.ShowFor(_player, won ? string.Format(_s.won, time, _run.Lives) : string.Format(_s.lost, time, Mathf.RoundToInt(_s.starSeconds))); PlayLog.Tell("block shower: " + time + " s, " + _run.Lives + " lives left"); Close();
        }
        private void Clear() { foreach (Transform t in blocks) if (t != null) t.gameObject.SetActive(false); foreach (Transform t in shadows) if (t != null) t.gameObject.SetActive(false); }
        private void Close() { bool was = _run != null; _run = null; _player = null; _hud.Hide(); if (was) Clear(); }
    }
}
