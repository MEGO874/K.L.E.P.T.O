using System.Collections.Generic;

namespace Klepto
{
    internal sealed class LayerAssignment
    {
        public const int Count = 3;

        private struct Region
        {
            public float Left, Top, Right, Bottom;
            public int Layer;
        }

        private readonly List<Region> occupied = new List<Region>();

        public void Clear()
        {
            occupied.Clear();
        }

        public int Assign(float left, float top, float right, float bottom)
        {
            int blocked = 0;
            foreach (var region in occupied)
            {
                if (left >= region.Right || right <= region.Left || top >= region.Bottom || bottom <= region.Top) continue;
                blocked |= 1 << region.Layer;
            }

            int layer = 0;
            while (layer < Count - 1 && (blocked & (1 << layer)) != 0) layer++;
            occupied.Add(new Region { Left = left, Top = top, Right = right, Bottom = bottom, Layer = layer });
            return layer;
        }
    }
}
