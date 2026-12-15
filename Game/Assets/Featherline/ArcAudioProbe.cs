using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Featherline
{
    // Attached only by the explicit audio regression command. Captures Unity's listener mix.
    public sealed class ArcAudioProbe:MonoBehaviour
    {
        float[] pcm;
        int hz;
        volatile int written;
        public void BeginCapture(){
            hz=AudioSettings.outputSampleRate;
            pcm=new float[hz*2*28];
        }
        void OnAudioFilterRead(float[] data,int channels){
            var dest=pcm;
            if(dest==null)return;
            int off=written;
            for(int i=0;i<data.Length && off+1<dest.Length;i+=channels){
                dest[off++]=data[i];
                dest[off++]=data[i+(channels>1?1:0)];
            }
            written=off;
        }
        public bool Save(){
            int count=written;
            float peak=0;
            using(var bw=new BinaryWriter(File.Create(Path.Combine(Application.dataPath,"../ArcSound.wav")))){
                bw.Write(0x46464952);bw.Write(36+count*2);bw.Write(0x45564157);bw.Write(0x20746D66);
                bw.Write(16);bw.Write((short)1);bw.Write((short)2);bw.Write(hz);bw.Write(hz*4);
                bw.Write((short)4);bw.Write((short)16);bw.Write(0x61746164);bw.Write(count*2);
                for(int i=0;i<count;i++){
                    peak=Mathf.Max(peak,Mathf.Abs(pcm[i]));
                    bw.Write((short)(Mathf.Clamp(pcm[i],-1,1)*32767));
                }
            }
            Debug.Log("LISTENER seconds="+count/(hz*2f)+" peak="+peak);
            return count>hz*20 && peak>.04f && peak<1;
        }
    }

    public sealed partial class CourtView
    {
        bool testingAudio;
        IEnumerator AudioCheck(){
            testingAudio=true;Application.runInBackground=true;
            AudioListener.volume=.85f;
            yield return new WaitForSecondsRealtime(.6f);
            var probe=eye.gameObject.AddComponent<ArcAudioProbe>();
            probe.BeginCapture();
            yield return new WaitForSecondsRealtime(3);
            bool good=theme.isPlaying;
            Debug.Log("AUDIO_MENU music="+theme.isPlaying+" loopNoise="+speaker.loop);
            Begin(false);
            float start=Time.realtimeSinceStartup;
            bool jumped=false;
            while(Time.realtimeSinceStartup-start<3.6f){
                float dt=Time.realtimeSinceStartup-start;
                if(dt>1.62f&&!jumped){practice.Leap();jumped=true;}
                Advance(Math.Min(.05,Time.unscaledDeltaTime),dt<1.2f?1:dt<2.5f?-1:0,0,false);
                yield return null;
            }
            Debug.Log("AUDIO_TRAIN steps="+nearFoot.count+" landings="+nearFoot.landings+" music="+theme.isPlaying);
            good &= nearFoot.count>=4 && nearFoot.landings==1 && theme.isPlaying;
            foreach(int stage in new[]{0,1,2}){
                Begin(true);
                if(stage==2)for(int j=0;j<14;j++)duel.Score.Point(false);
                duel.StartFlight(false,Flight.Serve(true,false));
                if(stage==1)duel.Rally=7;
                while(duel.State==RallyState.Play){
                    UpdateRally(.016,0,0,false);yield return null;
                }
                string expected=stage==0?"Claps":stage==1?"Cheer":"Final";
                Debug.Log("AUDIO_SCORE "+duel.State+" clip="+stands.clip.name+" music="+theme.isPlaying);
                good &= stands.clip.name.StartsWith(expected)&&theme.isPlaying;
                yield return new WaitForSecondsRealtime(stage==0?1.9f:stage==1?3f:4.6f);
            }
            good &= probe.Save();
            StartFeature();
            yield return new WaitForSecondsRealtime(.7f);
            bool demo=track.isPlaying && !theme.isPlaying;
            while(track.isPlaying && track.time<duration-.04f){
                Shoot(track.time);
                yield return null;
            }
            showTime=duration;FeatureInput();
            good &= demo && !feature && theme.isPlaying && !speaker.mute;
            Debug.Log("F3_AUDIO playing="+demo+" restored="+theme.isPlaying);
            Debug.Log("AUDIO_CHECK "+good);
            Application.Quit(good?0:2);
        }
    }
}
