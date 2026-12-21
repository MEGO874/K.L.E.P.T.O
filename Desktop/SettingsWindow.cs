using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Klepto
{
    internal sealed class SettingsWindow : Form
    {
        private const int PollMilliseconds = 95;
        private const int StatusMilliseconds = 670;
        private readonly Timer timer = new Timer { Interval = PollMilliseconds };
        private readonly Settings settings = new Settings();
        private readonly SessionController controller;
        private readonly MenuRenderer renderer;
        private readonly float scale;
        private DateTime nextStatus;
        private Bitmap frame;
        private string lastTexture;
        private Point? dragOrigin;
        private MenuRow? slider;
        private bool closeAfterGame;

        public SettingsWindow(GameSession session)
        {
            controller = new SessionController(session);
            renderer = new MenuRenderer(settings);
            Text = Product.Name;
            ShowIcon = false;
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            DoubleBuffered = true;
            StartPosition = FormStartPosition.CenterScreen;
            using (var canvas = CreateGraphics())
                scale = Math.Min(canvas.DpiX / 96f, (Screen.PrimaryScreen.WorkingArea.Height - 16f) / MenuLayout.FullHeight);
            ClientSize = new Size((int)(MenuLayout.Width * scale), (int)(MenuLayout.FullHeight * scale));
            timer.Tick += RefreshState;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Product.LoadProfile(settings);
            MenuImages.ExportFont();
            RefreshState(this, EventArgs.Empty);
            timer.Start();
        }

        private void RefreshState(object sender, EventArgs args)
        {
            try
            {
                bool changed = Profile.Reload(settings);
                if (DateTime.UtcNow >= nextStatus)
                {
                    nextStatus = DateTime.UtcNow.AddMilliseconds(StatusMilliseconds);
                    changed |= PollSession();
                }

                if (closeAfterGame && !controller.KeepOpen) Close();
                else if (changed || frame == null || lastTexture == null) Redraw();
            }
            catch (IOException) { lastTexture = null; }
            catch (UnauthorizedAccessException error) { Alert(error); }
        }

        private bool PollSession()
        {
            string previous = controller.Status;
            SessionAction previousAction = controller.Action;
            try { controller.Poll(); }
            catch (Exception error)
            {
                if (!controller.KeepOpen) WindowState = FormWindowState.Normal;
                Alert(error);
            }
            return previous != controller.Status || previousAction != controller.Action;
        }

        private void Redraw()
        {
            string encoded = Profile.Encode(settings);
            if (encoded != lastTexture)
            {
                using (var image = renderer.Render(MenuImages.TextureScale))
                    MenuImages.Save(image, Files.Menu);
                lastTexture = encoded;
            }
            var previous = frame;
            frame = renderer.Render(scale, controller.Status, controller.Button, controller.Action == SessionAction.Unavailable);
            if (previous != null) previous.Dispose();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (frame != null) e.Graphics.DrawImageUnscaled(frame, 0, 0);
        }

        private void ActivateButton()
        {
            if (controller.Action == SessionAction.Minimize)
            {
                WindowState = FormWindowState.Minimized;
                return;
            }

            try { controller.Activate(ConfirmBuild); }
            catch (Exception error) { Alert(error); }
            PollSession();
            Redraw();
        }

        private bool ConfirmBuild(BuildReport report)
        {
            string message = report.Summary() + "\n\n" + report.PathOnDisk + "\n\nStart this build anyway?";
            return MessageBox.Show(this, message, Product.Name, MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        private void DumpBuild()
        {
            try
            {
                var report = controller.Dump();
                string message = report.Summary() + "\n\n" + report.PathOnDisk + "\n\nShow report in Explorer?";
                var icon = report.Passed ? MessageBoxIcon.Information : MessageBoxIcon.Warning;
                if (MessageBox.Show(this, message, Product.Name, MessageBoxButtons.YesNo, icon) == DialogResult.Yes)
                    Process.Start("explorer.exe", "/select,\"" + report.PathOnDisk + "\"");
            }
            catch (Exception error) { Alert(error); }
        }

        private void Alert(Exception error)
        {
            MessageBox.Show(this, error.Message, Product.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void SaveChanges()
        {
            try
            {
                Profile.Save(settings);
                Redraw();
            }
            catch (Exception error) { Alert(error); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int x = (int)(e.X / scale);
            int y = (int)(e.Y / scale);

            if (y < MenuLayout.HeaderHeight)
            {
                if (x >= MenuLayout.CloseLeft) { Close(); return; }
                if (x >= MenuLayout.MinimizeLeft) { WindowState = FormWindowState.Minimized; return; }
                if (x < MenuLayout.MasterLeft) { dragOrigin = e.Location; return; }
            }

            if (y >= MenuLayout.Height)
            {
                if (y < MenuLayout.ActionTop || y >= MenuLayout.ActionTop + MenuLayout.ActionHeight) return;
                if (x >= MenuLayout.DumpLeft && x < MenuLayout.DumpLeft + MenuLayout.DumpWidth) DumpBuild();
                if (x >= MenuLayout.ActionLeft && x < MenuLayout.Width - MenuLayout.Padding) ActivateButton();
                return;
            }

            MenuLayout.Click(settings, x, y);
            if (MenuLayout.IsSlider(x, y)) slider = settings.Selection;
            SaveChanges();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (dragOrigin.HasValue)
            {
                Location = new Point(Left + e.X - dragOrigin.Value.X, Top + e.Y - dragOrigin.Value.Y);
                return;
            }
            if (!slider.HasValue) return;
            MenuLayout.DragSlider(settings, slider.Value, (int)(e.X / scale));
            SaveChanges();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            dragOrigin = null;
            slider = null;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (controller.KeepOpen)
            {
                e.Cancel = true;
                closeAfterGame = true;
                WindowState = FormWindowState.Minimized;
            }
            base.OnFormClosing(e);
        }

        protected override void OnResize(EventArgs e)
        {
            if (WindowState == FormWindowState.Normal) closeAfterGame = false;
            base.OnResize(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                if (frame != null) frame.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
