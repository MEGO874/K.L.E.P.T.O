using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Klepto
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                BundledFiles.RegisterMetadataReader();
                if (args.Length > 0) return RunCommand(args);
                SetProcessDPIAware();
                bool first;
                using (var mutex = new Mutex(true, @"Local\KleptoREPO", out first))
                {
                    if (!first)
                    {
                        MessageBox.Show("The settings window is already open.", Product.Name);
                        return 0;
                    }

                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.Run(new SettingsWindow(new GameSession(Product.GamePath)));
                    return 0;
                }
            }
            catch (Exception error)
            {
                if (args.Length == 0)
                    MessageBox.Show(error.Message, Product.Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        private static int RunCommand(string[] args)
        {
            if (args[0] != "--dump" || args.Length > 3) return 64;
            var session = new GameSession(args.Length > 1 ? args[1] : Product.GamePath);
            var report = session.Dump(args.Length > 2 ? args[2] : null);
            return report.Passed ? 0 : 2;
        }
    }
}
