using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace FeatherLine {
 public sealed partial class CourtView {
    bool nativeCheck;
    // Use the normal player window and the real singles simulation, without readbacks.
    IEnumerator NativeMatch(){
        Application.runInBackground=true;
        Preset(2);sizeIndex=8;full=true;ApplyOptions(true);
        Begin(true);verify=true;Rematch(47);
        int renders=0,playing=0,missed=0;
        void Count(ScriptableRenderContext context,Camera cam){if(cam==eye)renders++;}
        RenderPipelineManager.endCameraRendering+=Count;
        const int count=1800;
        var ms=new double[count];
        var timer=new System.Diagnostics.Stopwatch();
        double last=0;
        for(int i=-240;i<count;i++){
            if(i==0){timer.Start();renders=0;}
            var m=duel.Home;
            if(duel.State==RallyState.Serve && duel.Score.AServes)Hit(Shot.Clear);
            Vector2 delta=Vector2.zero;
            if(m.Phase==Stage.Incoming){
                delta=Vector2.ClampMagnitude(new Vector2((float)(m.Landing.X-m.X),(float)(m.Landing.Z-m.Z))/.6f,1);
                if(m.Reached)duel.Input(Shot.Smash,duel.Away.X>0?-2.22:2.22,5.35);
            }
            UpdateRally(Mathf.Min(.05f,Time.unscaledDeltaTime),delta.x,delta.y,true);
            if(i>=0 && duel.State==RallyState.Play){
                playing++;
                var v=eye.WorldToViewportPoint(shuttle.position);
                if(v.x<0 || v.x>1 || v.y<0 || v.y>1 || v.z<0)missed++;
            }
            yield return null;
            if(i<0)continue;
            double now=timer.Elapsed.TotalMilliseconds;
            ms[i]=now-last;last=now;
        }
        RenderPipelineManager.endCameraRendering-=Count;
        Array.Sort(ms);
        var pipe=(UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        Debug.Log($"WINDOW {Screen.width}x{Screen.height} {Screen.fullScreenMode} camera={eye.pixelWidth}x{eye.pixelHeight} renders={renders} inPlay={playing} outside={missed} scale={pipe.renderScale} MSAA={pipe.msaaSampleCount} fps={count*1000/last:F2} p95Ms={ms[count*95/100]:F2} p99Ms={ms[count*99/100]:F2}");
        Application.Quit(renders==count && playing>0 && missed==0?0:1);
    }
    // Compare identical poses at native resolution. File encoding is outside the timed interval.
    IEnumerator NativeCheck(){
        const int width=3200,height=2000,frames=720;
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../StudioChecks"));
        Directory.CreateDirectory(dir);
        for(int i=0;i<8;i++)yield return null;
        var pipe=(UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        var buffer=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,
                                                RenderTextureReadWrite.Default,pipe.msaaSampleCount);
        eye.enabled=false;eye.targetTexture=buffer;
        Application.targetFrameRate=-1;
        void Draw(float at){
            Shoot(at);FootShadows();PaintUI();Canvas.ForceUpdateCanvases();eye.Render();
        }
        void Read(Texture2D tex){
            var prev=RenderTexture.active;
            RenderTexture.active=buffer;
            tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0,false);
            RenderTexture.active=prev;
        }
        var photo=new Texture2D(width,height,TextureFormat.RGB24,false);
        foreach(int index in new[]{0,132,250,416,571,1048}){
            Draw(index/60f);Read(photo);
            File.WriteAllBytes(Path.Combine(dir,index+".png"),photo.EncodeToPNG());
            yield return null;
        }
        foreach(float a in new[]{0f,48f,146f}){
            Draw(.25f);
            var focus=player.Find("Head").position;
            eye.transform.position=focus+Quaternion.Euler(0,a,0)*new Vector3(0,.014f,.883f);
            eye.transform.LookAt(focus-Vector3.up*.052f);eye.fieldOfView=29;
            eye.Render();Read(photo);
            File.WriteAllBytes(Path.Combine(dir,"Face"+a+".png"),photo.EncodeToPNG());
        }
        Destroy(photo);
        var probe=new Texture2D(2,2,TextureFormat.RGB24,false);
        for(int i=0;i<90;i++){Draw(i*.05f);yield return null;}
        Read(probe);
        double[] ms=new double[frames];
        var clock=System.Diagnostics.Stopwatch.StartNew(); double start=0,last=0;
        for(int i=0;i<frames;i++){
            Draw(1.8f+16.2f*i/frames);
            yield return null;
            Read(probe); // Synchronize the GPU each frame, including readback cost.
            double now=clock.Elapsed.TotalSeconds;
            ms[i]=(now-last)*1000;last=now;
        }
        Array.Sort(ms);
        Debug.Log($"NATIVE {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} {QualitySettings.activeColorSpace} {buffer.width}x{buffer.height} scale={pipe.renderScale} msaa={buffer.antiAliasing} frames={frames} fps={frames/(last-start):F2} medianMs={ms[frames/2]:F2} p95Ms={ms[frames*95/100]:F2} p99Ms={ms[frames*99/100]:F2}");
        eye.targetTexture=null;Destroy(probe);RenderTexture.ReleaseTemporary(buffer);Application.Quit();
    }
 }
}
