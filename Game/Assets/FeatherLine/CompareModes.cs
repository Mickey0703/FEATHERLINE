using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace FeatherLine {
 public sealed partial class CourtView {
    bool compare;
    IEnumerator CompareModes(){
        for(int i=0;i<45;i++)yield return null;
        var pipeline=(UniversalRenderPipeline)RenderPipelineManager.currentPipeline;
        var pipe=(UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../ModeChecks"));
        Directory.CreateDirectory(dir);
        var args=Environment.GetCommandLineArgs();
        if(Array.IndexOf(args,"--vectors")>=0){
            resolutionMode=1;SetResolutionMode(pipe);
            if(activeMode!=1){Application.Quit(5);yield break;}
            // Hold camera and actor roots fixed. Only the cloth moves between these frames.
            Shoot(4.1f);
            for(int i=0;i<40;i++)yield return null;
            var shirt=player.Find("Chest/Shirt").GetComponent<MeshFilter>().sharedMesh;
            var points=shirt.vertices;
            var old=new System.Collections.Generic.List<Vector4>();
            shirt.GetUVs(3,old);
            for(int i=0;i<points.Length;i++){
                old[i]=new Vector4(points[i].x,points[i].y,points[i].z,2);
                points[i].x+=.065f;
            }
            shirt.SetUVs(3,old);shirt.SetVertices(points);
            ResolutionProbe.request=true;
            for(int i=0;i<100 && !ResolutionProbe.done;i++)yield return null;
            Debug.Log("VECTOR_CHECK "+ResolutionProbe.passed);
            Application.Quit(ResolutionProbe.passed?0:5);yield break;
        }
        bool shots=Array.IndexOf(args,"--shots")>=0;
        bool reverse=Array.IndexOf(args,"--reverse")>=0;
        if(shots)overlay.enabled=false;
        bool ok=dlssAvailable && Screen.width==3200 && Screen.height==2000;
        Debug.Log("MODE_DEVICE "+SystemInfo.graphicsDeviceName+" "+Screen.width+"x"+Screen.height+" options="+string.Join(",",pipeline.availableUpscalerIds));
        const int count=1020;
        var frames=new double[count];
        var timer=new System.Diagnostics.Stopwatch();
        var photo=shots?new Texture2D(3200,2000,TextureFormat.RGB24,false):null;
        for(int index=0;index<srLabels.Length;index++){
            int mode=reverse?srLabels.Length-1-index:index;
            if(!dlssAvailable && mode>0)break;
            resolutionMode=mode;SetResolutionMode(pipe);
            Application.targetFrameRate=-1;
            var cam=eye.GetUniversalAdditionalCameraData();
            if(shots){
                var target=RenderTexture.GetTemporary(3200,2000,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,pipe.msaaSampleCount);
                eye.targetTexture=target;
                foreach(int sample in new[]{30,250,416,571,1048}){
                    cam.resetHistory=true;
                    for(int i=sample-30;i<=sample;i++){Shoot(i/60f);yield return null;}
                    var previous=RenderTexture.active;
                    RenderTexture.active=target;
                    photo.ReadPixels(new Rect(0,0,3200,2000),0,0,false);RenderTexture.active=previous;
                    File.WriteAllBytes(Path.Combine(dir,mode+"-"+sample+".png"),photo.EncodeToPNG());
                }
                eye.targetTexture=null;RenderTexture.ReleaseTemporary(target);
                Debug.Log($"SHOT mode={mode} active={pipeline.activeUpscalerName} input={ResolutionProbe.width}x{ResolutionProbe.height}");
                continue;
            }
            cam.resetHistory=true;
            for(int j=0;j<120;j++){Shoot(j/60f);yield return null;}
            int first=ResolutionProbe.renderCount;
            double last=0;
            timer.Restart();
            for(int i=0;i<count;i++){
                Shoot((i+120)/60f);yield return null;
                double now=timer.Elapsed.TotalMilliseconds;
                frames[i]=now-last;last=now;
            }
            timer.Stop();
            int renders=ResolutionProbe.renderCount-first;
            Array.Sort(frames);
            int w=ResolutionProbe.width,h=ResolutionProbe.height;
            bool valid=renders==count && (mode==0?ResolutionProbe.samples==4:
                pipeline.activeUpscalerName==DLSSIUpscaler.registeredName && ResolutionProbe.samples==1)
                && (mode<=1?w==3200 && h==2000:w>0 && w<3200);
            ok&=valid;
            Debug.Log($"MODE {mode} {ResolutionName} input={w}x{h} output={eye.pixelWidth}x{eye.pixelHeight} MSAA={ResolutionProbe.samples} frames={renders} fps={count*1000/last:F2} p50={frames[count/2]:F3} p95={frames[count*95/100]:F3} p99={frames[count*99/100]:F3} valid={valid}");
        }
        if(photo)Destroy(photo);
        resolutionMode=0;SetResolutionMode(pipe);
        Debug.Log("MODE_DONE "+ok);
        Application.Quit(ok?0:3);
    }
 }
}
