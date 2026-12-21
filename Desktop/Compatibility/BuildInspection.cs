using System;
using System.Collections.Generic;
using System.IO;

namespace Klepto
{
    internal sealed class BuildInspection
    {
        private readonly string dataDirectory;
        private readonly string managed;
        private readonly Dictionary<string, byte[]> updates = new Dictionary<string, byte[]>();
        public readonly BuildReport Report;

        public BuildInspection(string root)
        {
            dataDirectory = Path.Combine(root, GameFiles.Data);
            managed = Path.Combine(dataDirectory, GameFiles.Managed);
            Report = new BuildReport(root);
            if (!File.Exists(Path.Combine(root, "REPO.exe"))) Report.Problems.Add("REPO.exe was not found.");
            try
            {
                GameFiles.RejectLink(root);
                GameFiles.RejectLink(dataDirectory);
                foreach (var manifest in UnityManifest.Required) CheckManifest(manifest.Name);
                GameFiles.RejectLink(managed);
                CheckConflicts(root);
                new ApiCheck(Report).Inspect(managed);
            }
            catch (Exception error)
            {
                Report.Problems.Add("Cannot inspect the game installation (" + error.GetType().Name + ").");
            }
            Report.Complete();
        }

        private void CheckConflicts(string root)
        {
            if (File.Exists(Path.Combine(managed, GameFiles.Runtime)))
                Report.Problems.Add("KleptoRuntime.dll already exists. Restore the previous session first.");
            if (File.Exists(Path.Combine(managed, "ContourRuntime.dll")) ||
                File.Exists(Path.Combine(root, @"BepInEx\plugins\Contour\Contour.dll")))
                Report.Problems.Add("Remove the previous overlay before starting this one.");
        }

        private void CheckManifest(string name)
        {
            try
            {
                byte[] original = GameFiles.Read(Path.Combine(dataDirectory, name));
                Report.Sha256[name] = GameFiles.Fingerprint(original);
                updates[name] = ManifestFormat.Prepare(name, original, Report);
            }
            catch (InvalidDataException error) { Report.Problems.Add(name + ": " + error.Message); }
            catch (Exception error) { Report.Problems.Add(name + ": cannot read JSON (" + error.GetType().Name + ")."); }
        }

        public void BackUp(string root, byte[] runtime)
        {
            if (!Report.Passed) throw new InvalidOperationException("Build checks failed.");
            foreach (var file in Report.Sha256)
            {
                if (!file.Key.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) continue;
                if (GameFiles.Fingerprint(GameFiles.Read(Path.Combine(managed, file.Key))) != file.Value)
                    throw new IOException(file.Key + " changed during inspection. Please retry.");
            }

            var journal = new List<string> { root, GameFiles.Fingerprint(runtime) };
            foreach (var manifest in UnityManifest.Required)
            {
                string hash = Report.Sha256[manifest.Name];
                manifest.BackUp(dataDirectory, hash);
                journal.Add(hash);
                journal.Add(GameFiles.Fingerprint(updates[manifest.Name]));
            }
            Files.WriteText(Files.Journal, string.Join("\n", journal));
        }

        public void Apply()
        {
            foreach (var manifest in UnityManifest.Required)
                manifest.Apply(dataDirectory, Report.Sha256[manifest.Name], updates[manifest.Name]);
        }
    }
}
