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
                Part(root,"Wall pad",navy,i*2.1f,1.58f,9.6f,2.08f,1.54f,.09f,PrimitiveType.Cube);
                Part(root,"Line",accent,i*2.1f,.84f,9.53f,2.08f,.028f,.02f,PrimitiveType.Cube);
            }
            // White inlaid end markers remain visible from the opposite baseline.
            var white=Ink(0xDFEFE7);
            for(int i=-1;i<=1;i++)
                Part(root,"Logo",accent,i*.31f,1.57f,9.52f,.17f,.88f,.02f,PrimitiveType.Cube).localRotation=Quaternion.Euler(0,0,-22);
            for(int d=-1;d<=1;d+=2){
                int n=swapped?1:2;
                for(int i=0;i<n;i++)Part(root,"End index",white,d*3.18f+(i-(n-1)*.5f)*.24f,1.57f,9.5f,.093f,.54f,.025f,PrimitiveType.Cube);
            }
            return root;
        }
        void SetupMatch()
        {
            hallA=EndPanel(false);hallB=EndPanel(true);
            training=practice;
            duel=new Singles(true,Environment.TickCount){Difficulty=difficulty,Adaptive=adaptive};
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
            if(active)Present(true);
            else{hallA.gameObject.SetActive(false);hallB.gameObject.SetActive(false);Pose();SetCamera(true);DrawBall();}
        }
        void Rematch(int seed)
        {
            duel=new Singles(true,seed){Difficulty=difficulty,Adaptive=adaptive};
            practice=duel.Home;ResetAim();lag=0;paused=false;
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
            duel.Input(kind,aim.x,aim.y);
            if(serve)speaker.PlayOneShot(launch);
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
            if(Input.GetKeyDown(KeyCode.H))assists=!assists;
            if(Input.GetKeyDown(KeyCode.Return)){
                if(duel.State==RallyState.Serve)Hit(Shot.Clear);
                else if(duel.State!=RallyState.Play){duel.Continue();Present(true);return;}
            }
            ReadStroke();
            if(Input.GetKeyDown(KeyCode.Space) && duel.State==RallyState.Play)practice.Leap();
            float h=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
            float f=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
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
            Color white=Color.white;
            Fill(26,25,318,136,Panel);
            Fill(26,25,318,3,Mint);
            Fill(26,64,318,1,Hairline);
            Fill(266,65,75,90,new Color(.14f,.30f,.22f,.42f));
            Words(45,31,169,"FEATHERLINE",17,Mint,TextAnchor.MiddleLeft,true);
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
            Words(w-246,65,206,(broadcast?"转播":"跟随")+"    /    "+levels[duel.Level]+"    /    15 分制",15,Secondary);
            bool final=state==RallyState.Final && duel.Timer>=.82;
            if(final){
                Fill(0,0,w,h,new Color(0,.03f,.02f,.54f));
                float left=w*.5f-294,top=h*.5f-171;
                Fill(left,top,588,342,Panel);Fill(left,top,588,4,Mint);
                Words(left,top+19,588,s.GamesA==2?"比赛胜利":"比赛结束",30,Mint,TextAnchor.MiddleCenter);
                Words(left,top+76,588,"玩家    "+s.GamesA+"  –  "+s.GamesB+"    电脑",26,white,TextAnchor.MiddleCenter);
                Words(left,top+123,588,string.Join("       /       ",duel.Games.ToArray()),21,white,TextAnchor.MiddleCenter);
                Words(left,top+175,588,"总得分    "+duel.TotalA+" : "+duel.TotalB+"        制胜分    "+duel.WinnersA+" : "+duel.WinnersB,18,Secondary,TextAnchor.MiddleCenter);
                Words(left,top+212,588,"最长回合   "+duel.Longest+" 拍       诱导误判   "+duel.Brain.WrongSteps+" 次",18,Secondary,TextAnchor.MiddleCenter);
                Words(left,top+276,588,"Enter 再来一场     V 回放     F1 训练     Esc 主菜单",20,Mint,TextAnchor.MiddleCenter);
                return;
            }
            bool serve=state==RallyState.Serve;
            bool playing=state==RallyState.Play;
            string tip;
            if(serve)tip=(s.ServeRight?"右区":"左区")+(s.AServes?"   你发球":"   电脑发球");
            else if(playing && practice.Path.NetContact.HasValue && practice.Time>=practice.Path.NetContact.Value.Time && practice.Path.Result==Verdict.Net)tip="下网";
            else if(playing)tip=practice.Phase==Stage.Returning?"准备回位":practice.Reached?"现在击球":practice.Armed.HasValue?"已引拍":Hint(0)?"移向蓝圈":"准备接球";
            else{
                string reason=duel.Reason==Finish.Winner?"落地":duel.Reason==Finish.Net?"下网":duel.Reason==Finish.Out?"界外":"发球违例";
                tip=(duel.WonA?"玩家":"电脑")+"得分   "+reason;
            }
            if(Hint(1) || !playing){
                bool hot=playing&&practice.Reached;
                Fill(26,h-151,249,46,hot?Mint:Panel);
                Words(26,h-146,249,tip,21,hot?Panel:white,TextAnchor.MiddleCenter);
            }
            if(duel.Timer>=.77 && (state==RallyState.Interval||state==RallyState.BetweenGames)){
                string title=state==RallyState.Interval?(duel.DeciderBreak?"决胜局间歇 · 交换场地":"局中间歇"):"本局结束 · 交换场地";
                Fill(w/2-212,h/2-62,424,124,Panel);
                Words(w/2-212,h/2-49,424,title,25,Mint,TextAnchor.MiddleCenter);
                Words(w/2-212,h/2+3,424,s.A+" – "+s.B+"      Enter 提前继续",19,white,TextAnchor.MiddleCenter);
            }
            Fill(0,h-77,w,77,Panel);
            string controls=serve&&s.AServes?"左键 / J   发短球          右键 / K   发高远球          按 M 切换落点方式":
                "WASD  移动      左键 / J  进攻      右键 / K  高远      Q / L  轻放      按住可提前准备";
            Words(0,h-73,w,controls,19,white,TextAnchor.MiddleCenter);
            Words(0,h-39,w,"Shift 加速      空格 起跳      V 回放      F1 训练      Tab 视角      H 提示      P 暂停      Esc 菜单",16,Secondary,TextAnchor.MiddleCenter);
        }
    }
}
