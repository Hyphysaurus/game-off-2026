using System.Linq;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The treasure detector (D-0463), for the toy: E at the post starts it; the beeps get faster near a buried treasure, standing
    /// still digs. Nothing is taken over. The rules are <see cref="DetectRun"/>. Numbers, words, sounds: Resources/DetectSettings.
    /// Lander: Shift Jam > Mini Games > Land Treasure Detector (D-0463).
    /// </summary>
    public sealed class DetectGame : MonoBehaviour, IInteractable, IMiniGameSpot
    {
        [SerializeField, Tooltip("Places on the ground that the toy can walk to, found by the lander.")] private Vector3[] places = new Vector3[0];
        [SerializeField, Tooltip("What is dug up, one after the other.")] private Transform[] treasures = new Transform[0];
        [SerializeField, Tooltip("Blinks with the beeps.")] private GameObject lamp;

        private DetectSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private Interactor _asked, _player;
        private DetectRun _run;
        private Vector2[] _flat;
        private float _blink, _far;
        private Vector3[] _up;

        private bool Playable => _s.on && places.Length >= _s.treasures * 4 && treasures.Length >= _s.treasures && (!NetSession.InParty || _s.online);

        private void Awake()
        {
            _s = DetectSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _flat = places.Select(p => new Vector2(p.x, p.z)).ToArray(); _up = new Vector3[treasures.Length]; _far = places.Length == 0 ? 0f : places.Max(p => (p - transform.position).magnitude) + 25f;
            foreach (Transform t in treasures) t.gameObject.SetActive(false); lamp.SetActive(false);
        }
        private void OnDisable() => Close();
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && _run == null && who != null && who.Shifter != null && !who.Shifter.Shifting && who.Shifter.Size == ShiftSize.Toy ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0) { _player = who; MiniGameTurn.Take(who, this, () => { if (_player == who) Close(); }); CancelInvoke(); Away(); _run = new DetectRun(_s, _flat, Flat(who), System.Environment.TickCount); Words(); }
            }
            if (_blink > 0f && (_blink -= Time.deltaTime) <= 0f) lamp.SetActive(false);
            for (int i = 0; i < treasures.Length; i++) if (treasures[i].gameObject.activeSelf) { treasures[i].position = Vector3.MoveTowards(treasures[i].position, _up[i], Time.deltaTime * 5f); treasures[i].Rotate(0f, 120f * Time.deltaTime, 0f, Space.World); }
            if (_run == null) return;
            if (_player == null || _player.Shifter == null || _player.Shifter.Size != ShiftSize.Toy || (_player.transform.position - transform.position).magnitude > _far) { Close(); return; }
            DetectRun.Event what = _run.Tick(Time.deltaTime, Flat(_player)); _hud.Seconds(Mathf.Max(0, Mathf.CeilToInt(_run.Left)), "{0}");
            if (what == DetectRun.Event.Beep) { _voice.Play(_s.beep); lamp.transform.position = _player.transform.position + Vector3.up * 2.5f; lamp.SetActive(true); _blink = 0.06f; }
            else if (what == DetectRun.Event.Nothing) { _voice.Play(_s.dig); Toasts.ShowFor(_player, _s.nothing); }
            else if (what == DetectRun.Event.Found)
            {
                int n = _run.Found.Count - 1; Vector3 at = places[_run.Last]; treasures[n].position = at + Vector3.down * 1.2f; _up[n] = at + Vector3.up * 2.4f; treasures[n].gameObject.SetActive(true); _voice.At(treasures[n]).Good(_s.found); Words();
            }
            if (_run.All) Finish(true); else if (_run.Left <= 0f) Finish(false);
        }
        private static Vector2 Flat(Interactor who) { Vector3 p = who.transform.position; return new Vector2(p.x, p.z); }
        private void Words() => _hud.Show(string.Format(_s.title, _run.Found.Count, _run.Places.Count), _s.keys);

        private void Finish(bool won)
        {
            int left = Mathf.Max(0, Mathf.FloorToInt(_run.Left)); _voice.End(won, _s.win, _s.lose); MiniGameScores.Keep("detector", _run.Found.Count * 1000 + left); if (won) Objectives.AwardStar(_s.star);
            Toasts.ShowFor(_player, won ? string.Format(_s.won, left) : string.Format(_s.late, _run.Found.Count, _run.Places.Count)); PlayLog.Tell("treasure detector: " + _run.Found.Count + " of " + _run.Places.Count + ", " + left + " s left"); Close();
        }
        private void Away() { foreach (Transform t in treasures) if (t != null) t.gameObject.SetActive(false); }
        private void Close() { if (_run != null && isActiveAndEnabled) Invoke(nameof(Away), 4f); _run = null; _player = null; _hud.Hide(); if (lamp != null) lamp.SetActive(false); }
    }
}
