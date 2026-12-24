using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FeatherLine {
    public sealed partial class CourtView {
        IEnumerator CheckUpscalers(bool restore){
            yield return null;yield return null;
            // A hidden test window may never present a frame on its own.
            if(RenderPipelineManager.currentPipeline==null)eye.Render();
            yield return null;
            RefreshPipeline();
            var urp=(UniversalRenderPipeline)RenderPipelineManager.currentPipeline;
            var pipe=(UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            void Check(bool result,string label){
                if(result)return;
                Debug.LogError("SR_FAIL "+label);Application.Quit(5);throw new Exception(label);
            }
            Check(urp!=null && pipe!=null,"pipeline");
            Open(Page.Home);SelectItem(7);SwitchTab(3);instantKeys=true;
            Debug.Log("SR_REGISTERED "+string.Join(",",urp.availableUpscalerIds));
            if(restore){
                int saved=PlayerPrefs.GetInt(pref+"sr",-1);
                Check(activeMode==saved && saved>=0,"restore "+saved);
                Debug.Log("SR_RESTORED "+ResolutionName);Application.Quit();yield break;
            }
            resolutionMode=0;Preset(2);ApplyOptions(false);
            void Render(){
                var rt=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,pipe.msaaSampleCount);
                eye.targetTexture=rt;eye.Render();eye.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
            }
            for(int i=0;i<8;i++){Render();yield return null;}
            int native=ResolutionProbe.width;
            Debug.Log($"SR_NATIVE input={native}x{ResolutionProbe.height} samples={ResolutionProbe.samples}");
            Check(native>0 && ResolutionProbe.samples==4,"native");
            foreach(int id in new[]{DlssRow,FsrRow,MetalRow}){
                selected=Array.IndexOf(CurrentRows,id);PaintUI();
                Capture("Provider"+id);
                if(Locked(id)){
                    int previous=activeMode;Change(id,1);Change(id,-1);
                    Check(activeMode==previous && Choice(id)==0,"disabled "+id);
                    Debug.Log("SR_DISABLED "+labels08[id]);continue;
                }
                for(int i=1;i<CountFor(id);i++){
                    Change(id,1);
                    int first=ResolutionProbe.renderCount;
                    for(int j=0;j<15;j++){Render();yield return null;}
                    int width=ResolutionProbe.width;
                    bool aa=i==1 && id!=MetalRow;
                    Debug.Log($"SR_FRAME id={id} choice={i} active={urp.activeUpscalerName} input={width}x{ResolutionProbe.height} native={native} samples={ResolutionProbe.samples}");
                    Check(Choice(id)==i && Locked(17) && Locked(18) && ResolutionProbe.samples==1 &&
                        ResolutionProbe.renderCount>first && (aa?width==native:width>0 && width<native),"mode "+id+"/"+i);
                }
                Change(id,1);
                for(int j=0;j<6;j++){Render();yield return null;}
                Check(!Rebuilt && !Locked(17) && pipe.msaaSampleCount==4 && ResolutionProbe.width==native,"native restore");
            }
            foreach(int id in new[]{DlssRow,FsrRow,MetalRow}){
                if(Locked(id))continue;
                Change(id,2);
                Check(Choice(DlssRow)+Choice(FsrRow)+Choice(MetalRow)==2 && Choice(id)==2,"exclusive");
                yield return null;
            }
            if(Rebuilt){int mode=activeMode;foreach(int id in CurrentRows)if(Locked(id))Change(id,1);
                Check(activeMode==mode,"locked setting changed reconstruction");}
            SaveOptions();
            Debug.Log("SR_PASS "+ResolutionName);Application.Quit();
        }
    }
}
