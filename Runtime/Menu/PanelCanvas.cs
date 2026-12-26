using UnityEngine;

namespace Klepto
{
    internal sealed class PanelCanvas : IPanelCanvas
    {
        private static readonly Color[] Palette =
        {
            new Color32(37, 38, 40, 235), new Color32(51, 60, 71, 255), new Color32(110, 111, 115, 255),
            new Color32(63, 67, 74, 255), new Color32(66, 88, 114, 255), new Color32(226, 226, 226, 255),
            new Color32(186, 190, 197, 255), new Color32(150, 199, 248, 255)
        };

        private Rect area;
        private GUIStyle style;

        private float scaleX, scaleY;

        public void Begin(Rect bounds, int width = RunPanel.Width, int height = RunPanel.Height)
        {
            area = bounds;
            scaleX = area.width / width;
            scaleY = area.height / height;
            if (style == null)
                style = new GUIStyle(GUI.skin.label) { richText = false, wordWrap = false, padding = new RectOffset(),
                    clipping = TextClipping.Clip };
            style.fontSize = Mathf.Max(10, Mathf.RoundToInt(13 * scaleY));
        }

        private Rect Scale(int x, int y, int width, int height)
        {
            return new Rect(area.x + x * scaleX, area.y + y * scaleY, width * scaleX, height * scaleY);
        }

        public void Fill(int x, int y, int width, int height, Shade color)
        {
            GUI.color = Palette[(int)color];
            GUI.DrawTexture(Scale(x, y, width, height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        public void Text(int x, int y, int width, int height, string caption, Shade color, bool center)
        {
            GUI.color = Color.white;
            style.normal.textColor = Palette[(int)color];
            style.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            GUI.Label(Scale(x, y, width, height), caption, style);
        }

        public void Toast(string text)
        {
            Begin(new Rect((Screen.width - RunPanel.Width) / 2, 42, RunPanel.Width, RunPanel.Height));
            Text(1, 1, RunPanel.Width, 23, text, Shade.Background, true);
            Text(0, 0, RunPanel.Width, 23, text, Shade.Notice, true);
        }
    }
}
