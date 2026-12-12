using UnityEngine;
using System;

namespace Featherline
{
    public sealed partial class CourtView
    {
        AudioClip smashSound,dropSound,whip,footstep,floorTap,netTap,cheer,hallNoise;
        Transform reachZone;
        AudioSource theme;
        void MenuMusic(){
            const int rate=44100;
            float[] track=new float[rate*10];
            int[] bass={38,34,41,36};
            int[] top={69,76,77,72,65,69,72,76,72,77,81,79,67,72,76,74};
            for(int note=0;note<32;note++){
                bool down=note%4==0;
                double hz=440*Math.Pow(2,((down?bass[note/8]:top[note/2])-69)/12.0);
                int offset=track.Length*note/32;
                for(int k=0;k<rate*1.48;k++){
                    double t=k/(double)rate;
                    double env=Math.Min(1,t*64)*Math.Exp(-(down?3.6:6.2)*t)*(down?.17:.062);
                    track[(k+offset)%track.Length]+=(float)(env*(Math.Sin(6.283185*hz*t)+.34*Math.Sin(12.568*hz*t)));
                }
            }
            theme=gameObject.AddComponent<AudioSource>();
            theme.clip=AudioClip.Create("Baseline / original loop",track.Length,1,rate,false);
            theme.clip.SetData(track,0);theme.loop=true;theme.volume=.6f;
        }
        double strideMark;
        Flight heard;
        bool heardTape,heardFloor;
        readonly string[] techniques={"高远球","挑球","吊球","网前球","杀球","平抽球"};
        AudioClip Synthesize(string label,int kind,float seconds)
        {
            int n=(int)(44100*seconds);
            var clip=AudioClip.Create(label,n,1,44100,false);
            var samples=new float[n];
            var random=new System.Random(934+kind);
            float low=0,mid=0;
            for(int i=0;i<n;i++){
                float t=i/44100f,r=t/seconds;
                float noise=(float)random.NextDouble()*2-1;
                low+=.034f*(noise-low);mid+=.28f*(noise-mid);
                float s;
                switch(kind){
                    case 0: s=(noise-mid)*.56f*Mathf.Exp(-190*t)+(.42f*Mathf.Sin(6710*t)+.28f*Mathf.Sin(1990*t))*Mathf.Exp(-48*t);break;
                    case 1: s=(.19f*Mathf.Sin(4510*t)+.27f*mid)*Mathf.Exp(-56*t);break;
                    case 2: s=(mid-low)*Mathf.Sin(Mathf.PI*r)*.29f;break;
                    case 3: s=.54f*low*Mathf.Exp(-34*t)+.082f*Mathf.Sin(2*Mathf.PI*t*(1170+170*r))*Mathf.Sin(r*Mathf.PI);break;
                    case 4: s=(Mathf.Sin(1150*t)*.24f+.45f*mid)*Mathf.Exp(-48*t);break;
                    case 5: s=.22f*noise*Mathf.Exp(-45*t)+.13f*Mathf.Sin(1110*t)*Mathf.Exp(-32*t);break;
                    default: s=(low+mid*.2f)*(.77f+.12f*Mathf.Sin(t*18)+.1f*Mathf.Sin(t*7))*(kind==6?Mathf.Sin(r*Mathf.PI):.24f);break;
                }
                samples[i]=s+(i>3032?.13f*samples[i-3032]:0)+(i>4912?.09f*samples[i-4912]:0);
            }
            clip.SetData(samples,0);return clip;
        }
        void SoundCheck()
        {
            smashSound=Synthesize("Smash",0,.18f);dropSound=Synthesize("Finesse",1,.13f);
            whip=Synthesize("Air",2,.117f);footstep=Synthesize("Stop",3,.093f);
            floorTap=Synthesize("Cork",4,.14f);netTap=Synthesize("Net",5,.15f);
            cheer=Synthesize("Stands",6,1.25f);hallNoise=Synthesize("Hall",7,3);
            speaker.clip=hallNoise;speaker.loop=true;speaker.Play();
            reachZone=Ring("Reach",Ink(0x73AE9C),1.05f);
        }
        void CourtSound(Practice p,float gain){
            if(verify)return;
            speaker.PlayOneShot(whip,gain*.58f);
            speaker.PlayOneShot(p.Stroke==Shot.Smash?smashSound:p.Stroke==Shot.Drop?dropSound:strike,gain);
        }
        void Effects(){
            if(reachZone==null)return;
            var m=practice;
            reachZone.gameObject.SetActive(page==Page.Play && Hint(4) && m.Phase==Stage.Incoming);
            reachZone.position=new Vector3((float)m.X,.023f,(float)m.Z+.29f);
            if(verify || page!=Page.Play || paused)return;
            if(System.Math.Abs(m.Stride-strideMark)>3.14){
                if(m.Height==0)speaker.PlayOneShot(footstep,.45f);
                strideMark=m.Stride;
            }
            if(heard!=m.Path){heard=m.Path;heardTape=heardFloor=false;}
            if(heard==null)return;
            if(!heardTape && heard.NetContact.HasValue && (m.Phase==Stage.Rest || m.Time>=heard.NetContact.Value.Time)){
                speaker.PlayOneShot(netTap);heardTape=true;
            }
            if(m.Phase==Stage.Rest && !heardFloor){
                speaker.PlayOneShot(floorTap);
                if(singles)speaker.PlayOneShot(cheer,duel.Rally>=7?.57f:.23f);
                heardFloor=true;
            }
        }
        void Coach(){
            if(paused || practice.Path==null || (singles && duel.State==RallyState.Final))return;
            if(Hint(5) && practice.Phase==Stage.Incoming && practice.Path.Result==Verdict.Out)
                Words(canvasW-250,canvasH-159,216,"预计出界",20,Coral,TextAnchor.MiddleRight);
            if(Hint(6)&&practice.Swing<.92){
                string qualityInfo=practice.Contact.Y>2.2?"高点":practice.Contact.Y>1.1?"平稳":"低点";
                Words(canvasW-334,canvasH-150,296,techniques[(int)Flight.Select(practice.Stroke,practice.Contact)]+"   /   "+qualityInfo,21,Mint,TextAnchor.MiddleRight);
            }
        }
    }
}
