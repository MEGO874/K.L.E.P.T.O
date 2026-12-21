using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Klepto
{
    internal static class ManifestFormat
    {
        private const int ScriptType = 16;
        private const string StartupEntry = "{\"assemblyName\":\"" + Product.Runtime + "\",\"nameSpace\":\"Klepto\","
            + "\"className\":\"Overlay\",\"methodName\":\"Begin\",\"loadTypes\":1,\"isUnityClass\":false}";

        public static byte[] Prepare(string name, byte[] original, BuildReport report)
        {
            var document = Parse(original);
            if (name == GameFiles.Scripts) RegisterLibrary(document, report);
            else if (name == GameFiles.Startup) RegisterStartup(document, report);
            else throw new InvalidDataException("Unsupported file.");

            using (var buffer = new MemoryStream())
            {
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(buffer, Encoding.UTF8, false))
                    document.WriteTo(writer);
                return buffer.ToArray();
            }
        }

        internal static XElement Parse(byte[] bytes)
        {
            var quotas = new XmlDictionaryReaderQuotas { MaxDepth = 16, MaxStringContentLength = 4096 };
            using (var stream = new MemoryStream(bytes))
            {
                if (bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf)
                    stream.Position = 3;
                using (var reader = JsonReaderWriterFactory.CreateJsonReader(stream, quotas))
                {
                    var root = XDocument.Load(reader).Root;
                    if (!HasType(root, "object")) throw new InvalidDataException("Expected a JSON object.");
                    return root;
                }
            }
        }

        private static void RegisterLibrary(XElement document, BuildReport report)
        {
            var names = ArrayProperty(document, "names");
            var types = ArrayProperty(document, "types");
            var libraries = names.Elements().ToArray();
            var flags = types.Elements().ToArray();
            if (libraries.Length != flags.Length) throw new InvalidDataException("names and types have different lengths.");

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < libraries.Length; i++)
            {
                string name = libraries[i].Value;
                if (!HasType(libraries[i], "string") || !name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ||
                    name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || !seen.Add(name))
                    throw new InvalidDataException("Invalid or repeated assembly name.");

                int flag = Number(flags[i]);
                if (name == GameFiles.GameLibrary && flag != ScriptType)
                    throw new InvalidDataException("Unknown script assembly type.");
            }
            if (!seen.Contains(GameFiles.GameLibrary)) throw new InvalidDataException("Missing Assembly-CSharp.dll.");
            if (seen.Contains(GameFiles.Runtime)) throw new InvalidDataException("Overlay is already registered.");
            report.ScriptCount = libraries.Length;
            names.Add(new XElement("item", new XAttribute("type", "string"), GameFiles.Runtime));
            types.Add(new XElement("item", new XAttribute("type", "number"), ScriptType));
        }

        private static void RegisterStartup(XElement document, BuildReport report)
        {
            var entries = ArrayProperty(document, "root");
            bool hasGame = false;
            foreach (var entry in entries.Elements())
            {
                string assembly = Property(entry, "assemblyName", "string").Value;
                if (string.Equals(assembly, Product.Runtime, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Overlay startup already exists.");
                if (assembly == GameFiles.AssemblyName) hasGame = true;
                Property(entry, "nameSpace", "string");
                if (string.IsNullOrWhiteSpace(assembly) || string.IsNullOrWhiteSpace(Property(entry, "className", "string").Value)
                    || string.IsNullOrWhiteSpace(Property(entry, "methodName", "string").Value))
                    throw new InvalidDataException("Incomplete startup entry.");
                Property(entry, "isUnityClass", "boolean");
                Number(Property(entry, "loadTypes", "number"));
            }
            if (!hasGame) throw new InvalidDataException("Game startup entries are missing.");
            report.StartupCount = entries.Elements().Count();
            var startup = Parse(Encoding.UTF8.GetBytes(StartupEntry));
            startup.Name = "item";
            entries.Add(startup);
        }

        private static bool HasType(XElement element, string type)
        {
            return element != null && (string)element.Attribute("type") == type;
        }

        private static XElement Property(XElement parent, string name, string type)
        {
            var field = parent.Element(name);
            if (!HasType(field, type) || parent.Elements(name).Skip(1).Any())
                throw new InvalidDataException("Missing, invalid or repeated field: " + name);
            return field;
        }

        private static XElement ArrayProperty(XElement parent, string name)
        {
            var array = Property(parent, name, "array");
            if (!array.HasElements) throw new InvalidDataException("Empty array: " + name);
            return array;
        }

        private static int Number(XElement element)
        {
            int value;
            if (!HasType(element, "number") || !int.TryParse(element.Value, out value) || value < 0)
                throw new InvalidDataException("Invalid Unity type value.");
            return value;
        }
    }
}
