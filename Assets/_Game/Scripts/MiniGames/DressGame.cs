using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Dress alike (D-0492), at either size: the guest shows up for a moment, then the doll beside it is dressed the same from memory.
    /// The rules are <see cref="DressRun"/>. Numbers, words, sounds: Resources/DressSettings. Lander: Shift Jam > Mini Games > Land
    /// Dress Alike (D-0492).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class DressGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Each has one child for every slot: hat, glasses, moustache, colour; and those hold the choices. An empty choice is nothing on.")] private Transform guest, doll;
        [SerializeField, Tooltip("Hides the guest; it goes up when the guest is shown.")] private Transform curtain;
        [SerializeField] private float curtainUp = 5f;
        [SerializeField, Tooltip("Beside the doll, at the height of each slot.")] private Transform pointer;
        [SerializeField] private float[] heights = new float[0];

        private DressSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private DressRun _run;
        private Interactor _asked;
        private int[] _many;
        private int _slot;
        private Vector3 _down;
        private bool _told;

        private bool Playable => _s.on && heights.Length == DressRun.Slots && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = DressSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _many = new int[DressRun.Slots]; for (int i = 0; i < _many.Length; i++) _many[i] = guest.GetChild(i).childCount; _down = curtain.localPosition; pointer.gameObject.SetActive(false);
            Wear(guest, new[] { 0, 1, 1, 0 }); Wear(doll, new[] { 2, 0, 0, 1 });
        }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null) { Interactor who = _asked; _asked = null; if (PromptFor(who).Length > 0 && session.Begin(who, view, _s.fieldOfView, false)) Begin(); }
            // what is under the curtain changes only while it is down
            bool shows = session.Active && _run != null && _run.Now != DressRun.Phase.Dress; Vector3 to = _down + Vector3.up * (shows || !session.Active ? curtainUp : 0f); curtain.localPosition = Vector3.MoveTowards(curtain.localPosition, to, 26f * Time.deltaTime);
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; } if (_told) { if (k.Confirm) Begin(); return; }
            if (_run.Tick(Time.deltaTime)) { if (_run.Over) { Finish(); return; } if (_run.Now == DressRun.Phase.Look) { Wear(guest, _run.Guest); Wear(doll, _run.Mine); } Title(); }
            bool dresses = _run.Now == DressRun.Phase.Dress; if (pointer.gameObject.activeSelf != dresses) pointer.gameObject.SetActive(dresses); if (!dresses) return;
            if (k.Step.y != 0) _slot = Mathf.Clamp(_slot - k.Step.y, 0, DressRun.Slots - 1); if (k.Step.x != 0) { _run.Change(_slot, k.Step.x); Wear(doll, _run.Mine); _voice.At(doll).Play(_s.change); } Vector3 p = pointer.localPosition; p.y = heights[_slot]; pointer.localPosition = p;
            if (!k.Confirm) return; _run.Done(); _voice.At(doll).Judge(_run.Wrong == 0, _s.good, _s.bad); Title();
        }

        private void Begin() { _run = new DressRun(_s, _many, System.Environment.TickCount); _told = false; _slot = 0; Wear(guest, _run.Guest); Wear(doll, _run.Mine); Title(); }
        public static void Wear(Transform who, int[] what) { for (int i = 0; i < what.Length; i++) { Transform slot = who.GetChild(i); for (int c = 0; c < slot.childCount; c++) { GameObject g = slot.GetChild(c).gameObject; if (g.activeSelf != (c == what[i])) g.SetActive(c == what[i]); } } }
        private void Title() => _hud.Show(_run.Now == DressRun.Phase.Tell ? _run.Wrong == 0 ? _s.right : string.Format(_s.wrong, _run.Wrong) : string.Format(_s.title, _run.Round + 1, _s.seen.Length, _run.Lives), _run.Now == DressRun.Phase.Dress ? _s.keys : _s.look);

        private void Finish()
        {
            _told = true; pointer.gameObject.SetActive(false); bool won = _run.Now == DressRun.Phase.Won; _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("dress", _run.Round * 10 + _run.Lives);
            _hud.Show(won ? string.Format(_s.won, _run.Round, _run.Lives) : string.Format(_s.lost, _run.Round, _s.seen.Length), _s.againKeys); PlayLog.Tell("dress alike: " + _run.Round + " guests, " + _run.Lives + " lives left");
        }
        private void Stop() { _hud.Hide(); if (pointer != null) pointer.gameObject.SetActive(false); _told = false; }
    }
}
