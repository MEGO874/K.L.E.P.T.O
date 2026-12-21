using System;
using System.IO;
using System.Reflection;

[assembly: AssemblyTitle("K.L.E.P.T.O.")]
[assembly: AssemblyProduct("K.L.E.P.T.O.")]
[assembly: AssemblyVersion("5.1.1.0")]

namespace Klepto
{
    internal static class Product
    {
        public const string Name = "K.L.E.P.T.O.";
        public const string Runtime = "KleptoRuntime";
        public const string SteamUri = "steam://rungameid/3241660";
        public const string GameBuild = "26893562";

        public static readonly string GamePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Steam\steamapps\common\REPO");

        public static void LoadProfile(Settings settings)
        {
            Directory.CreateDirectory(Files.Home);
            if (File.Exists(Files.Profile))
            {
                Profile.Reload(settings);
                return;
            }

            string previous = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"ContourREPO\v3\profile.txt");
            if (File.Exists(previous)) Profile.Decode(File.ReadAllText(previous), settings);
            Profile.Save(settings);
        }
    }
}
