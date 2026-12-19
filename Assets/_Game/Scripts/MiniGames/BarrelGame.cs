using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Barrel hill (D-0539), for the toy, on foot: up the road to the flag, over the barrels. The rules are <see cref="BarrelRun"/>.
    /// Numbers, words, sounds: Resources/BarrelSettings. Lander: Shift Jam > Mini Games > Land Barrel Hill (D-0539).
    /// </summary>
    public sealed class BarrelGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The middle of the hill's foot, on the ground.")] private Transform hill;
        [SerializeField, Tooltip("BarrelRun.Most of them; they lie along z.")] private Transform[] barrels = new Transform[0];

        private BarrelSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private BarrelRun _run;
        private Interactor _asked, _player;
        private PlayerMotor _motor;
        private Respawn _respawn;

        private bool Playable => _s.on && barrels.Length == BarrelRun.Most && (!NetSession.InParty || _s.online);

        private void Awake() { _s = BarrelSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); Hide(); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && who.TryGetComponent(out PlayerMotor motor)) { _player = who; _motor = motor; who.TryGetComponent(out _respawn); MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new BarrelRun(_s, System.Environment.TickCount); Back(); _voice.Play(_s.start); Title(); } }
            if (_run == null) return; if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = hill.InverseTransformPoint(_player.transform.position); if (Mathf.Abs(p.x) > 30f || Mathf.Abs(p.z) > 30f || p.y < -12f) { Close(); return; }
            BarrelRun.Event what = _run.Tick(Time.deltaTime, p); Show(_run, barrels); _hud.Seconds(Mathf.CeilToInt(Mathf.Max(0f, _run.Seconds)), "{0}");
            switch (what)
            {
                case BarrelRun.Event.Hit: _voice.Play(_s.hit); Back(); break;
                case BarrelRun.Event.Bend: _voice.Play(_s.bend, 1f, 1f + 0.06f * _run.Bends); Title(); break;
                case BarrelRun.Event.Won: case BarrelRun.Event.Lost: Finish(); break;
            }
        }

        private void Back() { if (_respawn != null) _respawn.SoftLandingOnce(); float way = _run.Bends % 2 == 0 ? 90f : -90f; _motor.Warp(hill.TransformPoint(_run.Back), hill.rotation * Quaternion.Euler(0f, way, 0f)); }
        public static void Show(BarrelRun r, Transform[] barrels)
        {
            for (int i = 0; i < barrels.Length; i++) { bool on = r.At[i] >= 0f; if (barrels[i].gameObject.activeSelf != on) barrels[i].gameObject.SetActive(on); if (!on) continue; Vector3 p = BarrelRun.Point(r.At[i], out Vector3 way); barrels[i].localPosition = p + Vector3.up * BarrelRun.Big; barrels[i].localRotation = Quaternion.LookRotation(Vector3.Cross(way, Vector3.up), Vector3.up) * Quaternion.Euler(0f, 0f, r.At[i] / BarrelRun.Big * Mathf.Rad2Deg); }
        }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Bends, BarrelRun.Lanes), _s.keys);

        private void Finish() { bool won = _run.Won; int left = Mathf.CeilToInt(Mathf.Max(0f, _run.Seconds)); _voice.Play(won ? _s.win : _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("barrels", _run.Bends * 100 + left); Toasts.ShowFor(_player, won ? string.Format(_s.won, left) : string.Format(_s.lost, _run.Bends, BarrelRun.Lanes)); PlayLog.Tell("barrel hill: " + _run.Bends + " bends, " + left + " s left"); Close(); }
        private void Hide() { foreach (Transform b in barrels) if (b != null) b.gameObject.SetActive(false); }
        private void Close() { _run = null; _player = null; _motor = null; _respawn = null; _hud.Hide(); Hide(); }
    }
}
