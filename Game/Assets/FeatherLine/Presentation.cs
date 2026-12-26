using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    Transform cup;
    Segment paintedSegment;
    readonly Practice walker=new Practice();
    const float Lead=1.54f;
    float SlowTime=>duel.ReplaySpan+LandingTail;
    bool skipPending;
    bool highlightOnly;
    const float WipeHalf=.34f;
    float revealStart=-10,manualCut=-10;
    int pendingFilm;
    bool revealOut,wasReplay;
    void ReplayWipe(){
        bool replay=duel.Show==Segment.Replay;
        if(wasReplay && !replay){
            revealStart=NowUI;revealOut=true;
        }
        wasReplay=replay && duel.ShowTime>=Lead;
        if(quiet)return;
        if(pendingFilm!=0){DrawMark(NowUI-manualCut,pendingFilm<0);return;}
        if(replay){
            float t=duel.ShowTime-Lead;
            if(t>=-WipeHalf && t<WipeHalf)DrawMark(t,false);
            else if(t>=SlowTime-WipeHalf)DrawMark(t-SlowTime,true);
        }else if(NowUI-revealStart<WipeHalf)DrawMark(NowUI-revealStart,revealOut);
    }
    // The centre of each sweep fully covers the camera cut.
    void DrawMark(float elapsed,bool outgoing){
        float u=elapsed/WipeHalf;
        if(Mathf.Abs(u)>=1)return;
        float w=canvasW,h=canvasH,dir=outgoing?-1:1;
        float travel=dir*(u<0?-1:1)*Ease((Mathf.Abs(u)-.17f)/.83f);
        float width=w+h*.27f+120;
        float cx=w*.5f+travel*(width+140);
        void Band(float offset,float size,Color c){
            Fill(cx+offset-size*.5f,-w*.115f-22,size,h+w*.23f+44,c,11);
        }
        Band(0,width+132,Alpha(Ice,.16f));
        Band(0,width+62,new Color32(12,65,103,255));
        Band(0,width+12,Ice);
        Band(0,width,new Color32(3,15,41,255));
        Band(-dir*width*.32f,width*.23f,new Color32(5,23,55,255));
        Band(dir*(width*.5f+22),6,Wire);
        float alpha=1-Ease((Mathf.Abs(u)-.22f)/.30f);
        float x=w*.5f+dir*(u*38+u*u*u*145);
        Type(x-390,h*.5f-110,780,178,"FeatherLine",141,displayFont,Alpha(Ivory,alpha),TextAnchor.MiddleCenter);
        float sweep=Ease((u+.57f)/.48f);
        Art(wordmarkLines,x-300+dir*(sweep-1)*75,h*.5f+53,368*sweep,37,Alpha(Wire,alpha));
    }
    void ChangeHighlights(bool open){
        if(open){
            var f=duel.Film;f.Select(f.Highlight(-1,1));viewing=highlightOnly=true;
            freezeFilm=coachReview=false;playhead=System.Math.Max(0,f.Duration-4.5);ShowFrame();
        }else LeaveFilm();
    }
    void QueueHighlights(bool open){
        if(quiet){ChangeHighlights(open);return;}
        pendingFilm=open?1:-1;manualCut=NowUI+WipeHalf;
    }
    void Entrance(){
        pendingFilm=0;wasReplay=false;revealStart=-10;
        if((!verify || probeRoom) && !quiet && (link==null || link.Host)){
            duel.Show=Segment.Entrance;duel.ShowTime=0;
        }
    }
    void Scored(){
        if(verify && !probeRoom)return;
        var film=duel.Film;
        skipPending=false;
        if(autoReplay && film.Total>0 && film.Current.highlight)duel.BeginHighlight();
        else if(duel.State==RallyState.Final && !quiet)duel.Show=Segment.Award;
        duel.ShowTime=0;
    }
    void ClearScene(){
        if(cup!=null)cup.gameObject.SetActive(false);
        human.Ceremony(false);opponent.Ceremony(false);
        human.root.localRotation=Quaternion.identity;opponent.root.localRotation=Quaternion.Euler(0,180,0);
        paintedSegment=Segment.Live;
    }
    const float LandingTail=.88f;
    void DirectShow(bool owner){
        if(owner)AdvanceShow(Mathf.Min(.1f,Time.unscaledDeltaTime),Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return));
        else PaintShow();
    }
    void AdvanceShow(float dt,bool skip){
        duel.ShowTime+=dt;
        skipPending|=skip;
        if(duel.Show!=Segment.Entrance && !duel.PointSettled){
            duel.SettlePoint(dt);
            if(!duel.PointSettled){
                duel.ShowTime=Mathf.Min(duel.ShowTime,Lead-WipeHalf);
                PaintShow();return;
            }
        }
        float limit=duel.Show==Segment.Entrance?3.7f:duel.Show==Segment.Replay?Lead+SlowTime:5.3f;
        if(skipPending || duel.ShowTime>=limit){
            skipPending=false;
            bool award=duel.Show==Segment.Replay && duel.State==RallyState.Final && !quiet;
            if(duel.Show==Segment.Replay && duel.State==RallyState.Point){
                duel.Continue();
            }
            if(duel.BreakSeconds>0)duel.Timer=0;
            duel.Show=award?Segment.Award:Segment.Live;
            duel.ShowTime=award?Lead:0;
            if(!award){
                if(duel.State==RallyState.Final)duel.Timer=System.Math.Max(.82,duel.Timer);
                ClearScene();Present(true);return;
            }
        }
        PaintShow();
    }
    void PaintShow(){
        var scene=duel.Show;
        if(scene!=Segment.Entrance && duel.ShowTime<Lead){Present(false);return;}
        if(paintedSegment!=scene){
            ClearScene();paintedSegment=scene;
            if(activeMode>0)eye.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().resetHistory=true;
        }
        float t=duel.ShowTime;
        reachZone.gameObject.SetActive(false);feedRing.gameObject.SetActive(false);aimRing.gameObject.SetActive(false);
        if(scene==Segment.Replay){
            if(duel.Film.Count==0)return;
            var film=duel.Film;
            float span=duel.ReplaySpan;
            float elapsed=t-Lead;
            playhead=film.Duration-System.Math.Min(film.Duration,span*.55)*(1-Mathf.Clamp01(elapsed/Mathf.Max(.001f,span)));
            ShowFrame(Mathf.Max(0,elapsed-span));return;
        }
        shuttle.gameObject.SetActive(false);arc.positionCount=0;
        var cam=eye.transform;
        if(scene==Segment.Entrance){
            float u=Ease(t/3.6f);
            for(int i=0;i<2;i++){
                var actor=i==0?human:opponent;
                walker.Stride=23*u+i*2;walker.VZ=1.85f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/3.6f));
                actor.Pose(walker,false,10,default,null,null,true);
                actor.root.localPosition=new Vector3(i==0?-1.04f:1.04f,0,7.4f-4.35f*u);
                actor.root.localRotation=Quaternion.Euler(0,180,0);
            }
            cam.position=new Vector3(-.68f+1.16f*u,1.26f,2.23f-1.89f*u);
            cam.LookAt(new Vector3(0,.92f,7.4f-4.35f*u));eye.fieldOfView=34+18*u;
        }else{
            if(cup==null)CreateCup();
            cup.gameObject.SetActive(!touring || tourMatch%7==6);
            var pose=new CupPose(t-Lead);
            float lift=pose.lift;
            bool won=duel.Score.GamesA==2;
            walker.Stride=walker.VZ=0;
            for(int i=0;i<2;i++){
                bool winner=(i==0)==won;
                var actor=i==0?human:opponent;
                actor.Ceremony(true);
                actor.Pose(walker,false,10,default,null,winner && cup.gameObject.activeSelf?pose:(CupPose?)null,false,winner?-1:t,winner && !cup.gameObject.activeSelf?lift:-1);
                actor.root.localPosition=winner?new Vector3(0,0,3.45f):new Vector3(1.28f,0,3.98f);
                actor.root.localRotation=Quaternion.Euler(0,180,0);
            }
            var winnerRoot=(won?human:opponent).root;
            cup.SetPositionAndRotation(winnerRoot.TransformPoint(pose.centre),winnerRoot.rotation*pose.rotation);
            cam.position=new Vector3(-1.2f+.24f*(t-Lead),1.32f,.42f);
            cam.LookAt(new Vector3(.23f,1.12f+.35f*lift,3.45f));eye.fieldOfView=45-6*lift;
        }
    }
    // One rigid frame drives the cup, both wrists and the shoulder girdle.
    public struct CupPose {
        public Vector3 centre;
        public Quaternion rotation;
        public float lift,dip,shrug;
        public CupPose(float t){
            float drive=Ease((t-.54f)/1.43f);
            dip=Ease((t-.12f)/.43f)*(1-Ease((t-.55f)/.55f));
            float settle=Ease((t-1.97f)/.56f);
            lift=drive-.053f*settle+.012f*settle*Mathf.Sin((t-2.4f)*4);
            shrug=Ease((t-.65f)/1.05f);
            float roll=Mathf.Sin(t*3.3f);
            centre=new Vector3(.017f*roll,1.16f-.067f*dip+.726f*lift,
                .39f+.132f*Mathf.Sin(drive*Mathf.PI)-.168f*drive);
            rotation=Quaternion.Euler(-6*(1-drive)+1.2f*roll,2*Mathf.Sin(2*t),1.9f*roll);
        }
        public Vector3 Grip(int side)=>centre+rotation*new Vector3(.18f*side,.138f,0);
    }
    void CreateCup(){
        cup=Joint(transform,"FeatherLine Cup");
        var gold=Surface(0xE9AB40,.78f);gold.SetFloat("_Metallic",.52f);
        var dark=Surface(0x102039,.48f);
        void Disc(float y,float w,float h,Material mat){
            Part(cup,"Trophy",mat,0,y,0,w,h*.5f,w,PrimitiveType.Cylinder);
        }
        Disc(-.10f,.21f,.065f,dark);Disc(-.068f,.218f,.012f,gold);
        Disc(0,.052f,.14f,gold);
        for(int i=0;i<20;i++){
            float f=i/19f;Disc(.068f+f*.165f,.10f+.165f*Mathf.Sqrt(f),.011f,gold);
        }
        Disc(.239f,.274f,.015f,gold);Disc(.247f,.246f,.002f,dark);
        for(int sign=-1;sign<=1;sign+=2)for(int j=0;j<=14;j++){
            float a=j*Mathf.PI/14;
            Part(cup,"Handle",gold,sign*(.105f+.075f*Mathf.Sin(a)),.138f+.078f*Mathf.Cos(a),0,.024f,.026f,.024f);
        }
    }
    string EventName=>touring?WorldTour.Stops[dressedStop]+"  /  "+WorldTour.Round(tourMatch%7):campusPlay?"校队联赛":duel.Friends?"好友对战":"单打比赛";
    void ShowHud(){
        float w=canvasW,h=canvasH,t=duel.ShowTime;
        var scene=duel.Show;
        if(scene!=Segment.Entrance && t<Lead){
            ScoreGraphic(26,25,duel.Score.A,duel.Score.B,-1,false,Mathf.Clamp01(t/.53f));
            LineReview();return;
        }
        bool replay=scene==Segment.Replay,award=scene==Segment.Award;
        float y=h-174+(quiet?0:28*(1-Ease((t-(scene==Segment.Entrance?0:Lead))/.35f)));
        float x=w/2-418;
        Fill(x,y,836,106,new Color32(3,15,42,242));Fill(x,y,836,3,Ice);
        Type(x+20,y+7,600,33,EventName,17,ui,Ice);
        Type(x+556,y+7,256,33,replay?"REPLAY   /   0.55×":award?"VICTORY":"COURT   01",20,codeFont,Frost,TextAnchor.MiddleRight);
        if(scene==Segment.Entrance){
            for(int i=0;i<2;i++){
                float a=x+20+435*i;
                Fill(a,y+51,5,38,TeamColor(i));AssociationFlag(a+16,y+57,touring?(i==0?nearId:farId):0);
                Type(a+62,y+39,308,60,(i==0?PlayerTag:FriendTag)+(touring?"  "+(i==0?nearRank:farRank):""),32,brand,Ivory);
            }
            Type(x+386,y+39,64,60,"VS",24,codeFont,Frost,TextAnchor.MiddleCenter);
        }else{
            bool a=award?duel.Score.GamesA==2:duel.WonA;
            Fill(x+20,y+51,5,38,TeamColor(a?0:1));
            Type(x+43,y+39,340,60,a?PlayerTag:FriendTag,34,brand,Ivory);
            string detail=award?"获胜    "+duel.Score.GamesA+"  –  "+duel.Score.GamesB:
                "精彩回放     "+duel.Rally+" 拍"+(duel.Film.Total>0 && duel.Film.Current.peak>0?"     最高杀速 "+duel.Film.Current.peak+" km/h":"");
            Type(x+366,y+39,446,60,detail,21,ui,Ivory,TextAnchor.MiddleRight);
            if(replay)Fill(x,y+104,836*Mathf.Clamp01((t-Lead)/SlowTime),2,Mint);
        }
        Keys(x,y+111,836,34,link!=null&&!link.Host?"房主可跳过":"空格  跳过",16,ui,Ivory,TextAnchor.MiddleRight);
    }
 }
}
