using UnityEngine;
namespace FeatherLine
{
    public sealed partial class CourtView
    {
        int aimMode;
        readonly string[] aimNames={"自动选点","场地直指","区域精瞄"};
        static readonly V3 DirectCenter=new V3(0,0,4.5);
        V3 directTarget=DirectCenter;
        Vector2? directMouse;
        Flight aimFlight;
        float autoLane,mouseLane;
        Vector2 exact=new Vector2(0,3.69f);
        int ActiveAim { get { return !verify && Input.GetKey(KeyCode.LeftAlt)?1:aimMode; } }
        bool Fine {get{return ActiveAim!=0;}}
        float Lane {get{
            if(!verify && Input.GetKey(KeyCode.LeftArrow))return -1;
            if(!verify && Input.GetKey(KeyCode.RightArrow))return 1;
            return mouseLane==0?autoLane:mouseLane;
        }}
        void ResetAim(){
            mouseLane=0;autoLane=0;aimFlight=null;
            directMouse=null;directTarget=DirectCenter;
            exact=new Vector2(0,3.69f);lastMouse=Input.mousePosition;
        }
        void PointAt(float u,float v){
            var p=Placement.Precision(u,v);
            exact=new Vector2((float)p.X,(float)p.Z);
            // Hysteresis keeps a small hand movement at a zone boundary from flipping the shot.
            if(u<.34f)mouseLane=-1;
            else if(u>.66f)mouseLane=1;
            else if(u>.39f && u<.61f)mouseLane=0;
        }
        void DirectAt(Vector3 mouse){
            // A moving camera must not drag a stationary player's target over the line.
            if(directMouse.HasValue && directMouse.Value==(Vector2)mouse)return;
            directMouse=(Vector2)mouse;
            // Intersect the analytic floor, never the net, player mesh or HUD.
            Ray ray=eye.ScreenPointToRay(mouse);
            float t;
            if(new Plane(Vector3.up,0).Raycast(ray,out t)){
                Vector3 p=ray.GetPoint(t);
                Placement.TryDirect(p.x,p.z,ref directTarget);
            }
        }
        void ReadAim(){
            bool toggle=Input.GetKeyDown(KeyCode.M);
            if(toggle){aimMode=(aimMode+1)%3;SaveOptions();}
            var mouse=Input.mousePosition;
            if(ActiveAim!=1)directMouse=null;
            else if(!practice.Armed.HasValue && practice.Phase==Stage.Incoming)DirectAt(mouse);
            float threshold=Fine?1:Mathf.Max(6,Screen.width*.008f);
            if((mouse-lastMouse).sqrMagnitude>threshold*threshold || toggle || Input.GetKeyUp(KeyCode.LeftAlt)){
                lastMouse=mouse;
                if(ActiveAim!=1)PointAt(mouse.x/Screen.width,mouse.y/Screen.height);
            }
            bool held=practice.Armed==Shot.Smash?Input.GetMouseButton(0)||Input.GetKey(KeyCode.J):
                practice.Armed==Shot.Clear?Input.GetMouseButton(1)||Input.GetKey(KeyCode.K):
                Input.GetKey(KeyCode.Q)||Input.GetMouseButton(3)||Input.GetKey(KeyCode.L);
            holdInput=held;
            if(held)practice.Hold();
        }
        void ReadStroke(){
            ReadAim();
            if(Input.GetMouseButtonDown(0)||Input.GetKeyDown(KeyCode.J))SendShot(Shot.Smash);
            else if(Input.GetMouseButtonDown(1)||Input.GetKeyDown(KeyCode.K))SendShot(Shot.Clear);
            else if(Input.GetKeyDown(KeyCode.Q)||Input.GetMouseButtonDown(3)||Input.GetKeyDown(KeyCode.L))SendShot(Shot.Drop);
        }
        void SendShot(Shot kind){if(singles)Hit(kind);else Choose(kind);}
        Vector2 TargetFor(Shot kind){
            if(ActiveAim==1)return new Vector2((float)directTarget.X,(float)directTarget.Z);
            if(ActiveAim==2)return exact;
            var p=Placement.Smart(kind,Lane);
            return new Vector2((float)p.X,(float)p.Z);
        }
        void PreviewAim(){
            if(practice.Phase==Stage.Incoming && practice.Path!=aimFlight){
                aimFlight=practice.Path;
                autoLane=singles?(duel.Away.X>.16?1:duel.Away.X<-.16?-1:
                    (practice.Landing.X>=0?-1:1)):0;
            }
            if(practice.Armed.HasValue || practice.Phase==Stage.Returning)
                aim=new Vector2((float)practice.AimX,(float)practice.AimZ);
            else if(practice.Phase==Stage.Incoming)aim=TargetFor(Shot.Smash);
        }
        void AimMap(){
            if(!Hint(2)||practice.Phase==Stage.Ready||practice.Phase==Stage.Rest ||
                (singles && (duel.State!=RallyState.Play || duel.Service && duel.LastA)))return;
            bool locked=practice.Armed.HasValue||practice.Phase==Stage.Returning;
            bool exactMode=Fine;
            bool outside=Mathf.Abs(aim.x)>(float)Flight.HalfWidth || aim.y>(float)Flight.End;
            Color targetColor=outside?Hot:Mint;
            if(locked||exactMode){
                // Draw above the net and character geometry so the selected floor point stays visible.
                var pixel=eye.WorldToScreenPoint(new Vector3(aim.x,0,aim.y));
                float cx=pixel.x/unit,cy=canvasH-pixel.y/unit;
                if(pixel.z>0){
                    Fill(cx-7,cy-7,14,14,InkBlack,45);
                    Fill(cx-5,cy-5,10,10,targetColor,45);
                    for(int side=-1;side<=1;side+=2){
                        Fill(cx+side*16-5,cy-1,10,2,targetColor);
                        Fill(cx-1,cy+side*16-5,2,10,targetColor);
                    }
                }
            }
            float x=canvasW-205,y=canvasH*.5f-132,w=144,h=178;
            Fill(x-17,y-44,w+34,h+(singles?60:92),new Color(.018f,.074f,.066f,.87f));
            string title=outside?"界外落点":locked?"落点已锁定":Fine?aimNames[ActiveAim]:Lane==autoLane && mouseLane==0?"自动选点":Lane<0?"左路":"右路";
            Words(x,y-36,w,title,16,targetColor,TextAnchor.MiddleCenter);
            Fill(x,y,w,h,new Color(.04f,.25f,.19f,1));
            Fill(x,y,w,2,Frost);Fill(x,y,2,h,Frost);Fill(x+w-2,y,2,h,Frost);
            Fill(x,y+h-3,w,3,Color.white);Fill(x,y+h*.7f,w,1,Frost);Fill(x+w*.5f,y,1,h*.7f,Frost);
            void Mark(Vector2 p,string label,Color c){
                float u=x+w*(.5f+p.x/5.18f),v=y+h*(1-p.y/6.7f);
                Fill(u-5,v-5,10,10,c,45);
                if(label.Length>0)Words(p.x>.1f?u-82:u+11,v-12,71,label,15,c,p.x>.1f?TextAnchor.MiddleRight:TextAnchor.MiddleLeft);
            }
            if(locked||exactMode){
                Mark(aim,"",targetColor);
                float px=x+w*(.5f+aim.x/5.18f),py=y+h*(1-aim.y/6.7f);
                Fill(px-10,py-1,20,2,targetColor);Fill(px-1,py-10,2,20,targetColor);
            }
            else{
                Mark(TargetFor(Shot.Clear),Lane==0?"高远":"平高",Color.white);
                Mark(TargetFor(Shot.Smash),"进攻",Mint);
                Mark(TargetFor(Shot.Drop),"轻放",Color.white);
            }
            if(!singles)KeyWords(x,y+h+9,w,"M  切换模式",15,Secondary,TextAnchor.MiddleCenter);
        }
    }
}
