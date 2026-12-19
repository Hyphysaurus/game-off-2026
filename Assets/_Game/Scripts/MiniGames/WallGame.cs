using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Sliding walls (D-0518), for the toy, on foot: be where the gap is when a wall comes past, or jump it. The rules are
    /// <see cref="WallRun"/>. Numbers, words, sounds: Resources/WallSettings. Lander: Shift Jam > Mini Games > Land Sliding Walls
    /// (D-0518).
    /// </summary>
    public sealed class WallGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The middle of the floor, on it; the walls come from its z.")] private Transform middle;
        [SerializeField, Tooltip("Each with four bars of size one as children: left, right, below and above the gap.")] private Transform[] walls = new Transform[0];
        [SerializeField] private float thick = 0.5f;

        private WallSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private WallRun _run;
        private Interactor _asked, _player;
        private PlayerMotor _motor;

        private bool Playable => _s.on && _s.walls > 0 && walls.Length > 0 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = WallSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); foreach (Transform w in walls) w.gameObject.SetActive(false); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && who.TryGetComponent(out PlayerMotor motor)) { _player = who; _motor = motor; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); motor.Warp(middle.TransformPoint(new Vector3(0f, 0.1f, -2f)), middle.rotation); _run = new WallRun(_s, System.Environment.TickCount); _voice.Play(_s.start); Title(); } }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = middle.InverseTransformPoint(_player.transform.position); if (Mathf.Abs(p.x) > 20f || Mathf.Abs(p.z) > 32f || Mathf.Abs(p.y) > 15f) { Close(); return; }
            WallRun.Event what = _run.Tick(Time.deltaTime, p); Show();
            switch (what)
            {
                case WallRun.Event.Through: _voice.Play(_s.through); Title(); break;
                case WallRun.Event.Hit: _voice.Play(_s.hit); _motor.Knock(-middle.forward * _s.shove + Vector3.up * 5f); Title(); break;
                case WallRun.Event.Won: case WallRun.Event.Lost: Finish(); break;
            }
        }

        private void Show() { for (int i = 0; i < walls.Length; i++) { bool on = i < _run.Walls.Count; if (walls[i].gameObject.activeSelf != on) walls[i].gameObject.SetActive(on); if (on) Pose(walls[i], _run.Walls[i], thick); } }
        /// <summary>The bars round the gap. A wall that has struck lies down.</summary>
        public static void Pose(Transform wall, WallRun.Wall w, float thick)
        {
            wall.localPosition = new Vector3(0f, 0f, w.Z); wall.localRotation = Quaternion.RotateTowards(wall.localRotation, Quaternion.Euler(w.Struck ? 80f : 0f, 0f, 0f), w.Struck ? 400f * Time.deltaTime : 360f); const float X = WallRun.HalfX, H = WallRun.High;
            Bar(wall.GetChild(0), -X, w.Left, 0f, H, thick); Bar(wall.GetChild(1), w.Right, X, 0f, H, thick); Bar(wall.GetChild(2), w.Left, w.Right, 0f, w.Low, thick); Bar(wall.GetChild(3), w.Left, w.Right, w.Top, H, thick);
        }
        private static void Bar(Transform b, float left, float right, float low, float top, float thick) { bool on = right - left > 0.01f && top - low > 0.01f; if (b.gameObject.activeSelf != on) b.gameObject.SetActive(on); if (!on) return; b.localPosition = new Vector3((left + right) * 0.5f, (low + top) * 0.5f, 0f); b.localScale = new Vector3(right - left, top - low, thick); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Met, _s.walls, _run.Lives), _s.keys);

        private void Finish()
        {
            bool won = _run.Won; _voice.Play(won ? _s.win : _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("walls", _run.Clean); Toasts.ShowFor(_player, string.Format(won ? _s.won : _s.lost, won ? _s.walls : _run.Met, _s.walls)); PlayLog.Tell("sliding walls: " + _run.Clean + " clean of " + _run.Met); Close();
        }
        private void Close() { _run = null; _player = null; _motor = null; _hud.Hide(); foreach (Transform w in walls) if (w != null) w.gameObject.SetActive(false); }
    }
}
