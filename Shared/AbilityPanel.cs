using System;

namespace Klepto
{
    internal static class AbilityPanel
    {
        public const int Height = 30;
        public const int TotalHeight = MenuLayout.Height + RunPanel.Gap + Height;
        private const int Column = RunPanel.TotalWidth / 3;
        private const int KeyLeft = Column - 68;
        private const int KeyWidth = 60;
        private static readonly string[] Labels = { "No Death", "No Damage", "Inf Stamina" };

        public static Ability? Hit(int x, int y, out bool bind)
        {
            bind = false;
            if (x < 0 || x >= Column * Labels.Length || y < 5 || y >= Height - 5) return null;
            int offset = x % Column;
            bind = offset >= KeyLeft && offset < KeyLeft + KeyWidth;
            if (!bind && (offset < 8 || offset >= KeyLeft - 5)) return null;
            return (Ability)(x / Column);
        }

        public static void Draw(IPanelCanvas canvas, AbilityBindings bindings, Ability? capture, Func<Ability, bool> enabled)
        {
            canvas.Fill(0, 0, RunPanel.TotalWidth, Height, Shade.Border);
            canvas.Fill(1, 1, RunPanel.TotalWidth - 2, Height - 2, Shade.Background);
            foreach (Ability ability in AbilityBindings.All)
            {
                int x = Column * (int)ability;
                bool active = enabled(ability);
                canvas.Fill(x + 8, 7, 16, 16, active ? Shade.Active : Shade.Button);
                if (active) canvas.Text(x + 8, 7, 16, 16, "X", Shade.Text, true);
                canvas.Text(x + 30, 5, KeyLeft - 35, 20, Labels[(int)ability], Shade.Text, false);
                bool editing = capture == ability;
                canvas.Fill(x + KeyLeft, 5, KeyWidth, 20, editing ? Shade.Active : Shade.Button);
                canvas.Text(x + KeyLeft, 5, KeyWidth, 20, editing ? "..." : bindings[ability], Shade.Text, true);
            }
        }
    }
}
