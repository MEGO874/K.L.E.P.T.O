using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace Klepto
{
    internal static class SessionTests
    {
        public static void Run(string game, string scratch, string output)
        {
            string steamApps = Path.Combine(scratch, "steamapps");
            string root = Path.Combine(steamApps, "common", "REPO");
            string fixture = Path.Combine(root, GameFiles.Data);
            string managed = Path.Combine(fixture, GameFiles.Managed);
            Directory.CreateDirectory(managed);
            File.WriteAllText(Path.Combine(root, "REPO.exe"), "Test placeholder");
            CopyInputs(game, fixture);
            var session = new GameSession(root);
            string runtime = Path.Combine(managed, GameFiles.Runtime);
            string startup = Path.Combine(fixture, GameFiles.Startup);
            byte[] original = File.ReadAllBytes(startup);
            TestRoundTrip(session, game, fixture, runtime);
            TestLegacyRecovery(session, root, fixture, runtime);
            TestUpdate(session, steamApps, startup, original, runtime);
            TestConflicts(session, startup, original, runtime);
            CompatibilityTests.Run(session, fixture, output);
        }

        private static void CopyInputs(string game, string fixture)
        {
            var report = new BuildInspection(game).Report;
            Tests.Equal("", string.Join("\n", report.Problems), "installed game compatibility");
            foreach (string file in report.Sha256.Keys)
            {
                string relative = file.EndsWith(".dll", StringComparison.Ordinal) ? Path.Combine(GameFiles.Managed, file) : file;
                File.Copy(Path.Combine(game, GameFiles.Data, relative), Path.Combine(fixture, relative));
            }
        }

        private static void TestRoundTrip(GameSession session, string game, string fixture, string runtime)
        {
            File.WriteAllText(Files.Status, "ok 99");
            using (File.Open(Files.Status, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Tests.Equal(true, session.Prepare(report => true), "prepare with locked previous status");
            Tests.Equal(true, session.Pending, "recovery journal");
            Tests.Equal(true, File.Exists(runtime), "runtime written");
            foreach (var manifest in UnityManifest.Required)
            {
                var updated = ManifestFormat.Parse(File.ReadAllBytes(Path.Combine(fixture, manifest.Name)));
                var before = ManifestFormat.Parse(File.ReadAllBytes(Path.Combine(game, GameFiles.Data, manifest.Name)));
                if (manifest.Name == GameFiles.Scripts)
                {
                    var name = updated.Element("names").Elements().Last();
                    var flag = updated.Element("types").Elements().Last();
                    Tests.Equal(GameFiles.Runtime, name.Value, "runtime name");
                    Tests.Equal("16", flag.Value, "runtime registration");
                    name.Remove();
                    flag.Remove();
                }
                else
                {
                    var entry = updated.Element("root").Elements().Last();
                    Tests.Equal(Product.Runtime, entry.Element("assemblyName").Value, "startup assembly");
                    Tests.Equal("Begin", entry.Element("methodName").Value, "startup method");
                    entry.Remove();
                }
                Tests.Equal(true, XNode.DeepEquals(before, updated), "unchanged existing entries");
            }
            session.Restore();
            Tests.Equal(false, File.Exists(runtime), "runtime removed");
            Tests.Equal(false, session.Pending, "journal removed");
            foreach (var manifest in UnityManifest.Required)
                Tests.Equal(true, File.ReadAllBytes(Path.Combine(fixture, manifest.Name))
                    .SequenceEqual(File.ReadAllBytes(Path.Combine(game, GameFiles.Data, manifest.Name))), "exact restoration");
        }

        private static void TestLegacyRecovery(GameSession session, string root, string fixture, string runtime)
        {
            foreach (var manifest in UnityManifest.Required)
            {
                byte[] original = File.ReadAllBytes(Path.Combine(fixture, manifest.Name));
                if (GameFiles.Fingerprint(original) != manifest.ReferenceHash) return;
            }
            session.Prepare(report => true);
            string scripts = Path.Combine(fixture, GameFiles.Scripts);
            string startup = Path.Combine(fixture, GameFiles.Startup);
            string names = File.ReadAllText(Path.Combine(Files.Home, GameFiles.Scripts + ".backup"));
            string entries = File.ReadAllText(Path.Combine(Files.Home, GameFiles.Startup + ".backup"));
            names = names.Insert(names.IndexOf(']'), ",\"KleptoRuntime.dll\"");
            Files.WriteText(scripts, names.Insert(names.LastIndexOf(']'), ",16"));
            const string legacy = ",{\"assemblyName\":\"KleptoRuntime\",\"nameSpace\":\"Klepto\",\"className\":\"Overlay\","
                + "\"methodName\":\"Begin\",\"loadTypes\":1,\"isUnityClass\":false}";
            Files.WriteText(startup, entries.Insert(entries.IndexOf(']'), legacy));
            string[] journal = File.ReadAllLines(Files.Journal);
            Files.WriteText(Files.Journal, string.Join("\n", journal.Take(2)));
            new GameSession(root).Restore();
            Tests.Equal(false, session.Pending || File.Exists(runtime), "5.0 recovery");
            foreach (var manifest in UnityManifest.Required)
                Tests.Equal(manifest.ReferenceHash, GameFiles.Fingerprint(File.ReadAllBytes(Path.Combine(fixture, manifest.Name))),
                    "5.0 original restored");
        }

        private static void TestUpdate(GameSession session, string steamApps, string startup, byte[] original, string runtime)
        {
            File.WriteAllText(Path.Combine(steamApps, "appmanifest_3241660.acf"), "  \"buildid\"  \"99999999\"\n");
            byte[] changed = Encoding.UTF8.GetPreamble().Concat(original).Concat(new byte[] { 10 }).ToArray();
            File.WriteAllBytes(startup, changed);
            bool prompted = false;
            bool started = session.Prepare(report =>
            {
                prompted = true;
                Tests.Equal("unverified", report.Result, "new build needs review");
                Tests.Equal("99999999", report.SteamBuild, "Steam build id");
                Tests.Equal(true, report.ChangedFiles.Contains(GameFiles.Startup), "manifest diff");
                Tests.Equal(true, File.Exists(report.PathOnDisk), "automatic dump on update");
                return false;
            });
            Tests.Equal(true, prompted, "asked before writing");
            Tests.Equal(false, started, "declined");
            Tests.Equal(false, File.Exists(runtime) || session.Pending, "cancel leaves no session");
            Tests.Equal(true, File.ReadAllBytes(startup).SequenceEqual(changed), "cancel preserves JSON");

            session.Prepare(report => true);
            session.Restore();
            Tests.Equal(true, File.ReadAllBytes(startup).SequenceEqual(changed), "new build BOM preserved");
            session.Prepare(report => true);
            File.WriteAllBytes(startup, original);
            session.Restore();
            Tests.Equal(true, File.ReadAllBytes(startup).SequenceEqual(original), "Steam update preserved");
            Tests.Equal(false, session.Pending, "partially restored session");
        }

        private static void TestConflicts(GameSession session, string startup, byte[] original, string runtime)
        {
            session.Prepare(report => true);
            byte[] applied = File.ReadAllBytes(startup);
            File.AppendAllText(startup, " ");
            ExpectConflict(session.Restore, "external edit");
            Tests.Equal(true, session.Pending, "keep journal on conflict");
            File.WriteAllBytes(startup, applied);
            string backup = Path.Combine(Files.Home, GameFiles.Startup + ".backup");
            File.AppendAllText(backup, " ");
            ExpectConflict(session.Restore, "invalid backup");
            File.WriteAllBytes(backup, original);
            session.Restore();
            Tests.Equal(false, File.Exists(runtime), "recovered after conflict");

            bool raced = false;
            ExpectConflict(() => session.Prepare(report =>
            {
                raced = true;
                File.AppendAllText(startup, " ");
                return true;
            }), "changed since inspection");
            Tests.Equal(true, raced, "confirmation before second read");
            Tests.Equal(false, File.Exists(runtime) || session.Pending, "no session after race");
            File.WriteAllBytes(startup, original);
        }

        private static void ExpectConflict(Action action, string name)
        {
            bool rejected = false;
            try { action(); }
            catch (IOException) { rejected = true; }
            Tests.Equal(true, rejected, name);
        }
    }
}
