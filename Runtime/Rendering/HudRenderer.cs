using System;
using System.Collections.Generic;
using UnityEngine;

namespace Klepto
{
    internal sealed class HudRenderer : IDisposable
    {
        private const int PlacementAttempts = 10;
        private const float Margin = 4;
        private readonly Settings settings;
        private readonly TargetColors colors;
        private readonly HudFont font = new HudFont();
        private readonly List<Rect> occupied = new List<Rect>();

        public HudRenderer(Settings settings, TargetColors colors)
        {
            this.settings = settings;
            this.colors = colors;
            font.Load();
        }

        public void Draw(VisibleScene scene)
        {
            occupied.Clear();
            foreach (var target in scene.Targets)
                if (target.Visible) DrawTarget(scene.View, target);
        }

        private void DrawTarget(Projection view, Target target)
        {
            Color color = colors.Caption(target);
            Vector3 world = target.HasBounds ? target.Bounds.center : target.Anchor.position;
            Vector3 viewport = view.Camera.WorldToViewportPoint(world);
            bool outside = viewport.z <= 0.05f || viewport.x < 0 || viewport.y < 0 || viewport.x > 1 || viewport.y > 1;
            if (outside && !HasEdgeMarker(target)) return;

            Vector2 point = view.ToPixels(viewport);
            if (outside) point = Markers.EdgeArrow(view, point, viewport.z < 0, color);
            float y = DrawMarkers(view, target, point, world, color);
            int distance = Mathf.RoundToInt(Vector3.Distance(view.Eye, world));
            string text = target.Caption(settings, distance);
            if (text.Length == 0) return;

            float scale = Mathf.Clamp(Mathf.Round(view.Height / 108f), 8, 18) / Glyphs.Advance;
            float width = font.Measure(text, target.Packed, scale);
            Rect rect = Place(view, point, y, width, Glyphs.CellHeight * scale);
            font.Draw(rect, text, color, scale, target.Packed);
        }

        private static bool HasEdgeMarker(Target target)
        {
            return target.Kind == TargetKind.Head || target.Group == Category.Extraction;
        }

        private float DrawMarkers(Projection view, Target target, Vector2 point, Vector3 world, Color color)
        {
            if (HasEdgeMarker(target)) return point.y - 5;
            float y = point.y - 15 * view.Scale;

            if (target.Kind == TargetKind.Monster)
            {
                if (settings.ShowLines) DrawSnapline(view, point, color);
                if (!target.HasBounds || !settings.ShowOutline(Category.Monsters)) return y;
                Rect box = view.Box(target.Bounds);
                if (box.width <= 0) return y;
                Markers.Corners(box, color, Mathf.Max(1, settings.Thickness * view.Scale));
                return box.yMin - Margin;
            }

            if (!target.HasBounds) return y;
            Vector3 top = world + Vector3.up * target.Bounds.extents.y;
            float topY = (1 - view.Camera.WorldToViewportPoint(top).y) * view.Height;
            return Mathf.Min(y, topY - Margin);
        }

        private static void DrawSnapline(Projection view, Vector2 point, Color color)
        {
            color.a = 0.68f;
            var origin = new Vector2(view.Width / 2f, view.Height - 8);
            Markers.Line(origin, point, color, Mathf.Max(1, view.Scale * 1.25f));
        }

        private Rect Place(Projection view, Vector2 point, float top, float width, float height)
        {
            float x = Mathf.Clamp(point.x - width / 2, Margin, view.Width - width - Margin);
            float preferred = Mathf.Clamp(top - height, Margin, view.Height - height - Margin);
            var rect = new Rect(x, preferred, width, height);
            for (int i = 0; i < PlacementAttempts && Overlaps(rect); i++)
            {
                float shift = i / 2 * (height + 1);
                float next = i % 2 == 0 ? preferred - height - 1 - shift : point.y + 10 + shift;
                if (next >= Margin && next < view.Height - height - Margin) rect.y = next;
            }
            occupied.Add(rect);
            return rect;
        }

        private bool Overlaps(Rect candidate)
        {
            foreach (var previous in occupied)
                if (previous.Overlaps(candidate)) return true;
            return false;
        }

        public void Dispose()
        {
            font.Dispose();
        }
    }
}
