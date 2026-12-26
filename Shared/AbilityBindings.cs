using System;
using System.IO;

namespace Klepto
{
    internal enum Ability { NoDeath, NoDamage, InfStamina }

    internal sealed class AbilityBindings
    {
        public static readonly Ability[] All = { Ability.NoDeath, Ability.NoDamage, Ability.InfStamina };
        private static readonly string[] FunctionKeys = { "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F9", "F10", "F11", "F12" };
        private static string PathName { get { return Path.Combine(Files.Home, "hotkeys.txt"); } }
        private string[] keys = { "P", "O", "I" };

        public string this[Ability ability] { get { return keys[(int)ability]; } }

        public static bool Allowed(string key)
        {
            return (key.Length == 1 && key[0] >= 'A' && key[0] <= 'Z') || Array.IndexOf(FunctionKeys, key) >= 0;
        }

        public void Load()
        {
            if (!File.Exists(PathName)) return;
            string[] saved = File.ReadAllText(PathName).Trim().Split(',');
            if (saved.Length != keys.Length) return;
            for (int i = 0; i < saved.Length; i++)
                if (!Allowed(saved[i]) || Array.IndexOf(saved, saved[i]) != i) return;
            keys = saved;
        }

        public bool Assign(Ability ability, string key)
        {
            if (!Allowed(key)) return false;
            if (this[ability] == key) return true;
            if (Array.IndexOf(keys, key) >= 0) return false;
            var next = (string[])keys.Clone();
            next[(int)ability] = key;
            Files.WriteText(PathName, string.Join(",", next));
            keys = next;
            return true;
        }
    }
}
