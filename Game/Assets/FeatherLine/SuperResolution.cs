using UnityEngine;
#if UNITY_STANDALONE_WIN
using UnityEngine.NVIDIA;
using AmdDevice=UnityEngine.AMD.GraphicsDevice;
using AmdFeature=UnityEngine.AMD.GraphicsDeviceFeature;
using Fsr3=UnityEngine.AMD.FSR3Quality;
using Fsr4=UnityEngine.AMD.FSR4Quality;
#elif UNITY_STANDALONE_OSX && !UNITY_EDITOR_WIN
using UnityEngine.Rendering.MetalFX;
#endif
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FeatherLine {
    public sealed partial class CourtView {
        // Preserve the original saved DLSS values. Only one reconstruction pass can own a frame.
        const int DlssRow=15,FsrRow=28,MetalRow=29;
        static readonly string[] srLabels={"Native","DLAA","DLSS Quality","DLSS Balanced","DLSS Performance","DLSS Ultra Perf."};
        static readonly string[] fsrLabels={"关闭","原生抗锯齿","质量","均衡","性能","超高性能"};
        static readonly string[] metalLabels={"关闭","质量","均衡","性能"};
#if UNITY_STANDALONE_WIN
        static readonly DLSSQuality[] presets={
            DLSSQuality.DLAA,DLSSQuality.MaximumQuality,DLSSQuality.Balanced,
            DLSSQuality.MaximumPerformance,DLSSQuality.UltraPerformance
        };
        static readonly Fsr3[] presets3={Fsr3.NativeAA,Fsr3.Quality,Fsr3.Balanced,Fsr3.Performance,Fsr3.UltraPerformance};
        static readonly Fsr4[] presets4={Fsr4.NativeAA,Fsr4.Quality,Fsr4.Balanced,Fsr4.Performance,Fsr4.UltraPerformance};
#endif
        int resolutionMode,activeMode=-1;
        UniversalRenderPipeline lastPipeline;
        bool dlssAvailable,metalAvailable;
        int fsrGeneration;
        string fsrVersion="",dlssVersion="";
        static int Provider(int mode)=>mode<=0?0:mode<=5?DlssRow:mode<=10?FsrRow:MetalRow;
        static int Offset(int id)=>id==FsrRow?5:id==MetalRow?10:0;
        static bool IsScaler(int id)=>id==DlssRow || id==FsrRow || id==MetalRow;
        bool Available(int id)=>id==DlssRow?dlssAvailable:id==FsrRow?fsrGeneration!=0:id==MetalRow && metalAvailable;
        bool Rebuilt=>activeMode>0;
        string ProviderName=>Provider(activeMode)==FsrRow?"FSR "+fsrVersion:Provider(activeMode)==MetalRow?"MetalFX":activeMode==1?"DLAA":"DLSS";
        string ResolutionName=>activeMode<=0?(scaleIndex<2?scales[scaleIndex]+"%":"Native"):
            activeMode<=5?srLabels[activeMode]:ProviderName+" "+OptionValue(Provider(activeMode));
        static bool Registered(UniversalRenderPipeline urp,string id){
            foreach(string available in urp.availableUpscalerIds)if(available==id)return true;
            return false;
        }
#if UNITY_STANDALONE_WIN
        bool DetectFsr(UniversalRenderPipeline urp,UniversalRenderPipelineAsset pipe,int generation){
            var feature=generation==4?AmdFeature.FSRUpscale4:AmdFeature.FSRUpscale3;
            string id=generation==4?FSR4IUpscaler.registeredId:FSR3IUpscaler.registeredId;
            if(!Registered(urp,id) || pipe.GetUpscalerOptions(id)==null ||
               AmdDevice.device==null || !AmdDevice.device.IsFeatureAvailable(feature))return false;
            fsrGeneration=generation;
            fsrVersion=AmdDevice.GetFeatureVersion(feature,out uint major,out uint minor,out uint patch) && major>0?
                $"{major}.{minor}.{patch}":generation==4?"4":"3.1";
            return true;
        }
#endif
        void ProbeProviders(UniversalRenderPipeline urp,UniversalRenderPipelineAsset pipe){
            dlssAvailable=metalAvailable=false;fsrGeneration=0;fsrVersion="";
#if UNITY_STANDALONE_WIN
            dlssAvailable=Registered(urp,DLSSIUpscaler.registeredId) &&
                pipe.GetUpscalerOptions(DLSSIUpscaler.registeredId) is DLSSOptions &&
                GraphicsDevice.device!=null && GraphicsDevice.device.IsFeatureAvailable(GraphicsDeviceFeature.DLSS);
            string dll=System.IO.Path.Combine(Application.dataPath,"../nvngx_dlss.dll");
            if(System.IO.File.Exists(dll)){
                var v=System.Diagnostics.FileVersionInfo.GetVersionInfo(dll);
                dlssVersion=$"{v.FileMajorPart}.{v.FileMinorPart}.{v.FileBuildPart}.{v.FilePrivatePart}";
            }
            if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D12 && !DetectFsr(urp,pipe,4))DetectFsr(urp,pipe,3);
#elif UNITY_STANDALONE_OSX && !UNITY_EDITOR_WIN
            metalAvailable=SystemInfo.graphicsDeviceType==GraphicsDeviceType.Metal &&
                Registered(urp,MetalFXTemporalUpscaler.registeredId) && new MetalFXTemporalUpscaler().isSupportedOnDevice;
#endif
            Debug.Log($"SR_DEVICE {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} DLSS={dlssAvailable} library={dlssVersion} FSR={fsrVersion} MetalFX={metalAvailable}");
        }
        bool Activate(UniversalRenderPipeline urp,UniversalRenderPipelineAsset pipe,int mode){
            int family=Provider(mode),index=mode-Offset(family)-1;
            if(!Available(family))return false;
#if UNITY_STANDALONE_WIN
            if(family==DlssRow){
                var o=(DLSSOptions)pipe.GetUpscalerOptions(DLSSIUpscaler.registeredId);
                o.resolutionMode=UpscalerResolutionMode.QualityMode;
                o.dlssQualityMode=presets[index];
                return urp.SetUpscaler(DLSSIUpscaler.registeredId) && UsesDlss(urp);
            }
            if(family==FsrRow && fsrGeneration==4){
                var o=(FSR4Options)pipe.GetUpscalerOptions(FSR4IUpscaler.registeredId);
                o.resolutionMode=UpscalerResolutionMode.QualityMode;
                o.fsr4QualityMode=presets4[index];
                return urp.SetUpscaler(FSR4IUpscaler.registeredId) && urp.activeUpscalerName==FSR4IUpscaler.registeredName;
            }
            if(family==FsrRow){
                var o=(FSR3Options)pipe.GetUpscalerOptions(FSR3IUpscaler.registeredId);
                o.resolutionMode=UpscalerResolutionMode.QualityMode;
                o.fsr3QualityMode=presets3[index];
                return urp.SetUpscaler(FSR3IUpscaler.registeredId) && urp.activeUpscalerName==FSR3IUpscaler.registeredName;
            }
#elif UNITY_STANDALONE_OSX && !UNITY_EDITOR_WIN
            if(family==MetalRow)return urp.SetUpscaler(MetalFXTemporalUpscaler.registeredId) &&
                urp.activeUpscalerName==MetalFXTemporalUpscaler.registeredName;
#endif
            return false;
        }
        void SetResolutionMode(UniversalRenderPipelineAsset pipe){
            var urp=RenderPipelineManager.currentPipeline as UniversalRenderPipeline;
            if(urp!=null && urp!=lastPipeline){
                lastPipeline=urp;activeMode=-1;
                ProbeProviders(urp,pipe);
            }
            if(urp!=null && resolutionMode!=activeMode){
                int mode=resolutionMode;
                if(mode>0 && !Activate(urp,pipe,mode)){
                    Debug.LogWarning("SR_UNAVAILABLE "+mode);
                    mode=resolutionMode=0;
                }
                if(mode==0)urp.SetUpscaler("unity.auto");
                activeMode=mode;
                overlay.renderMode=mode>0?RenderMode.ScreenSpaceOverlay:RenderMode.ScreenSpaceCamera;
                if(mode==0){overlay.worldCamera=eye;overlay.planeDistance=.096f;}
                eye.GetUniversalAdditionalCameraData().resetHistory=true;
                Debug.Log("SR_MODE "+ResolutionName+" active="+urp.activeUpscalerName);
            }
            pipe.msaaSampleCount=Rebuilt?1:1<<samples;
            // URP clamps MetalFX to the scaler's device-specific input range.
            pipe.renderScale=Provider(activeMode)==MetalRow?(activeMode==11?2f/3:activeMode==12?.59f:.5f):
                Rebuilt?1f:scales[scaleIndex]*.01f;
        }
        static bool UsesDlss(UniversalRenderPipeline pipeline){
#if UNITY_STANDALONE_WIN
            return pipeline.activeUpscalerName==DLSSIUpscaler.registeredName;
#else
            return false;
#endif
        }
        void RefreshPipeline(){
            if(RenderPipelineManager.currentPipeline!=lastPipeline &&
               GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipe)SetResolutionMode(pipe);
        }
    }
}
