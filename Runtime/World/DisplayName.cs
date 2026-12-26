namespace Klepto
{
    internal static class DisplayName
    {
        public static string Clean(string name, string fallback)
        {
            if (string.IsNullOrWhiteSpace(name)) return fallback;
            string clean = name.Replace("(Clone)", "").Replace("Valuable ", "").Replace("Enemy ", "")
                .Replace("\n", " ").Replace("\r", " ").Trim();
            if (clean.Length == 0) return fallback;
            return clean.Length > 33 ? clean.Substring(0, 32) + "…" : clean;
        }
    }
}
