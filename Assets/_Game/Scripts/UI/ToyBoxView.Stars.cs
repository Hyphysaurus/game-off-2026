using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>
    /// The stars' side (D-0612): every room at the left with its count, and the stars of the one picked beside it, twelve at a
    /// time. It opens on the room the player is in. A room nobody has been in is ???, and so are its stars.
    /// </summary>
    public sealed partial class ToyBoxView
    {
        private const int Across = 3, OnPage = 12;
        private const float RoomWide = 246f;
        private static readonly Rect MoreAt = new Rect(282f, 398f, 554f, 28f);
        private sealed class RoomRow { public Image Plate, Done; public TextMeshProUGUI Name, Count; }
        private sealed class StarCard { public Image Edge, Face, Dark, Star; public TextMeshProUGUI Name; }
        private RoomRow[] _roomRows = new RoomRow[0];
        private readonly StarCard[] _starCards = new StarCard[OnPage];
        private readonly List<int> _starRooms = new List<int>();   // the zones that have stars, in the chart's order
        private Image _moreStars;
        private TextMeshProUGUI _moreWords;
        private int _roomPick, _starPage, _starPick;
        private bool _onStars;                           // the pick is among the stars, not the rooms

        private static Rect RoomAt(int i) => new Rect(20f, 20f + i * 25f, RoomWide, 23f);
        private static Rect StarCardAt(int i) => new Rect(282f + i % Across * 187f, 20f + i / Across * 94f, 180f, 88f);

        private void ListRooms()
        {
            _starRooms.Clear();
            foreach (int zone in Objectives.ZoneOrder) if (Objectives.ZoneStars(zone).Count > 0 && _starRooms.Count < 16) _starRooms.Add(zone);
        }

        private void BuildStars(RectTransform wall)
        {
            ListRooms();
            _roomRows = new RoomRow[_starRooms.Count];
            for (int i = 0; i < _roomRows.Length; i++)
            {
                Rect at = RoomAt(i); var r = _roomRows[i] = new RoomRow { Plate = Flat(Box(wall, "Room", at.x, at.y, at.width, at.height), NightDark) };
                r.Done = Flat(Box(r.Plate.rectTransform, "Done", 0f, 19f, 0f, 4f), Gold);
                r.Name = Text(Box(r.Plate.rectTransform, "Name", 10f, 0f, 176f, 20f), 16, Cream);
                r.Count = Text(Box(r.Plate.rectTransform, "Count", 166f, 0f, 72f, 20f), 16, Sky, TextAlignmentOptions.MidlineRight);
            }
            for (int i = 0; i < OnPage; i++)
            {
                Rect at = StarCardAt(i); var c = _starCards[i] = new StarCard();
                c.Edge = Framed(Box(wall, "Star card", at.x, at.y, at.width, at.height), NightDark, NightDark, 5f, out c.Face);
                RectTransform on = c.Edge.rectTransform;
                c.Dark = Drawn(Box(on, "Star edge", 76f, 6f, 28f, 28f), StarEdge, Ink);
                c.Star = Drawn(Box(on, "Star", 78f, 8f, 24f, 24f), Star, Gold);
                c.Name = Text(Box(on, "Name", 8f, 36f, 164f, 46f), 16, Ink, TextAlignmentOptions.Center);
                c.Name.textWrappingMode = TextWrappingModes.Normal; c.Name.overflowMode = TextOverflowModes.Truncate; c.Name.characterSpacing = -6f;
            }
            _moreStars = Cut(Box(wall, "More", MoreAt.x, MoreAt.y, MoreAt.width, MoreAt.height), NightLit);
            _moreWords = Text(Box(_moreStars.rectTransform, "Words", 0f, 0f, MoreAt.width, MoreAt.height), 16, Cream, TextAlignmentOptions.Center);
        }

        private static Image Drawn(RectTransform rt, Sprite sprite, Color colour) { Image i = Flat(rt, colour); i.sprite = sprite; return i; }

        private int RoomZone => _starRooms[_roomPick];
        private int StarPages => Mathf.Max(1, (Objectives.ZoneStars(RoomZone).Count + OnPage - 1) / OnPage);
        private int StarsShown => Mathf.Min(OnPage, Objectives.ZoneStars(RoomZone).Count - _starPage * OnPage);
        private int StarOn(int i) => i >= 0 && i < StarsShown ? Objectives.ZoneStars(RoomZone)[_starPage * OnPage + i] : -1;
        private static bool Known(int zone) => Objectives.ZoneVisited(zone) || Objectives.ZoneStarCount(zone, out _) > 0;

        private void EnterStars()
        {
            ListRooms();
            _roomPick = Mathf.Max(0, _starRooms.IndexOf(Objectives.CurrentZone));
            _starPage = 0; _starPick = 0; _onStars = false;
        }

        private void FillStars()
        {
            for (int i = 0; i < _roomRows.Length; i++)
            {
                RoomRow r = _roomRows[i]; bool there = i < _starRooms.Count;
                r.Plate.gameObject.SetActive(there);
                if (!there) continue;
                bool on = i == _roomPick; int held = Objectives.ZoneStarCount(_starRooms[i], out int total);
                ChartZone zone = Objectives.ZoneAt(_starRooms[i]);
                r.Plate.color = on ? Gold : NightDark;
                r.Name.text = zone != null && Known(_starRooms[i]) ? zone.room : _s.unknown; r.Name.color = on ? Ink : Cream;
                r.Count.text = held + "/" + total; r.Count.color = on ? Ink : held == total ? Gold : Sky;
                r.Done.color = on ? Ink : Gold; r.Done.rectTransform.sizeDelta = new Vector2(total > 0 ? Mathf.Round(RoomWide * held / total) : 0f, 4f);
            }
            for (int i = 0; i < OnPage; i++)
            {
                StarCard c = _starCards[i]; int star = _starRooms.Count > 0 ? StarOn(i) : -1;
                c.Edge.gameObject.SetActive(star >= 0);
                if (star < 0) continue;
                bool got = Objectives.StarHeldAt(star), on = _onStars && i == _starPick;
                c.Edge.color = on ? Gold : got ? Card : NightDark;
                c.Face.color = got ? Card : on ? NightLit : NightDark;
                c.Dark.enabled = got; c.Star.color = got ? Gold : on ? NightDark : NightLit;
                ObjectiveStar s = Objectives.StarAt(star);
                c.Name.text = s != null && (got || Known(RoomZone)) ? s.title : _s.unknown;
                c.Name.color = got ? Ink : on ? Cream : Sky;
            }
            bool more = _starRooms.Count > 0 && StarPages > 1;
            _moreStars.gameObject.SetActive(more);
            if (more) _moreWords.text = _s.more + "  " + (_starPage + 1) + " / " + StarPages;
        }

        private void StarWords()
        {
            if (_starRooms.Count == 0) { Say("", "", false, false, ""); return; }
            int held = Objectives.ZoneStarCount(RoomZone, out int total); bool known = Known(RoomZone);
            ChartZone zone = Objectives.ZoneAt(RoomZone); string room = zone != null && known ? zone.room : _s.unknown, all = With(_s.starsAll, Objectives.StarCount, Objectives.StarTotal) + ".";
            if (!_onStars)
            {
                Say(room.ToUpperInvariant(), (known ? "" : _s.starHidden + " ") + With(_s.starsHere, held, total) + "\n" + all, false, false, Key("UP / DOWN", "UP / DOWN") + "  " + _s.otherRoom + "   -   ", _s.itsStars);
                return;
            }
            int star = StarOn(_starPick); bool got = Objectives.StarHeldAt(star); ObjectiveStar s = Objectives.StarAt(star);
            Say(s != null && (got || known) ? s.title.ToUpperInvariant() : _s.unknown, (got ? _s.starGot : known ? _s.starOut : _s.starHidden) + "\n" + With(_s.starsIn, room, held, total) + ".", false, false,
                Key("LEFT", "LEFT") + "  " + _s.backToRooms + "   -   ", StarPages > 1 ? _s.more : "");
        }

        private Ask ActStars(Hands h)
        {
            if (_starRooms.Count == 0) return Ask.Nothing;
            int room = _roomPick, page = _starPage, pick = _starPick; bool onStars = _onStars;
            int overRoom = Over(h.Mouse, _starRooms.Count, RoomAt), overStar = Over(h.Mouse, StarsShown, StarCardAt);
            bool overList = h.Mouse.x < WallX + StarCardAt(0).x - 8f, more = h.Pressed && StarPages > 1 && MoreAt.Contains(h.Mouse - new Vector2(WallX, WallY));
            if (h.Pressed && overRoom >= 0) { room = overRoom; onStars = false; }
            else if ((h.MouseMoved || h.Pressed) && overStar >= 0) { pick = overStar; onStars = true; }
            if (h.Wheel != 0f && overList) room = Mathf.Clamp(room - (int)h.Wheel, 0, _starRooms.Count - 1);
            else if (h.Wheel != 0f) { page = Mathf.Clamp(page - (int)h.Wheel, 0, StarPages - 1); }
            if (more) { page = (page + 1) % StarPages; pick = 0; }
            else if (!onStars)
            {
                if (h.Y != 0) room = (room + h.Y + _starRooms.Count) % _starRooms.Count;
                if (h.X > 0 || h.Ok) onStars = true;
            }
            else
            {
                if (h.Ok && StarPages > 1) { page = (page + 1) % StarPages; pick = 0; }
                if (h.X < 0 && pick % Across == 0) onStars = false;
                else if (h.X != 0 && !(h.X > 0 && pick % Across == Across - 1)) pick += h.X;
                if (h.Y < 0) { if (pick >= Across) pick -= Across; else if (page > 0) { page--; pick += OnPage - Across; } }
                else if (h.Y > 0) { if (pick / Across < (StarsShown - 1) / Across) pick += Across; else if (page < StarPages - 1) { page++; pick %= Across; } }
            }
            if (room != _roomPick) { page = 0; pick = 0; }
            if (room == _roomPick && page == _starPage && pick == _starPick && onStars == _onStars) return Ask.Nothing;
            bool big = room != _roomPick || page != _starPage;
            _roomPick = room; _starPage = page; _onStars = onStars; _starPick = Mathf.Clamp(pick, 0, Mathf.Max(0, StarsShown - 1));
            UiAudio.Play(big ? UiAudio.Kind.Select : UiAudio.Kind.Move);
            FillStars(); StarWords();
            return Ask.Nothing;
        }
    }
}
