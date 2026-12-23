using UnityEngine;
using UnityEngine.NVIDIA;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FeatherLine {
    public sealed partial class CourtView {
        static readonly string[] srLabels={"Native","DLAA","DLSS Quality","DLSS Balanced","DLSS Performance","DLSS Ultra Perf."};
        static readonly DLSSQuality[] presets={
            DLSSQuality.DLAA,DLSSQuality.MaximumQuality,DLSSQuality.Balanced,
            DLSSQuality.MaximumPerformance,DLSSQuality.UltraPerformance
        };
        int resolutionMode,activeMode=-1;
        UniversalRenderPipeline lastPipeline;
        bool dlssAvailable;
        string ResolutionName=>activeMode<=0 && scaleIndex<2?scales[scaleIndex]+"%":srLabels[dlssAvailable?resolutionMode:0];

        void SetResolutionMode(UniversalRenderPipelineAsset pipe){
            var urp=RenderPipelineManager.currentPipeline as UniversalRenderPipeline;
            if(urp!=null && urp!=lastPipeline){
                // The asset lists DLSS first and Auto second. URP probes support before selection.
                lastPipeline=urp;
                dlssAvailable=urp.activeUpscalerName==DLSSIUpscaler.registeredName
                    && pipe.GetUpscalerOptions(DLSSIUpscaler.registeredId) is DLSSOptions;
                activeMode=-1;
                Debug.Log("SR_DEVICE "+SystemInfo.graphicsDeviceName+" "+SystemInfo.graphicsDeviceType+
                    " DLSS="+dlssAvailable+" initial="+urp.activeUpscalerName);
            }
            int mode=dlssAvailable?resolutionMode:0;
            if(urp!=null && mode!=activeMode){
                if(mode>0){
                    var options=(DLSSOptions)pipe.GetUpscalerOptions(DLSSIUpscaler.registeredId);
                    options.resolutionMode=UpscalerResolutionMode.QualityMode;
                    options.dlssQualityMode=presets[mode-1];
                    if(!urp.SetUpscaler(DLSSIUpscaler.registeredId)){mode=0;dlssAvailable=false;}
                }
                if(mode==0)urp.SetUpscaler("unity.auto");
                activeMode=mode;
                // Keep pixel-aligned UI out of the jittered, low-resolution color buffer.
                overlay.renderMode=mode>0?RenderMode.ScreenSpaceOverlay:RenderMode.ScreenSpaceCamera;
                if(mode==0){overlay.worldCamera=eye;overlay.planeDistance=.096f;}
                eye.GetUniversalAdditionalCameraData().resetHistory=true;
                Debug.Log("SR_MODE "+srLabels[mode]+" active="+urp.activeUpscalerName);
            }
            pipe.msaaSampleCount=mode>0?1:1<<samples;
            pipe.renderScale=mode==0?scales[scaleIndex]*.01f:1f;
        }
        void RefreshPipeline(){
            if(RenderPipelineManager.currentPipeline!=lastPipeline &&
               GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipe)SetResolutionMode(pipe);
        }
    }
}
