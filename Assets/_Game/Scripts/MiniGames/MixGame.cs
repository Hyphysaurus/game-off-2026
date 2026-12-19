using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Paint mixing (D-0532), at either size: make the colour on the left from drops out of the pots. The rules are
    /// <see cref="MixRun"/>. Rounds, paints, words, sounds: Resources/MixSettings. Lander: Shift Jam > Mini Games > Land Paint Mixing
    /// (D-0532).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class MixGame : MonoBehaviour, IInteractable
    {
        private static readonly int Base = Shader.PropertyToID("_BaseColor");
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("In the order of the settings' paints; x to the right.")] private Transform[] pots = new Transform[0];
        [SerializeField] private MeshRenderer target, bowl;
        [SerializeField, Tooltip("One for each drop the round has; a drop shows its paint.")] private MeshRenderer[] drops = new MeshRenderer[0];
        [SerializeField] private Transform cursor;
        [SerializeField] private Color empty = new Color(0.85f, 0.85f, 0.83f);

        private MixSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private MaterialPropertyBlock _block;
        private MixRun _run;
        private Interactor _asked;
        private int[] _order;
        private int _at;
        private float _hop;
        private bool _told;

        private bool Playable { get { if (!_s.on || _s.drops.Length == 0 || pots.Length != _s.paints.Length || (NetSession.InParty && !_s.online)) return false; foreach (int n in _s.drops) if (n < 1 || n > drops.Length) return false; return true; } }

        private void Awake() { _s = MixSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); _block = new MaterialPropertyBlock(); _order = new int[drops.Length]; cursor.gameObject.SetActive(false); if (Playable) Show(new MixRun(_s, 3)); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, true)) Begin(); }
            if (!session.Active || _run == null) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) Begin(); return; }
            int was = _at; if (k.Step.x != 0) _at = Mathf.Clamp(_at + k.Step.x, 0, pots.Length - 1); bool on = true; if (k.HasPointer && (k.PointerMoved || k.Click)) { int p = Pointed(k.Pointer); on = p >= 0; if (on) _at = p; } if (was != _at) { Seat(was, 0f); Point(); } _hop = Mathf.MoveTowards(_hop, 0f, 4f * Time.deltaTime); Seat(_at, _hop);
            MixRun.Event what = _run.Tick(Time.deltaTime); _hud.Seconds(Mathf.CeilToInt(Mathf.Max(0f, _run.Seconds)), "{0}"); if (what == MixRun.Event.None && k.Alt) what = _run.Empty();
            if (what == MixRun.Event.None && (k.Confirm || (k.Click && on))) { int n = _run.In; what = _run.Drop(_at); if (what != MixRun.Event.None) { _order[n] = _at; _hop = 1f; } }
            switch (what)
            {
                case MixRun.Event.None: return;
                case MixRun.Event.Drop: _voice.At(cursor).Play(_s.drop); break;
                case MixRun.Event.Wrong: _voice.At(cursor).Bad(_s.wrong); break;
                case MixRun.Event.Emptied: _voice.At(cursor).Play(_s.empty); break;
                case MixRun.Event.Round: _voice.Good(_s.round); break;
                case MixRun.Event.Won: case MixRun.Event.Lost: Finish(); return;
            }
            Show(_run); Title();
        }

        private void Seat(int i, float hop) { Vector3 p = pots[i].localPosition; p.y = Mathf.Sin(hop * Mathf.PI) * 0.5f; pots[i].localPosition = p; }
        private void Point() { Vector3 p = pots[_at].localPosition; p.y = cursor.localPosition.y; cursor.localPosition = p; }
        private int Pointed(Vector2 pixels)
        {
            Transform on = pots[0].parent; Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(on.up, on.position + on.up * 0.8f).Raycast(ray, out float far)) return -1; Vector3 l = on.InverseTransformPoint(ray.GetPoint(far)); for (int i = 0; i < pots.Length; i++) { Vector3 d = pots[i].localPosition - l; if (Mathf.Abs(d.x) < 1.2f && Mathf.Abs(d.z) < 1.6f) return i; } return -1;
        }
        private void Begin() { _run = new MixRun(_s, System.Environment.TickCount); _told = false; _hop = 0f; cursor.gameObject.SetActive(true); Point(); Show(_run); Title(); }
        private void Paint(MeshRenderer r, Color c) { r.GetPropertyBlock(_block); _block.SetColor(Base, c); r.SetPropertyBlock(_block); }
        private void Show(MixRun r) { Paint(target, r.Target); Paint(bowl, r.In == 0 ? empty : MixRun.Colour(_s, r.Bowl)); for (int i = 0; i < drops.Length; i++) { bool on = i < r.Drops; if (drops[i].gameObject.activeSelf != on) drops[i].gameObject.SetActive(on); if (on) Paint(drops[i], i < r.In ? _s.paints[_order[i]] : empty); } }
        private void Title() => _hud.Show(string.Format(_s.title, _run.Round + 1, _s.drops.Length, _run.In, _run.Drops), _s.keys);

        private void Finish()
        {
            _told = true; cursor.gameObject.SetActive(false); bool won = _run.Won; int left = Mathf.CeilToInt(Mathf.Max(0f, _run.Seconds)); _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("mixing", _run.Round * 100 + left); _hud.Show(won ? string.Format(_s.won, _run.Round, left) : string.Format(_s.lost, _run.Round, _s.drops.Length), _s.againKeys); PlayLog.Tell("paint mixing: " + _run.Round + " colours, " + left + " s left");
        }
        private void Stop() { _hud.Hide(); _run = null; _told = false; if (cursor != null) cursor.gameObject.SetActive(false); foreach (Transform t in pots) if (t != null) { Vector3 p = t.localPosition; p.y = 0f; t.localPosition = p; } }
    }
}
