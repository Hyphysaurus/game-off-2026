using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Mirror picture (D-0538), at either size: put in the other half of the peg picture. The rules are <see cref="MirrorRun"/>. Rounds,
    /// words, sounds: Resources/MirrorSettings. Lander: Shift Jam > Mini Games > Land Mirror Picture (D-0538).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class MirrorGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("The board's middle, on it; x to the right, z up in the picture.")] private Transform board;
        [SerializeField, Tooltip("One for each hole, row by row from below.")] private MeshRenderer[] pegs = new MeshRenderer[0];
        [SerializeField, Tooltip("One for each colour.")] private Material[] colours = new Material[0];
        [SerializeField] private Transform cursor;
        [SerializeField] private float apart = 1.3f;

        private MirrorSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private MirrorRun _run;
        private Interactor _asked;
        private Vector2Int _at;
        private float _wait;
        private bool _told;

        private bool Playable => _s.on && _s.pegs.Length > 0 && pegs.Length == MirrorRun.Wide * MirrorRun.Rows && colours.Length >= MirrorRun.Colours && (!NetSession.InParty || _s.online);

        private void Awake() { _s = MirrorSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); _voice.Cursor(cursor); cursor.gameObject.SetActive(false); if (Playable) Show(new MirrorRun(_s, 3), pegs, colours); }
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
            if (_run.Clear) { if ((_wait -= Time.deltaTime) > 0f) return; _run.Next(); if (_run.Won) { Finish(); return; } _voice.Good(_s.round); Show(); Title(); return; }
            bool on = true; if (k.Step != Vector2Int.zero) { _at += k.Step; _at.x = Mathf.Clamp(_at.x, MirrorRun.Half, MirrorRun.Wide - 1); _at.y = Mathf.Clamp(_at.y, 0, MirrorRun.Rows - 1); Show(); } if (k.HasPointer && (k.PointerMoved || k.Click)) { on = Pointed(k.Pointer, out Vector2Int p); if (on && p != _at) { _at = p; Show(); } }
            MirrorRun.Event what = k.Confirm || (k.Click && on) ? _run.Step(_at.x, _at.y) : k.Alt ? _run.Put(_at.x, _at.y, 0) : MirrorRun.Event.None; if (what != MirrorRun.Event.None) { _voice.At(cursor).Play(_s.put); Show(); if (what == MirrorRun.Event.Clear) { _wait = _s.show; cursor.gameObject.SetActive(false); return; } }
            if (_run.Tick(Time.deltaTime) == MirrorRun.Event.Lost) Finish(); else _hud.Seconds(Mathf.CeilToInt(_run.Seconds), "{0}");
        }

        private bool Pointed(Vector2 pixels, out Vector2Int hole) { hole = default; Ray ray = session.View.ScreenPointToRay(pixels); if (!new Plane(board.up, board.position).Raycast(ray, out float far)) return false; Vector3 l = board.InverseTransformPoint(ray.GetPoint(far)) / apart; hole = new Vector2Int(Mathf.RoundToInt(l.x + (MirrorRun.Wide - 1) * 0.5f), Mathf.RoundToInt(l.z + (MirrorRun.Rows - 1) * 0.5f)); return hole.x >= MirrorRun.Half && hole.x < MirrorRun.Wide && hole.y >= 0 && hole.y < MirrorRun.Rows; }
        private void Begin() { _run = new MirrorRun(_s, System.Environment.TickCount); _told = false; _at = new Vector2Int(MirrorRun.Half, MirrorRun.Rows / 2); Show(); Title(); }
        private void Show() { Show(_run, pegs, colours); if (!cursor.gameObject.activeSelf) cursor.gameObject.SetActive(true); cursor.localPosition = new Vector3((_at.x - (MirrorRun.Wide - 1) * 0.5f) * apart, cursor.localPosition.y, (_at.y - (MirrorRun.Rows - 1) * 0.5f) * apart); }
        public static void Show(MirrorRun r, MeshRenderer[] pegs, Material[] colours) { for (int i = 0; i < pegs.Length; i++) { int c = r.At[i % MirrorRun.Wide, i / MirrorRun.Wide]; GameObject g = pegs[i].gameObject; if (g.activeSelf != c > 0) g.SetActive(c > 0); if (c > 0) pegs[i].sharedMaterial = colours[c - 1]; } }
        private void Title() => _hud.Show(string.Format(_run.Turned ? _s.turned : _s.mirrored, _run.Round + 1, _s.pegs.Length), _s.keys);

        private void Finish()
        {
            _told = true; cursor.gameObject.SetActive(false); bool won = _run.Won; int left = Mathf.CeilToInt(Mathf.Max(0f, _run.Seconds)); _voice.End(won, _s.win, _s.lose); if (won) Objectives.AwardStar(_s.star); MiniGameScores.Keep("mirror", _run.Round * 1000 + left); _hud.Show(won ? string.Format(_s.won, _run.Round, left) : string.Format(_s.lost, _run.Round, _s.pegs.Length), _s.againKeys); PlayLog.Tell("mirror picture: " + _run.Round + " pictures, " + left + " s left");
        }
        private void Stop() { _hud.Hide(); if (_run != null && !_told) PlayLog.Tell("mirror picture: left after " + _run.Round + " pictures"); _run = null; _told = false; if (cursor != null) cursor.gameObject.SetActive(false); }
    }
}
