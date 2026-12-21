using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace Klepto
{
    internal static class MenuTests
    {
        public static void Run(string folder)
        {
            var settings = new Settings();
            var renderer = new MenuRenderer(settings);
            for (int tab = 0; tab < Settings.CategoryCount; tab++)
            {
                MenuLayout.Click(settings, MenuLayout.TabLeft(tab) + 4, MenuLayout.TabTop + 4);
                Tests.Equal(tab, (int)settings.Tab, "tab");
                if (settings.Tab == Category.Valuables)
                {
                    ClickPrice(settings, MenuLayout.PriceUp);
                    Tests.Equal(500, settings.MinimumPrice, "price increment");
                    ClickPrice(settings, MenuLayout.PriceDown);
                    Tests.Equal(0, settings.MinimumPrice, "price decrement");
                    settings.MinimumPrice = 2500;
                }
                using (var bitmap = renderer.Render(MenuImages.TextureScale))
                    MenuImages.Save(bitmap, Path.Combine(folder, settings.Tab + ".png"));
            }

            MenuLayout.Click(settings, 10, MenuLayout.RowTop(MenuRow.FourthOption) + 2);
            Tests.Equal(false, settings.ShowTruck, "truck checkbox");
            MenuLayout.Click(settings, MenuLayout.MasterLeft, 10);
            Tests.Equal(false, settings.Enabled, "master checkbox");
            MenuLayout.Click(settings, MenuLayout.SwatchLeft + 1, MenuLayout.ColorTop + 3);
            Tests.Equal(0, settings.Colors[(int)Category.Extraction], "color selection");
            TestSliders(settings);
            CaptureWindow(folder);
        }

        private static void ClickPrice(Settings settings, int left)
        {
            MenuLayout.Click(settings, left + 3, MenuLayout.RowTop(MenuRow.LastOption) + 3);
        }

        private static void TestSliders(Settings settings)
        {
            for (int step = 0; step < 30; step++)
            {
                int x = MenuLayout.SliderLeft + (int)((step + 0.5) * MenuLayout.SliderWidth / 30);
                MenuLayout.Click(settings, x, MenuLayout.SlidersTop + 3);
                Tests.Equal((step + 1) * 10, settings.Range, "range");
            }
            for (int step = 0; step < 6; step++)
            {
                int x = MenuLayout.SliderLeft + (int)((step + 0.5) * MenuLayout.SliderWidth / 6);
                MenuLayout.Click(settings, x, MenuLayout.RowTop(MenuRow.Thickness) + 3);
                Tests.Equal(step + 1, settings.Thickness, "width");
            }
        }

        private static void CaptureWindow(string folder)
        {
            Profile.Save(new Settings());
            using (var window = new SettingsWindow(new GameSession(folder)))
            {
                var shown = typeof(SettingsWindow).GetMethod("OnShown", BindingFlags.Instance | BindingFlags.NonPublic);
                shown.Invoke(window, new object[] { EventArgs.Empty });
                using (var frame = new Bitmap(window.Width, window.Height))
                {
                    window.DrawToBitmap(frame, window.ClientRectangle);
                    MenuImages.Save(frame, Path.Combine(folder, "Window.png"));
                }
            }
        }
    }
}
