using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Klepto
{
    internal sealed class HudFont : IDisposable
    {
        private Texture2D atlas;
        private Font systemFont;
        private GUIStyle fallback;

        public void Load()
        {
            try
            {
                var bytes = File.ReadAllBytes(Files.Font);
                var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!image.LoadImage(bytes, true))
                {
                    Object.Destroy(image);
                    return;
                }
                image.wrapMode = TextureWrapMode.Clamp;
                image.filterMode = FilterMode.Bilinear;
                atlas = image;
            }
            catch (Exception error) { Debug.LogWarning(error.Message); }
        }

        public float Measure(string text, bool packed, float scale)
        {
            if (atlas && packed) return text.Length * Glyphs.Advance * scale + 4;
            return SystemStyle(scale).CalcSize(new GUIContent(text)).x + 6;
        }

        public void Draw(Rect rect, string text, Color color, float scale, bool packed)
        {
            if (!atlas || !packed)
            {
                DrawSystemText(rect, text, color, scale);
                return;
            }

            GUI.color = color;
            float advance = Glyphs.Advance * scale;
            float x = rect.center.x - (advance * text.Length + (Glyphs.CellWidth - Glyphs.Advance) * scale) / 2;
            float y = Mathf.Round(rect.center.y - Glyphs.CellHeight * scale / 2);
            foreach (char character in text)
            {
                int index = Glyphs.Index(character);
                if (index > 0)
                {
                    var cell = new Rect(Mathf.Round(x), y, Glyphs.CellWidth * scale, Glyphs.CellHeight * scale);
                    GUI.DrawTextureWithTexCoords(cell, atlas, Coordinates(index), true);
                }
                x += advance;
            }
        }

        private static Rect Coordinates(int index)
        {
            const float width = 1f / Glyphs.Columns;
            float height = 1f / Glyphs.Rows;
            return new Rect(index % Glyphs.Columns * width, 1 - (index / Glyphs.Columns + 1) * height, width, height);
        }

        private GUIStyle SystemStyle(float scale)
        {
            if (fallback == null)
            {
                string[] families = { "Consolas", "Lucida Console", "Arial" };
                try { systemFont = Font.CreateDynamicFontFromOSFont(families, 17); }
                catch (UnityException error) { Debug.LogWarning(error.Message); }
                fallback = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter, richText = false, wordWrap = false,
                    fontStyle = FontStyle.Bold, padding = new RectOffset()
                };
                if (systemFont) fallback.font = systemFont;
                fallback.normal.textColor = Color.white;
            }
            fallback.fontSize = Mathf.RoundToInt(Glyphs.PointSize * scale);
            return fallback;
        }

        private void DrawSystemText(Rect rect, string text, Color color, float scale)
        {
            GUIStyle style = SystemStyle(scale);
            Rect shadow = rect;
            shadow.x += 2;
            shadow.y += 2;
            GUI.color = Color.black;
            GUI.Label(shadow, text, style);
            GUI.color = color;
            GUI.Label(rect, text, style);
        }

        public void Dispose()
        {
            if (atlas) Object.Destroy(atlas);
            if (systemFont) Object.Destroy(systemFont);
        }
    }
}
