using UnityEngine;
using UnityEngine.UI;
namespace FeatherLine
{
    public sealed partial class CourtView
    {
        readonly float[] focusFrom=new float[16],focusAt=new float[16],focusTo=new float[16];
        readonly float[] rowDelay={0,.05f,.095f,.134f,.167f,.197f,.227f,.25f,.27f};
        bool instantKeys,quiet;
        float demoClock=-1;
        float NowUI=>demoClock<0?Time.unscaledTime:demoClock;
        static float Cubic(float t,float a,float b){
            float s=1-t;return 3*s*s*t*a+3*s*t*t*b+t*t*t;
        }
        // Invert the time coordinate, then evaluate the response coordinate.
        static float Response(float x,float a=.23f,float b=1,float c=.32f,float d=1){
            if(x<=0)return 0;if(x>=1)return 1;
            float lo=0,hi=1;
            for(int j=0;j<12;j++){
                float mid=(lo+hi)*.5f;
                if(Cubic(mid,a,c)<x)lo=mid;else hi=mid;
            }
            return Cubic((lo+hi)*.5f,b,d);
        }
        float Focus(int i){
            float dt=NowUI-focusAt[i];
            float u=focusTo[i]>0?Response(dt/.29f,.32f,.72f,0,1):Response(dt/.16f);
            return Mathf.Lerp(focusFrom[i],focusTo[i],u);
        }
        void Retarget(){
            if(paintedSelection==selected)return;
            bool fresh=paintedSelection<0;
            float clock=NowUI;
            for(int i=0;i<Rows;i++){
                float goal=i==selected?1:0;
                if(!fresh&&goal==focusTo[i])continue;
                focusFrom[i]=fresh||instantKeys?goal:Focus(i);
                focusAt[i]=clock;focusTo[i]=goal;
            }
            paintedSelection=selected;selectedAt=clock;
        }
        void Art(Texture2D t,float x,float y,float w,float h,Color color){
            Block<RawImage>(x,y,w,h,color).texture=t;
        }
        static Color Alpha(Color c,float a){c.a*=Mathf.Clamp01(a);return c;}
        void MenuRail(float y){
            float entry=quiet||instantKeys?1:Response((NowUI-opened)/.42f,.22f,.78f,.15f,1);
            float x=88-25*(1-entry);
            if(page==Page.Home){
                Type(x,y-359,620,138,"FeatherLine",111,displayFont,Alpha(new Color32(232,233,229,255),entry));
                // The three tapered strokes echo the feathers on the shuttle.
                for(int i=0;i<3;i++){
                    float length=(287-64*i)*entry;
                    Fill(x+4+i*11,y-229+i*6,length,4-i,Alpha(Wire,.86f*entry),2.6f);
                }
                Type(x+4,y-198,452,37,"中央球场",18,ui,Alpha(Frost,entry));
                Type(canvasW-280,38,210,32,"v"+Application.version,18,codeFont,Alpha(Color.white,.7f),TextAnchor.MiddleRight);
                Type(canvasW-420,canvasH-84,345,38,"F3    观看单打演示",18,ui,Color.white,TextAnchor.MiddleRight);
            }else Type(x,y-262,511,110,"暂停",65,ui,Alpha(Color.white,entry),TextAnchor.MiddleLeft,true);
            Type(88,canvasH-84,650,38,quiet?"↑ ↓   选择        Enter   确认        F8   开启动效":"↑ ↓   选择        Enter   确认        F8   简化动效",17,ui,Frost);
        }
        void DrawChoice(int i,bool guide){
            Rect r=Row(i);
            float enter=quiet||instantKeys?1:Response((NowUI-opened-rowDelay[i])/.32f,.23f,.8f,.25f,1);
            float f=Focus(i),x=r.x-18*(1-enter),y=r.y,w=r.width,h=r.height;
            Color ink=Color.Lerp(new Color32(211,218,228,255),Ivory,f);
            if(f>0){
                Art(halo,x-25,y-14,w+33,h+28,Alpha(Wire,.025f*f*enter));
                Art(chassis,x,y,w,h,Alpha(Night,f*enter));
                Art(charge,x,y,w,h,Alpha(FocusSurface,.78f*f*enter));
                Fill(x,y,4,h,Alpha(Wire,f*enter));
                Fill(x+w-20,y+h-3,14,2,Alpha(Wire,f*enter));
                float trail=quiet||instantKeys||selected!=i?1:Response((NowUI-selectedAt)/.3f,.2f,.6f,.47f,1);
                Art(gleam,x+(w-97)*trail,y+2,96,h-6,Alpha(Color.white,.13f*Mathf.Sin(trail*Mathf.PI)*f));
            }
            int symbol=guide?17:page==Page.Pause?(i==0?20:i==1?21:i==4?17:i):i==4?19:i==5?12:i==6?14:i==7?7:i==8?4:i;
            float offset=quiet?0:9*f;
            Art(marks[symbol],x+19+offset,y+(h-26)/2,26,26,Alpha(Color.Lerp(Frost,Wire,f),enter));
            string name=guide?"返回":touring && i==4?"返回巡回赛":campusPlay && i==4?"返回周历":(page==Page.Home?homeOptions:pauseOptions)[i];
            Type(x+73+offset,y,285,h,name,26,ui,Alpha(ink,enter),TextAnchor.MiddleLeft,true);
            if(f>0)Type(x+w-48,y-2,36,h,"›",34,ui,Alpha(Wire,f*enter));
        }
        System.Collections.IEnumerator ArcPreview(){
            string folder=System.IO.Path.Combine(Application.dataPath,"../ArcCheck");
            System.IO.Directory.CreateDirectory(folder);
            bool movie=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--frames")>=0;
            quiet=false;instantKeys=false;
            yield return null;
            demoClock=0;
            Open(Page.Home);
            for(int i=0;i<150;i++){
                demoClock=i/30f;
                if(i==28)selected=1;
                if(i==46)selected=2;
                if(i==50)selected=3;
                if(i==71)Open(Page.Settings);
                if(i==99)SwitchTab(3);
                if(i==120)SwitchTab(2);
                if(i==137)SwitchTab(1);
                Lobby();FootShadows();PaintUI();
                if(movie)Capture("ArcCheck/UI"+i.ToString("000"));
                if(i==25)Capture("ArcCheck/Home");
                if(i==116)Capture("ArcCheck/Quality");
                if(i==134)Capture("ArcCheck/Assist");
                if(i%5==0)yield return null;
            }
            var tips=new System.Collections.Generic.HashSet<string>();
            for(int t=0;t<tabs.Length;t++){
                SwitchTab(t);
                for(int i=0;i<Rows;i++){
                    selected=i;instantKeys=true;PaintUI();
                    string tip=SettingHint(CurrentRows[i]);
                    if(!tips.Add(tip)||string.IsNullOrWhiteSpace(tip))throw new System.Exception("Invalid option "+i);
                    foreach(char c in tip)if(!ui.HasCharacter(c))throw new System.Exception("Missing glyph "+c);
                }
            }
            quiet=true;Open(Page.Help);PaintUI();
            Debug.Log("ARC_MENU_OK tips="+tips.Count+" frames="+(movie?150:0)+" fastHover=true");
            Application.Quit();
        }
    }
}
