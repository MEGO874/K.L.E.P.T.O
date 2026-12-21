using System;
using System.IO;
using System.Text;

namespace Klepto
{
    internal sealed class UnityManifest
    {
        public static readonly UnityManifest[] Required =
        {
            new UnityManifest(GameFiles.Scripts,
                "D5FA289131AA726F1DC96F0DFD6034408C513523C388E532E507262E9E0490E5",
                "957FF9289067EB951B351D63339128903C7D596271F0EA325D1EA56487B41826"),
            new UnityManifest(GameFiles.Startup,
                "2E1E51DDDF656411F969EC9056CF7F62C424C3B516AFA000EAE073BC26958BBA",
                "AB5C7834662A73791652F2D7C4608D765811B7AD1077ACE7AAAF5CB26551E76F")
        };

        public readonly string Name;
        public readonly string ReferenceHash;
        private readonly string legacyOverlayHash;

        private UnityManifest(string name, string referenceHash, string legacyOverlayHash)
        {
            Name = name;
            ReferenceHash = referenceHash;
            this.legacyOverlayHash = legacyOverlayHash;
        }

        private string BackupPath { get { return Path.Combine(Files.Home, Name + ".backup"); } }

        public void BackUp(string dataDirectory, string expectedHash)
        {
            Files.Write(BackupPath, ReadVerified(Path.Combine(dataDirectory, Name), expectedHash));
        }

        public void Apply(string dataDirectory, string expectedHash, byte[] update)
        {
            string path = Path.Combine(dataDirectory, Name);
            ReadVerified(path, expectedHash);
            Files.Write(path, update);
        }

        private static byte[] ReadVerified(string path, string hash)
        {
            byte[] bytes = GameFiles.Read(path);
            if (GameFiles.Fingerprint(bytes) != hash)
                throw new IOException("File changed: " + Path.GetFileName(path) + ". Check the installation again.");
            return bytes;
        }

        public void Restore(string dataDirectory, string[] journal, int index)
        {
            bool legacy = journal.Length == 2;
            int offset = 2 + index * 2;
            string originalHash = legacy ? ReferenceHash : journal[offset];
            string appliedHash = legacy ? legacyOverlayHash : journal[offset + 1];
            string path = Path.Combine(dataDirectory, Name);
            byte[] current = GameFiles.Read(path);
            string hash = GameFiles.Fingerprint(current);
            if (hash == originalHash) return;
            if (hash == appliedHash)
            {
                Files.Write(path, ReadVerified(BackupPath, originalHash));
                return;
            }

            if (Encoding.UTF8.GetString(current).Contains(Product.Runtime))
                throw new IOException("Modified outside this session: " + Name + ". Verify the game in Steam.");
        }
    }
}
