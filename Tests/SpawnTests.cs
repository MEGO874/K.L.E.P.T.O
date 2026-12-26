using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;

namespace Klepto
{
    internal static class SpawnTests
    {
        public static void Run(string output)
        {
            var list = new SpawnList();
            list.Reset(new[] { "Vase", "Ring", "Watch", "Lamp", "Bottle", "Suitcase", "Painting", "Painting", "Piano" }
                .Select(name => new SpawnEntry(name, name, "Small")));
            Tests.Equal(2, list.PageCount, "page count");
            Tests.Equal("Bottle", list.Selected.Name, "alphabetical catalog");
            list.StepPage(1);
            Tests.Equal("Watch", list.Selected.Name, "page selection");
            Tests.Equal(null, list.At(1), "duplicate removed");
            list.Search("iAn");
            Tests.Equal("Piano", list.Selected.Name, "case insensitive search");
            Tests.Equal(0, list.Page, "reset to first page");
            list.Search("absent");
            Tests.Equal(null, list.Selected, "no stale selection on empty result");
            list.Reset(new SpawnEntry[0]);
            Tests.Equal("", list.Filter, "clear filter after travel");
            Tests.Equal(null, list.Selected, "no previous map items");
            list.ChangePrice(-1000);
            Tests.Equal(500, list.Price, "minimum");
            list.ChangePrice(10);
            Tests.Equal(5500, list.Price, "shift price");
            list.ChangePrice(1000);
            Tests.Equal(100000, list.Price, "upper limit");
            Tests.Equal(RunControl.Row, RunPanel.Hit(32, 178), "last visible row");
            Tests.Equal(RunControl.Spawn, RunPanel.Hit(10, 186), "spawn button");
            Tests.Equal(RunControl.Bag, RunPanel.Hit(244, 188), "money bag button");
            Tests.Equal(RunControl.None, RunPanel.Hit(104, 188), "spacing is inert");
            Tests.Equal(RunControl.None, RunPanel.Hit(222, 6), "inert header");
            Tests.Equal(RunControl.Filter, RunPanel.Hit(9, 28), "search");
            TestBindings();
            Preview(output);
        }

        private static void TestBindings()
        {
            var keys = new AbilityBindings();
            Tests.Equal("P", keys[Ability.NoDeath], "default death");
            Tests.Equal("O", keys[Ability.NoDamage], "default damage");
            Tests.Equal("I", keys[Ability.InfStamina], "default stamina");
            Tests.Equal(false, keys.Assign(Ability.NoDamage, "P"), "duplicate shortcut");
            Tests.Equal(false, keys.Assign(Ability.NoDamage, "F8"), "reserved shortcut");
            Tests.Equal(false, keys.Assign(Ability.NoDamage, "Home"), "reserved menu");
            Tests.Equal(true, keys.Assign(Ability.NoDeath, "F12"), "assign");
            Tests.Equal(true, keys.Assign(Ability.InfStamina, "P"), "reuse free key");
            keys = new AbilityBindings();
            keys.Load();
            Tests.Equal("F12", keys[Ability.NoDeath], "restore death key");
            Tests.Equal("P", keys[Ability.InfStamina], "restore stamina key");
            Files.WriteText(Path.Combine(Files.Home, "hotkeys.txt"), "A,B,B");
            keys.Load();
            Tests.Equal("F12", keys[Ability.NoDeath], "ignore corrupt file");
            bool bind;
            foreach (var ability in AbilityBindings.All)
            {
                int x = (int)ability * (RunPanel.TotalWidth / 3);
                Tests.Equal<Ability?>(ability, AbilityPanel.Hit(x + 11, 12, out bind), "select toggle");
                Tests.Equal(false, bind, "toggle only");
                Tests.Equal<Ability?>(ability, AbilityPanel.Hit(x + 170, 12, out bind), "select key");
                Tests.Equal(true, bind, "rebind only");
            }
            Tests.Equal<Ability?>(null, AbilityPanel.Hit(1, 2, out bind), "inert border");
        }

        private static void Preview(string output)
        {
            var list = new SpawnList();
            var names = new[] { "Antique Clock", "Book", "Bottle", "Chalice", "Crystal Ball", "Painting", "Vase", "Watch" };
            var sizes = new[] { "Tall", "Small", "Small", "Medium", "Medium", "Wide", "Big", "Tiny" };
            list.Reset(names.Select((name, index) => new SpawnEntry(name, name, sizes[index])));
            list.Select(2);
            var settings = new Settings { Tab = Category.Valuables, Selection = MenuRow.FirstOption };
            using (var menu = new MenuRenderer(settings).Render(2f))
            using (var image = new Bitmap(RunPanel.TotalWidth * 2, AbilityPanel.TotalHeight * 2))
            using (var graphics = Graphics.FromImage(image))
            using (var font = new Font("Segoe UI", 12.5f, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                graphics.Clear(Color.FromArgb(23, 25, 27));
                graphics.DrawImageUnscaled(menu, 0, 0);
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                graphics.ScaleTransform(2f, 2f);
                var preview = new PreviewCanvas(graphics, font);
                var state = graphics.Save();
                graphics.TranslateTransform(MenuLayout.Width + RunPanel.Gap, 0);
                new RunPanel(list).Draw(preview, "Valuables  /  Example map", false, true,
                    "Wheel: pages    Shift +/-: $5000");
                graphics.Restore(state);
                graphics.TranslateTransform(0, MenuLayout.Height + RunPanel.Gap);
                AbilityPanel.Draw(preview, new AbilityBindings(), null, ability => ability != Ability.NoDamage);
                MenuImages.Save(image, Path.Combine(output, "Spawn.png"));
            }
        }

        private sealed class PreviewCanvas : IPanelCanvas
        {
            private readonly Graphics canvas;
            private readonly Font font;
            private static readonly Color[] Palette =
            {
                Color.FromArgb(37,38,40), Color.FromArgb(51,60,71), Color.FromArgb(110,111,115),
                Color.FromArgb(63,67,74), Color.FromArgb(66,88,114), Color.FromArgb(226,226,226),
                Color.FromArgb(186,190,197), Color.FromArgb(150,199,248)
            };

            public PreviewCanvas(Graphics canvas, Font font)
            {
                this.canvas = canvas;
                this.font = font;
            }

            public void Fill(int x, int y, int w, int h, Shade shade)
            {
                using (var brush = new SolidBrush(Palette[(int)shade])) canvas.FillRectangle(brush, x, y, w, h);
            }

            public void Text(int x, int y, int w, int h, string text, Shade shade, bool center)
            {
                using (var brush = new SolidBrush(Palette[(int)shade]))
                using (var format = new StringFormat(StringFormat.GenericTypographic))
                {
                    format.Alignment = center ? StringAlignment.Center : StringAlignment.Near;
                    format.LineAlignment = StringAlignment.Center;
                    format.FormatFlags = StringFormatFlags.NoWrap;
                    canvas.DrawString(text, font, brush, new RectangleF(x, y, w, h), format);
                }
            }
        }
    }
}
