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
        bool full,profileTest,adaptive;
        readonly bool[] hints={true,true,true,true,false,false,false};
        readonly string[] hintNames={"来球落点","击球时机","回球目标","球路拖尾","击球范围","出界预测","击球质量"};
        readonly string[] levels={"入门","业余","专业","大师","世界级"};
        readonly string[] modes={"竞技","标准","精细"};
        // Keep the original four indices intact for existing saved preferences.
        readonly Vector2Int[] sizes={
            new Vector2Int(1280,720),new Vector2Int(1600,900),new Vector2Int(1920,1080),new Vector2Int(2560,1440),
            new Vector2Int(1440,900),new Vector2Int(1920,1200),new Vector2Int(2560,1600),new Vector2Int(2880,1800),
            new Vector2Int(3200,2000),new Vector2Int(1920,1280),new Vector2Int(2160,1440),new Vector2Int(2400,1600),
            new Vector2Int(3000,2000)
        };
        int WidePreset {get{return sizes.Length-1;}}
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
            profileTest=Array.IndexOf(Environment.GetCommandLineArgs(),"--net-check")>=0 ||
                        Array.IndexOf(Environment.GetCommandLineArgs(),"--preview-check")>=0 ||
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
            bool highDisplay=Display.main.systemWidth>=3000 && Display.main.systemHeight>=2000;
            sizeIndex=Mathf.Clamp(PlayerPrefs.GetInt(pref+"size041",highDisplay?WidePreset:PlayerPrefs.GetInt(pref+"size",1)),0,sizes.Length-1);
            aimMode=PlayerPrefs.GetInt(pref+"aimMode",0);
            full=PlayerPrefs.GetInt(pref+"full041",highDisplay?1:PlayerPrefs.GetInt(pref+"full",0))==1;
            difficulty=Mathf.Clamp(PlayerPrefs.GetInt(pref+"tier05",PlayerPrefs.GetInt(pref+"level",1)),0,4);
            adaptive=PlayerPrefs.GetInt(pref+"adaptive",0)==1;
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
            if(duel!=null){duel.Difficulty=difficulty;duel.Adaptive=adaptive;}
            if(resize)Screen.SetResolution(sizes[sizeIndex].x,sizes[sizeIndex].y,
                full?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
        }
        void SaveOptions(){
            PlayerPrefs.SetInt(pref+"aimMode",aimMode);
            PlayerPrefs.SetInt(pref+"quality",quality);PlayerPrefs.SetInt(pref+"full041",full?1:0);
            PlayerPrefs.SetInt(pref+"size041",sizeIndex);PlayerPrefs.SetInt(pref+"volume",volume);
            PlayerPrefs.SetInt(pref+"tier05",difficulty);PlayerPrefs.SetInt(pref+"adaptive",adaptive?1:0);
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
            if(viewing){FilmHud();}
            else if(!lab){
                if(page!=Page.Play)PanelUI();
                else if(singles)MatchHud();else TrainingHud();
                if(page==Page.Play){Coach();AimMap();TacticalHud();}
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
        int Rows {get{return page==Page.Settings?15:page==Page.Help?1:5;}}
        Rect Row(int i){
            float y=canvasH*.5f;
            if(page==Page.Help)return new Rect(88,y+277,292,58);
            if(page==Page.Settings){
                float left=canvasW*.5f-570;
                if(i==12)return new Rect(left,y+280,264,55);
                if(i<=4 || i>=13)return new Rect(left,y-222+(i>=13?i-8:i)*61,541,55);
                return new Rect(left+599,y-222+(i-5)*61,541,55);
            }
            return new Rect(88,y-94+i*75,439,67);
        }
        void Change(int i,int delta){
            switch(i){
                case 0:sizeIndex=(sizeIndex+delta+sizes.Length)%sizes.Length;
                    if(sizes[sizeIndex].y>=Display.main.systemHeight)full=true;
                    break;
                case 1:full=!full;break;
                case 2:quality=(quality+delta+3)%3;break;
                case 3:difficulty=(difficulty+delta+5)%5;break;
                case 14:adaptive=!adaptive;break;
                case 4:volume=(volume+delta+11)%11;break;
                case 12:Open(back);return;
                case 13:aimMode=(aimMode+delta+3)%3;break;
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
            if(step!=0){
                if(page==Page.Settings){
                    int[] order={0,1,2,3,4,13,14,5,6,7,8,9,10,11,12};
                    selected=order[(Array.IndexOf(order,selected)+Rows+step)%Rows];
                }else selected=(selected+Rows+step)%Rows;
            }
            Measure();
            Vector3 p=Input.mousePosition;
            Vector2 pos=new Vector2(p.x/unit,(Screen.height-p.y)/unit);
            bool click=Input.GetMouseButtonDown(0);
            if(click || (p-lastMouse).sqrMagnitude>1){
                lastMouse=p;
                for(int i=0;i<Rows;i++)if(Row(i).Contains(pos)){
                    selected=i;
                    if(click){SelectItem(i,page==Page.Settings && pos.x-Row(i).x>246 && pos.x-Row(i).x<335?-1:1);return true;}
                }
            }
            if(page==Page.Home && Input.GetKeyDown(KeyCode.Alpha1))SelectItem(0);
            else if(page==Page.Home && Input.GetKeyDown(KeyCode.Alpha2))SelectItem(1);
            else if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space))SelectItem(selected);
            else if(page==Page.Settings && (Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.RightArrow)))SelectItem(selected,Input.GetKeyDown(KeyCode.LeftArrow)?-1:1);
            return true;
        }
        void PanelUI(){
            float y=canvasH*.5f;
            Fill(0,0,canvasW,canvasH,new Color(.005f,.04f,.04f,paused?.62f:.12f));
            Block<RawImage>(0,0,Mathf.Max(970,canvasW*.71f),canvasH,new Color(.012f,.056f,.05f,.99f)).texture=fade;
            bool settings=page==Page.Settings,guide=page==Page.Help;
            if(settings)Fill(canvasW*.5f-620,y-384,1240,762,Solid);
            else if(guide)Fill(58,y-391,624,783,Solid);
            else{
                for(int i=0;i<3;i++)Fill(104+i*22,y-312,14,60,Mint,-22);
                Words(87,y-247,760,page==Page.Home?"FEATHERLINE":"暂停",page==Page.Home?79:61,Color.white,TextAnchor.MiddleLeft,page==Page.Home);
                if(page==Page.Home){
                    Words(90,y-140,430,"羽毛球单打",19,Color.white);
                    Words(399,y-137,123,"v0.5",16,Frost,TextAnchor.MiddleRight);
                }
                Words(90,canvasH-85,550,"方向键  选择        Enter  确认",17,Frost);
            }
            if(settings){
                float left=canvasW*.5f-570;
                Words(left,y-349,550,"设置",35,Color.white);
                Words(left+599,y-338,541,"自动保存    /    Esc 返回",16,Frost,TextAnchor.MiddleRight);
                Fill(left,y-278,1140,1,Hairline);
                Words(left+15,y-266,500,"显示与操作",18,Mint);
                Words(left+614,y-266,500,"击球辅助",18,Mint);
                string caption=selected==0?"左右切换分辨率。屏幕等高时自动使用无边框全屏。":
                    aimMode==1?"直接指向对方球场，移出场地保留上一个落点。":aimMode==2?"鼠标在屏幕中间区域选点，右侧小球场同步显示。":"自动选择空当，左键进攻、右键压后场、Q 放网前。";
                if(selected==14)caption="连赢或连输三分后，电脑在下一分最多上调或下调一档。";
                Words(left,y+203,1140,caption,16,Frost);
                Fill(left,y+239,1140,1,Hairline);
                Words(left+370,y+293,770,"↑ ↓ 选择项目       ← → 调整选项       M 比赛时切换瞄准",17,Frost,TextAnchor.MiddleRight);
            }
            if(guide){
                Words(88,y-367,538,"第一场比赛",39,Color.white);
                string[] steps={"01   发球","左键发短球，右键发高远球。发球区自动切换。","02   接球","WASD 跑向蓝圈，Shift 加速，空格起跳。","03   选择球路","左键进攻、右键打深、Q 放短。可提前按住击球键。","04   选择落点","M 切换自动、直指和精瞄。按住左 Alt 可临时直指。","05   假动作与回放","提前按住 J 引拍，触球前改按 L。按 V 回看上一分。"};
                for(int i=0;i<5;i++){
                    Words(90,y-257+i*100,565,steps[i*2],23,Mint);
                    Words(90,y-218+i*100,565,steps[i*2+1],19,Color.white);
                }
            }
            for(int i=0;i<Rows;i++){
                Rect r=Row(i);bool active=selected==i;
                if(active)Fill(r.x,r.y,r.width,r.height,Mint);
                else if(settings)Fill(r.x,r.y,r.width,r.height,new Color(.065f,.151f,.137f,.88f));
                else Fill(r.x,r.y+r.height-1,r.width,1,Hairline);
                Color c=active?InkBlack:Color.white;
                if(settings){
                    string name=i<5?new[]{"分辨率","显示模式","画质","电脑难度","音量"}[i]:i==12?"返回":i==13?"落点控制":i==14?"动态难度":hintNames[i-5];
                    Words(r.x+17,r.y+11,266,name,19,c);
                    if(i!=12){
                        string val=i==14?(adaptive?"开":"关"):i==13?aimNames[aimMode]:i==0?sizes[sizeIndex].x+" × "+sizes[sizeIndex].y:i==1?(full?"无边框全屏":"窗口"):i==2?modes[quality]:i==3?levels[difficulty]:i==4?volume*10+"%":hints[i-5]?"开":"关";
                        Words(r.x+296,r.y+11,210,val,19,c,TextAnchor.MiddleCenter);
                        Words(r.x+281,r.y+7,40,"‹",23,c);Words(r.x+508,r.y+7,30,"›",23,c);
                    }
                }else{
                    if(!guide)Words(r.x+21,r.y+18,54,(i+1).ToString("00"),18,active?InkBlack:Frost,TextAnchor.MiddleLeft,true);
                    Words(r.x+(guide?24:74),r.y+13,300,guide?"返回":(page==Page.Home?homeOptions:pauseOptions)[i],23,c);
                    if(active)Words(r.x+r.width-52,r.y+7,42,"›",31,c);
                }
            }
        }
    }
}
