using System;
using System.Diagnostics;
using System.IO;

namespace Klepto
{
    internal sealed class GameSession
    {
        private readonly string root;
        private readonly string dataDirectory;
        private readonly string managed;
        private readonly string runtimeFile;

        public GameSession(string gameDirectory)
        {
            root = Path.GetFullPath(gameDirectory);
            dataDirectory = Path.Combine(root, GameFiles.Data);
            managed = Path.Combine(dataDirectory, GameFiles.Managed);
            runtimeFile = Path.Combine(managed, GameFiles.Runtime);
        }

        public bool Pending { get { return File.Exists(Files.Journal); } }
        public static string Reports { get { return Path.Combine(Files.Home, "Reports"); } }

        public static bool Running()
        {
            Process[] games = Process.GetProcessesByName("REPO");
            foreach (var game in games) game.Dispose();
            return games.Length != 0;
        }

        private void CheckAccess()
        {
            if (!File.Exists(Path.Combine(root, "REPO.exe"))) throw new IOException("REPO.exe was not found.");
            if (Running()) throw new IOException("Close R.E.P.O. first.");
            foreach (string directory in new[] { root, dataDirectory, managed, Files.Home })
                GameFiles.RejectLink(directory);
        }

        public BuildReport Dump(string folder = null)
        {
            var report = new BuildInspection(root).Report;
            report.Save(folder ?? Reports);
            return report;
        }

        public bool Prepare(Func<BuildReport, bool> confirm)
        {
            Directory.CreateDirectory(Files.Home);
            if (Running()) throw new IOException("Close R.E.P.O. first.");
            if (Pending) Restore();

            var inspection = new BuildInspection(root);
            var report = inspection.Report;
            if (!report.IsReference)
            {
                report.Save(Reports);
                if (!report.Passed)
                    throw new IOException(report.Summary() + "\n\nLaunch blocked. Report saved to:\n" + report.PathOnDisk);
                if (!confirm(report)) return false;
            }

            CheckAccess();
            byte[] runtime = BundledFiles.Read("runtime");
            File.Delete(Files.Status);
            inspection.BackUp(root, runtime);
            try
            {
                using (var output = new FileStream(runtimeFile, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    output.Write(runtime, 0, runtime.Length);
                    output.Flush(true);
                }
                inspection.Apply();
                return true;
            }
            catch
            {
                Restore();
                throw;
            }
        }

        public void Restore()
        {
            if (!Pending) return;
            CheckAccess();
            string[] journal = File.ReadAllLines(Files.Journal);
            var manifests = UnityManifest.Required;
            if ((journal.Length != 2 && journal.Length != 2 + 2 * manifests.Length) ||
                !root.Equals(journal[0], StringComparison.OrdinalIgnoreCase))
                throw new IOException("Invalid recovery journal or different game folder.");

            for (int i = manifests.Length - 1; i >= 0; i--)
                manifests[i].Restore(dataDirectory, journal, i);

            RemoveRuntime(journal[1]);
            File.Delete(Files.Journal);
        }

        private void RemoveRuntime(string expectedHash)
        {
            if (!File.Exists(runtimeFile)) return;
            if (GameFiles.Fingerprint(GameFiles.Read(runtimeFile)) != expectedHash)
                throw new IOException("The runtime file changed. It has been left in place.");
            File.Delete(runtimeFile);
        }
    }
}
