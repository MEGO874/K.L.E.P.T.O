using System;
using UnityEngine;

namespace Klepto
{
    internal sealed class TargetColors
    {
        public static readonly int Count = Enum.GetValues(typeof(TargetKind)).Length;
        private readonly Color[] colors = new Color[Count];

        public void Apply(Settings settings)
        {
            for (int i = 0; i < Count; i++)
            {
                TargetKind kind = (TargetKind)i;
                Category category = Label.GroupFor(kind);
                string hex = Settings.Palette[settings.Colors[(int)category]];
                if (kind == TargetKind.SkinBox) hex = "C999FF";
                if (kind == TargetKind.Head) hex = "FFAD76";
                ColorUtility.TryParseHtmlString("#" + hex, out colors[i]);
            }
        }

        public Color Outline(int index)
        {
            return colors[index];
        }

        public Color Caption(Target target)
        {
            if (target.Kind == TargetKind.Extraction)
            {
                if (target.Label.Station == StationState.Inactive) return new Color(0.69f, 0.75f, 0.86f);
                if (target.Label.Station == StationState.Completed) return new Color(0.45f, 0.88f, 0.70f);
            }
            return colors[(int)target.Kind];
        }
    }
}
