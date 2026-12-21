using System;
using System.IO;

namespace Klepto
{
    internal static class StatusTests
    {
        public static void Run()
        {
            DateTime start = DateTime.UtcNow.AddMinutes(-1);
            var monitor = new StatusMonitor(start);
            Tests.Equal("Waiting for Unity", monitor.Read(start), "no status at startup");
            WriteAt("ok 99", start.AddSeconds(-1));
            Tests.Equal("Waiting for Unity", monitor.Read(start), "ignore previous session");
            WriteAt("ready", start.AddSeconds(1));
            Tests.Equal("Loading", monitor.Read(start.AddSeconds(2)), "startup status");
            WriteAt("ok 11", start.AddSeconds(3));
            Tests.Equal("Objects: 11", monitor.Read(start.AddSeconds(4)), "object count");
            WriteAt("ok 12", start.AddSeconds(5));
            using (File.Open(Files.Status, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                Tests.Equal("Objects: 11", monitor.Read(start.AddSeconds(6)), "locked status keeps last count");
                Tests.Equal("Waiting for Unity", new StatusMonitor(start).Read(start.AddSeconds(6)), "first read locked");
            }
            Tests.Equal("Objects: 12", monitor.Read(start.AddSeconds(7)), "retry after lock");
            WriteAt("ok ", start.AddSeconds(8));
            Tests.Equal("Objects: 12", monitor.Read(start.AddSeconds(9)), "partial message");
            File.Delete(Files.Status);
            Tests.Equal("Objects: 12", monitor.Read(start.AddSeconds(10)), "missing during replace");
            Tests.Equal("Waiting for Unity", monitor.Read(start.AddSeconds(16)), "stale signal expires");
            WriteAt("outline", start.AddSeconds(17));
            Tests.Equal("Labels only", monitor.Read(start.AddSeconds(18)), "outline fallback");
            WriteAt("error", start.AddSeconds(19));
            Tests.Equal("Overlay error", monitor.Read(start.AddSeconds(20)), "runtime error still visible");
            TestPublisher();
        }

        private static void WriteAt(string signal, DateTime updated)
        {
            File.WriteAllText(Files.Status, signal);
            File.SetLastWriteTimeUtc(Files.Status, updated);
        }

        private static void TestPublisher()
        {
            var publisher = new StatusPublisher();
            using (File.Open(Files.Status, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Tests.Equal(true, publisher.Publish("ok 80").Wait(5000), "publish tolerates lock");
            Tests.Equal("error", File.ReadAllText(Files.Status), "locked previous file intact");
            bool hasTemporary = Array.Exists(Directory.GetFiles(Files.Home),
                path => Path.GetFileName(path).StartsWith("status.txt.", StringComparison.Ordinal));
            Tests.Equal(false, hasTemporary, "no abandoned temporary files");
            using (File.Open(Files.Status, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                Tests.Equal(true, publisher.Publish("ok 81").Wait(5000), "replace with shared reader");
            Tests.Equal("ok 81", File.ReadAllText(Files.Status), "next heartbeat published");
        }
    }
}
