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

        #if NIGHTSHIFT_CAMPAIGN_CHECK
        internal static string LastCAS;
        #endif
        private sealed class Clarity : ScriptableRenderPass {
            RTHandle scratch;
            Material mat, blur;
            internal bool draft;
            internal Clarity(){renderPassEvent=RenderPassEvent.AfterRenderingPostProcessing;}
            public override void OnCameraSetup(CommandBuffer cmd,ref RenderingData data){
                var d=data.cameraData.cameraTargetDescriptor;
                d.depthBufferBits=0;d.msaaSamples=1;
                RenderingUtils.ReAllocateIfNeeded(ref scratch,d,FilterMode.Bilinear,name:"Lobby CAS");
                if(!mat)mat=CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("NightShift/Lobby/Clarity"));
                mat.SetVector("_Pixel",new Vector4(1f/d.width,0,0,0));
                mat.SetVector("_StepY",new Vector4(0,1f/d.height,0,0));
            }
            public override void Execute(ScriptableRenderContext context,ref RenderingData data){
                var target=data.cameraData.renderer.cameraColorTargetHandle;
                var cmd=CommandBufferPool.Get("Lobby CAS 0.30");
                #if NIGHTSHIFT_CAMPAIGN_CHECK
                LastCAS=$"CAS 0.30 {scratch.rt.width}x{scratch.rt.height} supported={mat.shader.isSupported}";
                #endif
                if(draft){
                    if(!blur)blur=CoreUtils.CreateEngineMaterial(Resources.Load<Shader>("NightShift/UI/ModuleGlass"));
                    Blitter.BlitCameraTexture(cmd,target,scratch,blur,0);
                }else Blitter.BlitCameraTexture(cmd,target,scratch,mat,0);
                Blitter.BlitCameraTexture(cmd,scratch,target);
                context.ExecuteCommandBuffer(cmd);CommandBufferPool.Release(cmd);
            }
            internal void Release(){scratch?.Release();scratch=null;CoreUtils.Destroy(mat);CoreUtils.Destroy(blur);}
        }
        Clarity clarity;
        protected override void Dispose(bool disposing){clarity?.Release();}
        private Pass pass;

        public override void Create() { pass = new Pass();clarity?.Release();clarity=new Clarity(); }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (renderingData.cameraData.resolveFinalTarget && DemoHud.Active != null &&
                renderingData.cameraData.camera == DemoHud.Active.TargetCamera)
                {
                    clarity.draft=DemoHud.Active.CurrentScreen=="mod_draft";
                    if(clarity.draft||DemoHud.Active.HangarActive)renderer.EnqueuePass(clarity);
                    renderer.EnqueuePass(pass);
                }
        }
    }
}
