using System;
using System.Collections.Generic;
using UnityEngine;

namespace Klepto
{
    internal sealed class VisibleScene : IDisposable
    {
        private readonly Settings settings;
        private readonly TargetScanner scanner = new TargetScanner();
        private readonly PoseCache poses = new PoseCache();
        private readonly LayerAssignment layers = new LayerAssignment();
        public readonly List<MeshPart> Outlined = new List<MeshPart>();
        public readonly Projection View = new Projection();
        public int LayerCount { get; private set; }
        public List<Target> Targets { get { return scanner.Targets; } }

        public VisibleScene(Settings settings)
        {
            this.settings = settings;
        }

        public void Scan()
        {
            scanner.Scan();
            poses.Retain(scanner.Parts);
        }

        public void RefreshStats()
        {
            foreach (Target target in Targets) target.Refresh();
        }

        public void Project(Camera camera)
        {
            View.Update(camera);
            Outlined.Clear();
            int rangeSquared = settings.Range * settings.Range;
            foreach (var target in Targets)
            {
                target.HasBounds = false;
                target.Layer = -1;
                target.Visible = target.Matches(settings) &&
                    (target.Anchor.position - View.Eye).sqrMagnitude <= rangeSquared;
            }

            CollectParts(false);
            foreach (var target in Targets) target.NeedsFallback = !target.HasBounds;
            CollectParts(true);
            AssignLayers();
        }

        private void CollectParts(bool fallback)
        {
            foreach (var part in scanner.Parts)
            {
                Target owner = part.Owner;
                Renderer renderer = part.Renderer;
                if (!owner.Visible || !renderer || !renderer.gameObject.activeInHierarchy) continue;
                if (renderer.enabled == fallback || (fallback && !owner.NeedsFallback)) continue;
                if (!IncludeBounds(part)) continue;
                if (!settings.ShowOutline(owner.Group) && owner.Kind != TargetKind.SkinBox && owner.Kind != TargetKind.Head)
                    continue;

                try
                {
                    if (part.Prepare(poses)) Outlined.Add(part);
                }
                catch (UnityException) { continue; }
            }
        }

        private bool IncludeBounds(MeshPart part)
        {
            Bounds bounds = part.WorldBounds();
            if (!GeometryUtility.TestPlanesAABB(View.Planes, bounds))
            {
                if (!part.Skin) return false;
                // Unity can leave stale skinned bounds while the source renderer is culled.
                Vector3 anchor = part.Owner.Anchor.position;
                if (!GeometryUtility.TestPlanesAABB(View.Planes, new Bounds(anchor, Vector3.one * 5))) return false;
                bounds = new Bounds(anchor, Vector3.one * 0.4f);
            }
            part.Owner.AddBounds(bounds);
            return true;
        }

        private void AssignLayers()
        {
            layers.Clear();
            LayerCount = 0;
            float padding = settings.Thickness * View.Height / 1080f + 2;
            foreach (var part in Outlined)
            {
                var target = part.Owner;
                if (target.Layer >= 0) continue;
                Rect box = View.Box(target.Bounds);
                if (box.width <= 0) box = new Rect(0, 0, View.Width, View.Height);
                target.Layer = layers.Assign(box.xMin - padding, box.yMin - padding, box.xMax + padding, box.yMax + padding);
                LayerCount = Math.Max(LayerCount, target.Layer + 1);
            }
        }

        public void Dispose()
        {
            poses.Dispose();
        }
    }
}
