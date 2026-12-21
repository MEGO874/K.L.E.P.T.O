using System.Globalization;
using System.Text;

namespace Klepto
{
    internal sealed class Label
    {
        public readonly TargetKind Kind;
        public readonly Category Category;
        public readonly string Name;
        public int Health = -1;
        public int MaxHealth;
        public int Price;
        public StationState Station;

        public Label(TargetKind kind, string name)
        {
            Kind = kind;
            Category = GroupFor(kind);
            Name = name;
        }

        public static Category GroupFor(TargetKind kind)
        {
            switch (kind)
            {
                case TargetKind.Monster: return Category.Monsters;
                case TargetKind.Valuable:
                case TargetKind.SkinBox: return Category.Valuables;
                case TargetKind.Player:
                case TargetKind.Head: return Category.Players;
                default: return Category.Extraction;
            }
        }

        public static StationState StationFrom(string state)
        {
            switch (state)
            {
                case "Complete": return StationState.Completed;
                case "Active":
                case "Warning":
                case "Extracting":
                case "Success":
                case "Surplus":
                case "TaxReturn": return StationState.Active;
                default: return StationState.Inactive;
            }
        }

        public static string CleanName(string name, string fallback)
        {
            if (string.IsNullOrWhiteSpace(name)) return fallback;
            string clean = name.Replace("(Clone)", "").Replace("Valuable ", "").Replace("Enemy ", "")
                .Replace("\n", " ").Replace("\r", " ").Trim();
            if (clean.Length == 0) return fallback;
            return clean.Length > 33 ? clean.Substring(0, 32) + "…" : clean;
        }

        private string Caption(Settings settings)
        {
            switch (Kind)
            {
                case TargetKind.Head: return settings.ShowName(Category.Players) ? "SOS " + Name : "SOS";
                case TargetKind.SkinBox: return "SKIN";
                case TargetKind.Truck: return "TRUCK";
                case TargetKind.Extraction:
                    if (Station == StationState.Active) return "EXTRACTION ON";
                    if (Station == StationState.Completed) return "COMPLETE";
                    return "EXTRACTION OFF";
                default: return settings.ShowName(Category) ? Name : "";
            }
        }

        public string Format(Settings settings, int distance)
        {
            var text = new StringBuilder(Caption(settings).ToUpperInvariant());
            if (Kind == TargetKind.Valuable && settings.ShowPrice)
                text.Append(" $").Append(Price.ToString(CultureInfo.InvariantCulture));

            bool hasHealth = Kind == TargetKind.Monster || Kind == TargetKind.Player;
            if (hasHealth && settings.ShowHealth(Category) && Health >= 0)
            {
                text.Append(' ').Append(Health);
                if (MaxHealth > 0) text.Append('/').Append(MaxHealth);
            }

            if (settings.ShowDistance(Category)) text.Append(" [").Append(distance).Append("m]");
            return text.ToString().TrimStart();
        }
    }
}
