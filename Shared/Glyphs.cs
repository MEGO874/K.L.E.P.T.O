using System.Text;

namespace Klepto
{
    internal static class Glyphs
    {
        public const int CellWidth = 26;
        public const int CellHeight = 44;
        public const int Columns = 16;
        public const int Advance = 20;
        public const int PointSize = 34;
        public static readonly string Characters = Alphabet();
        public static readonly int Rows = (Characters.Length + Columns - 1) / Columns;
        private static readonly int[] Lookup = BuildLookup();

        private static string Alphabet()
        {
            var text = new StringBuilder();
            for (int i = 32; i < 127; i++) text.Append((char)i);
            for (int i = 0x400; i <= 0x45f; i++) text.Append((char)i);
            for (int i = 0xc0; i <= 0xff; i++) text.Append((char)i);
            return text.Append("…·»«№—–").ToString();
        }

        private static int[] BuildLookup()
        {
            var indices = new int[char.MaxValue + 1];
            for (int i = 0; i < Characters.Length; i++) indices[Characters[i]] = i + 1;
            return indices;
        }

        public static int Index(char character)
        {
            return Lookup[character] - 1;
        }

        public static bool Contains(string text)
        {
            foreach (char character in text)
                if (Index(character) < 0) return false;
            return true;
        }
    }
}
