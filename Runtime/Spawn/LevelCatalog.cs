using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Klepto
{
    internal sealed class LevelCatalog
    {
        private readonly Dictionary<string, PrefabRef> prefabs = new Dictionary<string, PrefabRef>(StringComparer.Ordinal);
        private Level level;
        private LevelGenerator generator;

        public readonly SpawnList Items = new SpawnList();
        public string Location { get; private set; }
        public bool Available { get { return level && generator; } }

        public static Level ActiveLevel()
        {
            var current = LevelGenerator.Instance;
            if (!current || !current.Level || !RunManager.instance || !RunManager.instance.levelCurrent ||
                !GameDirector.instance || GameDirector.instance.currentState != GameDirector.gameState.Main ||
                !SemiFunc.LevelGenDone() || !SemiFunc.RunIsLevel() || SemiFunc.RunIsRecording() ||
                !ValuableDirector.instance) return null;
            return current.Level;
        }

        public bool Refresh(bool force)
        {
            var current = ActiveLevel();
            if (!force && ReferenceEquals(level, current) && generator == LevelGenerator.Instance) return false;
            level = current;
            generator = LevelGenerator.Instance;
            Location = level ? DisplayName.Clean(level.NarrativeName, level.name) : "No active level";
            prefabs.Clear();
            var entries = new List<SpawnEntry>();
            if (level && level.ValuablePresets != null)
            {
                var sets = level.ValuablePresets.Where(preset => preset).ToArray();
                Add(entries, "Tiny", sets, s => s.tiny);
                Add(entries, "Small", sets, s => s.small);
                Add(entries, "Medium", sets, s => s.medium);
                Add(entries, "Big", sets, s => s.big);
                Add(entries, "Wide", sets, s => s.wide);
                Add(entries, "Tall", sets, s => s.tall);
                Add(entries, "Very tall", sets, s => s.veryTall);
            }
            Items.Reset(entries);
            return true;
        }

        private void Add(List<SpawnEntry> result, string size, LevelValuables[] sets, Func<LevelValuables, List<PrefabRef>> group)
        {
            var candidates = sets.Select(group).Where(list => list != null).SelectMany(list => list)
                .Where(item => item != null && item.IsValid()).ToArray();
            bool finalized = candidates.Any(item => item.IsFinalized);
            foreach (var item in candidates)
            {
                if (finalized && !item.IsFinalized) continue;
                string key = item.ResourcePath;
                if (string.IsNullOrEmpty(key) || prefabs.ContainsKey(key)) continue;
                string name = item.PrefabName;
                if (string.IsNullOrWhiteSpace(name)) name = key.Substring(key.LastIndexOf('/') + 1);
                prefabs.Add(key, item);
                result.Add(new SpawnEntry(key, DisplayName.Clean(name, "Valuable"), size));
            }
        }

        public bool IsCurrent()
        {
            return Available && generator == LevelGenerator.Instance && level == ActiveLevel();
        }

        public PrefabRef SelectedPrefab()
        {
            PrefabRef prefab;
            var item = Items.Selected;
            return item != null && prefabs.TryGetValue(item.Key, out prefab) ? prefab : null;
        }
    }
}
