using System;
using UnityEngine;
namespace Featherline
{
    public sealed partial class CourtView
    {
        bool singles;
        Singles duel;
        Practice training;
        Transform hallA,hallB;
        static readonly Color Mint=new Color32(199,250,83,255),Coral=new Color32(255,149,106,255),
            Secondary=new Color32(190,208,204,255),Panel=new Color32(6,19,17,237);

        Transform EndPanel(bool swapped)
        {
            Transform root=Joint(rig,"End "+(swapped?"A":"B"));
            var accent=Ink(swapped?0xF78A55:0xBCEF51);
            var navy=Surface(0x071313);
            for(int i=-2;i<=2;i++){
                Part(root,"Wall pad",navy,i*2.1f,3.32f,10.37f,2.08f,1.54f,.09f,PrimitiveType.Cube);
                Part(root,"Line",accent,i*2.1f,2.58f,10.31f,2.08f,.028f,.02f,PrimitiveType.Cube);
            }
            // White inlaid end markers remain visible from the opposite baseline.
            var white=Ink(0xDFEFE7);
            for(int i=-1;i<=1;i++)
                Part(root,"Logo",accent,i*.31f,3.31f,10.29f,.17f,.88f,.02f,PrimitiveType.Cube).localRotation=Quaternion.Euler(0,0,-22);
            for(int d=-1;d<=1;d+=2){
                int n=swapped?1:2;
                for(int i=0;i<n;i++)Part(root,"End index",white,d*3.18f+(i-(n-1)*.5f)*.24f,3.31f,10.27f,.093f,.54f,.025f,PrimitiveType.Cube);
            }
            return root;
        }
        void SetupMatch()
        {
            hallA=EndPanel(false);hallB=EndPanel(true);
            training=practice;
            duel=new Singles(true,Environment.TickCount);
            SetSingles(true);
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--singles-test")>=0){
                verify=true;Application.runInBackground=true;StartCoroutine(CheckSingles());
            }
        }
        void SetSingles(bool active)
        {
            if(active)training=practice;
            singles=active;practice=active?duel.Home:training;
            lag=0;impact=0;paused=false;manual=false;
            aim=new Vector2(0,5.75f);lastMouse=Input.mousePosition;
            feeder.gameObject.SetActive(!active);
            opponent.root.gameObject.SetActive(active);
            if(active)Present(true);
            else{hallA.gameObject.SetActive(false);hallB.gameObject.SetActive(false);Pose();SetCamera(true);DrawBall();}
        }
        void Rematch(int seed)
        {
            duel=new Singles(true,seed);
            practice=duel.Home;manual=false;impact=0;lag=0;paused=false;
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
            if(!manual)aim=new Vector2(0,kind==Shot.Drop?1.86f:5.86f);
            duel.Input(kind,aim.x,aim.y);
            if(serve)speaker.PlayOneShot(launch);
        }
        void PlaySingles()
        {
            if(verify)return;
            if(Input.GetKeyDown(KeyCode.Escape)){Application.Quit();return;}
            if(duel.State==RallyState.Final){
                if(Input.GetKeyDown(KeyCode.R)||Input.GetKeyDown(KeyCode.Return))Rematch(Environment.TickCount);
                return;
            }
            if(Input.GetKeyDown(KeyCode.P))paused=!paused;
            if(paused){
                if(Input.GetKeyDown(KeyCode.R))Rematch(Environment.TickCount);
                return;
            }
            if(Input.GetKeyDown(KeyCode.Tab)){broadcast=!broadcast;SetCamera(true);}
            if(Input.GetKeyDown(KeyCode.H))assists=!assists;
            if(Input.GetKeyDown(KeyCode.Return)){
                if(duel.State==RallyState.Serve)Hit(Shot.Clear);
                else if(duel.State!=RallyState.Play){duel.Continue();Present(true);return;}
            }
            ReadAim();
            if(Input.GetMouseButtonDown(0))Hit(Shot.Smash);
            if(Input.GetMouseButtonDown(1))Hit(Shot.Clear);
            if(Input.GetKeyDown(KeyCode.Q)||Input.GetMouseButtonDown(3))Hit(Shot.Drop);
            if(Input.GetKeyDown(KeyCode.Space) && duel.State==RallyState.Play)practice.Leap();
            float h=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            float f=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
            if(impact>0){impact-=Time.unscaledDeltaTime;return;}
            UpdateRally(Math.Min(.05,Time.deltaTime)*.85,h,f,Input.GetKey(KeyCode.LeftShift));
        }
        void UpdateRally(double dt,float h,float f,bool sprint)
        {
            lag+=dt;
            bool snap=false;
            while(lag>=Practice.Tick){
                int rally=duel.Rally;
                var state=duel.State;
                duel.Step(h,f,sprint);lag-=Practice.Tick;
                if(duel.Rally>rally){
                    if(!verify)speaker.PlayOneShot(duel.Service?launch:strike,duel.LastA?1:.72f);
                    if(!duel.Service && duel.LastA)impact=.036f;
                }
                if(duel.State==RallyState.Serve && state!=RallyState.Serve)snap=true;
            }
            Present(snap);
        }
        void MatchHud()
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(txt==null)txt=new GUIStyle(GUI.skin.label){font=ui,fontStyle=FontStyle.Bold};
            float scale=Mathf.Min(Screen.width/1440f,Screen.height/900f),w=Screen.width/scale,h=Screen.height/scale;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            var s=duel.Score;var state=duel.State;
            Color white=Color.white;
            Fill(26,25,318,136,Panel);
            Words(45,31,169,"FEATHERLINE",17,Mint);
            Words(201,32,61,"局",15,Secondary,TextAnchor.MiddleCenter);
            Words(270,32,61,"分",15,Secondary,TextAnchor.MiddleCenter);
            for(int i=0;i<2;i++){
                bool a=i==0;float yy=65+45*i;
                Color color=a?Mint:Coral;
                Fill(26,yy,5,41,color);
                Words(45,yy+3,97,a?"玩家":"电脑",21,white);
                if(a==s.AServes && state!=RallyState.Final)Words(146,yy+8,54,"发球",15,color);
                Words(201,yy+2,61,(a?s.GamesA:s.GamesB).ToString(),22,Secondary,TextAnchor.MiddleCenter);
                Words(270,yy-4,61,(a?s.A:s.B).ToString(),30,color,TextAnchor.MiddleCenter);
            }
            bool point=duel.NextWins(true)||duel.NextWins(false);
            bool matchPoint=duel.NextWins(true)&&s.GamesA==1||duel.NextWins(false)&&s.GamesB==1;
            string label=point && !s.GameOver?(matchPoint?"赛点":"局点"):s.A==s.B && s.A>=14?"平分":"单打";
            Fill(w-266,25,240,74,Panel);
            Words(w-246,32,204,"第 "+duel.Number+" 局     "+label+"     "+duel.Rally+" 拍",19,white);
            Words(w-246,65,206,(broadcast?"转播":"跟随")+"    /    "+(s.Swapped?"B":"A")+" 端    /    15 分制",15,Secondary);
            bool final=state==RallyState.Final;
            if(paused || final){
                Fill(0,0,w,h,new Color(0,.03f,.02f,.54f));
                float left=w*.5f-294,top=h*.5f-171;
                Fill(left,top,588,342,Panel);Fill(left,top,588,4,Mint);
                Words(left,top+19,588,paused?"比赛暂停":s.GamesA==2?"比赛胜利":"比赛结束",30,Mint,TextAnchor.MiddleCenter);
                Words(left,top+76,588,"玩家    "+s.GamesA+"  –  "+s.GamesB+"    电脑",26,white,TextAnchor.MiddleCenter);
                Words(left,top+123,588,string.Join("       /       ",duel.Games.ToArray()),21,white,TextAnchor.MiddleCenter);
                Words(left,top+175,588,"总得分    "+duel.TotalA+" : "+duel.TotalB+"        制胜分    "+duel.WinnersA+" : "+duel.WinnersB,18,Secondary,TextAnchor.MiddleCenter);
                Words(left,top+212,588,"最长回合    "+duel.Longest+" 拍",18,Secondary,TextAnchor.MiddleCenter);
                Words(left,top+276,588,paused?"P 继续       R 重开比赛       Esc 退出":"Enter 再来一场       F1 训练       Esc 退出",20,Mint,TextAnchor.MiddleCenter);
                return;
            }
            bool serve=state==RallyState.Serve;
            bool playing=state==RallyState.Play;
            string tip;
            if(serve)tip=(s.ServeRight?"右区":"左区")+(s.AServes?"   你发球":"   电脑发球");
            else if(playing)tip=practice.Phase==Stage.Returning?"准备回位":practice.Reached?"现在击球":practice.Armed.HasValue?"已引拍":"移向蓝圈";
            else{
                string reason=duel.Reason==Finish.Winner?"落地":duel.Reason==Finish.Net?"下网":duel.Reason==Finish.Out?"界外":"发球违例";
                tip=(duel.WonA?"玩家":"电脑")+"得分   "+reason;
            }
            if(assists || !playing){
                bool hot=playing&&practice.Reached;
                Fill(26,h-151,249,46,hot?Mint:Panel);
                Words(26,h-146,249,tip,21,hot?Panel:white,TextAnchor.MiddleCenter);
            }
            if(state==RallyState.Interval||state==RallyState.BetweenGames){
                string title=state==RallyState.Interval?(duel.DeciderBreak?"决胜局间歇 · 交换场地":"局中间歇"):"本局结束 · 交换场地";
                Fill(w/2-212,h/2-62,424,124,Panel);
                Words(w/2-212,h/2-49,424,title,25,Mint,TextAnchor.MiddleCenter);
                Words(w/2-212,h/2+3,424,s.A+" – "+s.B+"      Enter 提前继续",19,white,TextAnchor.MiddleCenter);
            }
            Fill(0,h-77,w,77,Panel);
            string controls=serve&&s.AServes?"左键 / Q   发短球             右键 / Enter   发高远球":
                "WASD  移动      Shift  加速      空格  起跳          左键  进攻      右键  高远      Q  吊球      鼠标  瞄准";
            Words(0,h-73,w,controls,19,white,TextAnchor.MiddleCenter);
            Words(0,h-39,w,"F1 自由训练      Tab 视角      H 提示      P 暂停 / 重开      Esc 退出",16,Secondary,TextAnchor.MiddleCenter);
        }
    }
}
