using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Klepto
{
    internal sealed class RunTools
    {
        private readonly LevelCatalog catalog = new LevelCatalog();
        private readonly ValuableSpawner spawner = new ValuableSpawner();
        private readonly PanelCanvas canvas = new PanelCanvas();
        private readonly RunPanel panel;
        private Keyboard typing;
        private bool refresh = true;
        private string feedback;
        private float expires;
        private string blocked;

        public bool Searching { get { return typing != null; } }

        public RunTools()
        {
            panel = new RunPanel(catalog.Items);
        }

        public void Close()
        {
            EndSearch();
            refresh = true;
        }

        public void Update(Keyboard keyboard)
        {
            if (catalog.Refresh(refresh))
            {
                EndSearch();
                feedback = null;
            }
            refresh = false;
            blocked = ValuableSpawner.BlockReason(catalog);
            if (!Searching) return;
            if (keyboard != typing || keyboard.escapeKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
            {
                EndSearch();
                return;
            }
            string query = catalog.Items.Filter;
            if (keyboard.backspaceKey.wasPressedThisFrame && query.Length > 0)
                catalog.Items.Search(query.Substring(0, query.Length - 1));
        }

        public void EndSearch()
        {
            if (typing != null) typing.onTextInput -= OnText;
            typing = null;
        }

        private void OnText(char c)
        {
            string query = catalog.Items.Filter;
            if (query.Length < 22 && c >= ' ' && c <= '~') catalog.Items.Search(query + c);
        }

        public void MouseInput(int x, int y, float wheel, bool click, float now)
        {
            var control = RunPanel.Hit(x, y);
            if (wheel != 0)
            {
                int sign = wheel > 0 ? 1 : -1;
                if (y >= RunPanel.RowsTop + RunPanel.RowHeight * SpawnList.PageSize && x >= 109 && x < 232)
                    catalog.Items.ChangePrice(sign);
                else catalog.Items.StepPage(-sign);
            }
            if (!click) return;
            switch (control)
            {
                case RunControl.Filter:
                    typing = Keyboard.current;
                    if (typing != null) typing.onTextInput += OnText;
                    break;
                case RunControl.Previous: catalog.Items.StepPage(-1); break;
                case RunControl.Next: catalog.Items.StepPage(1); break;
                case RunControl.Row: catalog.Items.Select((y - RunPanel.RowsTop) / RunPanel.RowHeight); break;
                case RunControl.Less: case RunControl.More:
                    var keyboard = Keyboard.current;
                    int step = keyboard != null && keyboard.shiftKey.isPressed ? 10 : 1;
                    catalog.Items.ChangePrice(control == RunControl.Less ? -step : step);
                    break;
                case RunControl.Spawn: case RunControl.Bag:
                    try { Show(spawner.Spawn(catalog, control == RunControl.Bag, now), now); }
                    catch (Exception error)
                    {
                        Debug.LogException(error);
                        Show("Spawn failed. See Player.log", now);
                    }
                    break;
            }
        }

        public void Show(string text, float now)
        {
            if (text == null) return;
            feedback = text;
            expires = now + 2.5f;
        }

        public void Draw(bool open, Rect bounds)
        {
            bool recent = feedback != null && Time.unscaledTime < expires;
            if (!open)
            {
                if (recent) canvas.Toast(feedback);
                return;
            }
            string message = recent ? feedback : blocked ?? "Wheel: pages    Shift +/-: $5000";
            canvas.Begin(bounds);
            panel.Draw(canvas, catalog.Location ?? "Valuables", Searching, blocked == null, message);
        }
    }
}
