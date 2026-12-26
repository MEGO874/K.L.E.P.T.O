using System;
using System.Collections.Generic;

namespace Klepto
{
    internal sealed class SpawnEntry
    {
        public readonly string Key;
        public readonly string Name;
        public readonly string Size;

        public SpawnEntry(string key, string name, string size)
        {
            Key = key;
            Name = name;
            Size = size;
        }
    }

    internal sealed class SpawnList
    {
        public const int PageSize = 7;
        public const int PriceStep = 500;
        public const int MaximumPrice = 100000;
        private readonly List<SpawnEntry> entries = new List<SpawnEntry>();
        private readonly List<SpawnEntry> visible = new List<SpawnEntry>();
        public int Price { get; private set; }
        public int Page { get; private set; }
        public int PageCount { get { return Math.Max(1, (visible.Count + PageSize - 1) / PageSize); } }
        public string Filter { get; private set; }
        public SpawnEntry Selected { get; private set; }

        public SpawnList()
        {
            Price = 5000;
            Filter = "";
        }

        public void Reset(IEnumerable<SpawnEntry> source)
        {
            entries.Clear();
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in source)
                if (!string.IsNullOrEmpty(entry.Key) && keys.Add(entry.Key)) entries.Add(entry);
            entries.Sort((left, right) => StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name));
            Search("");
        }

        public void Search(string query)
        {
            Filter = query;
            visible.Clear();
            foreach (var entry in entries)
                if (entry.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) visible.Add(entry);
            Page = 0;
            Selected = At(0);
        }

        public void StepPage(int direction)
        {
            int page = Math.Min(PageCount - 1, Math.Max(0, Page + direction));
            if (page == Page) return;
            Page = page;
            Selected = At(0);
        }

        public SpawnEntry At(int row)
        {
            int offset = Page * PageSize + row;
            return row >= 0 && row < PageSize && offset < visible.Count ? visible[offset] : null;
        }

        public void Select(int row)
        {
            var entry = At(row);
            if (entry != null) Selected = entry;
        }

        public void ChangePrice(int steps)
        {
            Price = Math.Min(MaximumPrice, Math.Max(PriceStep, Price + steps * PriceStep));
        }
    }
}
