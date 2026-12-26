using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShiftJam
{
    /// <summary>The options on the inside of the lid (D-0612): pages of rows. The rows and their words are ToyBoxSettings', what they do is
    /// PlayerOptionRows'. Q and E turn the pages here, Esc goes back to the lid.</summary>
    public sealed partial class ToyBoxView
    {
        private const int Blocks = 10;
        private const float BlockX = 532f, BlockStep = 20f;
        private sealed class Row { public Image Plate; public TextMeshProUGUI Title, Value, Less, More; public readonly Image[] Bar = new Image[Blocks]; }
        private Row[] _rows = new Row[0];
        private (Image plate, TextMeshProUGUI words)[] _tabs = new (Image, TextMeshProUGUI)[0];
        private GameObject _optionPage;
        private int _optPage = -1, _optPick;

        private bool InOptions => _optPage >= 0 && _side == Side.Paused;
        private static Rect TabAt(int i) => new Rect(28f + i * 162f, 24f, 154f, 44f);
        private static Rect RowAt(int i) => new Rect(28f, 88f + i * 47f, 804f, 42f);

        private void BuildOptions(RectTransform wall)
        {
            RectTransform page = Box(wall, "Options page", 0f, 0f, WallWide, WallHigh);
            _optionPage = page.gameObject;
            _tabs = new (Image, TextMeshProUGUI)[Mathf.Min(5, _s.options.Length)];
            for (int i = 0; i < _tabs.Length; i++)
            {
                Rect at = TabAt(i); Image plate = Cut(Box(page, "Tab", at.x, at.y, at.width, at.height), Ink);
                _tabs[i] = (plate, Text(Box(plate.rectTransform, "Words", 0f, 0f, at.width, at.height), 16, Cream, TextAlignmentOptions.Center));
            }
            int most = 0; foreach (ToyBoxSettings.OptionPage p in _s.options) most = Mathf.Max(most, p.rows.Length);
            _rows = new Row[Mathf.Min(7, most)];
            for (int i = 0; i < _rows.Length; i++)
            {
                Rect at = RowAt(i); var r = _rows[i] = new Row { Plate = Cut(Box(page, "Row", at.x, at.y, at.width, at.height), Card) };
                RectTransform on = r.Plate.rectTransform;
                r.Title = Text(Box(on, "Title", 20f, 0f, 380f, 42f), 16, Ink);
                r.Value = Text(Box(on, "Value", 528f, 0f, 208f, 42f), 16, Teal, TextAlignmentOptions.Center);
                r.Less = Text(Box(on, "Less", 484f, 0f, 44f, 42f), 24, BerryDark, TextAlignmentOptions.Center); r.Less.text = "<";
                r.More = Text(Box(on, "More", 738f, 0f, 44f, 42f), 24, BerryDark, TextAlignmentOptions.Center); r.More.text = ">";
                r.Less.richText = r.More.richText = false;
                for (int b = 0; b < Blocks; b++) r.Bar[b] = Flat(Box(on, "Block", BlockX + b * BlockStep, 12f, 16f, 18f), Tan);
            }
            _optionPage.SetActive(false);
        }

        private ToyBoxSettings.OptionRow[] PageRows => _s.options[_optPage].rows;

        private void EnterOptions()
        {
            if (_s.options.Length == 0) { UiAudio.Play(UiAudio.Kind.Denied); return; }
            PlayerOptionRows.Begin();
            _optPage = 0; _optPick = 0;
            UiAudio.Play(UiAudio.Kind.Click);
            FillAll();
        }

        private void LeaveOptions() { _optPage = -1; UiAudio.Play(UiAudio.Kind.Back); FillAll(); }

        private void TurnPage(int way) => ToPage((_optPage + way + _tabs.Length) % _tabs.Length);
        private void ToPage(int page) { _optPage = page; _optPick = 0; UiAudio.Play(UiAudio.Kind.Move); FillAll(); }

        private void FillOptions()
        {
            for (int i = 0; i < _tabs.Length; i++) { bool on = i == _optPage; _tabs[i].plate.color = on ? Gold : Ink; _tabs[i].words.color = on ? Ink : Cream; _tabs[i].words.text = _s.options[i].title; }
            for (int i = 0; i < _rows.Length; i++)
            {
                Row r = _rows[i]; bool there = i < PageRows.Length;
                r.Plate.gameObject.SetActive(there);
                if (!there) continue;
                ToyBoxSettings.OptionRow row = PageRows[i];
                bool on = i == _optPick, bar = PlayerOptionRows.IsBar(row.what), opens = PlayerOptionRows.Opens(row.what), usable = PlayerOptionRows.Usable(row.what);
                r.Plate.color = on ? Gold : Card;
                r.Title.text = row.title;
                r.Value.text = PlayerOptionRows.Value(row);
                r.Value.color = on ? Ink : Teal;
                r.Value.rectTransform.anchoredPosition = new Vector2(bar ? 390f : 528f, 0f); r.Value.rectTransform.sizeDelta = new Vector2(bar ? 84f : 208f, 42f);
                r.Value.alignment = bar ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.Center;
                r.Less.gameObject.SetActive(!opens && usable); r.More.gameObject.SetActive(!opens && usable);
                int lit = Mathf.RoundToInt(PlayerOptionRows.Share(row.what) * Blocks);
                for (int b = 0; b < Blocks; b++) { r.Bar[b].gameObject.SetActive(bar); r.Bar[b].color = b < lit ? Teal : Tan; }
            }
        }

        private void OptionWords()
        {
            ToyBoxSettings.OptionRow row = PageRows[_optPick];
            bool opens = PlayerOptionRows.Opens(row.what), usable = PlayerOptionRows.Usable(row.what);
            Say(row.title, row.words + (PlayerOptionRows.BuiltOnly(row.what) ? _s.builtOnly : ""), false, false,
                opens || !usable ? "" : Key("LEFT / RIGHT", "LEFT / RIGHT") + "  " + _s.change + "   -   ", !usable ? "" : opens ? _s.show : _s.change);
        }

        private Ask ActOptions(Hands h)
        {
            int rows = PageRows.Length;
            if (h.Pressed) { int tab = Over(h.Mouse, _tabs.Length, TabAt); if (tab >= 0) { if (tab != _optPage) ToPage(tab); return Ask.Nothing; } }
            if (rows == 0) return Ask.Nothing;
            int over = Over(h.Mouse, rows, RowAt), to = _optPick;
            if ((h.MouseMoved || h.Pressed) && over >= 0) to = over;
            if (h.Y != 0) to = (_optPick + h.Y + rows) % rows;
            if (to != _optPick) { _optPick = to; UiAudio.Play(UiAudio.Kind.Move); FillOptions(); OptionWords(); }
            ToyBoxSettings.Option what = PageRows[_optPick].what;
            if (PlayerOptionRows.Opens(what))
            {
                if (h.Ok || (h.Pressed && over >= 0)) { UiAudio.Play(UiAudio.Kind.Click); CreditsRoll.Show(false); }
                return Ask.Nothing;
            }
            int step = h.X != 0 ? h.X : h.Ok ? 1 : 0;
            if (h.Pressed && over >= 0)
            {
                float x = h.Mouse.x - WallX - RowAt(over).x;
                if (PlayerOptionRows.IsBar(what) && x >= BlockX && x < BlockX + Blocks * BlockStep)
                {
                    PlayerOptionRows.SetShare(what, (Mathf.Floor((x - BlockX) / BlockStep) + 1f) / Blocks);
                    UiAudio.Play(UiAudio.Kind.Select); FillOptions();
                    return Ask.Nothing;
                }
                step = x >= 484f && x < BlockX ? -1 : x >= BlockX ? 1 : 0;
            }
            if (step == 0) return Ask.Nothing;
            UiAudio.Play(PlayerOptionRows.Step(what, step) ? UiAudio.Kind.Select : UiAudio.Kind.Denied);
            FillOptions();
            return Ask.Nothing;
        }
    }
}
