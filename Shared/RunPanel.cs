using System;

namespace Klepto
{
    internal enum RunControl { None, Filter, Previous, Next, Row, Spawn, Less, More, Bag }
    internal enum Shade { Background, Header, Border, Button, Active, Text, Muted, Notice }

    internal interface IPanelCanvas
    {
        void Fill(int x, int y, int width, int height, Shade color);
        void Text(int x, int y, int width, int height, string caption, Shade color, bool center);
    }

    internal sealed class RunPanel
    {
        public const int Width = 328;
        public const int Gap = 5;
        public const int TotalWidth = MenuLayout.Width + Gap + Width;
        public const int Height = MenuLayout.Height;
        public const int RowsTop = 47;
        public const int RowHeight = 19;
        private const int ButtonsTop = RowsTop + SpawnList.PageSize * RowHeight + 3;
        private const int FilterTop = 24;
        private readonly SpawnList list;
        private IPanelCanvas canvas;

        public RunPanel(SpawnList list)
        {
            this.list = list;
        }

        public static RunControl Hit(int x, int y)
        {
            if (x < 5 || x >= Width - 5 || y < 1 || y >= Height) return RunControl.None;
            if (y >= FilterTop && y < FilterTop + 20)
            {
                if (x < 210) return RunControl.Filter;
                if (x >= 215 && x < 237) return RunControl.Previous;
                if (x >= 301) return RunControl.Next;
            }
            if (y >= RowsTop && y < RowsTop + RowHeight * SpawnList.PageSize) return RunControl.Row;
            if (y < ButtonsTop || y >= ButtonsTop + 23) return RunControl.None;
            if (x < 104) return RunControl.Spawn;
            if (x >= 109 && x < 132) return RunControl.Less;
            if (x >= 209 && x < 232) return RunControl.More;
            if (x >= 237) return RunControl.Bag;
            return RunControl.None;
        }

        public void Draw(IPanelCanvas target, string level, bool typing, bool allowed, string message)
        {
            canvas = target;
            canvas.Fill(0, 0, Width, Height, Shade.Border);
            canvas.Fill(1, 1, Width - 2, Height - 2, Shade.Background);
            canvas.Fill(1, 1, Width - 2, 20, Shade.Header);
            canvas.Text(6, 1, Width - 12, 20, level, Shade.Text, false);
            string filter = typing ? list.Filter + "_" : list.Filter.Length == 0 ? "Search valuables" : list.Filter;
            canvas.Fill(5, FilterTop, 205, 20, typing ? Shade.Active : Shade.Button);
            canvas.Text(9, FilterTop, 197, 20, filter, typing || list.Filter.Length > 0 ? Shade.Text : Shade.Muted, false);
            Button(215, FilterTop, 22, 20, "<", false);
            canvas.Text(237, FilterTop, 64, 20, (list.Page + 1) + " / " + list.PageCount, Shade.Text, true);
            Button(301, FilterTop, 22, 20, ">", false);
            DrawRows();
            Button(5, ButtonsTop, 99, 23, "Spawn item", allowed && list.Selected != null);
            Button(109, ButtonsTop, 23, 23, "-", false);
            canvas.Text(132, ButtonsTop, 77, 23, "$" + list.Price, Shade.Text, true);
            Button(209, ButtonsTop, 23, 23, "+", false);
            Button(237, ButtonsTop, 86, 23, "Money bag", allowed);
            const int footer = ButtonsTop + 25;
            canvas.Text(6, footer, Width - 12, Height - footer - 2, message, Shade.Muted, false);
            canvas = null;
        }

        private void DrawRows()
        {
            if (list.At(0) == null)
            {
                canvas.Text(6, RowsTop, Width - 12, RowHeight * SpawnList.PageSize,
                    list.Filter.Length > 0 ? "No matching valuables" : "No valuables on this level", Shade.Muted, true);
                return;
            }
            for (int row = 0; row < SpawnList.PageSize; row++)
            {
                var entry = list.At(row);
                if (entry == null) break;
                int y = RowsTop + row * RowHeight;
                if (entry == list.Selected) canvas.Fill(5, y, Width - 10, RowHeight, Shade.Active);
                canvas.Text(9, y, 238, RowHeight, entry.Name, Shade.Text, false);
                canvas.Text(251, y, 70, RowHeight, entry.Size, Shade.Muted, true);
            }
        }

        private void Button(int x, int y, int w, int h, string text, bool selected)
        {
            canvas.Fill(x, y, w, h, selected ? Shade.Active : Shade.Button);
            canvas.Text(x, y, w, h, text, Shade.Text, true);
        }
    }
}
