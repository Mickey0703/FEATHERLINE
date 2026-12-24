using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FeatherLine
{
    public sealed partial class CourtView
    {
        IEnumerator CheckPreview(){
            verify=true;Application.runInBackground=true;
            if(pref=="fl09.sr.test."){yield return CheckUpscalers(Array.IndexOf(Environment.GetCommandLineArgs(),"--upscale-restore")>=0);yield break;}
            if(SettingsProbe){yield return CheckSettings08();yield break;}
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--arc-motion")>=0){
                yield return ArcPreview();yield break;
            }
            bool restore=Array.IndexOf(Environment.GetCommandLineArgs(),"--verify-settings")>=0;
            yield return null;yield return null;
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--net-check")>=0){
                yield return NetCheck();yield break;
            }
            Debug.Log("PREVIEW pipeline="+GraphicsSettings.currentRenderPipeline+" graphics="+SystemInfo.graphicsDeviceName);
            if(restore){
                bool kept=sizeIndex==WidePreset && sizes[sizeIndex]==new Vector2Int(3000,2000)
                    && Screen.width==3000 && Screen.height==2000 && full && aimMode==1 && adaptive && difficulty==4;
                Debug.Log("PREFERENCES restored="+kept+" mode="+Screen.fullScreenMode+" size="+Screen.width+"x"+Screen.height+" aim="+aimNames[aimMode]);
                Application.Quit(kept?0:1);yield break;
            }
            sizeIndex=0;Preset(1);full=false;difficulty=1;volume=7;aimMode=0;adaptive=false;
            for(int i=0;i<7;i++)hints[i]=i<4;
            sizeIndex=8;full=true;ApplyOptions(true);
            yield return new WaitForSecondsRealtime(.72f);
            Debug.Log("NATIVE_CHECK actual="+Screen.width+"x"+Screen.height);
            sizeIndex=0;Change(0,-1);
            yield return new WaitForSecondsRealtime(.65f);
            Debug.Log("RESOLUTION requested="+sizes[sizeIndex]+" actual="+Screen.width+"x"+Screen.height+" mode="+Screen.fullScreenMode+" options="+sizes.Length);
            Lobby();Capture("Home");
            SelectItem(7);
            yield return null;
            Capture("Settings");
            for(int i=0;i<7;i++){
                bool old=hints[i];Change(5+i,1);
                if(hints[i]==old)throw new Exception("Hint toggle failed");
                Change(5+i,1);
            }
            Change(13,1);Change(13,-1);
            for(int tier=0;tier<5;tier++){
                Change(3,1);if(duel.Level!=(tier+2)%5)throw new Exception("Difficulty mismatch");
            }
            Change(14,1);Capture("Adaptive");Change(14,-1);
            Debug.Log("DIFFICULTY tiers="+levels.Length+" adaptive="+adaptive);
            SelectItem(12);SelectItem(6);Capture("Controls");SelectItem(0);
            SelectItem(1);yield return null;
            for(int i=0;i<149;i++)Advance(1d/60,0,0,false);
            Capture("Practice");
            aimMode=1;
            var mark=new Vector3(-1.64f,0,5.6f);
            var pixel=eye.WorldToScreenPoint(mark);
            DirectAt(pixel);DrawBall();
            if((aim-new Vector2(mark.x,mark.z)).magnitude>.005)throw new Exception("direct point offset");
            DirectAt(eye.WorldToScreenPoint(new Vector3(0,0,-2)));
            DrawBall();
            if((aim-new Vector2(mark.x,mark.z)).magnitude>.005)throw new Exception("pointer reset");
            Debug.Log("DIRECT_OK expected="+mark+" retained="+aim);
            Capture("Direct");
            aimMode=2;PointAt(.28f,.71f);DrawBall();
            var expected=aim;
            broadcast=true;SetCamera(true);DrawBall();
            if(aim!=expected)throw new Exception("Camera changed target");
            Capture("Precision");
            Choose(Shot.Smash);PointAt(.8f,.25f);DrawBall();
            if(aim!=expected)throw new Exception("Input changed after lock");
            for(int i=0;i<200 && practice.Phase==Stage.Incoming;i++){practice.Hold();Advance(1d/60,0,0,false);}
            if(practice.Phase!=Stage.Returning || (practice.Path.Last.P+new V3(-expected.x,0,-expected.y)).Norm>.05)
                throw new Exception("Target missed");
            Debug.Log("AIM_CHECK camera=stable lock=stable hold=hit target="+expected+" end="+practice.Path.Last.P.Z);
            aimMode=0;broadcast=false;
            Open(Page.Pause);SelectItem(4);SelectItem(0);yield return null;
            Capture("Serve");
            Open(Page.Pause);Capture("Pause");SelectItem(1);
            if(page!=Page.Play||!singles||duel.Points!=0)throw new Exception("Pause restart failed");
            Debug.Log("UI_FLOW_OK hints=7 help training pause home restart");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--ui-only")>=0){difficulty=4;adaptive=true;aimMode=1;SaveOptions();Application.Quit();yield break;}
            for(int i=0;i<3;i++){
                Preset(i==2?0:1);
                ApplyOptions(false);
                Rematch(47);
                yield return Benchmark(i+1);
                for(int j=0;j<60;j++)UpdateRally(1d/60,0,0,false);
                Capture("Results");
            }
            Open(Page.Home);SelectItem(7);
            difficulty=4;adaptive=true;aimMode=1;ApplyOptions(true);SaveOptions();
            yield return new WaitForSecondsRealtime(.8f);
            Debug.Log("SAVED_SETTINGS mode="+Screen.fullScreenMode+" size="+Screen.width+"x"+Screen.height);
            Application.Quit();
        }
        IEnumerator Benchmark(int test){
            int width=2560,height=1440;
            var pipe=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(pipe==null)throw new Exception("Missing URP");
            var buffer=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,pipe.msaaSampleCount);
            var probe=new Texture2D(2,2,TextureFormat.RGB24,false);
            eye.targetTexture=buffer;
            eye.enabled=false;
            Application.targetFrameRate=-1;
            var samples=new List<double>();
            int outside=0;double worst=0;string where="";
            int visible=0;
            for(int i=0;i<50;i++){Canvas.ForceUpdateCanvases();eye.Render();yield return null;}
            double last=Time.realtimeSinceStartupAsDouble;
            // Several simulation ticks per presented frame keep all scoring transitions observable.
            for(int frame=0;frame<18000 && duel.State!=RallyState.Final;frame++){
                if(duel.State==RallyState.Serve && duel.Score.AServes)Hit(Shot.Clear);
                var m=duel.Home;
                for(int j=0;j<6;j++){
                    if(duel.State==RallyState.Serve && duel.Score.AServes)Hit(Shot.Clear);
                    float dx=0,dz=0;
                    if(m.Phase==Stage.Incoming && duel.Games.Count!=1){
                        dx=(float)(m.Landing.X-m.X);dz=(float)(m.Landing.Z-m.Z);
                        if(m.Reached){
                            bool drop=duel.Rally%4<2;
                            aim=new Vector2(duel.Away.X>0?2.38f:-2.38f,drop?1.4f:5.8f);
                            duel.Input(drop?Shot.Drop:Shot.Smash,aim.x,aim.y);
                        }
                    }
                    float gain=Mathf.Max(.6f,Mathf.Sqrt(dx*dx+dz*dz));
                    UpdateRally(1d/60,dx/gain,dz/gain,true);
                    if(duel.State==RallyState.Final)break;
                }
                if(duel.State==RallyState.Play){
                    Vector3 vp=eye.WorldToViewportPoint(shuttle.position);
                    if(vp.x<0||vp.x>1||vp.y<0||vp.y>1||vp.z<=0)outside++;
                }
                PaintUI();Canvas.ForceUpdateCanvases();eye.Render();
                // Synchronize CPU and GPU and sample the court. Do not count submission rate as FPS.
                var previous=RenderTexture.active;
                RenderTexture.active=buffer;
                probe.ReadPixels(new Rect(1280,580,2,2),0,0,false);
                if(probe.GetPixel(0,0).g>.08f)visible++;
                RenderTexture.active=previous;
                yield return null;
                double now=Time.realtimeSinceStartupAsDouble,delta=now-last;last=now;
                if(delta>worst){worst=delta;where=duel.State+"@"+duel.Number+"/"+duel.Points;}
                samples.Add(delta);
            }
            Debug.Log("RENDER_CHECK nonblack="+visible+" of "+samples.Count);
            if(visible==0)throw new Exception("Empty benchmark target");
            Destroy(probe);eye.enabled=true;eye.targetTexture=null;RenderTexture.ReleaseTemporary(buffer);
            if(!duel.Score.Finished||duel.Games.Count!=3||outside!=0)throw new Exception("Match validation failed: "+outside);
            samples.Sort();double sum=0,slow=0;int n=(int)Math.Ceiling(samples.Count*.01);
            for(int i=0;i<samples.Count;i++){sum+=samples[i];if(i>=samples.Count-n)slow+=samples[i];}
            Debug.Log(string.Format("PERF match={0} output=2560x1440 renderScale={1:F2} frames={2} avg={3:F1} low1={4:F1} worstMs={5:F2} at={6} games={7} points={8} outside={9}",test,pipe.renderScale,samples.Count,samples.Count/sum,n/slow,worst*1000,where,duel.Games.Count,duel.Points,outside));
        }
    }
}
