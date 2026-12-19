using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Tug of war (D-0524), at either size: pull when the marker is in the green. The rules are <see cref="TugRun"/>. Teams, words,
    /// sounds: Resources/TugSettings. Lander: Shift Jam > Mini Games > Land Tug Of War (D-0524).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class TugGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The rope with both teams on it; it slides along x, the player's side is -x.")] private Transform rope;
        [SerializeField, Tooltip("The player's own three, and three for each team; children of the rope.")] private Transform[] mine = new Transform[0], theirs = new Transform[0];
        [SerializeField, Tooltip("On the bar over the rope.")] private Transform marker, green;
        [SerializeField] private float barHalf = 4f, slide = 1.1f;

        private TugSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private TugRun _run;
        private Interactor _asked;
        private float _shown, _heave;
        private bool _told;

        private bool Playable => _s.on && _s.teams.Length > 0 && mine.Length > 0 && theirs.Length >= mine.Length && (!NetSession.InParty || _s.online);
        private int Teams => theirs.Length / mine.Length;

        private void Awake() { _s = TugSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); if (Playable) Team(0); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) Begin(); }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } Show();
            if (_told) { if (!k.Confirm) return; if (_run.Rests) { _run.Next(); _told = false; _shown = 0f; Team(_run.Team); Title(); } else Begin(); return; }
            switch (_run.Tick(Time.deltaTime, k.Confirm || k.Click))
            {
                case TugRun.Event.Pull: _voice.At(marker).Play(_s.pull); _heave = 1f; break;
                case TugRun.Event.Slip: _voice.Bad(_s.slip); _heave = -1f; break;
                case TugRun.Event.Beaten: _told = true; _voice.Good(_s.team); _hud.Show(string.Format(_s.beaten, _run.Team + 1), _s.nextKeys); break;
                case TugRun.Event.Won: case TugRun.Event.Lost: Finish(); break;
            }
        }

        private void Begin() { _run = new TugRun(_s); _told = false; _shown = _heave = 0f; Team(0); Show(); Title(); }
        private void Team(int n) { n %= Teams; for (int i = 0; i < theirs.Length; i++) { bool on = i / mine.Length == n; if (theirs[i].gameObject.activeSelf != on) theirs[i].gameObject.SetActive(on); } Vector3 g = green.localScale; g.x = Mathf.Lerp(_s.green.x, _s.green.y, n / (float)Mathf.Max(1, _s.teams.Length - 1)) * barHalf * 2f; green.localScale = g; }
        private void Show()
        {
            _shown = Mathf.Lerp(_shown, _run.Rope, 1f - Mathf.Exp(-10f * Time.deltaTime)); rope.localPosition = new Vector3(-_shown * slide, rope.localPosition.y, rope.localPosition.z); _heave = Mathf.MoveTowards(_heave, 0f, 3f * Time.deltaTime);
            float strain = Mathf.Sin(Time.time * 9f) * 2f; Lean(mine, 0, mine.Length, 12f + _heave * 12f + strain); Lean(theirs, 0, theirs.Length, -12f + _heave * 8f + strain); Vector3 m = marker.localPosition; m.x = _run.Marker * barHalf; marker.localPosition = m;
        }
        /// <summary>Everyone leans back, away from the middle.</summary>
        private static void Lean(Transform[] all, int from, int to, float by) { for (int i = from; i < to; i++) all[i].localRotation = Quaternion.Euler(0f, 0f, by); }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Team + 1, _s.teams.Length), _s.keys);

        private void Finish()
        {
            _told = true; bool won = _run.Won; _voice.End(won, _s.win, _s.lose); int beaten = won ? _s.teams.Length : _run.Team; if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("tug", beaten); _hud.Show(won ? string.Format(_s.won, beaten) : string.Format(_s.lost, _run.Team + 1, _s.teams.Length), _s.againKeys); PlayLog.Tell("tug of war: " + beaten + " teams beaten");
        }
        private void Stop() { _hud.Hide(); _run = null; _told = false; if (rope == null || marker == null) return; rope.localPosition = new Vector3(0f, rope.localPosition.y, rope.localPosition.z); Vector3 m = marker.localPosition; m.x = 0f; marker.localPosition = m; foreach (Transform t in mine) if (t == null) return; foreach (Transform t in theirs) if (t == null) return; Lean(mine, 0, mine.Length, 12f); Lean(theirs, 0, theirs.Length, -12f); if (Playable) Team(0); }
    }
}
