using System;
using UnityEngine;
namespace FeatherLine
{
    public sealed partial class CourtView
    {
        bool singles;
        Singles duel;
        Practice training;
        Transform hallA,hallB;
        static Color Mint=>Wire;
        static readonly Color Coral=new Color32(255,149,106,255),
            Secondary=new Color32(185,209,224,255),Panel=new Color32(9,13,26,241);

        Transform EndPanel(bool swapped)
        {
            Transform root=Joint(rig,"End "+(swapped?"A":"B"));
            for(int i=-2;i<=2;i++)
                Board(root,i*2.1f,.49f,9.45f,2.075f,.94f,0,i==0?"Final":i%2==0?"Vector":"Club");
            return root;
        }
        void SetupMatch()
        {
            hallA=EndPanel(false);hallB=EndPanel(true);
            training=practice;
            duel=new Singles(true,Environment.TickCount){AwayStyle=OpponentStyle,Difficulty=OpponentLevel,ErrorTier=difficulty,Adaptive=adaptive && !watching};
            SetSingles(true);
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--singles-test")>=0){
                verify=true;Application.runInBackground=true;StartCoroutine(CheckSingles());
            }
        }
        void SetSingles(bool active)
        {
            if(active)training=practice;
            singles=active;practice=active?duel.Home:training;
            lag=0;paused=false;ResetAim();
            aim=new Vector2(0,5.75f);lastMouse=Input.mousePosition;
            feeder.gameObject.SetActive(!active);
            opponent.root.gameObject.SetActive(active);
            Equip(practice);
            if(active)Present(true);
            else{hallA.gameObject.SetActive(false);hallB.gameObject.SetActive(false);Pose();SetCamera(true);DrawBall();}
        }
        void Rematch(int seed)
        {
            duel=new Singles(true,seed){AwayStyle=OpponentStyle,Difficulty=OpponentLevel,ErrorTier=difficulty,Adaptive=adaptive && !watching};
            practice=duel.Home;Equip(practice);ResetAim();lag=0;paused=false;
            aim=new Vector2(0,5.75f);lastMouse=Input.mousePosition;Present(true);
        }
        Vector3 HeldBall()
        {
            var s=duel.Score;
            float sign=s.AServes?1:-1;
            return new Vector3((s.ServeRight?.85f:-.85f)*sign,1.09f,-2.22f*sign);
        }
        void Present(bool snap)
        {
            // Rotate the display frame with the player at end changes so W always advances.
            bool flip=duel.Score.Swapped;
            if(duel.DeciderBreak && duel.State==RallyState.Interval)flip=!flip;
            hallA.gameObject.SetActive(!flip);hallB.gameObject.SetActive(flip);
            bool waiting=duel.State==RallyState.Serve;
            human.Pose(practice,waiting && duel.Score.AServes);
            opponent.Pose(duel.Away,waiting && !duel.Score.AServes);
            SetCamera(snap);DrawBall();
            if(duel.State==RallyState.Serve){
                shuttle.position=HeldBall();shuttle.gameObject.SetActive(true);
                shuttle.forward=Vector3.down;
                aimRing.gameObject.SetActive(false);
            }else if(duel.State!=RallyState.Play){
                aimRing.gameObject.SetActive(false);
            }
        }
        void Hit(Shot kind)
        {
            bool serve=duel.State==RallyState.Serve && duel.Score.AServes;
            aim=TargetFor(kind);
            if(link!=null && !link.Host){guestShot=kind;return;}
            duel.Input(kind,aim.x,aim.y);
            if(serve && !duel.Friends)speaker.PlayOneShot(launch);
        }
        void PlaySingles()
        {
            if(verify)return;

            if(duel.State==RallyState.Final){
                if(duel.Timer>=.82 && (Input.GetKeyDown(KeyCode.R)||Input.GetKeyDown(KeyCode.Return)))Rematch(Environment.TickCount);
                else if(duel.Timer<1.3)UpdateRally(Math.Min(.05,Time.deltaTime),0,0,false);
                return;
            }
            if(Input.GetKeyDown(KeyCode.Tab)){broadcast=!broadcast;SetCamera(true);}
            if(watching){
                if(Input.GetKeyDown(KeyCode.X))watchSpeed=watchSpeed==1?2:watchSpeed==2?4:1;
                if(Input.GetKeyDown(KeyCode.Return) && duel.BreakSeconds>0)duel.SkipBreak();
                UpdateRally(Math.Min(.05,Time.unscaledDeltaTime)*watchSpeed,0,0,false);return;
            }
            if(Input.GetKeyDown(KeyCode.H))assists=!assists;
            if(Input.GetKeyDown(KeyCode.Return)){
                if(duel.State==RallyState.Serve)Hit(Shot.Clear);
                else if(duel.BreakSeconds>0)duel.SkipBreak();
                else if(duel.State!=RallyState.Play){duel.Continue();Present(true);return;}
            }
            ReadStroke();
            if(Input.GetKeyDown(KeyCode.Space) && duel.State==RallyState.Play)practice.Leap();
            float h=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            float f=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            double dt=duel.BreakSeconds>0?Time.unscaledDeltaTime:Math.Min(.05,Time.deltaTime)*.85;
            UpdateRally(dt,h,f,Input.GetKey(KeyCode.LeftShift));
        }
        void UpdateRally(double dt,float h,float f,bool sprint)
        {
            lag+=dt;
            bool snap=false;
            while(lag>=Practice.Tick){
                int rally=duel.Rally;
                var state=duel.State;
                if(watching)duel.SpectateStep(tour.Level(nearId,farId),WorldTour.Style(nearId));else duel.Step(h,f,sprint);
                lag-=Practice.Tick;
                if(duel.Rally>rally){
                    if(!verify){
                        if(duel.Service)speaker.PlayOneShot(launch,.72f);
                        else CourtSound(duel.LastA?duel.Home:duel.Away,duel.LastA?1:.72f);
                    }
                }
                if(duel.State==RallyState.Serve && state!=RallyState.Serve)snap=true;
            }
            Present(snap);
        }
        void MatchHud()
        {
            float w=canvasW,h=canvasH;
            var s=duel.Score;var state=duel.State;
            if(link!=null){
                int ms=Transport.Rtt;
                Color qualityColor=ms<0?Frost:ms<90?Cyan:ms<180?GameGold:Coral;
                float x=w-206;
                Fill(x,48,180,37,Panel);
                Type(x+10,48,50,37,ViaRelay?"中继":link is RoomRelay route && route.P2P?"P2P":"直连",16,ui,Frost);
                int bars=ms<0?0:ms<90?3:ms<180?2:1;
                for(int i=0;i<3;i++)Fill(x+59+i*6,75-5-i*5,4,5+i*5,i<bars?qualityColor:Hairline);
                Type(x+78,48,90,37,ms<0?"-- ms":ms+" ms",19,ui,qualityColor,TextAnchor.MiddleRight);
            }
            if(remoteCard!=null && (NowUI-cardTime<4 || Input.GetKey(KeyCode.B)))ShowFriendKit(w);
            if(link!=null && NowUI<exitUntil)Words(w/2-220,42,440,"再次按 Esc 退出房间",20,Ivory,TextAnchor.MiddleCenter);
            Color white=Color.white;
            bool playing=state==RallyState.Play,serve=state==RallyState.Serve;
            float t=(float)duel.Timer;
            float pulse=quiet||playing||serve?1:Mathf.Clamp01(t/.53f);
            float expand=0;
            if(duel.BreakSeconds>0){
                float left=(float)Singles.BreakIntro+duel.BreakSeconds-t;
                expand=quiet?1:Mathf.Min(Response((t-.29f)/.48f,.44f,.01f,.21f,1),Response(left/.36f,.45f,0,.3f,1));
            }
            paintAlpha=Mathf.Clamp01(1-expand*1.7f);
            if(paintAlpha>0)ScoreGraphic(26-66*expand,25-18*expand,s.A,s.B,state==RallyState.Final?-1:s.AServes?0:1,false,pulse);
            paintAlpha=1;
            if(duel.BreakSeconds>0){BreakBoard(expand);return;}
            bool final=state==RallyState.Final && duel.Timer>=.82;
            if(final){
                Fill(0,0,w,h,new Color(0,.03f,.02f,.54f));
                float left=w*.5f-294,top=h*.5f-224;
                Fill(left,top,588,448,Panel);Fill(left,top,106,3,Mint);
                Words(left,top+19,588,watching?(s.GamesA==2?PlayerTag:FriendTag)+" 获胜":s.GamesA==2?"比赛胜利":"比赛结束",30,Mint,TextAnchor.MiddleCenter);
                Type(left+8,top+76,270,41,PlayerTag,NameSize,brand,Ivory,TextAnchor.MiddleRight);
                Type(left+278,top+76,32,41,"/",22,ui,Frost,TextAnchor.MiddleCenter);
                Type(left+310,top+76,270,41,FriendTag,NameSize,brand,Ivory);
                for(int j=0;j<duel.Games.Count;j++){
                    var result=duel.Games[j];
                    FinishedPair(left+294+140*(j-(duel.Games.Count-1)*.5f),top+123,result.A,result.B);
                }
                Words(left,top+175,588,"总得分    "+duel.TotalA+" : "+duel.TotalB+"        制胜分    "+duel.WinnersA+" : "+duel.WinnersB,18,Secondary,TextAnchor.MiddleCenter);
                Words(left,top+212,588,"最长回合   "+duel.Longest+" 拍       诱导误判   "+duel.Brain.WrongSteps+" 次",18,Secondary,TextAnchor.MiddleCenter);
                Fill(left+22,top+259,544,1,Hairline);
                for(int i=0;i<2;i++){
                    bool all=i==1;
                    float line=top+271+i*40;
                    Type(left+24,line,162,34,s.Conversion(true,all),23,codeFont,Ice,TextAnchor.MiddleCenter);
                    Type(left+187,line,214,34,all?"全场局点兑现":"本局局点兑现",18,ui,Ivory,TextAnchor.MiddleCenter);
                    Type(left+402,line,162,34,s.Conversion(false,all),23,codeFont,Ice,TextAnchor.MiddleCenter);
                }
                if(!duel.Friends)Words(left,top+354,588,watching?"V 回看比赛":"C 教练建议     V 逐分回放",17,Ice,TextAnchor.MiddleCenter);
                Words(left,top+392,588,touring?(saveFailed?"保存失败，按 Enter 重试":"Enter 返回巡回赛"):campusPlay?CampusPrompt:duel.Friends?(duel.ReadyHome?"等待好友     Esc 退出":"Enter 再来一场     Esc 退出"):"Enter 再来一场     F1 训练     Esc 主菜单",20,Ivory,TextAnchor.MiddleCenter);
                return;
            }
            if(touring && serve && s.A+s.B==0 && duel.Number==1 && duel.Timer<4){
                Fill(w/2-172,22,344,44,Panel);
                Type(w/2-172,22,344,44,WorldTour.Stops[dressedStop],22,ui,Ivory,TextAnchor.MiddleCenter);
            }
            if(watching){
                Type(w-514,25,484,45,"观战   "+watchSpeed+"×    X 变速    Tab 换机位    V 回放",18,ui,Ice,TextAnchor.MiddleRight);return;
            }
            if(serve && s.A+s.B==0 && duel.Timer<3){
                string opening="第 "+duel.Number+" 局    "+(s.AServes?"左键 / J   发短球      右键 / K   发高远球":duel.Friends?"好友发球":"电脑发球");
                float opacity=Mathf.Clamp01((3-(float)duel.Timer)*2);
                Fill(w/2-230,h-85,460,46,Panel*new Color(1,1,1,opacity));
                Words(w/2-230,h-78,460,opening,19,new Color(1,1,1,opacity),TextAnchor.MiddleCenter);
            }
            if(playing && Hint(1) && practice.Reached){
                Fill(26,h-83,145,42,Mint);
                Words(26,h-78,145,"现在击球",20,Panel,TextAnchor.MiddleCenter);
            }
            if(state==RallyState.Point && duel.Timer<1.1 && duel.Reason!=Finish.Winner){
                string reason=duel.Reason==Finish.Net?"下网":duel.Reason==Finish.Out?"界外":"发球违例";
                Words(w/2-110,h-82,220,reason,22,white,TextAnchor.MiddleCenter);
            }
        }

