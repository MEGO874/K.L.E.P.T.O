using System;
using System.Collections.Generic;
using System.Reflection;

namespace Klepto
{
    internal static class GameFields
    {
        private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Dictionary<Type, Dictionary<string, FieldInfo>> Cache =
            new Dictionary<Type, Dictionary<string, FieldInfo>>();

        private static FieldInfo Find(Type type, string name)
        {
            Dictionary<string, FieldInfo> fields;
            if (!Cache.TryGetValue(type, out fields))
            {
                fields = new Dictionary<string, FieldInfo>();
                Cache.Add(type, fields);
            }

            FieldInfo field;
            if (!fields.TryGetValue(name, out field))
            {
                field = type.GetField(name, InstanceFields);
                fields.Add(name, field);
            }
            return field;
        }

        public static T Read<T>(object instance, string name, T fallback)
        {
            if (instance == null) return fallback;
            var field = Find(instance.GetType(), name);
            if (field == null) return fallback;
            object value = field.GetValue(instance);
            return value is T ? (T)value : fallback;
        }

        public static bool Flag(object instance, string name)
        {
            return Read(instance, name, false);
        }
    }
}
