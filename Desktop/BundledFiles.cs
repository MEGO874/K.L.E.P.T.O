using System;
using System.IO;
using System.Reflection;

namespace Klepto
{
    internal static class BundledFiles
    {
        public static void RegisterMetadataReader()
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolveReader;
        }

        private static Assembly ResolveReader(object sender, ResolveEventArgs args)
        {
            if (new AssemblyName(args.Name).Name != "Mono.Cecil") return null;
            return Assembly.Load(Read("cecil"));
        }

        public static byte[] Read(string name)
        {
            using (var source = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using (var bytes = new MemoryStream())
            {
                if (source == null) throw new InvalidDataException("Missing resource: " + name);
                source.CopyTo(bytes);
                return bytes.ToArray();
            }
        }
    }
}