        void BreakBoard(float expand){
            var s=duel.Score;
            float a=Mathf.Clamp01((expand-.15f)/.85f);
            if(a<=0)return;
            paintAlpha=a;
            float nameWidth=ScoreNameWidth(FriendTag),extra=nameWidth-72;
            bool end=duel.State==RallyState.BetweenGames;
            float height=end?382:324;
            float x=canvasW/2-(608+extra)/2,y=canvasH/2-height/2+(1-a)*46;
            Fill(0,0,canvasW,canvasH,new Color(0,.02f,.06f,.32f));
            Fill(x,y,608+extra,height,Solid);
            Fill(x,y,608+extra,3,Cyan);
            string title=duel.State==RallyState.Interval?(duel.DeciderBreak?"决胜局间歇 · 交换场地":"局中间歇"):"本局结束 · 交换场地";
            Words(x+29,y+19,396,title,27,Color.white);
            Type(x+424+extra,y+9,154,62,"00:"+duel.Remaining.ToString("00"),43,brand,Mint,TextAnchor.MiddleRight);
            int cols=duel.Number;
            float cell=330f/cols;
            for(int j=0;j<cols;j++){
                float cx=x+248+extra+j*cell;
                Type(cx,y+78,cell,36,"第 "+(j+1)+" 局",17,ui,Frost,TextAnchor.MiddleCenter);
            }
            for(int i=0;i<2;i++){
                float top=y+117+i*61;
                Fill(x+28,top,550+extra,59,CompletedCell);
                Fill(x+28,top,5,59,TeamColor(i));
                Type(x+54,top,nameWidth,59,i==0?PlayerTag:FriendTag,NameSize,brand,Color.white);
                Type(x+139+extra,top,100,59,watching?"电脑":i==0?"玩家":duel.Friends?"好友":"电脑",17,ui,Frost);
                for(int j=0;j<cols;j++){
                    bool done=j<duel.Games.Count;
                    int home=done?duel.Games[j].A:s.A,away=done?duel.Games[j].B:s.B;
                    float cx=x+248+extra+j*cell;
                    Fill(cx,top,cell,59,done?CompletedCell:LiveCell);
                    Fill(cx,top,1,59,Hairline);
                    Type(cx,top,cell,59,(i==0?home:away).ToString(),done?32:36,brand,
                        ScoreColor(i==0?home:away,i==0?away:home,done),TextAnchor.MiddleCenter);
                }
            }
            if(end){
                Type(x+28,y+252,550+extra,30,"本局局点兑现",17,ui,Frost,TextAnchor.MiddleCenter);
                for(int i=0;i<2;i++){
                    float col=x+28+i*(550+extra)/2;
                    Type(col,y+284,(550+extra)/2,32,(i==0?PlayerTag:FriendTag)+"    "+s.Conversion(i==0,false),19,codeFont,Ice,TextAnchor.MiddleCenter);
                }
            }
            Words(x+28,y+height-62,550+extra,duel.Friends && duel.ReadyHome?"等待好友":"Enter 提前继续",18,Frost,TextAnchor.MiddleCenter);
            float ratio=Mathf.Clamp01(1-(float)(duel.Timer-Singles.BreakIntro)/duel.BreakSeconds);
            Fill(x,y+height-4,(608+extra)*ratio,4,Mint);
            paintAlpha=1;
        }
    }
}
