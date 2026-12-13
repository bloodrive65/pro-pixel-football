namespace ProPixelFootball
{
    /// <summary>
    /// The UI fonts. All are proportional pixel fonts: always use PixelUI.Measure for widths.
    /// Small = tiny labels (capital letters 5 px tall), Body = normal text (7 px), Big = headings and
    /// important names (10 px), Title = screen titles and big numbers (15 px).
    /// </summary>
    public enum PixFont { Small, Body, Big, Title }

    public enum Align { Left, Center, Right }

    /// <summary>One font: glyph bitmaps for ASCII 32..126.</summary>
    public sealed class FontTable
    {
        public readonly int CapHeight;   // height of a capital letter
        public readonly int Above;       // rows above the top of the capitals (tall symbols only)
        public readonly int Rows;        // total rows per glyph cell
        public readonly int[] Advance = new int[95];
        public readonly int[] Width = new int[95];
        public readonly uint[][] Bits = new uint[95][];

        public int Descent => Rows - Above - CapHeight;

        public FontTable(int capHeight, int above, int rows, string[] glyphs)
        {
            CapHeight = capHeight; Above = above; Rows = rows;
            for (int i = 0; i < 95; i++)
            {
                string[] parts = glyphs[i].Split(' ');
                Advance[i] = int.Parse(parts[0]);
                Width[i] = int.Parse(parts[1]);
                var bits = new uint[rows];
                for (int r = 0; r < rows && r + 2 < parts.Length; r++)
                    bits[r] = System.Convert.ToUInt32(parts[r + 2], 16);
                Bits[i] = bits;
            }
        }

        public static int Index(char c) => c >= 32 && c <= 126 ? c - 32 : '?' - 32;
    }

    public static partial class PixFontData
    {
        public static FontTable Get(PixFont font)
        {
            switch (font)
            {
                case PixFont.Small: return Small;
                case PixFont.Big: return Big;
                case PixFont.Title: return Title;
                default: return Body;
            }
        }
    }
}
