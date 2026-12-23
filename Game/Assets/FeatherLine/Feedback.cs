using UnityEngine;
using System;

namespace FeatherLine
{
    public sealed partial class CourtView
    {
        AudioClip smashSound,dropSound,whip,floorTap,netTap;
        readonly AudioClip[] shoes=new AudioClip[8];
        readonly AudioClip[] reactions=new AudioClip[5];
        Transform reachZone;
        AudioSource theme,stands;
        readonly Footfalls nearFoot=new Footfalls(),farFoot=new Footfalls();
        int applauseIndex,cheerIndex;
        static AudioClip Sound(string name){
            var clip=Resources.Load<AudioClip>("ArcAudio/"+name);
            if(!clip)throw new InvalidOperationException("Missing ArcAudio/"+name);
            return clip;
        }
        void MenuMusic(){
            theme=gameObject.AddComponent<AudioSource>();
            theme.clip=Sound("HalfCourt");
            theme.loop=true;
            theme.playOnAwake=false;
            theme.volume=.73f;
        }
        void MixLevels(){
            if(!theme || feature)return;
            float gain=paused?.19f:page==Page.Play?(singles?.29f:.39f):.73f;
            if(stands.isPlaying)gain*=.66f;
            theme.volume=Mathf.MoveTowards(theme.volume,gain,Time.unscaledDeltaTime*.68f);
        }
        sealed class Footfalls{
            Practice athlete;
            int previous,index;
            bool air;
            float next;
            public int count,landings;
            public void Tick(Practice person,AudioClip[] sounds,AudioSource source,float gain){
                int step=(int)Math.Floor(person.Stride/Math.PI);
                bool flying=person.Height>0;
                if(person!=athlete){
                    athlete=person;previous=step;air=flying;next=0;return;
                }
                bool landed=air && !flying;
                bool contact=step!=previous;
                previous=step;air=flying;
                if(flying)return;
                float speed=(float)Math.Sqrt(person.VX*person.VX+person.VZ*person.VZ);
                if(!landed && (!contact || speed<.46f || Time.unscaledTime<next))return;
                next=Time.unscaledTime+(landed?.19f:.114f);
                float volume=landed?.57f:Mathf.Lerp(.18f,.39f,Mathf.Clamp01(speed/5.7f));
                source.PlayOneShot(sounds[index],volume*gain);
                index=(index+3)%sounds.Length;
                count++;if(landed)landings++;
            }
        }
        void Audience(bool big,bool final){
            int index=final?4:big?2+(cheerIndex++%2):applauseIndex++%2;
            stands.clip=reactions[index];stands.volume=final?.84f:big?.68f:.61f;
            stands.Play();
        }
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

                    case 4: s=(Mathf.Sin(1150*t)*.24f+.45f*mid)*Mathf.Exp(-48*t);break;
                    case 5: s=.22f*noise*Mathf.Exp(-45*t)+.13f*Mathf.Sin(1110*t)*Mathf.Exp(-32*t);break;
                    default: throw new ArgumentOutOfRangeException(nameof(kind));
                }
                samples[i]=s+(i>3032?.13f*samples[i-3032]:0)+(i>4912?.09f*samples[i-4912]:0);
            }
            clip.SetData(samples,0);return clip;
        }
        void SoundCheck()
        {
            smashSound=Synthesize("Smash",0,.18f);dropSound=Synthesize("Finesse",1,.13f);
            whip=Synthesize("Air",2,.117f);
            floorTap=Synthesize("Cork",4,.14f);netTap=Synthesize("Net",5,.15f);
            for(int i=0;i<shoes.Length;i++)shoes[i]=Sound("Foot"+i);
            string[] names={"ClapsA","ClapsB","CheerA","CheerB","Final"};
            for(int i=0;i<names.Length;i++)reactions[i]=Sound(names[i]);
            stands=gameObject.AddComponent<AudioSource>();stands.playOnAwake=false;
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
            nearFoot.Tick(m,shoes,speaker,1);
            if(singles)farFoot.Tick(duel.Away,shoes,speaker,.52f);
            if(heard!=m.Path){heard=m.Path;heardTape=heardFloor=false;}
            if(heard==null)return;
            if(!heardTape && heard.NetContact.HasValue && (m.Phase==Stage.Rest || m.Time>=heard.NetContact.Value.Time)){
                speaker.PlayOneShot(netTap);heardTape=true;
            }
            if(m.Phase==Stage.Rest && !heardFloor){
                speaker.PlayOneShot(floorTap);
                if(singles){
                    bool big=duel.Rally>=6 || duel.State==RallyState.Interval || duel.Film.Misread ||
                             duel.Score.A>=14 || duel.Score.B>=14;
                    Audience(big,duel.Score.GameOver);
                }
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
