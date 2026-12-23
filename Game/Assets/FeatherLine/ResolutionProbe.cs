using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
namespace FeatherLine {
    // Read the descriptor used by the camera after URP negotiates the SDK resolution.
    public sealed class ResolutionProbe:ScriptableRendererFeature {
        internal static int width,height,samples,renderCount;
        internal static bool request,done,passed;
        sealed class ReadVectors:ScriptableRenderPass {
            sealed class Data { public TextureHandle source; }
            public override void RecordRenderGraph(RenderGraph graph,ContextContainer frame){
                var source=frame.Get<UniversalResourceData>().motionVectorColor;
                if(!source.IsValid())return;
                using var pass=graph.AddUnsafePass<Data>("Check player motion",out var data);
                data.source=source;pass.UseTexture(source,AccessFlags.Read);pass.AllowPassCulling(false);
                pass.SetRenderFunc(static (Data d,UnsafeGraphContext context)=>{
                    var cmd=CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);
                    RTHandle surface=d.source;
                    cmd.RequestAsyncReadback(surface.rt,0,TextureFormat.RGFloat,Report);
                });
            }
            static void Report(AsyncGPUReadbackRequest read){
                if(!read.hasError){
                    var field=read.GetData<Vector2>();int moving=0;
                    for(int i=0;i<field.Length;i++)if(field[i].sqrMagnitude>.000004f)moving++;
                    Debug.Log($"GPU motion: {moving} moving pixels of {field.Length}");
                    passed=moving>500 && moving<field.Length/8;
                }
                done=true;
            }
        }
        ReadVectors check;
        public override void Create(){
            check=new ReadVectors{renderPassEvent=RenderPassEvent.BeforeRenderingPostProcessing};
        }
        public override void AddRenderPasses(ScriptableRenderer renderer,ref RenderingData data){
            if(request){request=false;renderer.EnqueuePass(check);}
            var desc=data.cameraData.cameraTargetDescriptor;
            width=desc.width;height=desc.height;samples=desc.msaaSamples;renderCount++;
        }
    }
}
