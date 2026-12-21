using System;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Klepto
{
    internal static class GameFiles
    {
        public const string AssemblyName = "Assembly-CSharp";
        public const string GameLibrary = AssemblyName + ".dll";
        public const string Scripts = "ScriptingAssemblies.json";
        public const string Startup = "RuntimeInitializeOnLoads.json";
        public const string Managed = "Managed";
        public const string Data = "REPO_Data";
        public const string Runtime = Product.Runtime + ".dll";

        public static string Fingerprint(byte[] data)
        {
            using (var algorithm = SHA256.Create())
                return BitConverter.ToString(algorithm.ComputeHash(data)).Replace("-", "");
        }

        public static void RejectLink(string path)
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Unexpected link: " + Path.GetFileName(path));
        }

        public static byte[] Read(string path)
        {
            RejectLink(path);
            return File.ReadAllBytes(path);
        }

        public static string SteamBuild(string gameFolder)
        {
            var parent = Directory.GetParent(gameFolder.TrimEnd(Path.DirectorySeparatorChar));
            if (parent == null || parent.Parent == null) return null;
            string path = Path.Combine(parent.Parent.FullName, "appmanifest_3241660.acf");
            try
            {
                if (!File.Exists(path)) return null;
                RejectLink(path);
                foreach (string line in File.ReadLines(path))
                {
                    var match = Regex.Match(line, "^\\s*\"buildid\"\\s+\"([0-9]{1,16})\"\\s*$", RegexOptions.IgnoreCase);
                    if (match.Success) return match.Groups[1].Value;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return null;
        }
    }
}
