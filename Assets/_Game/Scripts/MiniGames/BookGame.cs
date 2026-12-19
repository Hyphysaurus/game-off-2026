using System.Collections.Generic;
using Playtest;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// The game book (D-0484), at either size: leaf through all mini games room by room, see which stars are won, and have a beam of
    /// light put over one of them. Several lie about the house and share one beam. The pages are <see cref="BookPages"/>. Numbers,
    /// words, sounds: Resources/BookSettings. Lander: Shift Jam > Mini Games > Land Game Books (D-0484).
    /// </summary>
    [DefaultExecutionOrder(-55)]
    public sealed class BookGame : MonoBehaviour, IInteractable
    {
        [SerializeField] private MiniGameSession session;
        [SerializeField] private Transform view;
        [SerializeField, Tooltip("Shared by all books.")] private BookMark mark;

        private BookSettings _s;
        private MiniGameVoice _voice;
        private readonly ClawGameHud _hud = new ClawGameHud();
        private List<BookPage> _pages;
        private Interactor _asked;
        private static string _last;   // every book opens where the last one was left

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void ResetStatics() => _last = null;
        private bool Playable => _s.on && (!NetSession.InParty || _s.online);

        private void Awake() { _s = BookSettings.Load(); _voice = new MiniGameVoice(gameObject, 0f); }
        private void OnEnable() { session.Ended += Stop; }
        private void OnDisable() { session.Ended -= Stop; Stop(); }
        private void OnDestroy() => _hud.Destroy();

        public string PromptFor(Interactor who) => Playable && who != null && who.Shifter != null && !who.Shifter.Shifting && !session.Active ? _s.prompt : "";
        public void Interact(Interactor who) => _asked = who;

        private int At { get { int i = _pages.FindIndex(p => p.Title == _last); return i < 0 ? 0 : i; } }

        private void Update()
        {
            if (_asked != null)
            {
                Interactor who = _asked; _asked = null;
                if (PromptFor(who).Length > 0)
                {
                    _pages = BookPages.All(Objectives.Set, gameObject.scene.handle);
                    if (_pages.Count > 0 && session.Begin(who, view, _s.fieldOfView, false)) { if (_last == null) Here(who); Show(); }
                }
            }
            if (!session.Active) return;
            MiniGameInput k = session.Read; if (k.Back) { session.End(); return; }
            if (k.Confirm)
            {
                BookPage p = _pages[At]; Interactor who = session.User; _voice.Play(_s.mark); mark.Put(p.Game, who, _s); Toasts.ShowFor(who, string.Format(_s.marked, p.Title, p.Room)); PlayLog.Tell("game book: marked " + p.Title); session.End(); return;
            }
            if (k.Alt) { for (int i = 1; i <= _pages.Count; i++) { int n = (At + i) % _pages.Count; if (_pages[n].Star.Length == 0 || Objectives.HasStar(_pages[n].Star)) continue; Turn(n); break; } return; }   // the next star still to win
            if (k.Step.x != 0) Turn((At + k.Step.x + _pages.Count) % _pages.Count); else if (k.Step.y != 0) Turn(Room(-k.Step.y));
        }

        /// <summary>The first time: the pages of the room the book lies in.</summary>
        private void Here(Interactor who) { BookPage near = null; float best = float.MaxValue; foreach (BookPage p in _pages) { float d = (p.Game.transform.position - who.transform.position).sqrMagnitude; if (d < best) { best = d; near = p; } } if (near != null) _last = _pages.Find(p => p.Room == near.Room).Title; }
        /// <summary>The first page of the next room that way.</summary>
        private int Room(int way) { int i = At; string was = _pages[i].Room; while (_pages[i].Room == was) { i = (i + way + _pages.Count) % _pages.Count; if (i == At) return i; } string now = _pages[i].Room; return _pages.FindIndex(p => p.Room == now); }
        private void Turn(int to) { _last = _pages[to].Title; _voice.Play(_s.turn); Show(); }

        private void Show()
        {
            int i = At; BookPage p = _pages[i]; int first = _pages.FindIndex(q => q.Room == p.Room), many = 0; foreach (BookPage q in _pages) if (q.Room == p.Room) many++;
            _hud.Show(string.Format(_s.title, p.Title, p.Room, i - first + 1, many, p.Star.Length == 0 ? _s.without : Objectives.HasStar(p.Star) ? _s.star : _s.noStar), _s.keys);
        }
        private void Stop() => _hud.Hide();
    }
}
