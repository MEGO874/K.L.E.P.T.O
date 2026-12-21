using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Klepto
{
    internal sealed class MeshPart
    {
        public readonly Target Owner;
        public readonly Renderer Renderer;
        public readonly SkinnedMeshRenderer Skin;
        private readonly MeshFilter filter;
        private Mesh mesh;
        private int subMeshCount;
        private Matrix4x4 matrix;

        private MeshPart(Target owner, Renderer renderer)
        {
            Owner = owner;
            Renderer = renderer;
            Skin = renderer as SkinnedMeshRenderer;
            if (!Skin) filter = renderer.GetComponent<MeshFilter>();
        }

        private Mesh Source
        {
            get
            {
                if (Skin) return Skin.sharedMesh;
                return filter ? filter.sharedMesh : null;
            }
        }

        public static void Collect(List<MeshPart> parts, Target owner, GameObject model)
        {
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(false))
            {
                if (!renderer || renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
                if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) continue;
                var part = new MeshPart(owner, renderer);
                var source = part.Source;
                if (source && source.subMeshCount > 0) parts.Add(part);
            }
        }

        private bool HasIndependentMesh
        {
            get { return filter && filter.sharedMesh && !Renderer.isPartOfStaticBatch; }
        }

        public Bounds WorldBounds()
        {
            if (!HasIndependentMesh) return Renderer.bounds;
            var local = filter.sharedMesh.bounds;
            var transform = filter.transform.localToWorldMatrix;
            var extents = local.extents;
            var size = new Vector3(
                ProjectExtent(transform.GetRow(0), extents),
                ProjectExtent(transform.GetRow(1), extents),
                ProjectExtent(transform.GetRow(2), extents));
            return new Bounds(transform.MultiplyPoint3x4(local.center), size * 2);
        }

        private static float ProjectExtent(Vector4 axis, Vector3 extents)
        {
            return Mathf.Abs(axis.x) * extents.x + Mathf.Abs(axis.y) * extents.y + Mathf.Abs(axis.z) * extents.z;
        }

        public bool Prepare(PoseCache poses)
        {
            mesh = null;
            if (Skin) mesh = poses.Bake(Skin);
            else if (HasIndependentMesh) mesh = filter.sharedMesh;

            if (mesh) matrix = Renderer.transform.localToWorldMatrix;
            Mesh source = mesh ? mesh : Source;
            subMeshCount = source ? source.subMeshCount : 0;
            return subMeshCount > 0;
        }

        public void Draw(CommandBuffer commands, Material material)
        {
            for (int index = 0; index < subMeshCount; index++)
            {
                if (mesh) commands.DrawMesh(mesh, matrix, material, index, 0);
                else if (Renderer) commands.DrawRenderer(Renderer, material, index, 0);
            }
        }
    }
}
