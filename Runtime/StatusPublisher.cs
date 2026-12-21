using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace Klepto
{
    internal sealed class StatusPublisher
    {
        private Task pending;

        public Task Publish(string signal)
        {
            if (pending != null && !pending.IsCompleted) return pending;
            string path = Files.Status;
            pending = Task.Run(() => Write(path, signal));
            return pending;
        }

        private static void Write(string path, string signal)
        {
            try { Files.Write(path, Encoding.UTF8.GetBytes(signal), flushToDisk: false); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
