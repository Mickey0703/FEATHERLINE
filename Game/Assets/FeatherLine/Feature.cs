using UnityEngine;
using System;
using System.IO;
using System.Collections;

namespace FeatherLine {
 public sealed partial class CourtView {
    // Metres, seconds. All contacts are in the same world space as the court.
    readonly struct Beat {
        public readonly float t,arc;
        public readonly Vector3 p;
        public Beat(float time,float x,float y,float z,float lift){
            t=time;p=new Vector3(x,y,z);arc=lift;
        }
    }
    static readonly Beat[] exchange={
        new Beat(1.8f,.72f,1.09f,-2.18f,.55f),
        new Beat(2.54f,-.94f,1.18f,1.57f,2.95f),
        new Beat(4.18f,1.94f,2.55f,-5.42f,3.05f),
        new Beat(5.85f,-2.06f,2.54f,5.45f,.57f),
        new Beat(6.95f,-1.45f,.86f,-1.29f,.72f),
        new Beat(7.78f,.98f,.92f,1.26f,3.36f),
        new Beat(9.52f,1.93f,2.69f,-5.09f,.24f),
        new Beat(10.04f,1.24f,.86f,3.39f,.89f),
        new Beat(11.35f,.44f,.85f,-1.41f,3.21f),
        new Beat(13.1f,-1.82f,2.57f,5.29f,.88f),
        new Beat(14.27f,-1.41f,1.04f,-2.08f,3.16f),
        new Beat(15.98f,-1.8f,2.54f,5.29f,2.45f),
        new Beat(17.47f,1.68f,2.83f,-4.65f,.11f),
        new Beat(18.02f,2.34f,.038f,4.89f,0)
    };
    const float duration=20.5f;
    bool feature,recording,study;
    float showTime;
    AudioSource track;
    readonly Practice[] actors={new Practice(),new Practice()};
    static float Ease(float u)=>Mathf.SmoothStep(0,1,u);
    // Tools/bake_point.py bakes position, velocity and step phase at 120 Hz.
    float[] route;
    Vector3 Run(int side,float t,out Vector3 velocity,out float phase){
        const int hz=120, count=(int)(duration*hz)+1;
        float frame=Mathf.Clamp(t*hz,0,count-1);
        int j=Mathf.Min((int)frame,count-2);
        int start=(side*count+j)*5;
        float SampleAt(int k)=>Mathf.Lerp(route[start+k],route[start+k+5],frame-j);
        velocity=new Vector3(SampleAt(2),0,SampleAt(3));
        phase=SampleAt(4);
        return new Vector3(SampleAt(0),0,SampleAt(1));
    }
    void Direct(int side,float t){
        int i=side;
        while(i+2<exchange.Length-1 && t>exchange[i].t+.62f)i+=2;
        Beat b=exchange[i];
        var m=actors[side];
        Vector3 p=Run(side,t,out var v,out float phase);
        m.X=p.x;m.Z=p.z;m.VX=v.x;m.VZ=v.z;m.Stride=phase;
        float dt=t-b.t;
        float peak=i==12?.34f:i==6?.23f:0;
        m.Height=Mathf.Max(0,peak-4.905f*dt*dt);
        float land=dt-Mathf.Sqrt(peak/4.905f);
        m.Jump=peak>0 && land>0 ? .575+land:2;
        m.Swing=dt<0?2:dt;
        m.Contact=new V3(side==0?b.p.x:-b.p.x,b.p.y,side==0?b.p.z:-b.p.z);
        // The staged run crosses the midline before some lunges. Choose the grip
        // from the actual contact beat, not the approach position each frame.
        m.LeftHanded=(side==0?human:opponent).LeftHanded;
        float contactX=Run(side,b.t,out _,out _).x;
        m.Backhand=(m.Contact.X-contactX)*(m.LeftHanded?-1:1)<-.17;
        m.Stroke=i==12||i==6?Shot.Smash:b.arc<1?Shot.Drop:Shot.Clear;
        m.Style=m.Stroke==Shot.Smash?Variant.Power:Variant.Basic;
        Vector3 outgoing=(Bird(b.t+.005f)-b.p).normalized;
        if(side!=0)outgoing=new Vector3(-outgoing.x,outgoing.y,-outgoing.z);
        (side==0?human:opponent).Pose(m,i==0,-dt,outgoing);
    }
    static Vector3 Bird(float t){
        if(t<exchange[0].t)return exchange[0].p+Vector3.up*.098f*(1-Ease((t-1.62f)/.18f));
        for(int i=1;i<exchange.Length;i++){
            Beat a=exchange[i-1],b=exchange[i];
            if(t>b.t)continue;
            float u=(t-a.t)/(b.t-a.t);
            return Vector3.Lerp(a.p,b.p,Mathf.Log(1+1.35f*u)/.8544153f)+Vector3.up*(4*a.arc*u*(1-u));
        }
        float rest=t-18.02f;
        return exchange[13].p+Vector3.forward*(.22f*Ease(rest/.37f))+Vector3.up*(.105f*Mathf.Abs(Mathf.Sin(rest*19))*Mathf.Exp(-rest*8));
    }
    void Shoot(float t){
        showTime=t;
        Direct(0,t);Direct(1,t);
        var bird=Bird(t);
        shuttle.position=bird;
        shuttle.localScale=Vector3.one*.06f;
        var line=Bird(t+.002f)-Bird(t-.002f);
        shuttle.forward=t<1.8f?Vector3.down:t>=18.02f?Vector3.right:line.normalized;
        var cam=eye.transform;
        var focus=(Run(0,t-.24f,out _,out _)+2*Run(0,t-.12f,out _,out _)+Run(0,t,out _,out _))*.25f;
        float intro=Ease((t-.12f)/1.64f),end=Ease((t-18.12f)/2.36f);
        float high=0;
        for(int i=-5;i<=5;i++)high+=Mathf.Max(0,Bird(t+i*.068f).y-2.6f)/11;
        var rear=new Vector3(.94f+.44f*focus.x,2.27f+.14f*high,-9.34f+.36f*(focus.z+3.3f)-.39f*high);
        cam.position=Vector3.Lerp(new Vector3(2.01f,1.36f,-4.95f),rear,intro);
        cam.position=Vector3.Lerp(cam.position,new Vector3(-1.63f,1.39f,-7.29f),end);
        var aim=new Vector3(.25f*focus.x,.49f+high*.73f,-1.2f);
        cam.LookAt(Vector3.Lerp(Vector3.Lerp(new Vector3(.59f,1.17f,-2.5f),aim,intro),new Vector3(.49f,1,-3.41f),end));
        eye.fieldOfView=Mathf.Lerp(Mathf.Lerp(34,44+high*3f,intro),32,end);
    }
    void InitFeature(){
        if(verify || profileTest)return;
        track=gameObject.AddComponent<AudioSource>();
        track.clip=Resources.Load<AudioClip>("FinalPoint");
        var args=Environment.GetCommandLineArgs();
        if(Array.IndexOf(args,"--native-match")>=0){
            StartCoroutine(NativeMatch());return;
        }
        compare=Array.IndexOf(args,"--sr-compare")>=0;
        if(compare){
            Preset(2);sizeIndex=8;full=true;resolutionMode=0;recording=true;
            ApplyOptions(true);StartFeature();return;
        }
        study=Array.IndexOf(args,"--player-film")>=0;
        nativeCheck=Array.IndexOf(args,"--native-check")>=0;
        recording=study || nativeCheck || Array.IndexOf(args,"--film-export")>=0 || Array.IndexOf(args,"--native-film")>=0;
        if(recording){Preset(2);ApplyOptions(false);Screen.SetResolution(1920,1080,false);}
        if(recording || Array.IndexOf(args,"--centre-court")>=0)StartFeature();
    }
    void StartFeature(){
        if(route==null){
            byte[] data=Resources.Load<TextAsset>("Footwork").bytes;
            route=new float[data.Length/4];
            Buffer.BlockCopy(data,0,route,0,data.Length);
        }
        eye.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().resetHistory=true;
        DressForPlay();
        feature=true;stands.Stop();theme.Pause();speaker.mute=true;
        rig.gameObject.SetActive(true);feeder.gameObject.SetActive(false);
        hallA.gameObject.SetActive(true);hallB.gameObject.SetActive(false);
        foreach(var r in new[]{reachZone,feedRing,aimRing,target})r.gameObject.SetActive(false);
        opponent.root.gameObject.SetActive(true);shuttle.gameObject.SetActive(true);
        Shoot(0);
        if(recording){Application.runInBackground=true;StartCoroutine(compare?CompareModes():nativeCheck?NativeCheck():Export());}
        else track.Play();
    }
    bool FeatureInput(){
        if(!feature){
            if(track && page==Page.Home && Input.GetKeyDown(KeyCode.F3)){StartFeature();return true;}
            return false;
        }
        if(recording)return true;
        if(Input.GetKeyDown(KeyCode.Escape)||showTime>=duration-.02f||Input.GetKeyDown(KeyCode.Return)){
            feature=false;DressForPlay();track.Stop();speaker.mute=false;theme.UnPause();shuttle.localScale=Vector3.one*.126f;
            if(Input.GetKeyDown(KeyCode.Return))Begin(true);else Open(Page.Home);
        }else Shoot(track.isPlaying?track.time:showTime+Time.unscaledDeltaTime);
        return true;
    }
    void FeatureScore(){
        if(study)return;
        float reveal=Ease((showTime-.36f)/.32f)*(1-Ease((showTime-19.92f)/.32f));
        if(reveal<=0)return;
        float change=Mathf.Clamp01((showTime-18.14f)/.42f);
        ScoreGraphic(46-560*(1-reveal),42,change>=.2f?21:20,19,showTime<18.12f?0:-1,true,Mathf.Sin(change*Mathf.PI));
    }
    void CheckContact(){
        float miss=0,peak=0,minDot=1;
        for(int i=0;i<exchange.Length-1;i++){
            int side=i%2;
            Figure figure=side==0?human:opponent;
            float at=exchange[i].t;
            Direct(side,at);
            miss=Mathf.Max(miss,Vector3.Distance(figure.SweetSpot,exchange[i].p));
            Vector3 dir=(Bird(at+.005f)-exchange[i].p).normalized;
            Direct(side,at-.002f);Vector3 before=figure.SweetSpot;
            Direct(side,at+.002f);
            float dot=Vector3.Dot((figure.SweetSpot-before).normalized,dir);
            minDot=Mathf.Min(minDot,dot);
            float fastest=0;int atFrame=0;
            Direct(side,at-.8f);var last=figure.RacketRotation;
            for(int j=-47;j<=36;j++){
                Direct(side,at+j/60f);
                float delta=Quaternion.Angle(last,figure.RacketRotation);
                if(delta>fastest){fastest=delta;atFrame=j;}
                last=figure.RacketRotation;
            }
            peak=Mathf.Max(peak,fastest);
            Debug.Log("STROKE "+i+" direction="+dot+" maxTurn="+fastest+" at="+atFrame);
        }
        if(verify && (miss>.01 || peak>42 || minDot<.65f))throw new Exception("Stroke continuity "+miss+" / "+peak+" / "+minDot);
        Debug.Log("STROKE_CHECK error_m="+miss+" minCos="+minDot+" peakDegreesPerFrame="+peak);
    }
    // Independent slow-motion cameras. The normal rally and player camera stay unchanged.
    void PortraitShot(float s){
        float t,az,dist,height,fov;
        if(s<3){
            float u=Ease(s/3);
            t=.26f+s*.42f;az=65-39*u;dist=1.43f-.4f*u;height=.078f;fov=32;
        }else if(s<6.5f){
            float u=Ease((s-3)/3.5f);
            t=3.49f+(s-3)*.37f;az=108+26*u;dist=2.86f;height=.21f;fov=56;
        }else if(s<10){
            float u=Ease((s-6.5f)/3.5f);
            t=6.32f+(s-6.5f)*.37f;az=53+34*u;dist=2.74f;height=.18f;fov=54;
        }else{
            float u=Ease((s-10)/4f);
            t=16.76f+(s-10)*.37f;az=199-37*u;dist=2.86f;height=.15f;fov=57;
        }
        Shoot(t);
        var focus=s<3?player.Find("Head").position-Vector3.up*.105f:
            player.position+Vector3.up*(s>=6.5f&&s<10?.93f:1.32f);
        eye.transform.position=focus+Quaternion.Euler(0,az,0)*new Vector3(0,height,dist);
        eye.transform.LookAt(focus);eye.fieldOfView=fov;
    }
    IEnumerator Export(){
        CheckContact();
        bool nativeFilm=Array.IndexOf(Environment.GetCommandLineArgs(),"--native-film")>=0;
        int w=nativeFilm?3200:1920,h=nativeFilm?2000:1080;
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,study?"../../WuFrames":nativeFilm?"../../StudioFrames":"../../ArcFrames"));
        Directory.CreateDirectory(dir);
        for(int i=0;i<6;i++)yield return null;
        var buffer=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        eye.targetTexture=buffer;
        var frame=new Texture2D(w,h,TextureFormat.RGB24,false);
        bool proof=Array.IndexOf(Environment.GetCommandLineArgs(),"--proof")>=0;
        for(int i=0;i<(study?14:duration)*60;i+=proof?15:1){
            if(study)PortraitShot(i/60f);else Shoot(i/60f);
            FootShadows();PaintUI();Canvas.ForceUpdateCanvases();
            var previous=RenderTexture.active;
            eye.Render();RenderTexture.active=buffer;
            frame.ReadPixels(new Rect(0,0,w,h),0,0,false);
            RenderTexture.active=previous;
            File.WriteAllBytes(Path.Combine(dir,i.ToString("D4")+".jpg"),frame.EncodeToJPG(96));
            if(!study && i>=108 && i<=1081){
                var uv=eye.WorldToViewportPoint(shuttle.position);
                if(uv.y<.02f||uv.y>.98f||uv.x<0||uv.x>1)Debug.LogWarning("FRAMING "+i+" "+uv);
            }
            if(i%15==0)yield return null;

        }
        eye.targetTexture=null;RenderTexture.ReleaseTemporary(buffer);Destroy(frame);Application.Quit();
    }
 }
}
