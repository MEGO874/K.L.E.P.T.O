namespace Klepto
{
    internal static class MenuLayout
    {
        public const int Width = 296;
        public const int HeaderHeight = 21;
        public const int TabTop = 24;
        public const int TabHeight = 19;
        public const int RowsTop = 46;
        public const int RowHeight = 19;
        public const int ColorTop = RowsTop + Settings.SwitchCount * RowHeight;
        public const int SlidersTop = ColorTop + RowHeight;
        public const int RowsBottom = SlidersTop + 2 * RowHeight;
        public const int Height = RowsBottom + 21;
        public const int FullHeight = Height + 31;
        public const int Padding = 6;
        public const int SwatchLeft = 106;
        public const int SwatchStep = 23;
        public const int SliderLeft = 74;
        public const int SliderWidth = Width - Padding - SliderLeft;
        public const int PriceDown = 157;
        public const int PriceUp = 265;
        public const int PriceButtonWidth = 25;
        public const int MasterLeft = 170;
        public const int MinimizeLeft = 251;
        public const int CloseLeft = 273;
        public const int DumpLeft = 124;
        public const int DumpWidth = 47;
        public const int ActionLeft = DumpLeft + DumpWidth + 4;
        public const int ActionTop = Height + 3;
        public const int ActionHeight = 23;

        public static readonly int[] TabWidths = { 67, 69, 56, 77 };

        public static int TabLeft(int index)
        {
            int x = Padding;
            for (int i = 0; i < index; i++) x += TabWidths[i] + 3;
            return x;
        }

        public static int RowTop(MenuRow row)
        {
            return RowsTop + (int)row * RowHeight;
        }

        public static bool IsSlider(int x, int y)
        {
            return x >= SliderLeft && x < SliderLeft + SliderWidth && y >= SlidersTop && y < RowsBottom;
        }

        public static void Click(Settings settings, int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return;
            if (y < HeaderHeight && x >= MasterLeft && x < MinimizeLeft)
                settings.Enabled = !settings.Enabled;

            if (y >= TabTop && y < TabTop + TabHeight) SelectTab(settings, x);
            if (y < RowsTop || y >= RowsBottom) return;

            var row = (MenuRow)((y - RowsTop) / RowHeight);
            settings.Selection = row;
            if (settings.IsPriceRow(row)) AdjustPrice(settings, x);
            else if (row == MenuRow.Color) SelectColor(settings, x);
            else if ((int)row < Settings.SwitchCount) settings.Adjust(1);
            else if (IsSlider(x, y)) DragSlider(settings, row, x);
        }

        private static void SelectTab(Settings settings, int x)
        {
            for (int i = 0; i < Settings.CategoryCount; i++)
            {
                int left = TabLeft(i);
                if (x >= left && x < left + TabWidths[i]) settings.SelectTab(i);
            }
        }

        private static void AdjustPrice(Settings settings, int x)
        {
            if (x >= PriceDown && x < PriceDown + PriceButtonWidth) settings.Adjust(-1);
            if (x >= PriceUp && x < PriceUp + PriceButtonWidth) settings.Adjust(1);
        }

        private static void SelectColor(Settings settings, int x)
        {
            if (x < SwatchLeft) return;
            int index = (x - SwatchLeft) / SwatchStep;
            if (index < Settings.Palette.Length) settings.Colors[(int)settings.Tab] = index;
        }

        public static void DragSlider(Settings settings, MenuRow row, int x)
        {
            int offset = Settings.Clamp(x - SliderLeft, 0, SliderWidth - 1);
            settings.Selection = row;
            if (row == MenuRow.Range)
            {
                int steps = Settings.MaxRange / Settings.RangeStep;
                settings.Range = (1 + offset * steps / SliderWidth) * Settings.RangeStep;
            }
            else if (row == MenuRow.Thickness)
            {
                settings.Thickness = 1 + offset * Settings.MaxThickness / SliderWidth;
            }
        }
    }
}
