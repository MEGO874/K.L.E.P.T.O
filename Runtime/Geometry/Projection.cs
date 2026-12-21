using UnityEngine;

namespace Klepto
{
    internal sealed class Projection
    {
        private const float NearClip = 0.08f;
        private const float MaxBoxWidth = 0.85f;
        private const float MaxBoxHeight = 1.3f;
        public readonly Plane[] Planes = new Plane[6];
        public Camera Camera { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public Vector3 Eye { get; private set; }
        public float Scale { get { return Mathf.Clamp(Height / 950f, 0.93f, 1.65f); } }

        public void Update(Camera camera)
        {
            Camera = camera;
            Width = Screen.width;
            Height = Screen.height;
            Eye = camera.transform.position;
            GeometryUtility.CalculateFrustumPlanes(camera.projectionMatrix * camera.worldToCameraMatrix, Planes);
        }

        public Vector2 ToPixels(Vector3 viewport)
        {
            return new Vector2(viewport.x * Width, (1 - viewport.y) * Height);
        }

        public Rect Box(Bounds bounds)
        {
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            Vector2 low = new Vector2(Width, Height);
            Vector2 high = Vector2.zero;

            for (int corner = 0; corner < 8; corner++)
            {
                var point = new Vector3(
                    (corner & 1) == 0 ? min.x : max.x,
                    (corner & 2) == 0 ? min.y : max.y,
                    (corner & 4) == 0 ? min.z : max.z);
                var viewport = Camera.WorldToViewportPoint(point);
                if (viewport.z <= NearClip) return new Rect();
                Vector2 pixel = ToPixels(viewport);
                low = Vector2.Min(low, pixel);
                high = Vector2.Max(high, pixel);
            }

            Vector2 size = high - low;
            if (size.x <= 0 || size.y <= 0 || size.x > Width * MaxBoxWidth || size.y > Height * MaxBoxHeight)
                return new Rect();
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }
    }
}
