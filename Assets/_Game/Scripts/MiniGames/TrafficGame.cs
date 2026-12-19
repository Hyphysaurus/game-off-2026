using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Cross the road (D-0500), for the toy, on foot: over the lanes and back, the toy cars never stop. A bumped toy is put back on the
    /// last safe strip. The rules are <see cref="TrafficRun"/>. Numbers, words, sounds: Resources/TrafficSettings. Lander: Shift Jam > Mini
    /// Games > Land Cross The Traffic (D-0500).
    /// </summary>
    public sealed class TrafficGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The middle of the near kerb's outer edge; z runs across the road.")] private Transform near;
        [SerializeField, Tooltip("Lane by lane, as many as the settings say; they face along their +z.")] private Transform[] cars = new Transform[0];

        private TrafficSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private TrafficRun _run;
        private Interactor _asked, _player;

        private bool Playable { get { if (!_s.on || _s.lanes.Length != TrafficRun.Lanes || _s.cars.Length != TrafficRun.Lanes || (NetSession.InParty && !_s.online)) return false; int n = 0; foreach (int c in _s.cars) n += c; return n == cars.Length; } }

        private void Awake() { _s = TrafficSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new TrafficRun(_s); Put(); _voice.Play(_s.start); Words(); }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = near.InverseTransformPoint(_player.transform.position); if (Mathf.Abs(p.x) > 24f || p.z < -14f || p.z > TrafficRun.Deep + 14f || Mathf.Abs(p.y) > 20f) { Close(); return; }
            TrafficRun.Event what = _run.Tick(Time.deltaTime, p); for (int lane = 0, n = 0; lane < TrafficRun.Lanes; lane++) for (int c = 0; c < _s.cars[lane]; c++, n++) Pose(cars[n], _s, lane, _run.Car(lane, c));
            switch (what)
            {
                case TrafficRun.Event.Over: _voice.Play(_s.over); Words(); break;
                case TrafficRun.Event.Bump: _voice.Play(_s.bump); Toasts.ShowFor(_player, _s.hit); Put(); Words(); break;
                case TrafficRun.Event.Won: case TrafficRun.Event.Lost: Finish(); break;
            }
        }

        public static void Pose(Transform car, TrafficSettings s, int lane, float x) { car.localPosition = new Vector3(x, 0.05f, TrafficRun.LaneAt(lane)); car.localRotation = Quaternion.Euler(0f, s.lanes[lane] >= 0f ? 90f : -90f, 0f); }
        private void Put() { if (!_player.TryGetComponent(out PlayerMotor motor)) return; motor.Warp(near.TransformPoint(new Vector3(0f, 0.2f, TrafficRun.StripAt(_run.Strip))), _run.Crossed % 2 == 0 ? near.rotation : near.rotation * Quaternion.Euler(0f, 180f, 0f)); }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Crossed, _s.crossings, _run.Lives), _s.keys);

        private void Finish()
        {
            bool won = _run.Won; _voice.Play(won ? _s.win : _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("traffic", _run.Crossed * 10 + _run.Lives);
            Toasts.ShowFor(_player, won ? string.Format(_s.won, _run.Crossed, _run.Lives) : string.Format(_s.lost, _run.Crossed, _s.crossings)); PlayLog.Tell("cross the road: " + _run.Crossed + " crossings, " + _run.Lives + " lives left"); Close();
        }
        private void Close() { _run = null; _player = null; _hud.Hide(); }
    }
}
