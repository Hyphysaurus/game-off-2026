using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Fruit catch in the garden (D-0454), for the toy: E on the cloth starts it, things fall, a shadow shows where; run under the
    /// fruit and away from the bombs. Nothing is taken over. The rules are <see cref="FruitRun"/>. Numbers, words, sounds:
    /// Resources/FruitSettings. Lander: Shift Jam > Mini Games > Land Fruit Catch (D-0454).
    /// </summary>
    public sealed class FruitGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("One of each kind, its middle at its pivot; copied as needed.")] private Transform[] things = new Transform[0];
        [SerializeField, Tooltip("Shows where a thing lands, one unit wide; copied as needed.")] private Transform shadow;
        [SerializeField, Tooltip("The same for what is better left alone.")] private Transform warning;

        private sealed class Shown { public int Id; public Transform Thing, Shadow; public int Kind; public bool Used; }
        private FruitSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private readonly System.Collections.Generic.List<Shown> _pool = new System.Collections.Generic.List<Shown>();
        private Interactor _asked, _player;
        private FruitRun _run;
        private int _told = -1;

        private bool Playable => _s.on && things.Length == _s.kinds.Length && (!NetSession.InParty || _s.online);

        private void Awake() { _s = FruitSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); foreach (Transform t in things) t.gameObject.SetActive(false); shadow.gameObject.SetActive(false); warning.gameObject.SetActive(false); }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); _run = new FruitRun(_s, System.Environment.TickCount); _told = -1; }
            }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy) { Close(); return; }
            Vector3 at = transform.InverseTransformPoint(_player.transform.position); if (new Vector2(at.x, at.z).magnitude > _s.half * 2.2f) { Close(); return; }
            FruitRun.Event what = _run.Tick(Time.deltaTime, new Vector2(at.x, at.z));
            if (what == FruitRun.Event.Caught) _voice.Play(_s.caught); else if (what == FruitRun.Event.Bomb) _voice.Play(_s.bomb); else if (what == FruitRun.Event.Dropped) _voice.Play(_s.drop);
            if (_run.Points != _told) { _told = _run.Points; if (_told >= _s.starPoints) Objectives.AwardStar(_s.star); _hud.Show(string.Format(_s.title, _told), _s.keys); }
            _hud.Seconds(Mathf.CeilToInt(_run.Left), "{0}"); Show();
            if (_run.Over) Finish();
        }

        private void Show()
        {
            foreach (Shown p in _pool) p.Used = false;
            foreach (FruitRun.Thing t in _run.Falling)
            {
                Shown p = _pool.Find(q => q.Id == t.Id && q.Kind == t.Kind) ?? _pool.Find(q => q.Kind == t.Kind && !q.Used && !_run.Falling.Exists(f => f.Id == q.Id)); bool bad = _s.kinds[t.Kind].points < 0;
                if (p == null) { p = new Shown { Kind = t.Kind, Thing = Instantiate(things[t.Kind], things[t.Kind].parent), Shadow = Instantiate(bad ? warning : shadow, shadow.parent) }; _pool.Add(p); }
                p.Id = t.Id; p.Used = true; if (!p.Thing.gameObject.activeSelf) { p.Thing.gameObject.SetActive(true); p.Shadow.gameObject.SetActive(true); }
                float gone = 1f - Mathf.Clamp01(t.Left / t.Whole), size = Mathf.Lerp(0.6f, bad ? _s.blast * 2f : 3f, gone);
                p.Thing.localPosition = new Vector3(t.At.x, Mathf.Lerp(_s.from, 0.9f, gone * gone), t.At.y); p.Thing.localRotation = Quaternion.Euler(gone * 50f, gone * 260f + t.Id * 70f, 0f);
                p.Shadow.localPosition = new Vector3(t.At.x, shadow.localPosition.y + 0.004f * (t.Id % 8), t.At.y); p.Shadow.localScale = new Vector3(size, shadow.localScale.y, size);
            }
            foreach (Shown p in _pool) if (!p.Used && p.Thing.gameObject.activeSelf) { p.Thing.gameObject.SetActive(false); p.Shadow.gameObject.SetActive(false); }
        }

        private void Finish()
        {
            _voice.Play(_s.done); MiniGameScores.Keep("fruit", _run.Points);
            Toasts.ShowFor(_player, Objectives.HasStar(_s.star) ? string.Format(_s.over, _run.Points, MiniGameScores.Best("fruit")) : string.Format(_s.starHint, _run.Points, _s.starPoints));
            PlayLog.Tell("fruit catch: " + _run.Points + " points"); Close();
        }

        private void Close()
        {
            _run = null; _player = null; _hud.Hide();
            foreach (Shown p in _pool) { if (p.Thing != null) p.Thing.gameObject.SetActive(false); if (p.Shadow != null) p.Shadow.gameObject.SetActive(false); }
        }
    }
}
