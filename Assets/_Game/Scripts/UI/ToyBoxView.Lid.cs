using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The lid (D-0612): the pause page of the toy box. Six slabs of wood and paper, and a card of the save: the view the game
    /// was paused on, the slot, where, how big, the stars and the last flag. Title Screen and Quit ask once more. What a slab
    /// does is its host's (Ask); in a party I Am Stuck goes and Title Screen reads Leave Party, in a browser Quit goes.
    /// </summary>
    public sealed partial class ToyBoxView
    {
        private const int ShotWide = 732, ShotHigh = 300;
        private sealed class Slab { public Image Edge, Face; public TextMeshProUGUI Name; }
        private Slab[] _slabs = new Slab[0];
        private readonly List<ToyBoxSettings.LidRow> _lidRows = new List<ToyBoxSettings.LidRow>();
        private GameObject _lidPage;
        private int _lidPick;
        private bool _sure;                              // the slab picked has been asked once more

        // the card
        private Func<RenderTexture, bool> _shoot;
        private RenderTexture _shotOf;
        private bool _shot;
        private RawImage _cardLook;
        private TextMeshProUGUI _cardSlot, _cardNow, _cardStars, _cardSaved;
        private Image _cardStar, _cardBar, _cardFill;

        private static Rect SlabAt(int i) => new Rect(40f, 28f + i * 65f, 340f, 56f);

        private void BuildLid(RectTransform wall)
        {
            RectTransform page = Box(wall, "Lid page", 0f, 0f, WallWide, WallHigh);
            _lidPage = page.gameObject;
            _slabs = new Slab[Mathf.Min(6, _s.lid.Length)];
            for (int i = 0; i < _slabs.Length; i++)
            {
                Rect at = SlabAt(i); var s = _slabs[i] = new Slab();
                s.Edge = Framed(Box(page, "Slab", at.x, at.y, at.width, at.height), Ink, Card, 5f, out s.Face);
                s.Name = Text(Box(s.Edge.rectTransform, "Name", 24f, 0f, 300f, 56f), i == 0 ? 24 : 16, Ink);
            }
            Framed(Box(page, "Save", 410f, 28f, 410f, 381f), Card, Ink, 6f, out Image inside);
            RectTransform on = inside.rectTransform;
            _cardLook = Box(on, "View", 16f, 16f, 366f, 150f).gameObject.AddComponent<RawImage>(); _cardLook.raycastTarget = false;
            _cardSlot = Text(Box(on, "Slot", 20f, 176f, 358f, 30f), 24, Gold);
            _cardNow = Text(Box(on, "Now", 20f, 208f, 358f, 22f), 16, Cream);
            _cardNow.textWrappingMode = TextWrappingModes.Normal;
            _cardStar = Box(on, "Star", 20f, 240f, 32f, 32f).gameObject.AddComponent<Image>(); _cardStar.sprite = Star; _cardStar.color = Gold; _cardStar.raycastTarget = false;
            _cardStars = Text(Box(on, "Stars", 64f, 242f, 314f, 28f), 16, Cream);
            _cardBar = Flat(Box(on, "Bar", 20f, 284f, 358f, 12f), Dim);
            _cardFill = Flat(Box(_cardBar.rectTransform, "Fill", 0f, 0f, 0f, 12f), Gold);
            _cardSaved = Text(Box(on, "Saved", 20f, 318f, 358f, 22f), 16, Soft);
            BuildOptions(wall);
        }

        private void FillLid()
        {
            _lidPage.SetActive(!InOptions); _optionPage.SetActive(InOptions);
            if (InOptions) { FillOptions(); return; }
            _lidRows.Clear();
            foreach (ToyBoxSettings.LidRow row in _s.lid)
                if (row != null && _lidRows.Count < _slabs.Length && !(row.what == ToyBoxSettings.LidItem.Quit && _here.Browser) && !(row.what == ToyBoxSettings.LidItem.Stuck && _here.Online)) _lidRows.Add(row);
            _lidPick = Mathf.Clamp(_lidPick, 0, Mathf.Max(0, _lidRows.Count - 1));
            for (int i = 0; i < _slabs.Length; i++)
            {
                Slab s = _slabs[i]; bool there = i < _lidRows.Count;
                s.Edge.gameObject.SetActive(there);
                if (!there) continue;
                s.Name.text = "<b>" + LidTitle(_lidRows[i]) + "</b>";
                s.Name.color = Usable(_lidRows[i]) ? Ink : new Color(Ink.r, Ink.g, Ink.b, 0.45f);
                s.Face.color = i == _lidPick ? Gold : Card;
            }
            FillCard();
        }

        private void FillCard()
        {
            _cardLook.texture = _shotOf; _cardLook.color = _shot ? Color.white : NightDark;
            int slot = SaveGame.Slot; bool saved = SaveGame.TryLoad(slot, out SaveGame.Data data), stars = _here.Stars && Objectives.StarTotal > 0;
            _cardSlot.text = _here.Online ? _s.inParty : With(_s.slot, slot + 1);
            string where = PlaceName(saved ? data.room : ""), size = _shifter == null ? "" : _shifter.Size == ShiftSize.Toy ? _s.asToy : _s.asKid;
            _cardNow.text = _here.Online ? _s.inPartyWords : where.Length > 0 && size.Length > 0 ? With(_s.slotNow, where, size) : where + size;
            _cardNow.rectTransform.sizeDelta = new Vector2(358f, _here.Online ? 60f : 22f); _cardNow.alignment = _here.Online ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft;
            _cardStar.gameObject.SetActive(stars); _cardStars.gameObject.SetActive(stars); _cardBar.gameObject.SetActive(stars);
            if (stars)
            {
                _cardStars.text = With(_s.slotStars, Objectives.StarCount, Objectives.StarTotal);
                _cardFill.rectTransform.sizeDelta = new Vector2(Mathf.Round(358f * Objectives.StarCount / Objectives.StarTotal), 12f);
            }
            _cardSaved.text = _here.Online ? "" : saved ? With(_s.slotSaved, data.when) : _s.slotEmpty;
        }

        private static string PlaceName(string savedRoom)
        {
            ChartZone zone = Objectives.ZoneAt(Objectives.CurrentZone);
            if (zone != null && !string.IsNullOrWhiteSpace(zone.room)) return zone.room;
            return string.IsNullOrEmpty(savedRoom) ? SceneManager.GetActiveScene().name : savedRoom;
        }

        // The picture is taken once an opening, and only when the lid is looked at.
        private void ShootCard()
        {
            if (_shot || _shoot == null) return;
            if (_shotOf == null) _shotOf = new RenderTexture(ShotWide, ShotHigh, 24, RenderTextureFormat.ARGB32) { name = "Toy box view", hideFlags = HideFlags.HideAndDontSave };
            _shot = _shoot(_shotOf);
        }

        private bool Usable(ToyBoxSettings.LidRow row) => row.what != ToyBoxSettings.LidItem.Stuck || _here.Recover;
        private bool Leaves(ToyBoxSettings.LidRow row) => row.what == ToyBoxSettings.LidItem.Title && _here.Online;
        private string LidTitle(ToyBoxSettings.LidRow row) => Leaves(row) ? _s.leaveParty : row.title;
        private string LidSure(ToyBoxSettings.LidRow row) => Leaves(row) ? _s.leavePartySure : row.sure;

        private void LidWords()
        {
            if (_lidRows.Count == 0) { Say("", "", false, false, ""); return; }
            ToyBoxSettings.LidRow row = _lidRows[_lidPick];
            if (_sure) { Say(LidTitle(row) + "?", LidSure(row), false, false, "", _s.yes); return; }
            if (!Usable(row)) { Say(LidTitle(row), _here.Car ? _s.stuckCar : _s.stuckNot, false, false, ""); return; }
            Say(LidTitle(row), Leaves(row) ? _s.leavePartyWords : row.words, false, false, "", row.what == ToyBoxSettings.LidItem.Resume ? row.title : _s.choose);
        }

        private Ask ActLid(Hands h)
        {
            if (_lidRows.Count == 0) return Ask.Nothing;
            int over = Over(h.Mouse, _lidRows.Count, SlabAt), to = _lidPick;
            if (over >= 0 && (h.Pressed || (h.MouseMoved && !_sure))) to = over;   // on its way to YES the mouse crosses the slabs
            if (h.Y != 0) to = (_lidPick + h.Y + _lidRows.Count) % _lidRows.Count;
            bool asked = _sure && to == _lidPick;
            if (to != _lidPick) { _lidPick = to; _sure = false; UiAudio.Play(UiAudio.Kind.Move); FillLid(); LidWords(); }
            if (!(h.Ok || (h.Pressed && over >= 0 && !asked))) return Ask.Nothing;
            ToyBoxSettings.LidRow row = _lidRows[_lidPick];
            if (!Usable(row)) { UiAudio.Play(UiAudio.Kind.Denied); return Ask.Nothing; }
            if (!_sure && !string.IsNullOrEmpty(LidSure(row))) { _sure = true; UiAudio.Play(UiAudio.Kind.Select); LidWords(); return Ask.Nothing; }
            _sure = false;
            switch (row.what)
            {
                case ToyBoxSettings.LidItem.Options: EnterOptions(); return Ask.Nothing;
                case ToyBoxSettings.LidItem.Keys: UiAudio.Play(UiAudio.Kind.Click); return Ask.Keys;
                case ToyBoxSettings.LidItem.Stuck: return Ask.Recover;
                case ToyBoxSettings.LidItem.Title: UiAudio.Play(UiAudio.Kind.Confirm); return Ask.Title;
                case ToyBoxSettings.LidItem.Quit: UiAudio.Play(UiAudio.Kind.Click); return Ask.Quit;
                default: return Ask.Close;
            }
        }

        private void Unsure() { _sure = false; UiAudio.Play(UiAudio.Kind.Back); LidWords(); }
    }
}
