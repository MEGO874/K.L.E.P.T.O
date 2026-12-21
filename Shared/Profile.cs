using System;
using System.IO;
using System.Text;

namespace Klepto
{
    internal static class Files
    {
        public static string Home = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "K.L.E.P.T.O.");

        public static string Profile { get { return Path.Combine(Home, "profile.txt"); } }
        public static string Menu { get { return Path.Combine(Home, "menu.png"); } }
        public static string Font { get { return Path.Combine(Home, "glyphs.png"); } }
        public static string Status { get { return Path.Combine(Home, "status.txt"); } }
        public static string Journal { get { return Path.Combine(Home, "session.txt"); } }

        public static void WriteText(string path, string text)
        {
            Write(path, Encoding.UTF8.GetBytes(text));
        }

        public static void Write(string path, byte[] bytes, bool flushToDisk = true)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temporary = path + "." + Guid.NewGuid().ToString("N");
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    if (flushToDisk) stream.Flush(true);
                }

                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }

    internal static class Profile
    {
        private const int SwitchOffset = 6;
        private const int ColorOffset = SwitchOffset + Settings.CategoryCount;
        private const int ValueCount = ColorOffset + Settings.CategoryCount;

        public static string Encode(Settings settings)
        {
            var values = new int[ValueCount];
            values[0] = (int)settings.Tab;
            values[1] = (int)settings.Selection;
            values[2] = settings.Enabled ? 1 : 0;
            values[3] = settings.Range;
            values[4] = settings.MinimumPrice;
            values[5] = settings.Thickness;
            settings.Switches.CopyTo(values, SwitchOffset);
            settings.Colors.CopyTo(values, ColorOffset);
            return string.Join(",", values);
        }

        public static bool Decode(string text, Settings settings)
        {
            var fields = text.Trim().Split(',');
            if (fields.Length != ValueCount) return false;

            var values = new int[ValueCount];
            for (int i = 0; i < values.Length; i++)
                if (!int.TryParse(fields[i], out values[i])) return false;

            settings.Tab = (Category)Settings.Clamp(values[0], 0, Settings.CategoryCount - 1);
            settings.Selection = (MenuRow)Settings.Clamp(values[1], 0, Settings.RowCount - 1);
            settings.Enabled = values[2] == 1;
            settings.Range = Settings.Clamp(values[3], Settings.RangeStep, Settings.MaxRange);
            settings.MinimumPrice = Settings.Clamp(values[4], 0, Settings.MaxPrice);
            settings.Thickness = Settings.Clamp(values[5], 1, Settings.MaxThickness);

            for (int i = 0; i < Settings.CategoryCount; i++)
            {
                settings.Switches[i] = values[SwitchOffset + i] & Settings.AllSwitches;
                settings.Colors[i] = Settings.Clamp(values[ColorOffset + i], 0, Settings.Palette.Length - 1);
            }
            return true;
        }

        public static bool Reload(Settings settings)
        {
            try
            {
                string saved = File.ReadAllText(Files.Profile).Trim();
                return saved != Encode(settings) && Decode(saved, settings);
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        public static void Save(Settings settings)
        {
            Files.WriteText(Files.Profile, Encode(settings));
        }
    }
}
