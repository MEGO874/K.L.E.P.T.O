using System;
using System.Globalization;
using System.IO;

namespace Klepto
{
    internal sealed class StatusMonitor
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
        private const int MaxSignalBytes = 32;
        private const string Waiting = "Waiting for Unity";
        private readonly DateTime sessionStart;
        private DateTime lastUpdate;
        private string lastLabel = Waiting;

        public StatusMonitor(DateTime sessionStart)
        {
            this.sessionStart = sessionStart;
        }

        public string Read(DateTime now)
        {
            try { Refresh(now); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            return now - lastUpdate <= Timeout ? lastLabel : Waiting;
        }

        private void Refresh(DateTime now)
        {
            string path = Files.Status;
            DateTime updated = File.GetLastWriteTimeUtc(path);
            if (updated < sessionStart || updated <= lastUpdate || updated > now || now - updated > Timeout) return;

            // Windows needs delete sharing for the writer to replace a file still open for reading.
            using (var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                if (input.Length == 0 || input.Length > MaxSignalBytes) return;
                using (var reader = new StreamReader(input))
                {
                    string label = Parse(reader.ReadToEnd());
                    if (label == null) return;
                    lastLabel = label;
                    lastUpdate = updated;
                }
            }
        }

        private static string Parse(string signal)
        {
            if (signal == "ready") return "Loading";
            if (signal == "error") return "Overlay error";
            if (signal == "outline") return "Labels only";
            if (!signal.StartsWith("ok ", StringComparison.Ordinal)) return null;
            int count;
            return int.TryParse(signal.Substring(3), NumberStyles.None, CultureInfo.InvariantCulture, out count)
                ? "Objects: " + count : null;
        }
    }
}
