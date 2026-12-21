using System;
using System.Diagnostics;
using System.IO;

namespace Klepto
{
    internal enum SessionAction { Launch, Cancel, Minimize, Restore, Unavailable }

    internal sealed class SessionController
    {
        private static readonly TimeSpan LaunchTimeout = TimeSpan.FromSeconds(100);
        private static readonly TimeSpan StatusTimeout = TimeSpan.FromSeconds(10);
        private readonly GameSession session;
        private DateTime started;
        private bool sawGame;
        private bool failed;

        public SessionAction Action { get; private set; }
        public string Status { get; private set; }
        public bool KeepOpen { get { return session.Pending && !failed; } }

        public SessionController(GameSession session)
        {
            this.session = session;
        }

        public string Button
        {
            get
            {
                switch (Action)
                {
                    case SessionAction.Cancel: return "Cancel launch";
                    case SessionAction.Minimize: return "Minimize";
                    case SessionAction.Restore: return "Restore";
                    case SessionAction.Unavailable: return "Close game first";
                    default: return "Start R.E.P.O.";
                }
            }
        }

        public BuildReport Dump()
        {
            if (session.Pending) throw new IOException("Finish the current session before making a report.");
            return session.Dump();
        }

        public void Activate(Func<BuildReport, bool> confirm)
        {
            if (Action == SessionAction.Restore || Action == SessionAction.Cancel)
            {
                if (!GameSession.Running()) Restore();
                return;
            }
            if (Action != SessionAction.Launch) return;

            try
            {
                if (!session.Prepare(confirm)) return;
                started = DateTime.UtcNow;
                sawGame = false;
                Process.Start(new ProcessStartInfo(Product.SteamUri) { UseShellExecute = true });
            }
            catch
            {
                if (session.Pending && !GameSession.Running()) Restore();
                throw;
            }
        }

        private void Restore()
        {
            failed = true;
            session.Restore();
            failed = false;
            sawGame = false;
        }

        public void Poll()
        {
            if (failed)
            {
                SetState("Restore required", SessionAction.Restore);
                return;
            }

            bool running = GameSession.Running();
            if (session.Pending && !running && (sawGame || DateTime.UtcNow - started > LaunchTimeout))
                Restore();

            if (!session.Pending)
            {
                if (running) SetState("Game already open", SessionAction.Unavailable);
                else SetState("Ready", SessionAction.Launch);
                return;
            }

            if (!running)
            {
                SetState("Waiting for Steam", SessionAction.Cancel);
                return;
            }

            sawGame = true;
            SetState(ReadStatus(), SessionAction.Minimize);
        }

        private void SetState(string text, SessionAction action)
        {
            Status = text;
            Action = action;
        }

        private static string ReadStatus()
        {
            if (DateTime.UtcNow - File.GetLastWriteTimeUtc(Files.Status) > StatusTimeout)
                return "Waiting for Unity";

            string signal = File.ReadAllText(Files.Status);
            if (signal == "error") return "Overlay error";
            if (signal == "outline") return "Labels only";
            return signal.StartsWith("ok ", StringComparison.Ordinal) ? "Objects: " + signal.Substring(3) : "Loading";
        }
    }
}
