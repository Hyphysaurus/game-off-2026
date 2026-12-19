using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The butterfly meadow (D-0536), for the toy, on foot: touch them before the time is up. The rules are <see cref="NetRun"/>.
    /// Numbers, words, sounds: Resources/NetSettings. Lander: Shift Jam > Mini Games > Land Butterflies (D-0536).
    /// </summary>
    public sealed class NetGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The meadow's middle, on the ground.")] private Transform middle;
        [SerializeField, Tooltip("NetRun.Count of them, in the order of their kinds; they look along +z.")] private Transform[] flyers = new Transform[0];
        [SerializeField, Tooltip("Left and right wing of each, turning round their own z.")] private Transform[] wings = new Transform[0];

        private NetSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private NetRun _run, _idle;
        private Interactor _asked, _player;
        private PlayerMotor _motor;

        private bool Playable => _s.on && flyers.Length == NetRun.Count && wings.Length == flyers.Length * 2 && _s.worth.Length >= 3 && _s.calm.Length >= 3 && _s.flees.Length >= 3 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = NetSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _idle = new NetRun(_s, 5); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && who.TryGetComponent(out PlayerMotor motor)) { _player = who; _motor = motor; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new NetRun(_s, System.Environment.TickCount); _voice.Play(_s.start); Title(); } }
            if (!Playable) return;
            // nobody plays: they fly about, far from anyone
            if (_run == null) { if (_idle.Seconds < 2f) _idle = new NetRun(_s, 5); _idle.Tick(Time.deltaTime, Vector3.down * 200f, 0f); Show(_idle); return; }
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = middle.InverseTransformPoint(_player.transform.position); if (new Vector2(p.x, p.z).magnitude > NetRun.Round + 14f || Mathf.Abs(p.y) > 15f) { Close(); return; }
            NetRun.Event what = _run.Tick(Time.deltaTime, p, _motor.PlanarVelocity.magnitude); Show(_run); _hud.Seconds(Mathf.CeilToInt(Mathf.Max(0f, _run.Seconds)), "{0}");
            if (what == NetRun.Event.Caught) { _voice.At(flyers[_run.Last]).Good(_s.caught, 1f, 1f + 0.12f * NetRun.Kind(_run.Last)); Title(); } else if (what != NetRun.Event.None) Finish();
        }

        private void Show(NetRun r)
        {
            for (int i = 0; i < flyers.Length; i++)
            {
                bool on = r.There(i); if (flyers[i].gameObject.activeSelf != on) flyers[i].gameObject.SetActive(on); if (!on) continue; flyers[i].localPosition = r.At[i]; Vector2 v = r.Pace[i]; if (v.sqrMagnitude > 0.2f) flyers[i].localRotation = Quaternion.Slerp(flyers[i].localRotation, Quaternion.LookRotation(new Vector3(v.x, 0f, v.y)), 1f - Mathf.Exp(-8f * Time.deltaTime));
                float flap = 35f + Mathf.Sin(Time.time * (14f + v.magnitude * 1.6f) + i) * 42f; wings[i * 2].localRotation = Quaternion.Euler(0f, 0f, -flap); wings[i * 2 + 1].localRotation = Quaternion.Euler(0f, 0f, flap);
            }
        }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Points, _s.points), _s.keys);

        private void Finish() { bool won = _run.Won; int left = Mathf.CeilToInt(Mathf.Max(0f, _run.Seconds)); _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("butterflies", _run.Points * 100 + left); Toasts.ShowFor(_player, won ? string.Format(_s.won, _run.Points, left) : string.Format(_s.lost, _run.Points, _s.points)); PlayLog.Tell("butterflies: " + _run.Points + " points, " + left + " s left"); Close(); }
        private void Close() { _run = null; _player = null; _motor = null; _hud.Hide(); }
    }
}
