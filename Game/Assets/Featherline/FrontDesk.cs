using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Featherline
{
    public sealed partial class CourtView
    {
        enum Page { Play,Home,Settings,Help,Pause }
        Page page,back;
        int selected,quality=1,sizeIndex=1,difficulty=1,volume=7;
        bool full,profileTest;
        readonly bool[] hints={true,true,true,true,false,false,false};
        readonly string[] hintNames={"来球落点","击球时机","回球目标","球路拖尾","击球范围","出界预测","击球质量"};
        readonly string[] levels={"入门","标准","挑战"};
        readonly string[] modes={"竞技","标准","精细"};
        readonly int[] widths={1280,1600,1920,2560};
        float canvasW,canvasH,unit;
        Canvas overlay;
        readonly List<Graphic> items=new List<Graphic>();
        int itemCount;
        Font brand;
        Texture2D fade;
        static readonly Color Frost=new Color32(177,202,196,255);
        static readonly Color InkBlack=new Color32(7,20,20,255);
        static readonly Color Solid=new Color32(11,31,29,247);
        static readonly Color Hairline=new Color32(145,194,162,65);
        readonly string[] homeOptions={"单打比赛","自由训练","操作指南","设置","退出游戏"};
        readonly string[] pauseOptions={"继续","重新开始","操作指南","设置","返回主菜单"};
        string pref="fl04.";
        void StartUI()
        {
            profileTest=Array.IndexOf(Environment.GetCommandLineArgs(),"--preview-check")>=0 ||
                        Array.IndexOf(Environment.GetCommandLineArgs(),"--verify-settings")>=0;
            if(profileTest)pref="fl04.test.";
            GameObject go=new GameObject("Match graphics",typeof(RectTransform),typeof(Canvas));
            overlay=go.GetComponent<Canvas>();overlay.renderMode=RenderMode.ScreenSpaceCamera;
            overlay.worldCamera=eye;overlay.planeDistance=.096f;overlay.sortingOrder=8;
            brand=Font.CreateDynamicFontFromOSFont(new[]{"Bahnschrift","Segoe UI","Arial"},52);
            fade=new Texture2D(128,1,TextureFormat.RGBA32,false);
            for(int x=0;x<128;x++)fade.SetPixel(x,0,new Color(1,1,1,1-Mathf.SmoothStep(0,1,x/127f)));
            fade.wrapMode=TextureWrapMode.Clamp;fade.Apply();
            if(verify && !profileTest)return;
            MenuMusic();
            quality=PlayerPrefs.GetInt(pref+"quality",1);
            sizeIndex=PlayerPrefs.GetInt(pref+"size",1);
            full=PlayerPrefs.GetInt(pref+"full",0)==1;
            difficulty=PlayerPrefs.GetInt(pref+"level",1);
            volume=PlayerPrefs.GetInt(pref+"volume",7);
            for(int i=0;i<hints.Length;i++)hints[i]=PlayerPrefs.GetInt(pref+"hint"+i,i<4?1:0)==1;
            ApplyOptions(!profileTest || Array.IndexOf(Environment.GetCommandLineArgs(),"--verify-settings")>=0);
            Open(Page.Home);
        }
        bool Hint(int i){return assists && hints[i];}
        void ApplyOptions(bool resize)
        {
            var pipe=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(pipe!=null){
                pipe.msaaSampleCount=quality==0?1:quality==1?2:4;
                pipe.renderScale=quality==0?.85f:1f;
                pipe.shadowDistance=quality==0?14:quality==1?24:34;
            }
            QualitySettings.vSyncCount=0;Application.targetFrameRate=quality==0?144:120;
            AudioListener.volume=volume*.1f;
            if(duel!=null)duel.Difficulty=difficulty;
            if(resize)Screen.SetResolution(widths[sizeIndex],widths[sizeIndex]*9/16,
                full?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
        }
        void SaveOptions(){
            PlayerPrefs.SetInt(pref+"quality",quality);PlayerPrefs.SetInt(pref+"full",full?1:0);
            PlayerPrefs.SetInt(pref+"size",sizeIndex);PlayerPrefs.SetInt(pref+"volume",volume);
            PlayerPrefs.SetInt(pref+"level",difficulty);
            for(int i=0;i<hints.Length;i++)PlayerPrefs.SetInt(pref+"hint"+i,hints[i]?1:0);
            PlayerPrefs.Save();
        }
        void Measure(){
            unit=Mathf.Min(eye.pixelWidth/1440f,eye.pixelHeight/900f);
            canvasW=eye.pixelWidth/unit;canvasH=eye.pixelHeight/unit;
        }
        T Block<T>(float x,float y,float w,float h,Color c,float angle=0) where T:Graphic
        {
            if(itemCount==items.Count || !(items[itemCount] is T)){
                var node=new GameObject(typeof(T).Name,typeof(RectTransform),typeof(CanvasRenderer),typeof(T));
                node.transform.SetParent(overlay.transform,false);
                T g=node.GetComponent<T>();g.raycastTarget=false;
                if(itemCount==items.Count)items.Add(g);
                else {
                    var old=items[itemCount].gameObject;
                    old.SetActive(false);old.transform.SetParent(null);Destroy(old);
                    items[itemCount]=g;node.transform.SetSiblingIndex(itemCount);
                }
                g.rectTransform.anchorMin=g.rectTransform.anchorMax=new Vector2(0,1);
            }
            T element=(T)items[itemCount++];
            if(!element.gameObject.activeSelf)element.gameObject.SetActive(true);
            var rect=element.rectTransform;
            rect.anchoredPosition=new Vector2((x+w*.5f)*unit,-(y+h*.5f)*unit);
            rect.sizeDelta=new Vector2(w*unit,h*unit);
            rect.localRotation=Quaternion.Euler(0,0,angle);
            element.color=c;
            return element;
        }
        void Fill(float x,float y,float w,float h,Color c,float angle=0){
            Block<RawImage>(x,y,w,h,c,angle).texture=Texture2D.whiteTexture;
        }
        void Words(float x,float y,float width,string value,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool sport=false){
            var text=Block<Text>(x,y,width,size*1.6f,color);
            text.font=sport?brand:ui;text.fontSize=Mathf.RoundToInt(size*unit);
            text.fontStyle=sport?FontStyle.BoldAndItalic:size>=20?FontStyle.Bold:FontStyle.Normal;
            text.alignment=align;text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;
            text.text=value;
        }
        void LateUpdate(){PaintUI();}
        void PaintUI()
        {
            if(overlay==null)return;
            Measure();itemCount=0;
            if(!lab){
                if(page!=Page.Play)PanelUI();
                else if(singles)MatchHud();else TrainingHud();
                if(page==Page.Play)Coach();
            }
            for(int i=itemCount;i<items.Count;i++)if(items[i].gameObject.activeSelf)items[i].gameObject.SetActive(false);
        }
        void Open(Page next){
            if(next==Page.Help||next==Page.Settings)back=page;
            page=next;selected=0;paused=next==Page.Pause||((next==Page.Help||next==Page.Settings)&&back==Page.Pause);
            lastMouse=Input.mousePosition;
            if(!verify && theme!=null){
                if(next==Page.Play || paused)theme.Stop();
                else if(!theme.isPlaying)theme.Play();
            }
            if(next==Page.Play){
                if(singles)Present(true);else {Pose();SetCamera(true);DrawBall();}
            }else if(!paused)Lobby();
        }
        void Lobby(){
            float t=Time.unscaledTime*.2f;
            eye.transform.position=new Vector3(3.5f+.16f*Mathf.Sin(t),1.43f,-6.76f);
            eye.transform.LookAt(new Vector3(-1.55f,.96f,-2.33f));
            eye.fieldOfView=32;
            human.Idle(t);opponent.root.gameObject.SetActive(false);rig.gameObject.SetActive(false);
            arc.positionCount=0;shuttle.gameObject.SetActive(false);player.gameObject.SetActive(true);
        }
        void Begin(bool game){
            rig.gameObject.SetActive(true);
            if(game!=singles)SetSingles(game);
            feeder.gameObject.SetActive(!game);opponent.root.gameObject.SetActive(game);
            if(game)Rematch(Environment.TickCount);else SetDrill(Drill.Centre);
            Open(Page.Play);
        }
        int Rows {get{return page==Page.Settings?13:page==Page.Help?1:5;}}
        Rect Row(int i){
            float y=canvasH*.5f;
            if(page==Page.Help)return new Rect(88,y+277,292,58);
            if(page==Page.Settings)return new Rect(88,y-304+i*49+(i>=5?14:0),564,45);
            return new Rect(88,y-94+i*75,439,67);
        }
        void Change(int i,int delta){
            switch(i){
                case 0:sizeIndex=(sizeIndex+delta+4)%4;break;
                case 1:full=!full;break;
                case 2:quality=(quality+delta+3)%3;break;
                case 3:difficulty=(difficulty+delta+3)%3;break;
                case 4:volume=(volume+delta+11)%11;break;
                case 12:Open(back);return;
                default:hints[i-5]=!hints[i-5];assists=true;break;
            }
            ApplyOptions(i<=1);SaveOptions();
        }
        void SelectItem(int i,int delta=1){
            speaker.PlayOneShot(launch,.22f);
            if(page==Page.Settings){Change(i,delta);return;}
            if(page==Page.Help){Open(back);return;}
            switch(i){
                case 0:if(page==Page.Pause)Open(Page.Play);else Begin(true);break;
                case 1:Begin(page==Page.Pause && singles);break;
                case 2:Open(Page.Help);break;
                case 3:Open(Page.Settings);break;
                case 4:if(page==Page.Pause)Open(Page.Home);else Application.Quit();break;
            }
        }
        bool UIInput(){
            if(verify)return true;
            if(page==Page.Play){
                if(lab)return false;
                if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.P)||paused){
                    Open(singles && duel.State==RallyState.Final?Page.Home:Page.Pause);return true;
                }
                return false;
            }
            if(!paused)Lobby();
            if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.P)&&page==Page.Pause){
                if(page==Page.Pause)Open(Page.Play);else if(page!=Page.Home)Open(back);
                return true;
            }
            if(page==Page.Pause && Input.GetKeyDown(KeyCode.R)){Begin(singles);return true;}
            int step=Input.GetKeyDown(KeyCode.UpArrow)?-1:Input.GetKeyDown(KeyCode.DownArrow)?1:0;
            if(step!=0)selected=(selected+Rows+step)%Rows;
            Measure();
            Vector3 p=Input.mousePosition;
            Vector2 pos=new Vector2(p.x/unit,(Screen.height-p.y)/unit);
            bool click=Input.GetMouseButtonDown(0);
            if(click || (p-lastMouse).sqrMagnitude>1){
                lastMouse=p;
                for(int i=0;i<Rows;i++)if(Row(i).Contains(pos)){
                    selected=i;
                    if(click){SelectItem(i,page==Page.Settings && pos.x>398 && pos.x<471?-1:1);return true;}
                }
            }
            if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space))SelectItem(selected);
            else if(page==Page.Settings && (Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.RightArrow)))SelectItem(selected,Input.GetKeyDown(KeyCode.LeftArrow)?-1:1);
            return true;
        }
        void PanelUI(){
            float y=canvasH*.5f;
            Fill(0,0,canvasW,canvasH,new Color(.005f,.04f,.04f,paused?.62f:.12f));
            Block<RawImage>(0,0,Mathf.Max(970,canvasW*.71f),canvasH,new Color(.012f,.056f,.05f,.99f)).texture=fade;
            bool settings=page==Page.Settings,guide=page==Page.Help;
            if(settings||guide)Fill(58,y-391,624,783,Solid);
            else{
                for(int i=0;i<3;i++)Fill(104+i*22,y-312,14,60,Mint,-22);
                Words(87,y-247,760,page==Page.Home?"FEATHERLINE":"暂停",page==Page.Home?79:61,Color.white,TextAnchor.MiddleLeft,page==Page.Home);
                if(page==Page.Home)Words(90,y-140,430,"羽毛球单打    /    试玩版  0.4",17,Frost);
                Words(90,canvasH-85,550,"方向键  选择        Enter  确认",17,Frost);
            }
            if(settings){
                Words(88,y-379,550,"设置",34,Color.white);
                Fill(90,y-63,560,1,Hairline);
            }
            if(guide){
                Words(88,y-367,538,"第一场比赛",39,Color.white);
                string[] steps={"01   发球","左键发短球，右键发高远球。发球区自动切换。","02   接球","WASD 跑向蓝圈，Shift 加速，空格起跳。","03   选择球路","左键进攻，右键拉高，Q 轻放。看准高度再出手。","04   选择落点","鼠标指向对方半场，移回己方半场恢复自动落点。","05   先练三拍","自由训练选 1。站在原地依次试右键、Q 和左键。"};
                for(int i=0;i<5;i++){
                    Words(90,y-257+i*100,565,steps[i*2],23,Mint);
                    Words(90,y-218+i*100,565,steps[i*2+1],19,Color.white);
                }
            }
            for(int i=0;i<Rows;i++){
                Rect r=Row(i);bool active=selected==i;
                if(active)Fill(r.x,r.y,r.width,r.height,Mint);
                else if(!settings)Fill(r.x,r.y,r.width,r.height,new Color(.045f,.12f,.108f,.88f));
                Color c=active?InkBlack:Color.white;
                if(settings){
                    string name=i<5?new[]{"分辨率","显示模式","画质","电脑难度","音量"}[i]:i==12?"返回":hintNames[i-5];
                    Words(r.x+17,r.y+7,266,name,19,c);
                    if(i<12){
                        string val=i==0?widths[sizeIndex]+" × "+widths[sizeIndex]*9/16:i==1?(full?"无边框全屏":"窗口"):i==2?modes[quality]:i==3?levels[difficulty]:i==4?volume*10+"%":hints[i-5]?"开":"关";
                        Words(r.x+311,r.y+6,231,val,19,c,TextAnchor.MiddleCenter);
                        Words(r.x+325,r.y+3,40,"‹",23,c);Words(r.x+524,r.y+3,30,"›",23,c);
                    }
                }else{
                    Words(r.x+24,r.y+13,300,guide?"返回":(page==Page.Home?homeOptions:pauseOptions)[i],23,c);
                    if(active)Words(r.x+r.width-52,r.y+7,42,"›",31,c);
                }
            }
        }
    }
}
