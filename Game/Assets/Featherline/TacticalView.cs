using UnityEngine;

namespace Featherline
{
    public sealed partial class CourtView
    {
        bool viewing,freezeFilm;
        double playhead;
        static readonly string[] actions={"","点杀","重杀","跳杀","劈吊","勾对角"};
        string StrokeName(Practice p){
            return p.Style==Variant.Basic?techniques[(int)Flight.Select(p.Stroke,p.Contact)]:actions[(int)p.Style];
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
                    float y=i==0?126:30;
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
                Words((canvasW-w)*.5f,canvasH-145,w,message,19,Mint,TextAnchor.MiddleCenter);
            }
        }
        void EnterFilm(){
            viewing=true;freezeFilm=false;
            playhead=System.Math.Max(0,duel.Film.Duration-4.5);
            ShowFrame();
        }
        void LeaveFilm(){
            viewing=false;lastMouse=Input.mousePosition;Present(true);
        }
        bool FilmInput(){
            if(!singles||lab||page!=Page.Play)return false;
            if(!viewing){
                if(!Input.GetKeyDown(KeyCode.V)||duel.Film.Count==0)return false;
                EnterFilm();return true;
            }
            if(Input.GetKeyDown(KeyCode.V)||Input.GetKeyDown(KeyCode.Escape)){LeaveFilm();return true;}
            if(Input.GetKeyDown(KeyCode.Space)){
                if(playhead>=duel.Film.Duration){playhead=0;freezeFilm=false;}
                else freezeFilm=!freezeFilm;
            }
            int direction=Input.GetKey(KeyCode.LeftArrow)?-1:Input.GetKey(KeyCode.RightArrow)?1:0;
            if(direction!=0){freezeFilm=true;playhead+=direction*Time.unscaledDeltaTime*1.5;}
            if(!freezeFilm)playhead+=Time.unscaledDeltaTime*.5;
            playhead=System.Math.Max(0,System.Math.Min(duel.Film.Duration,playhead));
            ShowFrame();return true;
        }
        void ShowFrame(){
            var snap=duel.Film.At(playhead);
            human.Pose(snap.A);opponent.Pose(snap.B);
            feedRing.gameObject.SetActive(false);aimRing.gameObject.SetActive(false);
            reachZone.gameObject.SetActive(false);shuttle.gameObject.SetActive(true);
            var m=snap.A;
            eye.transform.position=new Vector3(4.8f,8.3f,-14.5f);
            eye.transform.LookAt(new Vector3(0,2.55f,0));eye.fieldOfView=64;
            RenderShuttle(m.Path,m.Ball,-1);
            arc.positionCount=22;
            for(int i=0;i<22;i++)arc.SetPosition(i,World(m.Path.At(m.Time-i*.009).P));
        }
        void FilmHud(){
            var f=duel.Film;var current=f.At(playhead);
            float w=canvasW,h=canvasH;
            Fill(26,24,373,78,Panel);Fill(26,24,5,78,Mint);
            Words(47,32,327,"上一分    /    0.5×    /    第 "+current.Rally+" 拍",21,Mint);
            var hitter=current.A.Phase==Stage.Returning?current.A:current.B;
            string action=current.Rally==1?"发球":StrokeName(hitter);
            Words(47,67,338,(hitter==current.A?"玩家":"电脑")+"   "+(hitter.Deceived?"变招 · ":"")+action+
                "    "+hitter.Contact.Y.ToString("F2")+" m",16,Color.white);
            Meter(current.A,26,110,"玩家",Mint);
            Meter(current.B,w-248,24,"电脑",Coral);
            Fill(0,h-129,w,129,Panel);
            Fill(35,h-128,w-70,4,Secondary);
            Fill(35,h-128,(w-70)*(float)(playhead/System.Math.Max(.001,f.Duration)),4,Mint);
            Words(0,h-110,w,f.Explanation,23,Color.white,TextAnchor.MiddleCenter);
            string status=playhead>=f.Duration?"空格 重播":freezeFilm?"空格 继续":"空格 暂停";
            Words(0,h-56,w,levels[f.PlayedLevel]+"       "+status+"       ← → 拖动       V 返回比赛",17,Frost,TextAnchor.MiddleCenter);
        }
    }
}
