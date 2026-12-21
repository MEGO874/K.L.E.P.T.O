using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace Klepto
{
    internal sealed class MenuRenderer
    {
        private static readonly string[] Tabs = { "Monsters", "Valuables", "Players", "Extraction" };
        private static readonly string[][] Options =
        {
            new[] { "Monsters", "Outline + 2D box", "Name", "Health", "Distance", "Snaplines" },
            new[] { "Valuables", "Outline", "Name", "Price", "Skin boxes", "Min. price" },
            new[] { "Players", "Outline", "Name", "Health", "Distance", "Revive heads" },
            new[] { "Extraction", "Active", "Inactive", "Completed", "Truck", "Distance" }
        };

        private static readonly Color Frame = Color.FromArgb(110, 111, 115);
        private static readonly Color TextColor = Color.FromArgb(226, 226, 226);
        private static readonly Color Muted = Color.FromArgb(171, 174, 179);
        private static readonly Color Control = Color.FromArgb(63, 67, 74);
        private static readonly Color Selection = Color.FromArgb(66, 88, 114);
        private static readonly Color Highlight = Color.FromArgb(130, 166, 206);

        private readonly Settings settings;
        private Graphics graphics;
        private Font font;
        private bool inGame;

        public MenuRenderer(Settings settings)
        {
            this.settings = settings;
        }

        public Bitmap Render(float scale, string status = null, string action = null, bool disabled = false)
        {
            inGame = action == null;
            int height = inGame ? MenuLayout.Height : MenuLayout.FullHeight;
            var bitmap = new Bitmap((int)(MenuLayout.Width * scale), (int)(height * scale), PixelFormat.Format32bppArgb);
            using (graphics = Graphics.FromImage(bitmap))
            using (font = new Font("Segoe UI", 12.5f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                graphics.ScaleTransform(scale, scale);
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                graphics.PixelOffsetMode = PixelOffsetMode.Half;
                graphics.Clear(Color.FromArgb(inGame ? 229 : 255, 37, 38, 40));
                DrawTitle();
                DrawTabs();
                DrawOptions();
                DrawColors();
                DrawSlider(MenuRow.Range, "Range", settings.Range / Settings.RangeStep,
                    Settings.MaxRange / Settings.RangeStep, settings.Range + " m");
                DrawSlider(MenuRow.Thickness, "Width", settings.Thickness, Settings.MaxThickness, settings.Thickness + " px");
                Text("Ins: menu    F8: all    Arrows / Enter / +/-", 7, MenuLayout.RowsBottom, 283, 19, Muted);
                if (!inGame) DrawActions(status, action, disabled);
                Border(0, 0, MenuLayout.Width, height, Frame);
            }
            return bitmap;
        }

        private void DrawTitle()
        {
            Fill(0, 0, MenuLayout.Width, MenuLayout.HeaderHeight, Color.FromArgb(51, 60, 71));
            Text(Product.Name, 6, 0, 155, MenuLayout.HeaderHeight, TextColor);
            CheckBox(MenuLayout.MasterLeft, 4, settings.Enabled);
            Text("Enabled", MenuLayout.MasterLeft + 17, 0, 60, MenuLayout.HeaderHeight, TextColor);
            if (inGame) return;
            Text("–", MenuLayout.MinimizeLeft, 0, 22, 20, TextColor, true);
            Text("×", MenuLayout.CloseLeft, 0, 22, 20, TextColor, true);
        }

        private void DrawTabs()
        {
            for (int i = 0; i < Tabs.Length; i++)
            {
                int x = MenuLayout.TabLeft(i);
                int width = MenuLayout.TabWidths[i];
                bool selected = (int)settings.Tab == i;
                Button(Tabs[i], x, MenuLayout.TabTop, width, MenuLayout.TabHeight, selected ? Selection : Control);
            }
        }

        private void DrawOptions()
        {
            for (int i = 0; i < Settings.SwitchCount; i++)
            {
                var row = (MenuRow)i;
                int top = DrawSelection(row);
                if (settings.IsPriceRow(row))
                {
                    DrawPrice(top);
                    continue;
                }
                CheckBox(MenuLayout.Padding, top + 3, settings.IsOn(settings.Tab, row));
                Text(Options[(int)settings.Tab][i], 24, top, 252, MenuLayout.RowHeight, TextColor);
            }
        }

        private int DrawSelection(MenuRow row)
        {
            int top = MenuLayout.RowTop(row);
            if (inGame && row == settings.Selection)
                Fill(3, top, MenuLayout.Width - 6, MenuLayout.RowHeight, Color.FromArgb(49, 61, 74));
            return top;
        }

        private void DrawPrice(int top)
        {
            int width = MenuLayout.PriceButtonWidth;
            string price = settings.MinimumPrice == 0 ? "All" : "$" + settings.MinimumPrice;
            Text(Options[(int)Category.Valuables][(int)MenuRow.LastOption], 6, top, 140, MenuLayout.RowHeight, TextColor);
            Button("-", MenuLayout.PriceDown, top + 1, width, 17, Control);
            Text(price, MenuLayout.PriceDown + width, top, MenuLayout.PriceUp - MenuLayout.PriceDown - width,
                MenuLayout.RowHeight, TextColor, true);
            Button("+", MenuLayout.PriceUp, top + 1, width, 17, Control);
        }

        private void DrawColors()
        {
            int top = DrawSelection(MenuRow.Color);
            Text("Color", 6, top, 85, MenuLayout.RowHeight, TextColor);
            for (int i = 0; i < Settings.Palette.Length; i++)
            {
                int x = MenuLayout.SwatchLeft + i * MenuLayout.SwatchStep;
                var swatch = ColorTranslator.FromHtml("#" + Settings.Palette[i]);
                Fill(x + 3, top + 5, 15, 9, swatch);
                if (settings.Colors[(int)settings.Tab] == i) Border(x + 1, top + 3, 19, 13, TextColor);
            }
        }

        private void DrawSlider(MenuRow row, string name, int step, int steps, string value)
        {
            int top = DrawSelection(row);
            const int left = MenuLayout.SliderLeft;
            const int width = MenuLayout.SliderWidth;
            const int thumb = 8;
            int position = (step - 1) * (width - thumb) / (steps - 1);
            Text(name, 6, top, 65, MenuLayout.RowHeight, TextColor);
            Fill(left, top + 1, width, 17, Control);
            Fill(left + position, top + 2, thumb, 15, Highlight);
            Text(value, left, top, width, MenuLayout.RowHeight, Color.White, true);
        }

        private void DrawActions(string status, string action, bool disabled)
        {
            Text(status, 6, MenuLayout.ActionTop, MenuLayout.DumpLeft - 10, MenuLayout.ActionHeight, Muted);
            Button("Dump", MenuLayout.DumpLeft, MenuLayout.ActionTop, MenuLayout.DumpWidth, MenuLayout.ActionHeight, Control);
            Button(action, MenuLayout.ActionLeft, MenuLayout.ActionTop,
                MenuLayout.Width - MenuLayout.ActionLeft - MenuLayout.Padding,
                MenuLayout.ActionHeight, disabled ? Control : Selection);
        }

        private void CheckBox(int x, int y, bool on)
        {
            Fill(x, y, 13, 13, Control);
            Border(x, y, 13, 13, Frame);
            if (!on) return;
            using (var pen = new Pen(Highlight, 1.7f))
            {
                graphics.DrawLine(pen, x + 3, y + 6, x + 5, y + 9);
                graphics.DrawLine(pen, x + 5, y + 9, x + 10, y + 3);
            }
        }

        private void Button(string caption, int x, int y, int width, int height, Color color)
        {
            Fill(x, y, width, height, color);
            Text(caption, x, y, width, height, TextColor, true);
        }

        private void Text(string text, int x, int y, int width, int height, Color color, bool center = false)
        {
            using (var brush = new SolidBrush(color))
            using (var format = new StringFormat(StringFormat.GenericTypographic))
            {
                format.Alignment = center ? StringAlignment.Center : StringAlignment.Near;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags = StringFormatFlags.NoWrap;
                graphics.DrawString(text, font, brush, new RectangleF(x, y, width, height), format);
            }
        }

        private void Fill(int x, int y, int width, int height, Color color)
        {
            using (var brush = new SolidBrush(color))
                graphics.FillRectangle(brush, x, y, width, height);
        }

        private void Border(int x, int y, int width, int height, Color color)
        {
            Fill(x, y, width, 1, color);
            Fill(x, y + height - 1, width, 1, color);
            Fill(x, y, 1, height, color);
            Fill(x + width - 1, y, 1, height, color);
        }
    }
}
