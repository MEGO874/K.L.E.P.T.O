using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Klepto
{
    internal sealed class OutlineRenderer : IDisposable
    {
        private const int MaxHeight = 1440;
        private const float Diagonal = 0.7071f;
        private static readonly Vector2[] Offsets =
        {
            Vector2.right, Vector2.left, Vector2.up, Vector2.down,
            new Vector2(Diagonal, Diagonal), new Vector2(Diagonal, -Diagonal),
            new Vector2(-Diagonal, Diagonal), new Vector2(-Diagonal, -Diagonal)
        };

        private readonly CommandBuffer commands = new CommandBuffer();
        private readonly Material[] colors = new Material[TargetColors.Count];
        private readonly RenderTexture[] layers = new RenderTexture[LayerAssignment.Count];
        private Material erase;

        public void Initialize(TargetColors palette)
        {
            Shader shader = Shader.Find("Hidden/Internal-Colored");
            if (!shader || !shader.isSupported) throw new InvalidOperationException("Missing outline shader.");
            erase = CreateMaterial(shader, BlendMode.Zero);
            for (int i = 0; i < colors.Length; i++) colors[i] = CreateMaterial(shader, BlendMode.One);
            SetColors(palette);
        }

        private static Material CreateMaterial(Shader shader, BlendMode source)
        {
            var material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            material.SetInt("_SrcBlend", (int)source);
            material.SetInt("_DstBlend", (int)BlendMode.Zero);
            material.SetInt("_ZWrite", 0);
            material.SetInt("_Cull", (int)CullMode.Off);
            material.SetInt("_ZTest", (int)CompareFunction.Always);
            return material;
        }

        public void SetColors(TargetColors palette)
        {
            for (int i = 0; i < colors.Length; i++) colors[i].color = palette.Outline(i);
        }

        private RenderTexture GetLayer(int layer, int width, int height)
        {
            var texture = layers[layer];
            if (!texture || texture.width != width || texture.height != height)
            {
                Release(texture);
                texture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear
                };
                layers[layer] = texture;
            }
            if (!texture.IsCreated()) texture.Create();
            return texture;
        }

        public void Draw(VisibleScene scene, int thickness)
        {
            if (scene.LayerCount == 0) return;
            Projection view = scene.View;
            float scale = Math.Min(1f, MaxHeight / (float)view.Height);
            int width = Mathf.RoundToInt(view.Width * scale);
            int height = Mathf.RoundToInt(view.Height * scale);
            float radius = Mathf.Max(1f, thickness * height / 1080f);

            commands.Clear();
            for (int layer = 0; layer < scene.LayerCount; layer++)
                DrawLayer(scene, layer, GetLayer(layer, width, height), radius);

            RenderTexture previous = RenderTexture.active;
            try { Graphics.ExecuteCommandBuffer(commands); }
            finally { RenderTexture.active = previous; }

            GUI.color = Color.white;
            var screen = new Rect(0, 0, view.Width, view.Height);
            for (int layer = 0; layer < scene.LayerCount; layer++)
                GUI.DrawTexture(screen, layers[layer], ScaleMode.StretchToFill, true);
        }

        private void DrawLayer(VisibleScene scene, int layer, RenderTexture output, float radius)
        {
            var camera = scene.View.Camera;
            var projection = camera.projectionMatrix;
            var view = camera.worldToCameraMatrix;
            commands.SetRenderTarget(output);
            commands.ClearRenderTarget(false, true, Color.clear);

            foreach (var offset in Offsets)
            {
                var delta = new Vector3(offset.x * radius * 2 / output.width, offset.y * radius * 2 / output.height, 0);
                commands.SetViewProjectionMatrices(view, Matrix4x4.Translate(delta) * projection);
                DrawSilhouettes(scene, layer, false);
            }
            commands.SetViewProjectionMatrices(view, projection);
            DrawSilhouettes(scene, layer, true);
        }

        private void DrawSilhouettes(VisibleScene scene, int layer, bool clearCenter)
        {
            foreach (var part in scene.Outlined)
            {
                if (part.Owner.Layer != layer) continue;
                part.Draw(commands, clearCenter ? erase : colors[(int)part.Owner.Kind]);
            }
        }

        private static void Release(RenderTexture texture)
        {
            if (!texture) return;
            texture.Release();
            Object.Destroy(texture);
        }

        public void Dispose()
        {
            commands.Release();
            foreach (var layer in layers) Release(layer);
            foreach (var material in colors) if (material) Object.Destroy(material);
            if (erase) Object.Destroy(erase);
        }
    }
}
