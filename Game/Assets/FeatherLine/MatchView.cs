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
                if(duel.Timer>=.82 && (Input.GetKeyDown(KeyCode.R)||Input.GetKeyDown(KeyCode.Return))){Rematch(Environment.TickCount);Entrance();}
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
                if(state==RallyState.Play && duel.State!=RallyState.Play){
                    Scored();if(duel.Show!=Segment.Live){lag=0;break;}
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
            if(link!=null && NowUI<exitUntil)KeyWords(w/2-220,42,440,"再次按 Esc 退出房间",20,Ivory,TextAnchor.MiddleCenter);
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
            if(paintAlpha>0 && !(state==RallyState.Final && duel.Timer>=.82))ScoreGraphic(26-66*expand,25-18*expand,s.A,s.B,state==RallyState.Final?-1:s.AServes?0:1,false,pulse);
            paintAlpha=1;
            if(duel.BreakSeconds>0){StatsBoard(false,Mathf.Clamp01((expand-.15f)/.85f));return;}
            if(state==RallyState.Final && duel.Timer>=.82){StatsBoard(true,1);return;}
            SpeedHud();
            if(touring && serve && s.A+s.B==0 && duel.Number==1 && duel.Timer<4){
                Fill(w/2-172,22,344,44,Panel);
                Type(w/2-172,22,344,44,WorldTour.Stops[dressedStop],22,ui,Ivory,TextAnchor.MiddleCenter);
            }
            if(watching){
                Keys(w-514,25,484,45,"观战   "+watchSpeed+"×    X 变速    Tab 换机位    V 回放",18,ui,Ice,TextAnchor.MiddleRight);return;
            }
            if(serve && s.A+s.B==0 && duel.Timer<3){
                string opening="第 "+duel.Number+" 局    "+(s.AServes?"左键 / J   发短球      右键 / K   发高远球":duel.Friends?"好友发球":"电脑发球");
                float opacity=Mathf.Clamp01((3-(float)duel.Timer)*2);
                Fill(w/2-230,h-85,460,46,Panel*new Color(1,1,1,opacity));
                KeyWords(w/2-230,h-78,460,opening,19,new Color(1,1,1,opacity),TextAnchor.MiddleCenter);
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
    }
}
