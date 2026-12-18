using UnityEngine;

namespace ShiftJam
{
    /// <summary>A small picture drawn dot by dot, for the games on the family computer (D-0424): 160 x 120, the top left corner
    /// is 0, 0. Games only draw into it; <see cref="PixelDisplay"/> shows it.</summary>
    public sealed class PixelScreen
    {
        public const int Width = 160, Height = 120;
        public readonly Color32[] Dots = new Color32[Width * Height];   // rows from the bottom up, as a texture has them

        public static readonly Color32 Night = new Color32(7, 19, 24, 255), Ink = new Color32(188, 245, 226, 255), Mint = new Color32(93, 245, 181, 255),
            Amber = new Color32(255, 184, 105, 255), Dim = new Color32(60, 104, 104, 255), Rose = new Color32(255, 110, 130, 255),
            Sky = new Color32(110, 190, 255, 255), Gold = new Color32(255, 225, 90, 255), Lilac = new Color32(190, 150, 255, 255);

        public void Clear(Color32 c) { for (int i = 0; i < Dots.Length; i++) Dots[i] = c; }

        public void Dot(int x, int y, Color32 c) { if (x >= 0 && x < Width && y >= 0 && y < Height) Dots[(Height - 1 - y) * Width + x] = c; }

        public void Box(int x, int y, int w, int h, Color32 c)
        {
            int x1 = Mathf.Min(Width, x + w), y1 = Mathf.Min(Height, y + h);
            for (int py = Mathf.Max(0, y); py < y1; py++)
            {
                int row = (Height - 1 - py) * Width;
                for (int px = Mathf.Max(0, x); px < x1; px++) Dots[row + px] = c;
            }
        }

        public void Frame(int x, int y, int w, int h, Color32 c) { Box(x, y, w, 1, c); Box(x, y + h - 1, w, 1, c); Box(x, y, 1, h, c); Box(x + w - 1, y, 1, h, c); }

        /// <summary>A picture of '#' dots, one string a row.</summary>
        public void Sprite(string[] rows, int x, int y, Color32 c)
        {
            for (int r = 0; r < rows.Length; r++)
                for (int k = 0; k < rows[r].Length; k++)
                    if (rows[r][k] == '#') Dot(x + k, y + r, c);
        }

        // ------------------------------------------------------------------------------------------------ letters, 3 x 5

        // each letter is five rows of three dots, read as one 15 bit number
        private static readonly int[] Font = MakeFont();
        private static int[] MakeFont()
        {
            var f = new int[128];
            string[] all =
            {
                "A010101111101101", "B110101110101110", "C011100100100011", "D110101101101110", "E111100110100111", "F111100110100100",
                "G011100101101011", "H101101111101101", "I111010010010111", "J001001001101010", "K101101110101101", "L100100100100111",
                "M101111111101101", "N110101101101101", "O010101101101010", "P110101110100100", "Q010101101111011", "R110101110101101",
                "S011100010001110", "T111010010010010", "U101101101101111", "V101101101101010", "W101101111111101", "X101101010101101",
                "Y101101010010010", "Z111001010100111", "0111101101101111", "1010110010010111", "2110001010100111", "3110001010001110",
                "4101101111001001", "5111100110001110", "6011100111101111", "7111001010010010", "8111101111101111", "9111101111001110",
                ".000000000000010", ",000000000010100", ":000010000010000", "!010010010000010", "?110001010000010", "-000000111000000",
                "+000010111010000", "/001001010100100", "'010010000000000", ">100010001010100", "<001010100010001", "(010100100100010", ")010001001001010",
            };
            foreach (string s in all) { int bits = 0; for (int i = 1; i < 16; i++) bits = bits << 1 | (s[i] - '0'); f[s[0]] = bits; }
            return f;
        }

        public static int WideOf(string text, int size = 1) => text.Length * 4 * size - size;

        public void Text(string text, int x, int y, Color32 c, int size = 1)
        {
            foreach (char raw in text)
            {
                char ch = char.ToUpperInvariant(raw);
                int bits = ch < 128 ? Font[ch] : 0;
                for (int i = 0; i < 15; i++)
                    if ((bits >> (14 - i) & 1) != 0) { if (size == 1) Dot(x + i % 3, y + i / 3, c); else Box(x + i % 3 * size, y + i / 3 * size, size, size, c); }
                x += 4 * size;
            }
        }

        public void Middle(string text, int y, Color32 c, int size = 1) => Text(text, (Width - WideOf(text, size)) / 2, y, c, size);
    }
}
