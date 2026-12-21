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
            scale = Mathf.Min(scale, (Screen.height - 30f) / MenuLayout.Height, (Screen.width - 30f) / MenuLayout.Width);
            float width = Mathf.Round(MenuLayout.Width * scale);
            float height = Mathf.Round(MenuLayout.Height * scale);
            return new Rect(Mathf.Round((Screen.width - width) / 2), Mathf.Round((Screen.height - height) / 2), width, height);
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
            if (!Application.isFocused) return false;
            var keyboard = Keyboard.current;
            bool toggleMenu = keyboard != null && (keyboard.insertKey.wasPressedThisFrame || keyboard.homeKey.wasPressedThisFrame);
            bool toggleAll = keyboard != null && keyboard.f8Key.wasPressedThisFrame;
            if (!open && !toggleMenu && !toggleAll) return false;

            string previous = Profile.Encode(settings);
            if (toggleMenu) Toggle();
            if (toggleAll) settings.Enabled = !settings.Enabled;
            if (open && keyboard != null) HandleKeys(keyboard);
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
            int x = (int)((position.x - area.x) * MenuLayout.Width / area.width);
            int y = (int)((Screen.height - position.y - area.y) * MenuLayout.Height / area.height);
            if (mouse.leftButton.wasPressedThisFrame)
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
            if (!open || !image) return;
            GUI.color = Color.white;
            GUI.DrawTexture(Bounds(), image, ScaleMode.StretchToFill, true);
        }

        public void Dispose()
        {
            if (open) Toggle();
            if (image) Object.Destroy(image);
        }
    }
}
