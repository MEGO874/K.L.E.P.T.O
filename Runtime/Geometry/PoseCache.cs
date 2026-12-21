using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Klepto
{
    internal sealed class PoseCache : IDisposable
    {
        private readonly Dictionary<int, Mesh> meshes = new Dictionary<int, Mesh>();
        private readonly HashSet<int> active = new HashSet<int>();
        private readonly List<int> expired = new List<int>();

        public void Retain(IEnumerable<MeshPart> parts)
        {
            active.Clear();
            expired.Clear();
            foreach (var part in parts)
                if (part.Skin) active.Add(part.Skin.GetInstanceID());

            foreach (var entry in meshes)
            {
                if (active.Contains(entry.Key)) continue;
                Object.Destroy(entry.Value);
                expired.Add(entry.Key);
            }
            foreach (int key in expired) meshes.Remove(key);
        }

        public Mesh Bake(SkinnedMeshRenderer renderer)
        {
            int key = renderer.GetInstanceID();
            Mesh mesh;
            if (!meshes.TryGetValue(key, out mesh))
            {
                mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
                mesh.MarkDynamic();
                meshes.Add(key, mesh);
            }

            try { renderer.BakeMesh(mesh, false); }
            catch (UnityException) { return null; }
            return mesh.vertexCount > 0 && mesh.subMeshCount > 0 ? mesh : null;
        }

        public void Dispose()
        {
            foreach (var mesh in meshes.Values)
                if (mesh) Object.Destroy(mesh);
            meshes.Clear();
        }
    }
}
