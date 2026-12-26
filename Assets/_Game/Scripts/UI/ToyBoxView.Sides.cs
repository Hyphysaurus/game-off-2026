using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>The four walls of the toy box (D-0576): gear, weapons, his 3D map, the stickers.</summary>
    public sealed partial class ToyBoxView
    {
        private const float PlateWide = 189.5f;

        private RawImage Picture4(RectTransform rt, Rect px)
        {
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = _pixels.Sheet; raw.uvRect = Uv(px); raw.raycastTarget = false;
            return raw;
        }

        // A hair inside its pixels: on the very edge the neighbour's row would show.
        private static Rect Uv(Rect px)
        {
            const float hair = 0.03f;
            return new Rect((px.x + hair) / PixelStage.SheetWide, 1f - (px.y + px.height - hair) / PixelStage.SheetHigh, (px.width - 2f * hair) / PixelStage.SheetWide, (px.height - 2f * hair) / PixelStage.SheetHigh);
        }

        /// <summary>The pictures' models as the player's things are now: new ones put up, gone ones taken down, moved ones on their way.</summary>
        private void Models()
        {
            for (int i = 0; i < _gear.Length; i++)
            {
                ToyBoxSettings.Gear g = _gear[i].Gear;
                if (!_gearModels.ContainsKey(i) && g.model != null) _gearModels[i] = _pixels.Put(g.model.transform, GearPx(i), g.turn, g.bright);
            }
            var there = new HashSet<Weapon>();
            foreach (ToyBox.Thing t in _box.Things)
            {
                there.Add(t.Weapon);
                var px = new Rect(t.X * PixelStage.Square, t.Y * PixelStage.Square, t.Wide * PixelStage.Square, t.High * PixelStage.Square);
                if (_weaponModels.TryGetValue(t.Weapon, out PixelStage.Model m)) _pixels.Slide(m, px, false);
                else _weaponModels[t.Weapon] = _pixels.Put(t.Weapon.transform, px, t.Arm.turn, t.Arm.bright);
            }
            foreach (Weapon gone in new List<Weapon>(_weaponModels.Keys)) if (!there.Contains(gone)) { _pixels.Remove(_weaponModels[gone]); _weaponModels.Remove(gone); }
        }

        // ------------------------------------------------------------------ gear

        private sealed class Hollow { public ToyBoxSettings.Gear Gear; public Image Plate; public TextMeshProUGUI Key, Name; public RawImage Look; }
        private Hollow[] _gear = new Hollow[0];
        private readonly Dictionary<int, PixelStage.Model> _gearModels = new Dictionary<int, PixelStage.Model>();
        private int _gearPick;

        private static Rect GearPx(int i) => new Rect(i % 4 * PixelStage.GearSquare, PixelStage.BoardHigh + i / 4 * PixelStage.GearSquare, PixelStage.GearSquare, PixelStage.GearSquare);
        private static Rect HollowAt(int i) => new Rect(30f + i % 4 * (PlateWide + 14f), 22f + i / 4 * 202f, PlateWide, 190f);
        private PixelStage.Model GearModel(int i) => _gearModels.TryGetValue(i, out PixelStage.Model m) ? m : null;

        private void BuildGear(RectTransform wall)
        {
            var shown = new List<ToyBoxSettings.Gear>();
            foreach (ToyBoxSettings.Gear g in _s.gear) if (g != null && shown.Count < 8) shown.Add(g);
            _gear = new Hollow[shown.Count];
            for (int i = 0; i < _gear.Length; i++)
            {
                Rect at = HollowAt(i); var h = _gear[i] = new Hollow { Gear = shown[i] };
                h.Plate = Cut(Box(wall, shown[i].title, at.x, at.y, at.width, at.height), Deep);
                RectTransform on = h.Plate.rectTransform;
                h.Look = Picture4(Box(on, "Look", (PlateWide - 128f) * 0.5f, 30f, 128f, 128f), GearPx(i));
                h.Key = Text(Box(on, "Key", 12f, 7f, 160f, 24f), 16, Gold);
                h.Name = Text(Box(on, "Name", 0f, 160f, PlateWide, 24f), 16, Cream, TextAlignmentOptions.Center);
            }
        }

        private Carryable Torch()
        {
            if (_bar == null) return null;
            foreach (Inventory.Item item in _bar.Items) if (item.Tool != null && item.Tool.TryGetComponent(out Flashlight _)) return item.Tool;
            return null;
        }

        private int TorchSlot() { Carryable torch = Torch(); if (torch != null) for (int i = 0; i < _bar.Items.Count; i++) if (_bar.Items[i].Tool == torch) return i; return -1; }

        private bool Found(int i)
        {
            if (i < 0 || i >= _gear.Length) return false;
            switch (_gear[i].Gear.kind)
            {
                case ToyBoxSettings.GearKind.Flashlight: return Torch() != null;
                case ToyBoxSettings.GearKind.Parachute: return _player.TryGetComponent(out Glider g) && g.HasParachute;
                case ToyBoxSettings.GearKind.Plane: return _player.TryGetComponent(out Glider p) && p.Owned;
                case ToyBoxSettings.GearKind.Hook: return _player.TryGetComponent(out Grapple hook) && hook.Owned;
                case ToyBoxSettings.GearKind.Map: return HouseMapState.Owned;
                case ToyBoxSettings.GearKind.Charge: return _player.TryGetComponent(out ShiftCharge _);
                case ToyBoxSettings.GearKind.Grenades: return _player.TryGetComponent(out GrenadeThrower _);
                case ToyBoxSettings.GearKind.Springs: return _player.TryGetComponent(out SpringShoes springs) && springs.Owned;
                default: return false;
            }
        }

        private void FillGear()
        {
            for (int i = 0; i < _gear.Length; i++)
            {
                Hollow h = _gear[i]; bool found = Found(i), picked = i == _gearPick && _side == Side.Gear;
                h.Plate.color = picked ? Lit : found ? Deep : Dark;
                h.Name.text = found ? h.Gear.title : _s.unknown; h.Name.color = found ? Cream : Soft;
                h.Name.characterSpacing = 0f; float wide = h.Name.GetPreferredValues(h.Name.text).x; if (wide > PlateWide - 10f) h.Name.characterSpacing = -Mathf.Min(12f, (wide - PlateWide + 10f) / Mathf.Max(1, h.Name.text.Length) / 16f * 100f);
                h.Key.text = found ? Key(h.Gear.key, h.Gear.padKey) + (InSlot(h.Gear.kind) ? "  " + _s.inSlot : "") : ""; h.Key.color = picked ? Cream : Gold;
                h.Look.enabled = GearModel(i) != null;
                h.Look.color = found ? Color.white : new Color(0.13f, 0.05f, 0.22f, 1f);   // a dark shape: something goes here
            }
        }

        private void GearWords()
        {
            if (_gear.Length == 0) { Say("", "", false, false, ""); return; }
            ToyBoxSettings.Gear g = _gear[_gearPick].Gear; bool found = Found(_gearPick);
            string words = found ? g.words : g.missing;
            if (found && g.kind == ToyBoxSettings.GearKind.Charge && _player.TryGetComponent(out ShiftCharge charge)) words = With(words, charge.Charges, charge.Max);
            if (found && g.kind == ToyBoxSettings.GearKind.Grenades && _player.TryGetComponent(out GrenadeThrower thrower)) words = With(words, thrower.Carried, thrower.MostCarried);
            if (found && g.kind == ToyBoxSettings.GearKind.Plane && _player.TryGetComponent(out Glider paper)) words = paper.Flights > 0 ? With(words, paper.FlightsLeft, paper.Flights) : With(words, "all", "its");   // the Workshop's is never worn out
            string ok = !found ? "" : Slotted(g.kind, out _) ? InSlot(g.kind) ? "" : _s.putInSlot : g.kind == ToyBoxSettings.GearKind.Flashlight ? (_bar.IsInHand(TorchSlot()) ? _s.putAway : _s.putInHand) : g.kind == ToyBoxSettings.GearKind.Map ? _s.openMap : "";
            Say(found ? g.title : _s.unknown, words, found && GearModel(_gearPick) != null, false, ok.Length > 0 ? Key("ENTER", "A") + "  " + ok + "   -   " : "");
        }

        private Ask ActGear(Hands h)
        {
            if (_gear.Length == 0) return Ask.Nothing;
            int over = Over(h.Mouse, _gear.Length, HollowAt), to = _gearPick;
            if ((h.MouseMoved || h.Pressed) && over >= 0) to = over;
            if (h.X != 0 || h.Y != 0) { int x = Mathf.Clamp(to % 4 + h.X, 0, 3), y = Mathf.Clamp(to / 4 + h.Y, 0, 1); to = Mathf.Min(_gear.Length - 1, y * 4 + x); }
            if (to != _gearPick) { _gearPick = to; UiAudio.Play(UiAudio.Kind.Move); FillGear(); GearWords(); }
            if (h.Look) LookAtGear();
            else if (h.Ok || (h.Pressed && over >= 0)) return UseGear();
            return Ask.Nothing;
        }

        private Ask UseGear()
        {
            if (!Found(_gearPick)) { UiAudio.Play(UiAudio.Kind.Denied); return Ask.Nothing; }
            switch (_gear[_gearPick].Gear.kind)
            {
                case ToyBoxSettings.GearKind.Flashlight:
                    bool done = _bar.Toggle(TorchSlot());
                    UiAudio.Play(done ? UiAudio.Kind.Confirm : UiAudio.Kind.Denied);
                    FillAll();
                    return Ask.Nothing;
                case ToyBoxSettings.GearKind.Map: return Ask.Map;
                default:
                    if (!Slotted(_gear[_gearPick].Gear.kind, out ItemSlot.Item item) || InSlot(_gear[_gearPick].Gear.kind)) { LookAtGear(); return Ask.Nothing; }
                    UiAudio.Play(_player.TryGetComponent(out ItemSlot slot) && slot.Wear(item) ? UiAudio.Kind.Confirm : UiAudio.Kind.Denied);
                    FillAll();
                    return Ask.Nothing;
            }
        }

        /// <summary>It is one of the things that go in the item slot (D-0610).</summary>
        private bool Slotted(ToyBoxSettings.GearKind kind, out ItemSlot.Item item)
        {
            item = kind == ToyBoxSettings.GearKind.Hook ? ItemSlot.Item.Hook : ItemSlot.Item.Parachute;
            return (kind == ToyBoxSettings.GearKind.Hook || kind == ToyBoxSettings.GearKind.Parachute) && ItemSlotSettings.Load().mustEquip;
        }

        private bool InSlot(ToyBoxSettings.GearKind kind) => Slotted(kind, out ItemSlot.Item item) && _player.TryGetComponent(out ItemSlot slot) && slot.Worn == item;

        private void LookAtGear()
        {
            ToyBoxSettings.Gear g = _gear.Length > 0 ? _gear[_gearPick].Gear : null;
            if (g == null || !Found(_gearPick) || g.model == null) { UiAudio.Play(UiAudio.Kind.Denied); return; }
            LookCloser(g.model.transform, g.turn, g.bright, g.title, g.clue);
        }

        /// <summary>Which of <paramref name="n"/> places of the wall in front the mouse is over, or -1.</summary>
        private static int Over(Vector2 mouse, int n, Func<int, Rect> place)
        {
            Vector2 at = mouse - new Vector2(WallX, WallY);
            for (int i = 0; i < n; i++) if (place(i).Contains(at)) return i;
            return -1;
        }

        // ------------------------------------------------------------------ weapons

        private const float BoardX = 30f, BoardY = 60f, Cell = 64f;
        private struct Lying { public ToyBox.Thing Thing; public int X, Y, Wide, High; public bool Darts => Thing == null; }
        private readonly List<Lying> _lying = new List<Lying>();
        private readonly List<(Image edge, Image face)> _plates = new List<(Image, Image)>();
        private readonly Dictionary<Weapon, PixelStage.Model> _weaponModels = new Dictionary<Weapon, PixelStage.Model>();
        private readonly List<PixelStage.Model> _dartModels = new List<PixelStage.Model>();
        private readonly Image[] _slots = new Image[4];
        private readonly RawImage[] _slotLooks = new RawImage[4];
        private readonly TextMeshProUGUI[] _slotKeys = new TextMeshProUGUI[4];
        private RectTransform _plateHolder;
        private Image _cover, _bigOnly;
        private int _armPick, _spare;
        private Weapon _armPicked;
        private ToyBox.Thing _carried, _pressedOn;
        private int _carryX, _carryY;
        private bool _carryByMouse;
        private Vector2 _pressAt, _grab;
        private float _flash;

        private PixelStage.Model PickedModel() => _armPick >= 0 && _armPick < _lying.Count && !_lying[_armPick].Darts && _weaponModels.TryGetValue(_lying[_armPick].Thing.Weapon, out PixelStage.Model m) ? m : null;

        private void BuildWeapons(RectTransform wall)
        {
            Flat(Box(wall, "Board", BoardX - 8f, BoardY - 8f, 652f, 332f), Ink);
            for (int y = 0; y < ToyBoxSettings.High; y++) for (int x = 0; x < ToyBoxSettings.Wide; x++) Flat(Box(wall, "Square", BoardX + x * Cell, BoardY + y * Cell, 60f, 60f), Deep);
            _plateHolder = Box(wall, "Plates", BoardX, BoardY, Cell * 10f, Cell * 5f);
            Picture4(Box(wall, "Weapons", BoardX - 2f, BoardY - 2f, Cell * 10f, Cell * 5f), new Rect(0f, 0f, PixelStage.SheetWide, PixelStage.BoardHigh));
            _cover = Flat(Box(wall, "Life size half", BoardX + Cell * 5f, BoardY, Cell * 5f - 4f, Cell * 5f - 4f), Color.white);
            _cover.sprite = Hatch; _cover.type = Image.Type.Tiled; _cover.pixelsPerUnitMultiplier = 1f;
            _bigOnly = Cut(Box(_cover.rectTransform, "Words", 38f, 132f, 240f, 52f), Ink);
            Text(Box(_bigOnly.rectTransform, "Says", 0f, 0f, 240f, 52f), 16, Gold, TextAlignmentOptions.Center).text = _s.bigOnly;
            Text(Box(wall, "In hand", 698f, 52f, 140f, 24f), 16, Cream).text = _s.inHand;
            for (int i = 0; i < 4; i++)
            {
                _slots[i] = Cut(Box(wall, "Slot " + (i + 1), 698f, 88f + i * 76f, 132f, 64f), Deep);
                _slotLooks[i] = Picture4(Box(_slots[i].rectTransform, "Look", 0f, 0f, 10f, 10f), new Rect(0f, 0f, 1f, 1f));
                _slotKeys[i] = Text(Box(_slots[i].rectTransform, "Key", 10f, 4f, 24f, 24f), 16, Gold);
                _slotKeys[i].text = (i + 1).ToString();
            }
        }

        private static Rect Square(int x, int y, int wide, int high) => new Rect(BoardX + x * Cell, BoardY + y * Cell, wide * Cell - 4f, high * Cell - 4f);

        private void FillWeapons()
        {
            _lying.Clear(); _spare = 0;
            foreach (ToyBox.Thing t in _box.Things)
            {
                _lying.Add(new Lying { Thing = t, X = t.X, Y = t.Y, Wide = t.Wide, High = t.High });
                if (t.Weapon is BlasterWeapon gun && !gun.Magazine.Endless) _spare += gun.Magazine.Reserve;
            }
            _lying.Sort((a, b) => a.X / 5 != b.X / 5 ? a.X / 5 - b.X / 5 : a.Y != b.Y ? a.Y - b.Y : a.X - b.X);
            Darts();
            _armPick = Mathf.Clamp(_armPicked != null ? Mathf.Max(0, _lying.FindIndex(l => !l.Darts && l.Thing.Weapon == _armPicked)) : _armPick, 0, Mathf.Max(0, _lying.Count - 1));
            _armPicked = _lying.Count > 0 && !_lying[_armPick].Darts ? _lying[_armPick].Thing.Weapon : null;
            _cover.gameObject.SetActive(_box.IsToy);
            FillSlots();
        }

        // The bar's four, as pictures of the things where they lie on the board just now.
        private void FillSlots()
        {
            for (int i = 0; i < 4; i++)
            {
                bool has = _bar != null && i < _bar.Items.Count, reach = _bar != null && i < _bar.Usable;
                Rect px = default; bool picture = false;
                if (has && _bar.Items[i].Weapon != null) { ToyBox.Thing t = _box.Of(_bar.Items[i].Weapon); if (t != null && _weaponModels.ContainsKey(t.Weapon)) { px = new Rect((t == _carried ? _carryX : t.X) * 16, (t == _carried ? _carryY : t.Y) * 16, t.Wide * 16, t.High * 16); picture = true; } }
                else if (has && _bar.Items[i].Tool == Torch()) for (int g = 0; g < _gear.Length; g++) if (_gear[g].Gear.kind == ToyBoxSettings.GearKind.Flashlight && GearModel(g) != null) { px = GearPx(g); picture = true; }
                _slotLooks[i].enabled = picture;
                if (picture)
                {
                    float by = Mathf.Min(3f, 112f / px.width, 56f / px.height); Vector2 size = px.size * by;
                    _slotLooks[i].uvRect = Uv(px); _slotLooks[i].rectTransform.sizeDelta = size; _slotLooks[i].rectTransform.anchoredPosition = new Vector2((132f - size.x) * 0.5f + 6f, -(64f - size.y) * 0.5f);
                    _slotLooks[i].color = _bar.CanUse(i) ? Color.white : new Color(1f, 1f, 1f, 0.35f);
                }
                _slots[i].color = !reach ? Darker : has && _bar.IsInHand(i) ? Lit : Deep;
                _slotKeys[i].color = reach ? Gold : Soft;
            }
        }

        // The spare darts of all guns, as boxes in what squares are left: they give way to anything.
        private void Darts()
        {
            foreach (PixelStage.Model m in _dartModels) _pixels.Remove(m);
            _dartModels.Clear();
            int boxes = _spare <= 0 || _s.dartModel == null ? 0 : Mathf.Clamp(Mathf.CeilToInt(_spare / 80f), 1, 3);
            for (int half = 0; half < 2 && boxes > 0; half++)
                for (int y = ToyBoxSettings.High - 1; y >= 0 && boxes > 0; y--)
                    for (int x = half * 5 + 4; x >= half * 5 && boxes > 0; x--)
                    {
                        if (_lying.Exists(l => x >= l.X && x < l.X + l.Wide && y >= l.Y && y < l.Y + l.High)) continue;
                        _lying.Add(new Lying { X = x, Y = y, Wide = 1, High = 1 }); boxes--;
                        _dartModels.Add(_pixels.Put(_s.dartModel.transform, new Rect(x * 16, y * 16, 16, 16), Vector3.zero, 1.5f));
                    }
        }

        private void PlaceWeapons(float dt)
        {
            _flash = Mathf.Max(0f, _flash - dt);
            int n = _lying.Count + (_carried != null ? 1 : 0);
            while (_plates.Count < n) { Image edge = Flat(Box(_plateHolder, "Plate", 0f, 0f, 10f, 10f), Cream); _plates.Add((edge, Flat(Box(edge.rectTransform, "Face", 0f, 0f, 10f, 10f), Plate))); }
            for (int i = 0; i < _plates.Count; i++)
            {
                (Image edge, Image face) = _plates[i];
                bool shown = i < n;
                if (edge.gameObject.activeSelf != shown) edge.gameObject.SetActive(shown);
                if (!shown) continue;
                bool ghost = i == _lying.Count;
                Lying l = ghost ? new Lying { Thing = _carried, X = _carryX, Y = _carryY, Wide = _carried.Wide, High = _carried.High } : _lying[i];
                bool picked = !ghost && i == _armPick && _carried == null, fits = ghost && _box.Fits(_carried, _carryX, _carryY);
                float w = l.Wide * Cell - 4f, h = l.High * Cell - 4f, rim = picked || ghost ? 4f : 0f;
                edge.rectTransform.anchoredPosition = new Vector2(l.X * Cell, -l.Y * Cell); edge.rectTransform.sizeDelta = new Vector2(w, h);
                face.rectTransform.anchoredPosition = new Vector2(rim, -rim); face.rectTransform.sizeDelta = new Vector2(w - rim * 2f, h - rim * 2f);
                edge.color = ghost ? (fits ? Cyan : No) : _flash > 0f && picked ? No : Cream;
                face.color = ghost ? (fits ? Hex(0x1F7C8C) : Hex(0x7A1F3C)) : picked ? Purple : _carried != null && l.Thing == _carried ? Fill : l.Darts ? Deep : Plate;
            }
        }

        private void WeaponWords()
        {
            if (_lying.Count == 0) { Say("", _s.noWeapons, false, true, ""); return; }
            Lying l = _lying[_armPick];
            if (_carried != null) { Say(_carried.Weapon.DisplayName.ToUpperInvariant(), With(_s.squares, _carried.Wide, _carried.High), false, false, Key("ARROWS", "STICK") + "  " + _s.move + "   -   " + Key("ENTER", "A") + "  " + _s.setDown + "   -   "); return; }
            if (l.Darts) { Say("DARTS", With(_s.dartBox, _spare), false, true, ""); return; }
            Weapon w = l.Thing.Weapon; string words = With(_s.squares, l.Wide, l.High);
            if (w is BlasterWeapon gun && !gun.Magazine.Endless) words += With(_s.rounds, gun.Magazine.Rounds, gun.Magazine.Reserve);
            words += !l.Thing.Big ? _s.toyCan : _box.IsToy ? _s.toyCannot : _s.onlyBig;
            bool held = _bar != null && _bar.IsInHand(_bar.SlotOf(w));
            Say(w.DisplayName.ToUpperInvariant(), words, true, true, Key("ENTER", "A") + "  " + (held ? _s.putAway : _s.putInHand) + "   -   " + Key("X", "X") + "  " + _s.move + "   -   ");
        }

        private Ask ActWeapons(Hands h)
        {
            if (h.Shift && _carried == null) return Ask.Shift;
            Vector2 at = h.Mouse - new Vector2(WallX + BoardX, WallY + BoardY);
            if (_carried != null) { Carry(h, at); return Ask.Nothing; }
            int over = -1;
            for (int i = 0; i < _lying.Count; i++) if (Square(_lying[i].X, _lying[i].Y, _lying[i].Wide, _lying[i].High).Contains(at + new Vector2(BoardX, BoardY))) over = i;
            if ((h.MouseMoved || h.Pressed) && over >= 0 && !h.Held) PickArm(over);
            if (h.Pressed)
            {
                _pressedOn = null;
                for (int i = 0; i < 4; i++) if (new Rect(WallX + 698f, WallY + 88f + i * 76f, 132f, 64f).Contains(h.Mouse)) { InHand(i); return Ask.Nothing; }
                if (over >= 0) { PickArm(over); if (!_lying[over].Darts) { _pressedOn = _lying[over].Thing; _pressAt = h.Mouse; _grab = at - new Vector2(_lying[over].X, _lying[over].Y) * Cell; } }
            }
            if (_pressedOn != null && h.Held && (h.Mouse - _pressAt).sqrMagnitude > 144f) { Lift(_pressedOn, true); _pressedOn = null; Carry(h, at); return Ask.Nothing; }
            if (_pressedOn != null && h.Released) { _pressedOn = null; InHand(-1); return Ask.Nothing; }
            if (h.X != 0 || h.Y != 0) Step(h.X, h.Y);
            if (_lying.Count == 0) { if (h.Ok) UiAudio.Play(UiAudio.Kind.Denied); return Ask.Nothing; }
            if (h.Slot > 0) InHand(h.Slot - 1);
            else if (h.Ok) InHand(-1);
            else if (h.Look) LookAtWeapon();
            else if (h.Carry && !_lying[_armPick].Darts) Lift(_lying[_armPick].Thing, false);
            else if (h.Drop && !_lying[_armPick].Darts) { Weapon gone = _lying[_armPick].Thing.Weapon; _armPicked = null; _player.GetComponent<WeaponHolder>().LeaveHere(gone); UiAudio.Play(UiAudio.Kind.Back); }
            return Ask.Nothing;
        }

        private void PickArm(int i)
        {
            if (i == _armPick || i < 0 || i >= _lying.Count) return;
            _armPick = i; _armPicked = _lying[i].Darts ? null : _lying[i].Thing.Weapon;
            UiAudio.Play(UiAudio.Kind.Move);
            WeaponWords();
        }

        // To the nearest thing that way.
        private void Step(int x, int y)
        {
            if (_lying.Count == 0) return;
            Lying from = _lying[_armPick]; Vector2 a = new Vector2(from.X + from.Wide * 0.5f, from.Y + from.High * 0.5f); int best = -1; float bestFar = float.MaxValue;
            for (int i = 0; i < _lying.Count; i++)
            {
                if (i == _armPick) continue;
                Vector2 gap = new Vector2(_lying[i].X + _lying[i].Wide * 0.5f, _lying[i].Y + _lying[i].High * 0.5f) - a;
                float ahead = gap.x * x + gap.y * y, aside = Mathf.Abs(gap.x * y) + Mathf.Abs(gap.y * x);
                if (ahead < 0.4f) continue;
                float far = ahead + aside * 2.2f;
                if (far < bestFar) { bestFar = far; best = i; }
            }
            if (best >= 0) PickArm(best);
        }

        private void InHand(int slot)
        {
            if (_lying.Count == 0 || _lying[_armPick].Darts) { UiAudio.Play(UiAudio.Kind.Denied); return; }
            Weapon w = _lying[_armPick].Thing.Weapon; int has = _bar.SlotOf(w);
            bool done = has >= 0 && _bar.IsInHand(has) && (slot < 0 || slot == has) ? _bar.Toggle(has) : _box.PutInHand(w, slot);
            if (!done) _flash = 0.3f;
            UiAudio.Play(done ? UiAudio.Kind.Confirm : UiAudio.Kind.Denied);
            FillAll();
        }

        private void LookAtWeapon()
        {
            if (_lying.Count == 0) return;
            Lying l = _lying[_armPick];
            if (l.Darts) { if (_s.dartModel != null) LookCloser(_s.dartModel.transform, Vector3.zero, 1.5f, "DARTS", ""); return; }
            LookCloser(l.Thing.Weapon.transform, l.Thing.Arm.turn, l.Thing.Arm.bright, l.Thing.Weapon.DisplayName.ToUpperInvariant(), l.Thing.Arm.clue);
        }

        // ---- moving a thing

        private void Lift(ToyBox.Thing thing, bool byMouse)
        {
            if (_box.IsToy && thing.Big) { _flash = 0.3f; UiAudio.Play(UiAudio.Kind.Denied); return; }
            _carried = thing; _carryX = thing.X; _carryY = thing.Y; _carryByMouse = byMouse;
            UiAudio.Play(UiAudio.Kind.Select);
            WeaponWords();
        }

        private void Carry(Hands h, Vector2 at)
        {
            int x = _carryX, y = _carryY;
            if (_carryByMouse) { x = Mathf.RoundToInt((at.x - _grab.x) / Cell); y = Mathf.RoundToInt((at.y - _grab.y) / Cell); }
            else { x += h.X; y += h.Y; }
            x = Mathf.Clamp(x, 0, (_box.IsToy ? ToyBoxSettings.ToyWide : ToyBoxSettings.Wide) - _carried.Wide); y = Mathf.Clamp(y, 0, ToyBoxSettings.High - _carried.High);
            if (x != _carryX || y != _carryY)
            {
                _carryX = x; _carryY = y;
                UiAudio.Play(UiAudio.Kind.Move);
                if (_weaponModels.TryGetValue(_carried.Weapon, out PixelStage.Model m)) _pixels.Slide(m, new Rect(x * 16, y * 16, _carried.Wide * 16, _carried.High * 16), false);
                FillSlots();
            }
            if (!(_carryByMouse ? h.Released || !h.Held : h.Ok || h.Carry)) return;
            ToyBox.Thing thing = _carried;
            if (_box.Fits(thing, _carryX, _carryY)) { x = _carryX; y = _carryY; _carried = null; _box.Move(thing, x, y); UiAudio.Play(UiAudio.Kind.Confirm); }
            else if (_carryByMouse) PutBack();
            else UiAudio.Play(UiAudio.Kind.Denied);
            if (_carried == null) { Models(); FillAll(); }
        }

        private void PutBack()
        {
            if (_carried == null) return;
            _carried = null;
            UiAudio.Play(UiAudio.Kind.Back);
            Models(); FillAll();
        }

        // ------------------------------------------------------------------ his 3D map

        private const float MapX = 26f, MapY = 22f, MapWide = 808f, MapHigh = 396f;
        private Func<HouseDollhouse> _map;
        private HouseDollhouse _house;
        private RawImage _mapLook;
        private TextMeshProUGUI _mapNone;
        private readonly List<(RectTransform chip, TextMeshProUGUI words)> _rooms = new List<(RectTransform, TextMeshProUGUI)>();
        private readonly List<WarpPoint> _flags = new List<WarpPoint>();
        private float _mapYaw = 28f, _mapYawTo = 28f, _mapPitch = 48f, _mapPitchTo = 48f, _mapFar, _mapFarTo, _mapStill;
        private Vector3 _mapAt, _mapAtTo;
        private Vector2 _mapPress;
        private readonly Vector2[] _nameAt = new Vector2[14], _nameTo = new Vector2[14], _nameAside = new Vector2[14];   // where a room's name belongs, where it finds room, how far it has gone aside

        private void BuildMap(RectTransform wall)
        {
            RectTransform at = Box(wall, "Map", MapX, MapY, MapWide, MapHigh);
            _mapLook = at.gameObject.AddComponent<RawImage>(); _mapLook.raycastTarget = false;
            for (int i = 0; i < 14; i++)
            {
                RectTransform chip = Box(at, "Room", 0f, 0f, 10f, 28f); chip.pivot = new Vector2(0.5f, 0.5f);
                Cut(chip, new Color(Ink.r, Ink.g, Ink.b, 0.82f));
                TextMeshProUGUI words = Text(BuildUiKit.Fill("Words", chip), 16, Cream, TextAlignmentOptions.Center); words.gameObject.layer = Layer;
                chip.gameObject.SetActive(false);
                _rooms.Add((chip, words));
            }
            _mapNone = Text(Box(wall, "No map", 60f, 160f, 740f, 120f), 24, Dark, TextAlignmentOptions.Center); _mapNone.textWrappingMode = TextWrappingModes.Normal;
        }

        private void EnterMap()
        {
            _house = HouseMapState.Owned && _map != null ? _map() : null;
            if (_house == null) return;
            _house.FitTexture(Mathf.RoundToInt(MapWide * _scale), Mathf.RoundToInt(MapHigh * _scale));
            _house.Open(false, _player.transform, FlatZone.Current);
            WarpTravel.Raised(_flags);
            Storey(_house.FloorOf(_player.transform.position), false);
            _mapFar = _mapFarTo; _mapStill = 9f;
        }

        // The wall comes to the front: now the rooms visited since the last look open their boxes, as on the big map.
        private void LookAtMap()
        {
            if (_house == null) return;
            Storey(_house.Floor, true);
            _mapFar = _mapFarTo * 1.5f; _mapStill = 0f;
        }

        private void LeaveMap() { if (_house != null) _house.Close(); _house = null; if (_mapLook != null) _mapLook.texture = null; }

        private void Storey(int floor, bool reveal)
        {
            floor = Mathf.Clamp(floor, 0, _house.FloorCount - 1);
            _house.ShowFloor(floor, reveal);
            for (int i = 0; i < _nameAside.Length; i++) _nameAside[i] = Vector2.zero;
            Bounds b = _house.FloorBounds(floor);
            _mapAtTo = new Vector3(b.center.x, b.min.y, b.center.z); _mapAt = new Vector3(_mapAtTo.x, _mapAtTo.y, _mapAtTo.z);
            // far enough for all of it, whichever way it is turned
            float round = new Vector2(b.extents.x, b.extents.z).magnitude, slope = Mathf.Tan((_house.Camera != null ? _house.Camera.fieldOfView : 40f) * 0.5f * Mathf.Deg2Rad);
            _mapFarTo = Mathf.Max(round * 0.8f / slope, round / (slope * MapWide / MapHigh)) + round * 0.45f;
        }

        private void FillMap()
        {
            _mapLook.enabled = _house != null;
            _mapNone.text = _house != null ? "" : HouseMapState.Owned ? _s.mapElsewhere : Missing(ToyBoxSettings.GearKind.Map);
        }

        private string Missing(ToyBoxSettings.GearKind kind) { foreach (ToyBoxSettings.Gear g in _s.gear) if (g != null && g.kind == kind) return g.missing; return _s.unknown; }

        private void MapWords()
        {
            if (_house == null) { Say(HouseMapState.Owned ? _s.sides[(int)Side.Map] : _s.unknown, "", false, false, ""); return; }
            Say(_house.FloorName(_house.Floor).ToUpperInvariant(), _s.mapWords, false, false, (_house.FloorCount > 1 ? Key("UP / DOWN", "UP / DOWN") + "  " + _s.otherFloor + "   -   " : "") + Key("ENTER", "A") + "  " + _s.openMap + "   -   ");
        }

        private Ask ActMap(Hands h, float dt)
        {
            if (_house == null) { if (h.Ok) UiAudio.Play(UiAudio.Kind.Denied); return Ask.Nothing; }
            bool on = new Rect(WallX + MapX, WallY + MapY, MapWide, MapHigh).Contains(h.Mouse);
            _mapStill += dt;
            if (h.Pressed) _mapPress = on ? h.Mouse : new Vector2(-9999f, 0f);
            if (h.Held && _mapPress.x > -9000f) { _mapYawTo += h.Drag.x * 0.35f; _mapPitchTo += h.Drag.y * 0.25f; if (h.Drag.sqrMagnitude > 0.1f) _mapStill = 0f; }
            if (h.Stick != Vector2.zero) { _mapYawTo += h.Stick.x * 130f * dt; _mapPitchTo -= h.Stick.y * 70f * dt; _mapStill = 0f; }
            if (h.X != 0) { _mapYawTo -= h.X * 22f; _mapStill = 0f; }
            if (h.Wheel != 0f) _mapFarTo = Mathf.Clamp(_mapFarTo * Mathf.Pow(0.88f, h.Wheel), 180f, 3200f);
            if (_mapStill > 2.5f) _mapYawTo += 5f * dt;   // left alone it turns by itself
            _mapPitchTo = Mathf.Clamp(_mapPitchTo, 26f, 80f);
            if (h.Y != 0 && _house.FloorCount > 1)
            {
                int was = _house.Floor; Storey(was + h.Y, true);
                if (_house.Floor != was) { UiAudio.Play(UiAudio.Kind.Select); _mapFar = _mapFarTo * 1.25f; MapWords(); }
            }
            if (h.Ok || (h.Released && on && (h.Mouse - _mapPress).sqrMagnitude < 64f)) return Ask.Map;
            return Ask.Nothing;
        }

        private void PlaceMap(float dt)
        {
            if (_house == null) return;
            bool shown = _walls[(int)Side.Map].gameObject.activeSelf;
            if (_house.Camera != null && _house.Camera.enabled != shown) _house.Camera.enabled = shown;
            if (!shown) return;
            if (_side != Side.Map) _mapYawTo += 5f * dt;
            float share = 1f - Mathf.Exp(-9f * dt);
            _mapYaw = Mathf.Lerp(_mapYaw, _mapYawTo, share); _mapPitch = Mathf.Lerp(_mapPitch, _mapPitchTo, share); _mapFar = Mathf.Lerp(_mapFar, _mapFarTo, share); _mapAt = Vector3.Lerp(_mapAt, _mapAtTo, share);
            _house.FitTexture(Mathf.RoundToInt(MapWide * _scale), Mathf.RoundToInt(MapHigh * _scale));
            _house.SetView(_mapAt, _mapYaw, _mapPitch, _mapFar);
            _house.Draw(_flags, null, true, _player.transform.position, _player.transform.forward);
            if (_mapLook.texture != _house.Texture) _mapLook.texture = _house.Texture;
            int n = 0;
            foreach (HouseDollhouse.RoomModel room in _house.Rooms)
            {
                if (room.Floor != _house.Floor || room.Room == null || room.Covered || n >= _rooms.Count) continue;
                Bounds b = room.Room.Box; bool seen = room.Reveal > 0.5f;
                if (!_house.Project(new Vector3(b.center.x, room.Room.FloorY + (seen ? 8f : 54f), b.center.z), out Vector2 at) || at.x < 0f || at.x > 1f || at.y < 0f || at.y > 1f) continue;
                bool here = room.Room.Contains(_player.transform.position + Vector3.up);
                Chip(n, seen ? room.Room.Title.ToUpperInvariant() + (here ? ": YOU" : "") : "?", here ? Gold : seen ? Cream : Soft);
                _nameAt[n] = new Vector2(at.x * MapWide, (at.y - 1f) * MapHigh);
                n++;
            }
            MakeWay(n, dt);
            for (int i = n; i < _rooms.Count; i++) if (_rooms[i].chip.gameObject.activeSelf) _rooms[i].chip.gameObject.SetActive(false);
        }

        private void Chip(int i, string words, Color colour)
        {
            (RectTransform chip, TextMeshProUGUI text) = _rooms[i];
            if (text.text != words) { text.text = words; chip.sizeDelta = new Vector2(PixelKit.Wide(text, words) + 20f, 28f); }
            text.color = colour;
            if (!chip.gameObject.activeSelf) chip.gameObject.SetActive(true);
        }

        // Names that would lie over each other make way. Where they go is worked out afresh from where the rooms are now,
        // so none stays in another's place while the map turns; they only slide there.
        private void MakeWay(int n, float dt)
        {
            for (int i = 0; i < n; i++) _nameTo[i] = OnMap(i, _nameAt[i]);
            for (int pass = 0; pass < 30; pass++)
            {
                bool clear = true;
                for (int i = 0; i < n; i++)
                    for (int j = i + 1; j < n; j++)
                    {
                        Vector2 off = _nameTo[i] - _nameTo[j], need = (_rooms[i].chip.sizeDelta + _rooms[j].chip.sizeDelta) * 0.5f + new Vector2(4f, 3f), order = _nameAt[i] - _nameAt[j];
                        if (Mathf.Abs(off.x) > need.x - 0.05f || Mathf.Abs(off.y) > need.y - 0.05f) continue;
                        clear = false;
                        float sideX = order.x < 0f ? -1f : 1f, sideY = order.y < 0f ? -1f : 1f, x = need.x - sideX * off.x, y = need.y - sideY * off.y;
                        Vector2 push = x < y ? new Vector2(sideX * x, 0f) : new Vector2(0f, sideY * y);
                        _nameTo[i] = OnMap(i, _nameTo[i] + push * 0.5f); _nameTo[j] = OnMap(j, _nameTo[j] - push * 0.5f);
                    }
                if (clear) break;
            }
            float share = 1f - Mathf.Exp(-9f * dt);
            for (int i = 0; i < n; i++)
            {
                _nameAside[i] = Vector2.Lerp(_nameAside[i], _nameTo[i] - _nameAt[i], share);
                _rooms[i].chip.anchoredPosition = OnMap(i, _nameAt[i] + _nameAside[i]);
            }
        }

        private Vector2 OnMap(int i, Vector2 at)
        {
            float half = _rooms[i].chip.sizeDelta.x * 0.5f + 4f;   // all of the name on the map
            return new Vector2(Mathf.Clamp(at.x, half, MapWide - half), Mathf.Clamp(at.y, 18f - MapHigh, -18f));
        }

        // ------------------------------------------------------------------ stickers

        private const float StickerHigh = 122f;
        private sealed class Sticker { public Image Plate, Star; public TextMeshProUGUI Name; }
        private readonly Sticker[] _stickers = new Sticker[12];
        private readonly List<(int zone, int from, int count)> _pages = new List<(int, int, int)>();
        private int _page, _starPick;

        private static Rect StickerAt(int i) => new Rect(30f + i % 4 * (PlateWide + 14f), 26f + i / 4 * (StickerHigh + 11f), PlateWide, StickerHigh);

        private void BuildStickers(RectTransform wall)
        {
            for (int i = 0; i < 12; i++)
            {
                Rect at = StickerAt(i); var s = _stickers[i] = new Sticker { Plate = Cut(Box(wall, "Sticker", at.x, at.y, at.width, at.height), Deep) };
                s.Star = Box(s.Plate.rectTransform, "Star", (PlateWide - 48f) * 0.5f, 12f, 48f, 48f).gameObject.AddComponent<Image>(); s.Star.sprite = Star; s.Star.raycastTarget = false;
                s.Name = Text(Box(s.Plate.rectTransform, "Name", 8f, 64f, PlateWide - 16f, 50f), 16, Cream, TextAlignmentOptions.Center);
                s.Name.textWrappingMode = TextWrappingModes.Normal; s.Name.overflowMode = TextOverflowModes.Truncate; s.Name.characterSpacing = -6f;
            }
        }

        // Room by room, twelve to a page; it opens on the room the player is in.
        private void EnterStickers()
        {
            _pages.Clear(); int here = 0;
            foreach (int zone in Objectives.ZoneOrder)
            {
                int n = Objectives.ZoneStars(zone).Count;
                if (zone == Objectives.CurrentZone && n > 0) here = _pages.Count;
                for (int from = 0; from < n; from += 12) _pages.Add((zone, from, Mathf.Min(12, n - from)));
            }
            _page = here; _starPick = 0;
        }

        private int StarOn(int i) { (int zone, int from, int count) = _pages[_page]; return i >= 0 && i < count ? Objectives.ZoneStars(zone)[from + i] : -1; }

        private void FillStickers()
        {
            for (int i = 0; i < 12; i++)
            {
                int star = _pages.Count > 0 ? StarOn(i) : -1; Sticker s = _stickers[i];
                s.Plate.gameObject.SetActive(star >= 0);
                if (star < 0) continue;
                bool got = Objectives.StarHeldAt(star), known = got || Objectives.ZoneVisited(_pages[_page].zone), picked = i == _starPick && _side == Side.Stickers;
                s.Plate.color = picked ? Lit : got ? Deep : Dark;
                s.Star.color = got ? Gold : Darker;
                s.Name.text = known && Objectives.StarAt(star) != null ? Objectives.StarAt(star).title : _s.unknown;
                s.Name.color = got ? Cream : Soft;
            }
        }

        private void StickerWords()
        {
            if (_pages.Count == 0) { Say("", "", false, false, ""); return; }
            int zone = _pages[_page].zone, star = StarOn(_starPick), held = Objectives.ZoneStarCount(zone, out int total);
            bool got = Objectives.StarHeldAt(star), known = got || Objectives.ZoneVisited(zone);
            ChartZone z = Objectives.ZoneAt(zone); string room = z == null ? "" : (string.IsNullOrWhiteSpace(z.title) ? z.room : z.title).ToUpperInvariant();
            Say(known && Objectives.StarAt(star) != null ? Objectives.StarAt(star).title.ToUpperInvariant() : _s.unknown,
                (got ? _s.starGot : known ? _s.starOut : _s.starHidden) + "  " + With(_s.starsIn, room, held, total) + ".  " + With(_s.starsAll, Objectives.StarCount, Objectives.StarTotal) + ".", false, false,
                _pages.Count > 1 ? Key("UP / DOWN", "UP / DOWN") + "  " + _s.otherRoom + "  " + (_page + 1) + " / " + _pages.Count + "   -   " : "");
        }

        private Ask ActStickers(Hands h)
        {
            if (_pages.Count == 0) return Ask.Nothing;
            int page = _page, pick = _starPick, count = _pages[_page].count, over = Over(h.Mouse, count, StickerAt);
            if ((h.MouseMoved || h.Pressed) && over >= 0) pick = over;
            if (h.X != 0) { pick += h.X; if (pick < 0) { page--; pick = 99; } else if (pick >= count) { page++; pick = 0; } }
            if (h.Y != 0) { pick += h.Y * 4; if (pick < 0) { page--; pick = 99; } else if (pick >= count) { if (pick / 4 > (count - 1) / 4) { page++; pick = 0; } else pick = count - 1; } }
            if (h.Wheel != 0f) { page -= (int)h.Wheel; pick = 0; }
            page = (page + _pages.Count) % _pages.Count;
            pick = Mathf.Clamp(pick, 0, _pages[page].count - 1);
            if (page == _page && pick == _starPick) return Ask.Nothing;
            UiAudio.Play(page != _page ? UiAudio.Kind.Select : UiAudio.Kind.Move);
            _page = page; _starPick = pick;
            FillStickers(); StickerWords();
            return Ask.Nothing;
        }
    }
}
