using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FeatherLine
{
    public sealed partial class CourtView
    {
        enum Page { Play,Home,Settings,Help,Pause,Room,Studio,Campus }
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
        float paintAlpha=1;
        Font brand;
        Texture2D fade;
        static readonly Color Frost=new Color32(177,202,196,255);
        static readonly Color InkBlack=new Color32(7,20,20,255);
        static readonly Color Solid=new Color32(12,15,29,248);
        static readonly Color Hairline=new Color32(145,194,162,65);
        readonly string[] homeOptions={"单打比赛","自由训练","操作指南","设置","好友对战","球员工坊","校队生涯","退出游戏"};
        readonly string[] pauseOptions={"继续","重新开始","操作指南","设置","返回主菜单"};
        string pref="fl67.";
        void StartUI()
        {
            profileTest=Array.IndexOf(Environment.GetCommandLineArgs(),"--net-check")>=0 ||
                        Array.IndexOf(Environment.GetCommandLineArgs(),"--preview-check")>=0 ||
                        Array.IndexOf(Environment.GetCommandLineArgs(),"--verify-settings")>=0;
            if(profileTest)pref="fl67.test.";
            GameObject go=new GameObject("Match graphics",typeof(RectTransform),typeof(Canvas));
            overlay=go.GetComponent<Canvas>();overlay.renderMode=RenderMode.ScreenSpaceCamera;
            overlay.worldCamera=eye;overlay.planeDistance=.096f;overlay.sortingOrder=8;
            brand=Resources.Load<Font>("Type/BarlowSemiCondensed-Bold");
            overlay.pixelPerfect=true;
            GraphicsKit();MakeArcArt();quiet=PlayerPrefs.GetInt(pref+"reducedMotion",0)==1;
            fade=new Texture2D(128,1,TextureFormat.RGBA32,false);
            for(int x=0;x<128;x++)fade.SetPixel(x,0,new Color(1,1,1,1-Mathf.SmoothStep(0,1,x/127f)));
            fade.wrapMode=TextureWrapMode.Clamp;fade.Apply();
            if(verify && !profileTest)return;
            MenuMusic();
            quality=PlayerPrefs.GetInt(pref+"quality",1);
            resolutionMode=Mathf.Clamp(PlayerPrefs.GetInt(pref+"sr",0),0,5);
            bool highDisplay=Display.main.systemWidth>=3000 && Display.main.systemHeight>=2000;
            sizeIndex=Mathf.Clamp(PlayerPrefs.GetInt(pref+"size041",highDisplay?WidePreset:PlayerPrefs.GetInt(pref+"size",1)),0,sizes.Length-1);
            aimMode=PlayerPrefs.GetInt(pref+"aimMode",0);
            full=PlayerPrefs.GetInt(pref+"full041",highDisplay?1:PlayerPrefs.GetInt(pref+"full",0))==1;
            difficulty=Mathf.Clamp(PlayerPrefs.GetInt(pref+"tier05",PlayerPrefs.GetInt(pref+"level",1)),0,4);
            adaptive=PlayerPrefs.GetInt(pref+"adaptive",0)==1;
            volume=PlayerPrefs.GetInt(pref+"volume",7);
            for(int i=0;i<hints.Length;i++)hints[i]=PlayerPrefs.GetInt(pref+"hint"+i,i<4?1:0)==1;
            if(!profileTest && Array.IndexOf(Environment.GetCommandLineArgs(),"--native-quality")>=0){
                quality=2;sizeIndex=8;full=true;
            }
            ApplyOptions(!profileTest || Array.IndexOf(Environment.GetCommandLineArgs(),"--verify-settings")>=0);
            Open(Page.Home);
        }
        bool Hint(int i){return assists && hints[i];}
        void ApplyOptions(bool resize)
        {
            var pipe=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(pipe!=null){
                SetResolutionMode(pipe);
                pipe.shadowDistance=quality==0?18:quality==1?24:27;
                if(rubber)rubber.SetFloat("_Extra",quality==2?1:0);
                eye.GetUniversalAdditionalCameraData().SetRenderer(quality==2?1:0);
            }
            QualitySettings.vSyncCount=0;Application.targetFrameRate=quality==0?144:120;
            AudioListener.volume=volume*.1f;
            if(duel!=null){duel.Difficulty=OpponentLevel;duel.Adaptive=adaptive;}
            if(resize)Screen.SetResolution(sizes[sizeIndex].x,sizes[sizeIndex].y,
                full?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
        }
        void SaveOptions(){
            PlayerPrefs.SetInt(pref+"sr",resolutionMode);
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
            // Reuse the nearest matching graphic. Swapping layouts must not destroy a canvas full of nodes.
            if(itemCount==items.Count || !(items[itemCount] is T)){
                int reuse=itemCount+1;
                while(reuse<items.Count && !(items[reuse] is T))reuse++;
                T g;
                if(reuse<items.Count){
                    g=(T)items[reuse];
                    items.RemoveAt(reuse);
                }else{
                    var node=new GameObject(typeof(T).Name,typeof(RectTransform),typeof(CanvasRenderer),typeof(T));
                    node.transform.SetParent(overlay.transform,false);
                    g=node.GetComponent<T>();g.raycastTarget=false;
                    g.rectTransform.anchorMin=g.rectTransform.anchorMax=new Vector2(0,1);
                }
                items.Insert(itemCount,g);
                g.transform.SetSiblingIndex(itemCount);
            }
            T element=(T)items[itemCount++];
            if(!element.gameObject.activeSelf)element.gameObject.SetActive(true);
            var rect=element.rectTransform;
            rect.anchoredPosition=new Vector2((x+w*.5f)*unit,-(y+h*.5f)*unit);
            rect.sizeDelta=new Vector2(w*unit,h*unit);
            rect.localRotation=Quaternion.Euler(0,0,angle);
            element.color=Alpha(c,paintAlpha);
            return element;
        }
        void Fill(float x,float y,float w,float h,Color c,float angle=0){
            Block<RawImage>(x,y,w,h,c,angle).texture=Texture2D.whiteTexture;
        }
        void Words(float x,float y,float width,string value,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool sport=false){
            var text=Block<Text>(x,y,width,size*1.6f,color);
            text.font=sport?brand:size>=23?chineseTitle:ui;text.fontSize=Mathf.RoundToInt(size*unit);
            text.fontStyle=FontStyle.Normal;
            text.alignment=align;text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;
            text.text=value;
        }
        void LateUpdate(){RefreshPipeline();MixLevels();FootShadows();PaintUI();}
        void PaintUI()
        {
            if(overlay==null)return;
            Measure();itemCount=0;
            if(feature){FeatureScore();}
            else if(viewing){FilmHud();}
            else if(!lab){
                if(page==Page.Campus)CampusPanel();else if(page==Page.Studio)StudioPanel();else if(page==Page.Room)RoomPanel();else if(page!=Page.Play)PanelUI();
                else if(singles)MatchHud();else TrainingHud();
                if(page==Page.Play && (!singles || duel.BreakSeconds==0)){Coach();AimMap();TacticalHud();}
            }
            for(int i=itemCount;i<items.Count;i++)if(items[i].gameObject.activeSelf)items[i].gameObject.SetActive(false);
        }
        void Open(Page next){
            if(next==Page.Help||next==Page.Settings)back=page;
            page=next;opened=NowUI;paintedSelection=-1;selected=0;paused=next==Page.Pause||((next==Page.Help||next==Page.Settings)&&back==Page.Pause);
            lastMouse=Input.mousePosition;
            if(!verify && theme!=null){
                if(next==Page.Home)stands.Stop();
                if(!theme.isPlaying)theme.Play();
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
            if(game)Rematch(campusPlay?season.seed^fixtureWeek:Environment.TickCount);else SetDrill(campusPlay?(Drill)(3+activeCard.drill):Drill.Centre);
            Open(Page.Play);
        }
        int Rows {get{return page==Page.Settings?16:page==Page.Help?1:page==Page.Home?homeOptions.Length:5;}}
        Rect Row(int i){
            float y=canvasH*.5f;
            if(page==Page.Help)return new Rect(88,y+277,292,58);
            if(page==Page.Settings){
                float left=canvasW*.5f-570;
                if(i==12)return new Rect(left,y+280,264,55);
                if(i<=4 || i>=13){
                    int r=i==15?3:i>=13?i-7:i>=3?i+1:i;
                    return new Rect(left,y-222+r*52,541,49);
                }
                return new Rect(left+599,y-222+(i-5)*61,541,55);
            }
            return page==Page.Home?new Rect(88,y-115+i*56,439,51):new Rect(88,y-94+i*75,439,67);
        }
        void Change(int i,int delta){
            switch(i){
                case 0:sizeIndex=(sizeIndex+delta+sizes.Length)%sizes.Length;
                    if(sizes[sizeIndex].y>=Display.main.systemHeight)full=true;
                    break;
                case 1:full=!full;break;
                case 2:quality=(quality+delta+3)%3;break;
                case 3:difficulty=(difficulty+delta+5)%5;break;
                case 15:if(!dlssAvailable)return;resolutionMode=(resolutionMode+delta+6)%6;break;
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
                case 1:if(campusPlay){StartFixture();break;}Begin(page==Page.Pause && singles);break;
                case 2:Open(Page.Help);break;
                case 3:Open(Page.Settings);break;
                case 4:if(campusPlay)BackToCalendar();else if(page==Page.Pause)Open(Page.Home);else ShowRoom();break;
                case 5:EnterStudio();break;
                case 6:EnterCampus();break;
                case 7:Application.Quit();break;
            }
        }
        bool UIInput(){
            if(verify)return true;
            if(page==Page.Campus){CampusInput();return true;}
            if(campusPlay && page==Page.Play && CampusFinished())return true;
            if(page==Page.Studio){StudioInput();return true;}
            if(page==Page.Play){
                if(lab)return false;
                if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.P)||paused){
                    Open(singles && duel.State==RallyState.Final?Page.Home:Page.Pause);return true;
                }
                return false;
            }
            if(!paused)Lobby();
            if(Input.GetKeyDown(KeyCode.F8)){quiet=!quiet;PlayerPrefs.SetInt(pref+"reducedMotion",quiet?1:0);PlayerPrefs.Save();}
            if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.P)&&page==Page.Pause){
                if(page==Page.Pause)Open(Page.Play);else if(page!=Page.Home)Open(back);
                return true;
            }
            if(page==Page.Pause && Input.GetKeyDown(KeyCode.R)){if(campusPlay)StartFixture();else Begin(singles);return true;}
            int step=Input.GetKeyDown(KeyCode.UpArrow)?-1:Input.GetKeyDown(KeyCode.DownArrow)?1:0;
            if(step!=0){
                instantKeys=true;
                if(page==Page.Settings){
                    int[] order={0,1,2,15,3,4,13,14,5,6,7,8,9,10,11,12};
                    selected=order[(Array.IndexOf(order,selected)+Rows+step)%Rows];
                }else selected=(selected+Rows+step)%Rows;
            }
            Measure();
            Vector3 p=Input.mousePosition;
            Vector2 pos=new Vector2(p.x/unit,(Screen.height-p.y)/unit);
            bool click=Input.GetMouseButtonDown(0);
            if(click || (p-lastMouse).sqrMagnitude>1){
                instantKeys=false;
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
        string SettingHint(int row){
            switch(row){
                case 0: return "选择画面的宽度和高度。分辨率越高，细节越清晰，对显卡的要求也越高。";
                case 1: return "窗口模式方便切换应用，无边框全屏让游戏画面铺满屏幕。";
                case 2: return "竞技优先保证流畅，标准兼顾画质和帧率，精细让物体边缘更平滑、远处阴影更清晰。";
                case 3: return "难度越高，电脑反应越快，也越擅长预判你的回球和寻找空当。";
                case 4: return "同时调节菜单音乐、击球声、脚步声和观众声。调至 0% 可静音。";
                case 5: return "蓝圈标出对方来球的预计落点，方便你提前跑位。";
                case 6: return "当羽毛球进入你能击到的范围时，画面会提示你挥拍。";
                case 7: return "显示你准备把球打到哪里，并在右侧小球场标出目标。";
                case 8: return "在飞行的羽毛球后方显示一小段轨迹，方便追踪高速来球。";
                case 9: return "在脚边画出大致的接球范围，帮助你判断还要不要再迈一步。";
                case 10: return "来球预计会落在界外时，提前提示你可以让球落地。";
                case 11: return "击球后短暂显示本拍使用的技术和触球高度，方便你调整下一拍的时机。";
                case 12: return "返回上一页。刚才的设置已自动保存。";
                case 13: return aimMode==1?"直接指向对方场地选点。鼠标移出有效区域时，保留上一次的落点。":
                    aimMode==2?"用屏幕中间区域控制落点。镜头移动时，选中的位置保持不变。":
                    "系统自动选择空当。左右移动鼠标可以指定线路，击球键决定远近。";
                case 15: return dlssAvailable?"DLAA 保持分辨率，DLSS 提高帧率。Native 使用画质设置。":"DLSS / DLAA unavailable. Native rendering active.";
                case 14: return "连续赢或输三分后，电脑会在回合之间调整难度，最多比手动选择高或低一档。";
                default: return "";
            }
        }
        void PanelUI(){
            Retarget();
            float y=canvasH*.5f;
            Fill(0,0,canvasW,canvasH,new Color(.05f,.009f,.024f,paused?.62f:.12f));
            Block<RawImage>(0,0,Mathf.Max(970,canvasW*.71f),canvasH,new Color(.043f,.028f,.069f,.99f)).texture=fade;
            bool settings=page==Page.Settings,guide=page==Page.Help;
            if(settings){
                float edge=canvasW*.5f-620;
                Fill(edge,y-384,1240,762,Solid);
                Fill(edge,y-384,1240,2,Hairline);
                Fill(edge,y-384,110,3,Signal);
                Fill(edge+1118,y-384,122,3,Hot);
                Fill(edge+49,y+205,3,19,Cyan);
                Fill(edge+619,y-216,1,410,Hairline);
            }
            else if(guide)Fill(58,y-391,624,783,Solid);
            else{
                MenuRail(y);
            }
            if(settings){
                float left=canvasW*.5f-570;
                Words(left,y-349,550,"设置",35,Color.white);
                Words(left+599,y-338,541,"自动保存    /    Esc 返回",16,Frost,TextAnchor.MiddleRight);
                Fill(left,y-278,1140,1,Hairline);
                Words(left+15,y-266,500,"显示与操作",18,Mint);
                Words(left+614,y-266,500,"击球辅助",18,Mint);
                Words(left+19,y+202,1118,SettingHint(selected),16,Frost);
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
            for(int i=0;i<Rows;i++)DrawChoice(i,settings,guide);
        }
    }
}
