using System;

namespace Klepto
{
    internal enum Category { Monsters, Valuables, Players, Extraction }

    internal enum MenuRow
    {
        Enabled, FirstOption, SecondOption, ThirdOption, FourthOption, LastOption,
        Color, Range, Thickness
    }

    internal enum TargetKind { Monster, Valuable, SkinBox, Player, Head, Extraction, Truck }
    internal enum StationState { Active = 1, Inactive, Completed }

    internal sealed class Settings
    {
        public const int CategoryCount = 4;
        public const int RowCount = 9;
        public const int SwitchCount = 6;
        public const int AllSwitches = (1 << SwitchCount) - 1;
        public const int RangeStep = 10;
        public const int MaxRange = 300;
        public const int MaxPrice = 100000;
        private const int PriceThreshold = 10000;
        private const int StandardPriceStep = 500;
        private const int LargePriceStep = 1000;
        public const int MaxThickness = 6;

        public static readonly string[] Palette =
        {
            "FF677F", "53EDBF", "64B9FF", "FFC36B", "C69AFF", "FF965F", "F4F6FF", "C0EC64"
        };

        public Category Tab;
        public MenuRow Selection;
        public bool Enabled = true;
        public int Range = 120;
        public int MinimumPrice;
        public int Thickness = 2;
        public readonly int[] Switches = { AllSwitches, AllSwitches, AllSwitches, AllSwitches };
        public readonly int[] Colors = { 0, 1, 2, 3 };

        public bool IsOn(Category category, MenuRow row)
        {
            return (Switches[(int)category] & (1 << (int)row)) != 0;
        }

        public bool ShowCategory(Category category)
        {
            return IsOn(category, MenuRow.Enabled);
        }

        public bool ShowOutline(Category category)
        {
            return IsOn(category, MenuRow.FirstOption);
        }

        public bool ShowName(Category category)
        {
            return IsOn(category, MenuRow.SecondOption);
        }

        public bool ShowHealth(Category category)
        {
            return IsOn(category, MenuRow.ThirdOption);
        }

        public bool ShowDistance(Category category)
        {
            if (category == Category.Valuables) return true;
            var row = category == Category.Extraction ? MenuRow.LastOption : MenuRow.FourthOption;
            return IsOn(category, row);
        }

        public bool ShowStation(StationState state)
        {
            return IsOn(Category.Extraction, (MenuRow)state);
        }

        public bool ShowLines { get { return IsOn(Category.Monsters, MenuRow.LastOption); } }
        public bool ShowPrice { get { return IsOn(Category.Valuables, MenuRow.ThirdOption); } }
        public bool ShowBoxes { get { return IsOn(Category.Valuables, MenuRow.FourthOption); } }
        public bool ShowHeads { get { return IsOn(Category.Players, MenuRow.LastOption); } }
        public bool ShowTruck { get { return IsOn(Category.Extraction, MenuRow.FourthOption); } }

        public void SelectTab(int index)
        {
            Tab = (Category)Wrap(index, CategoryCount);
            Selection = MenuRow.Enabled;
        }

        public void MoveSelection(int direction)
        {
            Selection = (MenuRow)Wrap((int)Selection + direction, RowCount);
        }

        public void Adjust(int direction)
        {
            int tab = (int)Tab;
            if (IsPriceRow(Selection))
            {
                bool useLargeStep = MinimumPrice > PriceThreshold || (MinimumPrice == PriceThreshold && direction > 0);
                int step = useLargeStep ? LargePriceStep : StandardPriceStep;
                MinimumPrice = Clamp(MinimumPrice + direction * step, 0, MaxPrice);
                return;
            }

            switch (Selection)
            {
                case MenuRow.Color:
                    Colors[tab] = Wrap(Colors[tab] + direction, Palette.Length);
                    break;
                case MenuRow.Range:
                    Range = Clamp(Range + direction * RangeStep, RangeStep, MaxRange);
                    break;
                case MenuRow.Thickness:
                    Thickness = Clamp(Thickness + direction, 1, MaxThickness);
                    break;
                default:
                    Switches[tab] ^= 1 << (int)Selection;
                    break;
            }
        }

        public bool IsPriceRow(MenuRow row)
        {
            return Tab == Category.Valuables && row == MenuRow.LastOption;
        }

        public static int Clamp(int value, int min, int max)
        {
            return Math.Min(max, Math.Max(min, value));
        }

        private static int Wrap(int index, int count)
        {
            return (index + count) % count;
        }
    }
}
