using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The tumble course (D-0488), for the toy, on foot: past swinging hammers and turning bars to the far end. A knock puts the toy
    /// back on the last safe spot. The pieces move only during a run. The rules are <see cref="TumbleRun"/>. Numbers, words, sounds:
    /// Resources/TumbleSettings. Lander: Shift Jam > Mini Games > Land Tumble Course (D-0488).
    /// </summary>
    public sealed class TumbleGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The near end's middle, on top of the mats; z along the course.")] private Transform near;
        [SerializeField] private TumblePiece[] pieces = new TumblePiece[0];
        [SerializeField, Tooltip("What moves, in the pieces' order; their pivots are where they hang or turn.")] private Transform[] moving = new Transform[0];
        [SerializeField, Tooltip("How far along each safe spot lies, the start first.")] private float[] safe = new float[0];
        [SerializeField] private float half = 3.3f, end = 46f;

        private TumbleSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private TumbleRun _run;
        private Interactor _asked, _player;

        private bool Playable => _s.on && moving.Length == pieces.Length && safe.Length > 0 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = TumbleSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new TumbleRun(_s, pieces, safe, half, end); _voice.Play(_s.start); Words(); }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = near.InverseTransformPoint(_player.transform.position); if (Mathf.Abs(p.x) > 25f || p.z < -20f || p.z > end + 20f || Mathf.Abs(p.y) > 25f) { Close(); return; }
            TumbleRun.Event what = _run.Tick(Time.deltaTime, p); _hud.Seconds(Mathf.FloorToInt(_run.Time), "{0}"); for (int i = 0; i < moving.Length; i++) Pose(moving[i], pieces[i], TumbleRun.Angle(_s, pieces[i], _run.Time));
            switch (what)
            {
                case TumbleRun.Event.Safe: _voice.Play(_s.safe); break;
                case TumbleRun.Event.Knocked: _voice.Play(_s.knock); Toasts.ShowFor(_player, _s.knocked); Back(); Words(); break;
                case TumbleRun.Event.Off: Toasts.ShowFor(_player, _s.off); Back(); break;
                case TumbleRun.Event.Done: Finish(); break;
            }
        }

        public static void Pose(Transform t, TumblePiece p, float angle) => t.localRotation = p.spins ? Quaternion.Euler(0f, angle, 0f) : Quaternion.Euler(0f, 0f, angle);
        private void Back() { if (_player.TryGetComponent(out PlayerMotor motor)) motor.Warp(near.TransformPoint(new Vector3(0f, 0.15f, safe[_run.Spot])), near.rotation); }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Knocks), string.Format(_s.keys, Mathf.RoundToInt(_s.starSeconds)));

        private void Finish()
        {
            int time = Mathf.CeilToInt(_run.Time); bool good = _run.Time <= _s.starSeconds; _voice.Play(good ? _s.win : _s.lose); if (good) Objectives.AwardStar(_s.star); MiniGameScores.Keep("tumble", 999 - time);   // the board keeps the highest
            Toasts.ShowFor(_player, Objectives.HasStar(_s.star) ? string.Format(_s.done, time, 999 - MiniGameScores.Best("tumble")) : string.Format(_s.starHint, time, Mathf.RoundToInt(_s.starSeconds))); PlayLog.Tell("tumble course: " + time + " s, " + _run.Knocks + " knocks"); Close();
        }
        private void Close() { _run = null; _player = null; _hud.Hide(); }
    }
}
