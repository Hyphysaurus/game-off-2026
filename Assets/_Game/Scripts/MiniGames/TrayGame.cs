using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The waiter (D-0517), for the toy, on foot: carry stacks of cups from table to table; they sway with every change of speed. The
    /// rules are <see cref="TrayRun"/>. Numbers, words, sounds: Resources/TraySettings. Lander: Shift Jam > Mini Games > Land Waiter
    /// (D-0517).
    /// </summary>
    public sealed class TrayGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("The yard's middle on the ground, z from the first table to the second.")] private Transform middle;
        [SerializeField, Tooltip("Carried over the toy's head.")] private Transform tray;
        [SerializeField, Tooltip("On the tray, from the bottom up; each load has one more.")] private Transform[] cups = new Transform[0];
        [SerializeField, Tooltip("Lit while it is the next one.")] private GameObject[] gateLights = new GameObject[0];
        [SerializeField, Tooltip("Lies where the toy has to go when it is a table: the near one, the far one.")] private GameObject[] tableLights = new GameObject[0];
        [SerializeField] private float over = 2.05f, cupHigh = 0.42f;
        [SerializeField] private int firstCups = 3;

        private TraySettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private TrayRun _run;
        private Interactor _asked, _player;
        private Vector3[] _fly;
        private float _falling;

        private bool Playable => _s.on && _s.sway.Length > 0 && cups.Length >= firstCups + _s.sway.Length - 1 && gateLights.Length == TrayRun.Gates.Length && tableLights.Length == 2 && (!NetSession.InParty || _s.online);

        private void Awake() { _s = TraySettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _fly = new Vector3[cups.Length]; Hide(); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); if (who.TryGetComponent(out PlayerMotor motor)) motor.Warp(middle.TransformPoint(new Vector3(0f, 0.15f, -TrayRun.Table - 0.3f + TrayRun.Reach)), middle.rotation); _run = new TrayRun(_s); _falling = 0f; Lights(); Title(); } }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 p = middle.InverseTransformPoint(_player.transform.position); if (Mathf.Abs(p.x) > 22f || Mathf.Abs(p.z) > 32f || Mathf.Abs(p.y) > 15f) { Close(); return; }
            TrayRun.Event what = _run.Tick(Time.deltaTime, new Vector2(p.x, p.z)); _hud.Seconds(Mathf.CeilToInt(Mathf.Max(0f, _run.Left)), "{0}"); if (what == TrayRun.Event.Drop) Scatter(); Show(p);
            switch (what)
            {
                case TrayRun.Event.Take: _voice.Play(_s.take); Lights(); break;
                case TrayRun.Event.Gate: _voice.Play(_s.gate); Lights(); break;
                case TrayRun.Event.Drop: _voice.Play(_s.drop); Toasts.ShowFor(_player, _s.fell); Lights(); break;
                case TrayRun.Event.Load: _voice.Play(_s.load); Lights(); Title(); break;
                case TrayRun.Event.Won: case TrayRun.Event.Lost: Finish(); break;
            }
        }

        private int Cups => Mathf.Min(cups.Length, firstCups + Mathf.Min(_run.Load, _s.sway.Length - 1));
        private void Show(Vector3 toy)
        {
            if (_falling > 0f) { _falling -= Time.deltaTime; for (int i = 0; i < cups.Length; i++) { _fly[i] += Vector3.down * (22f * Time.deltaTime); cups[i].localPosition += _fly[i] * Time.deltaTime; cups[i].Rotate(300f * Time.deltaTime, 0f, 190f * Time.deltaTime, Space.Self); } if (_falling > 0f) return; }
            bool on = _run.Carries; if (tray.gameObject.activeSelf != on) tray.gameObject.SetActive(on); if (!on) return; Pose(tray, cups, Cups, _run.Lean, toy + Vector3.up * over, cupHigh);
        }
        /// <summary>The tray tilts a little, every cup up the stack a bit further out.</summary>
        public static void Pose(Transform tray, Transform[] cups, int n, Vector2 lean, Vector3 at, float high)
        {
            var out3 = new Vector3(lean.x, 0f, lean.y); tray.localPosition = at; tray.localRotation = Quaternion.AngleAxis(lean.magnitude * 12f, Vector3.Cross(Vector3.up, out3)); for (int i = 0; i < cups.Length; i++) { bool on = i < n; if (cups[i].gameObject.activeSelf != on) cups[i].gameObject.SetActive(on); float up = (i + 1f) / n; cups[i].localPosition = Vector3.up * (0.08f + i * high) + out3 * (up * up * 0.75f); cups[i].localRotation = Quaternion.AngleAxis(lean.magnitude * 22f * up, Vector3.Cross(Vector3.up, out3)); }
        }
        private void Scatter() { _falling = 0.6f; var out3 = new Vector3(_run.Lean.x, 0f, _run.Lean.y); for (int i = 0; i < cups.Length; i++) _fly[i] = out3 * (2f + i * 0.8f) + Vector3.up * (1.5f + i * 0.4f); }
        private void Lights() { Vector2 to = _run.Goal; for (int i = 0; i < gateLights.Length; i++) gateLights[i].SetActive(_run.Carries && _run.Passed < TrayRun.Gates.Length && i == _run.GateNow); for (int i = 0; i < 2; i++) tableLights[i].SetActive(Mathf.Approximately(to.y, i == 0 ? -TrayRun.Table : TrayRun.Table)); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Load + 1, _s.sway.Length), _s.keys);

        private void Finish()
        {
            bool won = _run.Won; int left = Mathf.CeilToInt(Mathf.Max(0f, _run.Left)); _voice.Play(won ? _s.win : _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("waiter", _run.Load * 100 + left);
            Toasts.ShowFor(_player, won ? string.Format(_s.won, _run.Load, left) : string.Format(_s.lost, _run.Load, _s.sway.Length)); PlayLog.Tell("waiter: " + _run.Load + " loads, dropped " + _run.Dropped + ", " + left + " s left"); Close();
        }
        private void Hide() { if (tray != null) tray.gameObject.SetActive(false); foreach (GameObject g in gateLights) if (g != null) g.SetActive(false); foreach (GameObject g in tableLights) if (g != null) g.SetActive(false); }
        private void Close() { _run = null; _player = null; _hud.Hide(); Hide(); }
    }
}
