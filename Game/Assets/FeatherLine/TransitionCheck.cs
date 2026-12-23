using System;
using System.Collections;
using UnityEngine;
namespace FeatherLine {
    public sealed partial class CourtView {
        // Exercise first-use audio, fonts and the regular play canvas together.
        IEnumerator TransitionCheck(){
            testingAudio=true;Application.runInBackground=true;
            quality=2;sizeIndex=8;full=true;ApplyOptions(true);
            yield return new WaitForSecondsRealtime(1);
            int rebuilds=0;
            void Atlas(Font f){rebuilds++;}
            Font.textureRebuilt+=Atlas;
            bool ok=Array.TrueForAll(reactions,c=>c.loadState==AudioDataLoadState.Loaded);
            var elapsed=new double[300];
            foreach(int points in new[]{0,1,7,8,14,7,14}){
                Begin(true);Rematch(47);
                for(int j=0;j<points;j++)duel.Score.Point(false);
                duel.StartFlight(false,Flight.Serve(duel.Score.ServeRight,false));
                if(points==8)duel.Rally=7;
                var clock=System.Diagnostics.Stopwatch.StartNew();
                double maxStep=0,worst=0,when=0,hit=0,atHit=0;
                int n=0,old=rebuilds;
                string loaded=string.Join(",",Array.ConvertAll(reactions,c=>c.loadState.ToString()));
                for(int i=0;i<500;i++){
                    bool play=duel.State==RallyState.Play;
                    if(duel.BreakSeconds>0 && duel.Timer>1.18)duel.SkipBreak();
                    double start=clock.Elapsed.TotalMilliseconds;
                    UpdateRally(1d/120,0,0,false);
                    double step=clock.Elapsed.TotalMilliseconds-start;
                    bool point=play && duel.State!=RallyState.Play;
                    if(point){
                        hit=step;
                        loaded+=" -> "+(stands.clip?stands.clip.name+" "+stands.clip.loadState:"missing");
                        ok &= stands.isPlaying && stands.clip && (points==14?duel.State==RallyState.BetweenGames:points==7?duel.State==RallyState.Interval:duel.State==RallyState.Point);
                    }
                    double t=duel.Timer;
                    yield return null;
                    double dt=clock.Elapsed.TotalMilliseconds-start;
                    if(point)atHit=dt;
                    if(!play||point){
                        elapsed[n++]=dt;maxStep=Math.Max(maxStep,step);
                        if(dt>worst){worst=dt;when=t;}
                    }
                    if(duel.State==RallyState.Serve)break;
                }
                ok &= duel.State==RallyState.Serve && n>120;
                Array.Sort(elapsed,0,n);
                Debug.Log($"TRANSITION prior={points} audio={loaded} hitCPU={hit:F2} hitFrame={atHit:F2} maxStep={maxStep:F2} worst={worst:F2}@{when:F3} p99={elapsed[n*99/100]:F2} frames={n} atlas={rebuilds-old}");
            }
            Font.textureRebuilt-=Atlas;
            Debug.Log($"TRANSITION_OK={ok} {Screen.width}x{Screen.height}");
            Application.Quit(ok?0:1);
        }
    }
}
