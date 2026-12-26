using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Klepto
{
    internal sealed class GameMenu : IDisposable
    {
        private const float DragInterval = 0.065f;
        private const float InputLock = 0.12f;
        private const float RefreshLockAt = 0.10f;
        private readonly Settings settings;
        private readonly RunTools tools = new RunTools();
        private readonly AbilityInput abilities = new AbilityInput();
        private readonly PanelCanvas abilityCanvas = new PanelCanvas();
        private Texture2D image;
        private long imageStamp;
        private bool open;
        private bool cursorVisible;
        private CursorLockMode cursorLock;
        private MenuRow? drag;
        private float nextDrag;

        public GameMenu(Settings settings)
        {
            this.settings = settings;
        }

        private static Rect Bounds()
        {
            float scale = Mathf.Clamp(Screen.height / 1080f, 0.9f, 1.45f);
            scale = Mathf.Min(scale, (Screen.height - 30f) / AbilityPanel.TotalHeight, (Screen.width - 30f) / RunPanel.TotalWidth);
            float width = Mathf.Round(MenuLayout.Width * scale);
            float height = Mathf.Round(MenuLayout.Height * scale);
            return new Rect(Mathf.Round((Screen.width - RunPanel.TotalWidth * scale) / 2),
                Mathf.Round((Screen.height - AbilityPanel.TotalHeight * scale) / 2), width, height);
        }

        private static Rect AbilityBounds(Rect menu)
        {
            float scale = menu.width / MenuLayout.Width;
            return new Rect(menu.x, menu.yMax + RunPanel.Gap * scale, RunPanel.TotalWidth * scale, AbilityPanel.Height * scale);
        }

        private static Rect PanelBounds(Rect menu)
        {
            float scale = menu.width / MenuLayout.Width;
            return new Rect(menu.xMax + RunPanel.Gap * scale, menu.y, RunPanel.Width * scale, menu.height);
        }

        public void RefreshImage()
        {
            if (!open || !File.Exists(Files.Menu)) return;
            long stamp = File.GetLastWriteTimeUtc(Files.Menu).Ticks;
            if (stamp == imageStamp) return;
            if (!image) image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!image.LoadImage(File.ReadAllBytes(Files.Menu), false)) return;
            image.filterMode = FilterMode.Bilinear;
            imageStamp = stamp;
        }

        private void Toggle()
        {
            open = !open;
            drag = null;
            if (!open)
            {
                tools.Close();
                abilities.Cancel();
                Cursor.lockState = cursorLock;
                Cursor.visible = cursorVisible;
                return;
            }

            cursorVisible = Cursor.visible;
            cursorLock = Cursor.lockState;
            CaptureInput();
            RefreshImage();
        }

        public void CaptureInput()
        {
            if (!open || !Application.isFocused) return;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            var director = GameDirector.instance;
            if (!director || !PlayerController.instance) return;
            if (GameFields.Read(director, "DisableInputTimer", 0f) < RefreshLockAt) director.SetDisableInput(InputLock);
            if (GameFields.Read(director, "disableEscMenuTimer", 0f) < RefreshLockAt) director.SetDisableEscMenu(InputLock);
        }

        public bool HandleInput(float now)
        {
            if (!Application.isFocused)
            {
                tools.EndSearch();
                abilities.Cancel();
                return false;
            }
            var keyboard = Keyboard.current;
            bool toggleMenu = keyboard != null && (keyboard.insertKey.wasPressedThisFrame || keyboard.homeKey.wasPressedThisFrame);
            bool toggleAll = keyboard != null && keyboard.f8Key.wasPressedThisFrame;
            bool editing = tools.Searching || abilities.Listening;
            bool chat = ChatManager.instance && !ChatManager.instance.StateIsInactive();
            if (chat) abilities.Cancel();
            if (keyboard != null && !chat && !tools.Searching && !toggleMenu)
                tools.Show(abilities.Read(keyboard), now);
            if (!open && !toggleMenu && !toggleAll) return false;

            string previous = Profile.Encode(settings);
            if (toggleMenu) Toggle();
            if (toggleAll && !editing) settings.Enabled = !settings.Enabled;
            if (open) tools.Update(keyboard);
            if (open && keyboard != null && !editing) HandleKeys(keyboard);
            if (open && Mouse.current != null) HandleMouse(Mouse.current, now);
            return previous != Profile.Encode(settings);
        }

        private void HandleKeys(Keyboard keyboard)
        {
            if (keyboard.escapeKey.wasPressedThisFrame) Toggle();
            if (keyboard.rightArrowKey.wasPressedThisFrame) settings.SelectTab((int)settings.Tab + 1);
            else if (keyboard.leftArrowKey.wasPressedThisFrame) settings.SelectTab((int)settings.Tab - 1);
            if (keyboard.upArrowKey.wasPressedThisFrame) settings.MoveSelection(-1);
            if (keyboard.downArrowKey.wasPressedThisFrame) settings.MoveSelection(1);
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame) settings.Adjust(1);
            if (keyboard.minusKey.wasPressedThisFrame || keyboard.numpadMinusKey.wasPressedThisFrame) settings.Adjust(-1);
            if (keyboard.equalsKey.wasPressedThisFrame || keyboard.numpadPlusKey.wasPressedThisFrame) settings.Adjust(1);
        }

        private void HandleMouse(Mouse mouse, float now)
        {
            Vector2 position = mouse.position.ReadValue();
            Rect area = Bounds();
            var panel = PanelBounds(area);
            Vector2 point = new Vector2(position.x, Screen.height - position.y);
            bool click = mouse.leftButton.wasPressedThisFrame;
            if (click)
            {
                tools.EndSearch();
                abilities.Cancel();
                Rect bar = AbilityBounds(area);
                if (bar.Contains(point))
                {
                    drag = null;
                    tools.Show(abilities.Click((int)((point.x - bar.x) * RunPanel.TotalWidth / bar.width),
                        (int)((point.y - bar.y) * AbilityPanel.Height / bar.height)), now);
                    return;
                }
            }
            if (panel.Contains(point))
            {
                drag = null;
                tools.MouseInput((int)((point.x - panel.x) * RunPanel.Width / panel.width),
                    (int)((point.y - panel.y) * RunPanel.Height / panel.height), mouse.scroll.ReadValue().y, click, now);
                return;
            }
            int x = (int)((position.x - area.x) * MenuLayout.Width / area.width);
            int y = (int)((Screen.height - position.y - area.y) * MenuLayout.Height / area.height);
            if (click)
            {
                MenuLayout.Click(settings, x, y);
                if (MenuLayout.IsSlider(x, y)) drag = settings.Selection;
                return;
            }

            if (!mouse.leftButton.isPressed) drag = null;
            if (!drag.HasValue || now < nextDrag) return;
            MenuLayout.DragSlider(settings, drag.Value, x);
            nextDrag = now + DragInterval;
        }

        public void Draw()
        {
            if (!open)
            {
                tools.Draw(false, default(Rect));
                return;
            }
            GUI.color = Color.white;
            Rect area = Bounds();
            if (image) GUI.DrawTexture(area, image, ScaleMode.StretchToFill, true);
            tools.Draw(true, PanelBounds(area));
            abilityCanvas.Begin(AbilityBounds(area), RunPanel.TotalWidth, AbilityPanel.Height);
            abilities.Draw(abilityCanvas);
        }

        public void Dispose()
        {
            if (open) Toggle();
            Survival.Disable();
            if (image) Object.Destroy(image);
        }
    }
}
