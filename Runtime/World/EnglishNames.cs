using System;
using System.Collections.Generic;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace Klepto
{
    internal sealed class EnglishNames
    {
        private readonly Dictionary<LocalizedAsset, string> names = new Dictionary<LocalizedAsset, string>();
        private Locale english;

        public string Monster(EnemyParent monster)
        {
            string fallback = DisplayName.Clean(monster.enemyName, DisplayName.Clean(monster.name, "Monster"));
            var asset = monster.enemyNameLocalized;
            if (asset == null) return fallback;

            string name;
            if (names.TryGetValue(asset, out name)) return name;

            try
            {
                name = Translate(asset);
                if (string.IsNullOrWhiteSpace(name) || name.StartsWith("No translation", StringComparison.OrdinalIgnoreCase))
                    return fallback;
                names[asset] = DisplayName.Clean(name, fallback);
                return names[asset];
            }
            catch (Exception)
            {
                // The localization tables may still be loading during a scene change.
                return fallback;
            }
        }

        private string Translate(LocalizedAsset asset)
        {
            if (!english) english = EnglishLocale();
            if (!english) return null;

            // LocalizedAsset.GetLocalizedString changes the locale override on the game's shared reference.
            var entry = GameFields.Read<LocalizedString>(asset, "stringReference", null);
            if (entry == null) return null;
            return LocalizationSettings.StringDatabase.GetLocalizedString(
                entry.TableReference, entry.TableEntryReference, english, FallbackBehavior.DontUseFallback);
        }

        private static Locale EnglishLocale()
        {
            var locales = LocalizationSettings.AvailableLocales;
            if (locales == null) return null;
            var exact = locales.GetLocale(new LocaleIdentifier("en"));
            if (exact) return exact;

            foreach (var locale in locales.Locales)
                if (locale && locale.Identifier.Code.StartsWith("en-", StringComparison.OrdinalIgnoreCase))
                    return locale;

            return null;
        }

        public static string Player(PlayerAvatar avatar)
        {
            return DisplayName.Clean(GameFields.Read(avatar, "playerName", ""), "Player");
        }
    }
}
