using UnityEngine;

namespace FeatherLine
{
    public sealed partial class CourtView
    {
        bool viewing,freezeFilm;
        double playhead;
        static readonly string[] actions={"","点杀","重杀","跳杀","劈吊","勾对角","搓球","平抽","挡网"};
        string StrokeName(Practice p){
            string shot=p.PunchClear?"平高球":p.Style==Variant.Basic?techniques[(int)Flight.Select(p.Stroke,p.Contact)]:actions[(int)p.Style];
            return (p.AttackRun>1?"连攻 · ":"")+(p.Backhand?"反手":"正手")+shot;
        }
        void Meter(Practice p,float x,float y,string title,Color tint){
            Fill(x,y,222,51,Panel);
            Words(x+12,y+4,196,title+"    "+Mathf.RoundToInt((float)p.Energy)+" / "+Mathf.RoundToInt((float)p.Reserve),16,Secondary);
            Fill(x+13,y+34,196,6,new Color(.20f,.29f,.26f));
            Fill(x+13,y+34,(float)p.Energy*1.96f,6,p.Energy<30?Coral:tint);
            Fill(x+12+(float)p.Reserve*1.96f,y+31,2,12,Color.white);
        }
        void TacticalHud(){
            if(singles){
                if(duel.State==RallyState.Final)return;
                for(int i=0;i<2;i++){
                    var p=i==0?practice:duel.Away;
                    float x=i==0?26:canvasW-288;
                    float y=i==0?30+2*RowHeight+BoardShift:30;
                    Fill(x,y,262,8,Panel);
                    Fill(x+1,y+1,(float)p.Energy*2.6f,6,i==0?Mint:Coral);
                    Fill(x+(float)p.Reserve*2.6f,y,2,8,Color.white);
                }
                return;
            }
            Meter(practice,26,117,"体力",Mint);
            string message="";
            if(practice.Phase==Stage.Returning && practice.Swing<1.04){
                message=(practice.Deceived?"变招  ·  ":"")+StrokeName(practice);
            }
            else if(practice.Visible==Shot.Smash)message="进攻引拍   /   触球前按 L 改吊";
            else if(practice.Phase==Stage.Ready)message="按住 J 引拍，触球前按 L 变招";
            if(message.Length>0){
                float w=Mathf.Max(252,message.Length*20+38);
                Fill((canvasW-w)*.5f,canvasH-151,w,44,Panel);
                KeyWords((canvasW-w)*.5f,canvasH-145,w,message,19,Mint,TextAnchor.MiddleCenter);
            }
        }
        bool coachReview;
        void EnterFilm(bool coach=false){
            var f=duel.Film;
            highlightOnly=false;coachReview=coach;viewing=true;freezeFilm=false;
            f.Select(coach?f.Suggest():f.Total-1);
            playhead=System.Math.Max(0,duel.Film.Duration-4.5);
            ShowFrame();
        }
        void LeaveFilm(){
            duel.Film.Select(duel.Film.Total-1);coachReview=highlightOnly=false;viewing=false;lastMouse=Input.mousePosition;Present(true);
        }
        bool FilmInput(){
            if(!singles||lab||page!=Page.Play)return false;
            if(pendingFilm!=0){
                if(NowUI>=manualCut){
                    revealStart=manualCut;revealOut=pendingFilm<0;
                    pendingFilm=0;ChangeHighlights(!revealOut);
                }
                return true;
            }
            if(!viewing){
                if(Input.GetKeyDown(KeyCode.G) && duel.State==RallyState.Final && duel.Film.Highlight(-1,1)>=0){
                    QueueHighlights(true);return true;
                }
                if(duel.Friends)return false;
                bool coach=!watching && Input.GetKeyDown(KeyCode.C);
                if((!coach && !Input.GetKeyDown(KeyCode.V)) || duel.Film.Count==0)return false;
                if(duel.State==RallyState.Final && ((touring && tour.serial==tourMatch)||(campusPlay && season.week==fixtureWeek)))return false;
                EnterFilm(coach);return true;
            }
            if(Input.GetKeyDown(KeyCode.V)||Input.GetKeyDown(KeyCode.Escape)){if(highlightOnly)QueueHighlights(false);else LeaveFilm();return true;}
            var film=duel.Film;
            if(!watching && !duel.Friends && Input.GetKeyDown(KeyCode.C)){EnterFilm(!coachReview);return true;}
            int step=Input.GetKeyDown(KeyCode.UpArrow)?-1:Input.GetKeyDown(KeyCode.DownArrow)?1:0;
            if(step!=0){
                film.Select(highlightOnly?film.Highlight(film.Selected,step):coachReview?film.NextExample(step):(film.Selected+film.Total+step)%film.Total);
                freezeFilm=false;playhead=0;
            }
            if(coachReview && duel.State==RallyState.Final && Input.GetKeyDown(KeyCode.T)){CoachTraining();return true;}
            double end=film.Duration+LandingTail;
            if(Input.GetKeyDown(KeyCode.Space)){
                if(playhead>=end){playhead=0;freezeFilm=false;}
                else freezeFilm=!freezeFilm;
            }
            int direction=Input.GetKey(KeyCode.LeftArrow)?-1:Input.GetKey(KeyCode.RightArrow)?1:0;
            if(direction!=0){freezeFilm=true;playhead+=direction*Time.unscaledDeltaTime*1.5;}
            if(!freezeFilm)playhead+=Time.unscaledDeltaTime*.5;
            playhead=System.Math.Max(0,System.Math.Min(end,playhead));
            ShowFrame((float)System.Math.Max(0,playhead-film.Duration));return true;
        }
        void CoachTraining(){
            var drill=duel.Film.Current.drill;LeaveFilm();
            if(touring)LeaveTour();else if(campusPlay){campusPlay=false;LeaveCampus();}
            Begin(false);SetDrill(drill);
        }
        void ShowFrame(float tail=0){
            var snap=duel.Film.PoseAt(playhead);
            if(tail>0){
                snap.A.Phase=snap.B.Phase=Stage.Rest;
                for(int i=0;i<tail/Practice.Tick;i++){snap.A.Move(0,0,false);snap.B.Move(0,0,false);}
            }
            human.Pose(snap.A);opponent.Pose(snap.B);
            feedRing.gameObject.SetActive(false);aimRing.gameObject.SetActive(false);
            reachZone.gameObject.SetActive(false);shuttle.gameObject.SetActive(true);
            var m=snap.A;
            if(duel.Show==Segment.Replay || highlightOnly){
                var film=duel.Film;
                Vector3 focus=Vector3.zero;
                for(int i=-3;i<=3;i++)focus+=World(film.ShuttleAt(playhead+i*.05).P)/7;
                eye.transform.position=new Vector3(8.3f,4.65f,-4.15f+focus.z*.34f);
                eye.transform.LookAt(new Vector3(focus.x*.68f,1.08f+focus.y*.57f,focus.z*.76f));
                eye.fieldOfView=47;
            }else{
                eye.transform.position=new Vector3(4.8f,8.3f,-14.5f);
                eye.transform.LookAt(new Vector3(0,2.55f,0));eye.fieldOfView=64;
            }
            var sample=duel.Film.ShuttleAt(playhead);
            RenderShuttle(m.Path,tail>0?m.Path.Last:sample,tail>0?tail:-1);
            arc.positionCount=tail>0?0:22;
            for(int i=0;i<arc.positionCount;i++)arc.SetPosition(i,World(m.Path.At(sample.Time-i*.009).P));
        }
        void FilmHud(){
            var f=duel.Film;var current=f.At(playhead);
            float w=canvasW,h=canvasH;
            Fill(26,24,373,78,Panel);Fill(26,24,5,78,Mint);
            Words(47,32,327,"第 "+(f.Selected+1)+" / "+f.Total+" 分    0.5×    第 "+current.Rally+" 拍",21,Mint);
            var hitter=current.A.Phase==Stage.Returning?current.A:current.B;
            string action=current.Rally==1?"发球":StrokeName(hitter);
            int speed=Singles.SmashSpeed(hitter,hitter.Path,current.Rally==1);
            Words(47,67,338,(hitter==current.A?PlayerTag:FriendTag)+"   "+(hitter.Deceived?"变招 · ":"")+action+
                (speed>0?"    "+speed+" km/h":"    "+hitter.Contact.Y.ToString("F2")+" m"),16,Color.white);
            Meter(current.A,26,110,PlayerTag,Mint);
            Meter(current.B,w-248,24,FriendTag,Coral);
            Fill(0,h-129,w,129,Panel);
            Fill(35,h-128,w-70,4,Secondary);
            Fill(35,h-128,(w-70)*(float)(playhead/(f.Duration+LandingTail)),4,Mint);
            var p=f.Current;
            string why=watching||duel.Friends?(p.won?PlayerTag:FriendTag)+" 得分":f.Explanation;
            Words(0,h-110,w,"第 "+p.game+" 局   "+p.a+" : "+p.b+"    "+why,22,Color.white,TextAnchor.MiddleCenter);
            if(coachReview){
                Fill(0,h-203,w,74,Panel);
                string note=p.won?"本场尚未丢分。回看这次得分，留意击球前的站位。":
                    p.drill==Drill.Corners?"来球落地前没能到位。击球后先回中，再向落点移动。":
                    p.drill==Drill.Short?"网前轻放时，尽量在高点触球，瞄准边线内侧。":
                    p.drill==Drill.Sideline?"回球出了侧边线。先站稳，再把目标向场内收一点。":
                    p.drill==Drill.Deep?"回球出了底线。瞄准后场时，给底线留出余量。":
                    "检查发球方向和挥拍时机，提前准备好下一拍。";
                string sample=p.won?"":"全场 "+f.Total+" 分中，有 "+f.Samples(p.drill)+" 分因同类问题丢失。";
                Words(0,h-184,w,"教练建议    "+sample+note,19,Wire,TextAnchor.MiddleCenter);
            }
            string status=playhead>=f.Duration+LandingTail?"空格 重播":freezeFilm?"空格 继续":"空格 暂停";
            KeyWords(0,h-56,w,status+"     ← → 拖动     ↑ ↓ "+(highlightOnly?"精彩回合":coachReview?"同类回合":"切换回合")+(watching||duel.Friends?"":coachReview?"     C 全部回合":"     C 教练建议")+(coachReview && duel.State==RallyState.Final?"     T 练习"+drills[(int)p.drill]:"")+"     V 返回比赛",17,Frost,TextAnchor.MiddleCenter);
        }
    }
}
