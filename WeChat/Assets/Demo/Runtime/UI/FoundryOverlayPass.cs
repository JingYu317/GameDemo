using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NightShift
{
    public sealed class FoundryOverlayPass : ScriptableRendererFeature
    {
        private sealed class Pass : ScriptableRenderPass
        {
            internal Pass()
            {
                // The final blit is at AfterRendering + 1 in URP 14.
                renderPassEvent = RenderPassEvent.AfterRendering + 3;
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                var hud = DemoHud.Active;
                var camera = renderingData.cameraData.camera;
                if (hud == null || hud.TargetCamera != camera) return;

                CommandBuffer command = CommandBufferPool.Get("NightShift custom overlay");
                try
                {
                    var output = camera.targetTexture == null
                        ? new RenderTargetIdentifier(BuiltinRenderTextureType.CameraTarget)
                        : new RenderTargetIdentifier(camera.targetTexture);
                    command.SetRenderTarget(output, RenderBufferLoadAction.Load, RenderBufferStoreAction.Store);
                    command.SetViewport(camera.pixelRect);
                    hud.DrawOverlay(command);
                    context.ExecuteCommandBuffer(command);
                }
                finally { CommandBufferPool.Release(command); }
            }
        }

        private Pass pass;

        public override void Create() { pass = new Pass(); }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (renderingData.cameraData.resolveFinalTarget && DemoHud.Active != null &&
                renderingData.cameraData.camera == DemoHud.Active.TargetCamera)
                renderer.EnqueuePass(pass);
        }
    }
}
