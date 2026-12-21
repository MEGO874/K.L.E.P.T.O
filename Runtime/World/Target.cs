using System;
using UnityEngine;

namespace Klepto
{
    internal sealed class Target
    {
        public readonly Component Root;
        public readonly Transform Anchor;
        public readonly Label Label;
        public EnemyHealth MonsterHealth;
        public PlayerHealth PlayerHealth;
        public int Layer;
        public bool Visible;
        public bool NeedsFallback;
        public bool HasBounds;
        public Bounds Bounds;
        public bool Packed { get; private set; }

        private int lastDistance;
        private string caption;

        public Target(Component root, TargetKind kind, string name, Transform anchor)
        {
            Root = root;
            Anchor = anchor ? anchor : root.transform;
            Label = new Label(kind, name);
        }

        public TargetKind Kind { get { return Label.Kind; } }
        public Category Group { get { return Label.Category; } }

        public string Caption(Settings settings, int distance)
        {
            if (caption != null && distance == lastDistance) return caption;
            caption = Label.Format(settings, distance);
            lastDistance = distance;
            Packed = Glyphs.Contains(caption);
            return caption;
        }

        public void Refresh()
        {
            if (!Root) return;
            caption = null;
            if (MonsterHealth)
            {
                Label.Health = GameFields.Flag(MonsterHealth, "dead") ? 0 : GameFields.Read(MonsterHealth, "healthCurrent", -1);
                Label.MaxHealth = MonsterHealth.health;
            }
            if (PlayerHealth)
            {
                Label.Health = GameFields.Read(PlayerHealth, "health", -1);
                Label.MaxHealth = GameFields.Read(PlayerHealth, "maxHealth", 0);
            }
            if (Kind == TargetKind.Valuable)
                Label.Price = Mathf.Max(0, Mathf.RoundToInt(GameFields.Read(Root, "dollarValueCurrent", 0f)));
            if (Kind == TargetKind.Extraction)
                Label.Station = Label.StationFrom(Convert.ToString(GameFields.Read<object>(Root, "currentState", null)));
        }

        public bool Matches(Settings settings)
        {
            if (!Root || !Anchor || !Root.gameObject.activeInHierarchy || !settings.ShowCategory(Group)) return false;
            switch (Kind)
            {
                case TargetKind.Monster:
                    return TargetScanner.IsSpawned((EnemyParent)Root) && !(MonsterHealth && GameFields.Flag(MonsterHealth, "dead"));
                case TargetKind.Valuable: return Label.Price >= settings.MinimumPrice;
                case TargetKind.SkinBox: return settings.ShowBoxes;
                case TargetKind.Player: return TargetScanner.IsAlive(Root);
                case TargetKind.Head: return settings.ShowHeads && GameFields.Flag(Root, "triggered");
                case TargetKind.Extraction: return settings.ShowStation(Label.Station);
                case TargetKind.Truck: return settings.ShowTruck;
                default: return false;
            }
        }

        public void AddBounds(Bounds part)
        {
            if (HasBounds) Bounds.Encapsulate(part);
            else Bounds = part;
            HasBounds = true;
        }
    }
}
