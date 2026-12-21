using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Mono.Cecil;

namespace Klepto
{
    internal sealed class ManagedLibraries : IAssemblyResolver
    {
        private readonly Dictionary<string, AssemblyDefinition> loaded =
            new Dictionary<string, AssemblyDefinition>(StringComparer.OrdinalIgnoreCase);
        private readonly string directory;
        private readonly BuildReport report;

        public ManagedLibraries(string directory, BuildReport report)
        {
            this.directory = directory;
            this.report = report;
        }

        public AssemblyDefinition Resolve(AssemblyNameReference name, ReaderParameters parameters)
        {
            return Resolve(name);
        }

        public AssemblyDefinition Resolve(AssemblyNameReference name)
        {
            string key = name.Name;
            if (!Regex.IsMatch(key, @"\A[A-Za-z0-9_][A-Za-z0-9_.-]*\z"))
                throw new InvalidDataException("Invalid assembly name.");
            AssemblyDefinition existing;
            if (loaded.TryGetValue(key, out existing)) return existing;

            string file = key + ".dll";
            byte[] bytes = GameFiles.Read(Path.Combine(directory, file));
            report.Sha256[file] = GameFiles.Fingerprint(bytes);
            var assembly = Read(bytes);
            if (assembly.Name.Name != key)
            {
                assembly.Dispose();
                throw new InvalidDataException("Assembly identity mismatch.");
            }
            loaded.Add(key, assembly);
            return assembly;
        }

        public AssemblyDefinition Read(byte[] bytes)
        {
            return AssemblyDefinition.ReadAssembly(new MemoryStream(bytes, false),
                new ReaderParameters { AssemblyResolver = this, ReadSymbols = false });
        }

        public void Dispose()
        {
            foreach (var assembly in loaded.Values) assembly.Dispose();
            loaded.Clear();
        }
    }
}
