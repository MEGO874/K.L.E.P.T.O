using UnityEngine;

namespace Klepto
{
    internal static class Markers
    {
        private static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
        }

        public static void Line(Vector2 from, Vector2 to, Color color, float thickness)
        {
            var delta = to - from;
            if (delta.sqrMagnitude < 1) return;
            var previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, from);
            Fill(new Rect(from.x, from.y, delta.magnitude, thickness), color);
            GUI.matrix = previous;
        }

        public static void Corners(Rect box, Color color, float thickness)
        {
            float length = Mathf.Min(18, Mathf.Min(box.width, box.height) * 0.3f);
            if (length < 2) return;
            for (int corner = 0; corner < 4; corner++)
            {
                bool left = (corner & 1) == 0;
                bool top = (corner & 2) == 0;
                float x = left ? box.x : box.xMax;
                float y = top ? box.y : box.yMax;
                Fill(new Rect(left ? x : x - length + thickness, y, length, thickness), color);
                Fill(new Rect(x, top ? y : y - length + thickness, thickness, length), color);
            }
        }

        public static Vector2 EdgeArrow(Projection view, Vector2 point, bool behind, Color color)
        {
            const float marginX = 95, marginY = 46;
            var center = new Vector2(view.Width / 2f, view.Height / 2f);
            var direction = (point - center) * (behind ? -1 : 1);
            if (direction.sqrMagnitude < 1) direction = Vector2.down;

            float x = (center.x - marginX) / Mathf.Max(0.01f, Mathf.Abs(direction.x));
            float y = (center.y - marginY) / Mathf.Max(0.01f, Mathf.Abs(direction.y));
            Vector2 origin = center + direction * Mathf.Min(x, y);
            Vector2 unit = direction.normalized;
            Vector2 normal = new Vector2(-unit.y, unit.x);
            Line(origin + unit * 8 + normal * 5, origin + unit * 16, color, 2);
            Line(origin + unit * 8 - normal * 5, origin + unit * 16, color, 2);
            return origin;
        }
    }
}
