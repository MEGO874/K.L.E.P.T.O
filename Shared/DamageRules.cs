using System;

namespace Klepto
{
    internal static class DamageRules
    {
        private static readonly string[] HazardNames =
            { "acid", "lava", "deathpit", "killzone", "outofbounds", "killplane", "voidzone", "deathzone",
              "voidpit", "deathplane", "voidplane", "bottomlesspit" };

        public static bool HazardName(string name)
        {
            name = name.Replace(" ", "").Replace("_", "").Replace("-", "");
            foreach (string marker in HazardNames)
                if (name.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }
    }
}
