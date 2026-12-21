using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace Klepto
{
    internal static class MenuImages
    {
        public const float TextureScale = 2f;

        public static void Save(Bitmap image, string path)
        {
            using (var bytes = new MemoryStream())
            {
                image.Save(bytes, ImageFormat.Png);
                Files.Write(path, bytes.ToArray());
            }
        }

        public static void ExportFont()
        {
            int width = Glyphs.Columns * Glyphs.CellWidth;
            int height = Glyphs.Rows * Glyphs.CellHeight;
            using (var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb))
            using (var graphics = Graphics.FromImage(bitmap))
            using (var family = new FontFamily("Consolas"))
            using (var edge = new Pen(Color.Black, 5.1f) { LineJoin = LineJoin.Round })
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 1; i < Glyphs.Characters.Length; i++) DrawGlyph(graphics, family, edge, i);
                Save(bitmap, Files.Font);
            }
        }

        private static void DrawGlyph(Graphics graphics, FontFamily family, Pen edge, int index)
        {
            int left = index % Glyphs.Columns * Glyphs.CellWidth;
            int top = index / Glyphs.Columns * Glyphs.CellHeight;
            var origin = new PointF(left + 3.7f, top + 1);
            using (var path = new GraphicsPath())
            {
                path.AddString(Glyphs.Characters[index].ToString(), family, (int)FontStyle.Bold,
                    Glyphs.PointSize, origin, StringFormat.GenericTypographic);
                graphics.SetClip(new Rectangle(left + 1, top + 1, Glyphs.CellWidth - 2, Glyphs.CellHeight - 2));
                graphics.DrawPath(edge, path);
                graphics.FillPath(Brushes.White, path);
                graphics.ResetClip();
            }
        }
    }
}
