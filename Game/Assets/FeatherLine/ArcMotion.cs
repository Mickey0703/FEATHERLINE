using UnityEngine;
using UnityEngine.UI;
namespace FeatherLine
{
    public sealed partial class CourtView
    {
        readonly float[] focusFrom=new float[16],focusAt=new float[16],focusTo=new float[16];
        readonly float[] rowDelay={0,.05f,.095f,.134f,.167f,.197f,.227f,.25f};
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
            float t=NowUI-opened;
            float entry=quiet?1:Response(t/.29f,.32f,.72f,0,1);
            float x=88-24*(1-entry);
            Fill(x,y-324,424,2,Alpha(Hot,entry));
            for(int i=0;i<6;i++)Fill(x+435+i*10,y-331,4,15,Alpha(Hot,quiet?1:Response((t-.032f*i)/.2f)),24);
            Type(x,y-309,392,31,page==Page.Home?"FL    //    CENTRE COURT":"FL    //    TIME OUT",18,codeFont,Alpha(Cyan,entry));
            float title=quiet?1:Response((t-.046f)/.29f,.32f,.72f,0,1);
            float tx=86-28*(1-title);
            if(page==Page.Home){
                Type(tx+3,y-281,600,109,"FeatherLine",88,displayFont,Alpha(Hot,.55f*title),TextAnchor.MiddleLeft,true);
                Type(tx,y-284,600,109,"FeatherLine",88,displayFont,Alpha(Signal,title),TextAnchor.MiddleLeft,true);
                Type(x,y-161,261,32,"羽毛球单打",26,ui,Alpha(Color.white,title),TextAnchor.MiddleLeft,true);
            }else Type(tx,y-272,511,102,"暂停",69,ui,Alpha(Signal,title),TextAnchor.MiddleLeft,true);
            Type(88,canvasH-83,540,36,quiet?"方向键  选择       Enter  确认       F8  开启动效":"方向键  选择       Enter  确认       F8  简化动效",16,ui,Frost);
            if(page==Page.Home){
                Art(chassis,canvasW-356,canvasH-76,322,47,Color.white);
                Type(canvasW-337,canvasH-76,62,47,"F3",22,codeFont,Signal);
                Art(marks[20],canvasW-295,canvasH-64,22,22,Cyan);
                Type(canvasW-261,canvasH-76,225,47,"中央球场    比赛演示",19,ui,Cyan);
            }
        }
        void DrawChoice(int i,bool settings,bool guide){
            Rect r=Row(i);
            int row=settings?(i==12?6:i>=13?i-8:i>=5?i-5:i):i;
            float t=NowUI-opened;
            bool active=i==selected;
            float enter=quiet||instantKeys?1:Response((t-rowDelay[row])/(settings?.36f:.29f),.32f,.72f,0,1);
            float f=Focus(i);
            float dt=NowUI-selectedAt;
            float follow=active?Response((dt-.042f)/.25f):f;
            if(instantKeys||quiet)follow=0;
            float x=r.x-(settings?14:29)*(1-enter)+follow*5;
            float y=r.y,w=r.width,h=r.height;
            float opacity=.23f+.77f*enter;
            Color ink=Color.Lerp(Color.white,InkBlack,f);
            Color accent=Color.Lerp(Cyan,InkBlack,f);
            Color tint=Alpha(ink,opacity);
            float trail=active&&!quiet&&!instantKeys?Mathf.Clamp01(dt/.29f):1;
            Art(halo,x-18,y-9,w+36,h+19,Alpha(Signal,.18f*f*opacity));
            Art(chassis,x+3,y+4,w,h,Alpha(new Color(.08f,.08f,.15f),opacity));
            Art(chassis,x,y,w,h,Alpha(Color.white,opacity));
            Art(charge,x,y,w,h,Alpha(Color.white,f*opacity));
            Fill(x-10,y,4,h,Alpha(Hot,f*opacity));
            Fill(x+7,y+6,17,1,Alpha(accent,.7f*opacity));
            Fill(x+6,y+7,1,9,Alpha(accent,.7f*opacity));
            Fill(x+w-48,y+h-5,23,1,Alpha(accent,.75f*opacity));
            Art(gleam,x+(w-97)*Response(trail,.32f,.72f,0,1),y+2,96,h-6,
                Alpha(Color.white,.41f*Mathf.Sin(trail*Mathf.PI)*f*opacity));
            int symbol=settings?(i==15?5:5+i):guide?17:page==Page.Pause?(i==0?20:i==1?21:i==4?17:i):i==4?19:i==5?12:i==6?10:i==7?4:i;
            float sz=settings?27:34;
            float ix=x+19+(settings?0:2),iy=y+(h-sz)*.5f;
            Art(marks[symbol],ix+1.6f,iy+1.7f,sz,sz,Alpha(f>.5f?Color.white:Hot,.39f*opacity));
            Art(marks[symbol],ix,iy,sz,sz,Alpha(accent,opacity));
            Fill(x+(settings?58:69),y+12,1,h-24,Alpha(accent,.37f*opacity));
            if(settings){
                string label=i==15?"DLSS / DLAA":i<5?new[]{"分辨率","显示模式","画质","电脑难度","音量"}[i]:i==12?"返回":i==13?"落点控制":i==14?"动态难度":hintNames[i-5];
                Words(x+74+follow*3,y+11,230,label,19,tint);
                if(i==12)return;
                string value=i==15?ResolutionName:i==14?(adaptive?"开":"关"):i==13?aimNames[aimMode]:i==0?sizes[sizeIndex].x+" × "+sizes[sizeIndex].y:i==1?(full?"无边框全屏":"窗口"):i==2?modes[quality]:i==3?levels[difficulty]:i==4?volume*10+"%":hints[i-5]?"开":"关";
                Words(x+296,y+11,210,value,19,tint,TextAnchor.MiddleCenter);
                Words(x+281,y+7,40,"‹",23,Alpha(accent,opacity));
                Words(x+508,y+7,30,"›",23,Alpha(accent,opacity));
            }else{
                if(!guide)Type(x+84,y,44,h,(i+1).ToString("00"),17,codeFont,Alpha(Color.Lerp(Hot,InkBlack,f),opacity));
                Words(x+(guide?86:129)+follow*6,y+(page==Page.Home?2:8),255,guide?"返回":campusPlay && i==4?"返回周历":(page==Page.Home?homeOptions:pauseOptions)[i],29,tint);
                if(!guide)Art(marks[i==(page==Page.Home?7:4)?4:20],x+w-50+follow*5,y+22,23,23,Alpha(ink,.74f*f*opacity));
            }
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
                if(i==99)selected=2;
                if(i==120)selected=7;
                if(i==137)selected=13;
                Lobby();FootShadows();PaintUI();
                if(movie)Capture("ArcCheck/UI"+i.ToString("000"));
                if(i==25)Capture("ArcCheck/Home");
                if(i==116)Capture("ArcCheck/Quality");
                if(i==134)Capture("ArcCheck/Assist");
                if(i%5==0)yield return null;
            }
            var tips=new System.Collections.Generic.HashSet<string>();
            for(int i=0;i<Rows;i++){
                selected=i;instantKeys=true;PaintUI();
                string tip=SettingHint(i);
                if(!tips.Add(tip)||string.IsNullOrWhiteSpace(tip)||Focus(i)<.99f)throw new System.Exception("Invalid option "+i);
                foreach(char c in tip)if(!ui.HasCharacter(c))throw new System.Exception("Missing glyph "+c);
            }
            quiet=true;Open(Page.Help);PaintUI();
            Debug.Log("ARC_MENU_OK tips="+tips.Count+" frames="+(movie?150:0)+" fastHover=true");
            Application.Quit();
        }
    }
}
