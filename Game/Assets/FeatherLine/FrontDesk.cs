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
        enum Page { Play,Home,Settings,Help,Pause,Room,Studio,Campus,Tour }
        Page page,back;
        bool SettingsProbe=>Array.IndexOf(Environment.GetCommandLineArgs(),"--settings08-check")>=0 || Array.IndexOf(Environment.GetCommandLineArgs(),"--settings08-load")>=0;
        int selected,quality=1,sizeIndex=1,difficulty=1,volume=7;
        bool full,profileTest,adaptive;
        readonly bool[] hints={true,true,true,true,false,false,false};
        readonly string[] hintNames={"来球落点","击球时机","回球目标","球路拖尾","击球范围","出界预测","击球质量"};
        readonly string[] levels={"入门","业余","专业","大师","世界级"};
        readonly string[] modes={"竞技","标准","精细","自定义"};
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
        static readonly Color Frost=new Color32(181,192,207,255);
        static readonly Color InkBlack=new Color32(7,20,20,255);
        static readonly Color Solid=new Color32(11,16,26,247);
        static readonly Color Hairline=new Color32(150,172,194,75);
        // Keep the action and its icon together when rearranging the home menu.
        readonly (string label,int icon,int action)[] homeOptions={
            ("单打比赛",0,0),("自由训练",1,1),("好友对战",19,4),("球员工坊",12,5),
            ("校队生涯",14,6),("国际巡回赛",7,7),("操作指南",2,2),("设置",3,3),("退出游戏",4,8)
        };
        readonly string[] pauseOptions={"继续","重新开始","操作指南","设置","返回主菜单"};
        string pref="fl67.";
        void StartUI()
        {
            profileTest=Array.IndexOf(Environment.GetCommandLineArgs(),"--net-check")>=0 ||
                        Array.IndexOf(Environment.GetCommandLineArgs(),"--preview-check")>=0 ||
                        Array.IndexOf(Environment.GetCommandLineArgs(),"--verify-settings")>=0;
            if(profileTest)pref="fl67.test.";
            if(SettingsProbe){profileTest=true;pref="fl08.ui.test.";}
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--upscale-check")>=0 || Array.IndexOf(Environment.GetCommandLineArgs(),"--upscale-restore")>=0){profileTest=true;pref="fl09.sr.test.";}
            GameObject go=new GameObject("Match graphics",typeof(RectTransform),typeof(Canvas));
            overlay=go.GetComponent<Canvas>();overlay.renderMode=RenderMode.ScreenSpaceCamera;
            overlay.worldCamera=eye;overlay.planeDistance=.096f;overlay.sortingOrder=8;
            brand=Resources.Load<Font>("Type/BarlowSemiCondensed-Bold");
            overlay.pixelPerfect=true;
            GraphicsKit();MakeArcArt();NeonArt();quiet=PlayerPrefs.GetInt(pref+"reducedMotion",0)==1;
            fade=new Texture2D(128,1,TextureFormat.RGBA32,false);
            for(int x=0;x<128;x++)fade.SetPixel(x,0,new Color(1,1,1,1-Mathf.SmoothStep(0,1,x/127f)));
            fade.wrapMode=TextureWrapMode.Clamp;fade.Apply();
            if(verify && !profileTest)return;
            MenuMusic();
            autoReplay=PlayerPrefs.GetInt(pref+"autoReplay",1)==1;
            speedReadout=PlayerPrefs.GetInt(pref+"speedReadout",1)==1;
            professional=PlayerPrefs.GetInt(pref+"professional",0)==1;
            rivalStyle=Mathf.Clamp(PlayerPrefs.GetInt(pref+"rivalStyle",0),0,WorldTour.Styles.Length-1);
            ReadGraphics();
            resolutionMode=Mathf.Clamp(PlayerPrefs.GetInt(pref+"sr",0),0,13);
            bool highDisplay=Display.main.systemWidth>=3000 && Display.main.systemHeight>=2000;
            sizeIndex=Mathf.Clamp(PlayerPrefs.GetInt(pref+"size041",highDisplay?WidePreset:PlayerPrefs.GetInt(pref+"size",1)),0,sizes.Length-1);
            aimMode=PlayerPrefs.GetInt(pref+"aimMode",0);
            full=PlayerPrefs.GetInt(pref+"full041",highDisplay?1:PlayerPrefs.GetInt(pref+"full",0))==1;
            difficulty=Mathf.Clamp(PlayerPrefs.GetInt(pref+"tier05",PlayerPrefs.GetInt(pref+"level",1)),0,4);
            adaptive=PlayerPrefs.GetInt(pref+"adaptive",0)==1;
            volume=PlayerPrefs.GetInt(pref+"volume",7);
            for(int i=0;i<hints.Length;i++)hints[i]=PlayerPrefs.GetInt(pref+"hint"+i,i<4?1:0)==1;
            if(!profileTest && Array.IndexOf(Environment.GetCommandLineArgs(),"--native-quality")>=0){
                Preset(2);sizeIndex=8;full=true;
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
                pipe.shadowDistance=distances[shadows];
                if(rubber)rubber.SetFloat("_Extra",extraShadow?1:0);
                eye.GetUniversalAdditionalCameraData().SetRenderer(occlusion?1:0);
            }
            QualitySettings.vSyncCount=sync?1:0;Application.targetFrameRate=sync?-1:frameCaps[cap];
            AudioListener.volume=volume*.1f;
            if(practice!=null && link==null)practice.Professional=professional && !watching;
            if(duel!=null){duel.AwayStyle=OpponentStyle;duel.Difficulty=OpponentLevel;duel.ErrorTier=difficulty;duel.Adaptive=!watching && adaptive;}
            if(resize)Screen.SetResolution(sizes[sizeIndex].x,sizes[sizeIndex].y,
                full?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
        }
        void SaveOptions(){
            PlayerPrefs.SetInt(pref+"professional",professional?1:0);
            PlayerPrefs.SetInt(pref+"rivalStyle",rivalStyle);
            PlayerPrefs.SetInt(pref+"autoReplay",autoReplay?1:0);
            PlayerPrefs.SetInt(pref+"speedReadout",speedReadout?1:0);
            WriteGraphics();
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
            if(element is RawImage image){
                image.uvRect=new Rect(0,0,1,1);
                if(lineMaterial!=null && image.material==lineMaterial)image.material=null;
            }
            element.color=Alpha(c,paintAlpha);
            return element;
        }
        void Fill(float x,float y,float w,float h,Color c,float angle=0){
            Block<RawImage>(x,y,w,h,c,angle).texture=Texture2D.whiteTexture;
        }
        void Words(float x,float y,float width,string value,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,bool sport=false){
            var text=Block<Text>(x,y,width,size*1.6f,color);
            text.lineSpacing=1;text.font=sport?brand:size>=23?chineseTitle:ui;text.fontSize=Mathf.RoundToInt(size*unit);
            text.fontStyle=FontStyle.Normal;
            text.alignment=align;text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;
            text.text=value;
        }
        void LateUpdate(){RefreshPipeline();MixLevels();CrowdUpdate();FootShadows();PaintUI();}
        void PaintUI()
        {
            if(overlay==null)return;
            Measure();itemCount=0;MenuFocus();
            if(feature){FeatureScore();}
            else if(page==Page.Play && singles && duel.Show!=Segment.Live){ShowHud();}
            else if(viewing){FilmHud();}
            else if(!lab){
                if(page==Page.Tour)TourPanel();else if(page==Page.Campus)CampusPanel();else if(page==Page.Studio)StudioPanel();else if(page==Page.Room)RoomPanel();else if(page!=Page.Play)PanelUI();
                else if(singles)MatchHud();else TrainingHud();
                if(page==Page.Play && !watching && (!singles || duel.BreakSeconds==0)){Coach();AimMap();TacticalHud();}
                if(page==Page.Play && singles)LineReview();
            }
            if(lab && page==Page.Play){
                Fill(16,canvasH-60,1050,44,Panel);
                Keys(32,canvasH-60,1018,44,"1 高远    2 放短    3 杀球    左键 瞄准    滚轮 力度    空格 重播    S 慢放    Tab 视角    Esc 返回",17,ui,Ivory);
            }
            if(page==Page.Play && singles && !lab && !feature)ReplayWipe();
            for(int i=itemCount;i<items.Count;i++)if(items[i].gameObject.activeSelf)items[i].gameObject.SetActive(false);
        }
        void Open(Page next){
            if(next==Page.Help||next==Page.Settings)back=page;
            if(next==Page.Settings){SwitchTab(0);instantKeys=false;}
            page=next;opened=NowUI;paintedSelection=-1;selected=0;paused=next==Page.Pause||((next==Page.Help||next==Page.Settings)&&back==Page.Pause);
            if(next==Page.Home || next==Page.Room)DressForPlay();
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
            human.Idle(t);
            if(page==Page.Home||page==Page.Settings)Portrait(t);
            opponent.root.gameObject.SetActive(false);rig.gameObject.SetActive(false);
            arc.positionCount=0;shuttle.gameObject.SetActive(false);player.gameObject.SetActive(true);
        }
        void Begin(bool game){
            DressForPlay();
            rig.gameObject.SetActive(true);
            if(game!=singles)SetSingles(game);
            feeder.gameObject.SetActive(!game);opponent.root.gameObject.SetActive(game);
            if(game)Rematch(touring?tour.MatchSeed:campusPlay?season.seed^fixtureWeek:Environment.TickCount);else SetDrill(campusPlay?(Drill)(3+activeCard.drill):Drill.Centre);
            Open(Page.Play);if(game)Entrance();
        }
        int Rows {get{return page==Page.Settings?CurrentRows.Length:page==Page.Help?1:page==Page.Home?homeOptions.Length:5;}}
        Rect Row(int i){
            float y=canvasH*.5f;
            if(page==Page.Help)return new Rect(88,y+277,292,58);
            return page==Page.Home?new Rect(88,y-137+i*52,412,48):new Rect(88,y-94+i*75,439,67);
        }
        void SelectItem(int i,int delta=1){
            speaker.PlayOneShot(launch,.22f);
            if(page==Page.Settings){Change(i,delta);return;}
            if(page==Page.Help){Open(back);return;}
            if(page==Page.Home)i=homeOptions[i].action;
            switch(i){
                case 0:if(page==Page.Pause)Open(Page.Play);else Begin(true);break;
                case 1:if(touring){StartTourMatch();break;}if(campusPlay){StartFixture();break;}Begin(page==Page.Pause && singles);break;
                case 2:Open(Page.Help);break;
                case 3:Open(Page.Settings);break;
                case 4:if(touring)ReturnTour();else if(campusPlay)BackToCalendar();else if(page==Page.Pause)Open(Page.Home);else ShowRoom();break;
                case 5:EnterStudio();break;
                case 6:EnterCampus();break;
                case 7:EnterTour();break;
                case 8:Application.Quit();break;
            }
        }
        bool UIInput(){
            if(verify)return true;
            if(page==Page.Settings){SettingsInput();return true;}
            if(page==Page.Tour){TourInput();return true;}
            if(touring && page==Page.Play && FinishTour())return true;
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
            if(page==Page.Pause && Input.GetKeyDown(KeyCode.R)){if(touring)StartTourMatch();else if(campusPlay)StartFixture();else Begin(singles);return true;}
            int step=Input.GetKeyDown(KeyCode.UpArrow)?-1:Input.GetKeyDown(KeyCode.DownArrow)?1:0;
            if(step!=0){
                instantKeys=false;
                selected=(selected+Rows+step)%Rows;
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
                    if(click){SelectItem(i);return true;}
                }
            }
            if(page==Page.Home && Input.GetKeyDown(KeyCode.Alpha1))SelectItem(0);
            else if(page==Page.Home && Input.GetKeyDown(KeyCode.Alpha2))SelectItem(1);
            else if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Space))SelectItem(selected);
            return true;
        }
        string SettingHint(int row){
            switch(row){
                case 0: return "选择游戏画面的宽度和高度。所选高度达到屏幕高度时，游戏会切换到无边框全屏。";
                case 1: return "窗口模式方便切换应用，无边框全屏让游戏画面铺满屏幕。";
                case 2: return "竞技预设优先保证帧率。精细预设会开启更多阴影效果。单独调整渲染比例、抗锯齿或阴影后，预设会切换为自定义。";
                case 32: return "精彩回合结束后自动播放慢镜头。好友对战由房主控制，关闭后仍可在赛后按 G 回看。";
                case 33: return "显示杀球离拍时的速度，单位为公里每小时。关闭显示不影响技术统计。";
                case 30: return professional?"专业模式需要自己完成最后一步。触球过低、跑动中出手或准备不足会让落点偏移。好友对战跟随房主。":"标准模式会辅助最后一步，尽量让球落在选定的位置。好友对战跟随房主。";
                case 31: return "选择普通单打对手的打法。校队和巡回赛选手各有自己的习惯。";
                case 3: return "难度越高，电脑预判越快，回球失误越少。世界级不会主动打出界或下网，但仍可能接不到球。";
                case 4: return "同时调节菜单音乐、击球声、脚步声和观众声。调至 0% 可静音。";
                case 5: return "蓝圈标出对方来球的预计落点，方便你提前跑位。";
                case 6: return "来球进入击球范围时，画面会提示你挥拍。";
                case 7: return "显示你准备把球打到哪里，并在右侧小球场标出目标。";
                case 8: return "在飞行的羽毛球后方显示一小段轨迹，方便追踪高速来球。";
                case 9: return "在脚边画出大致的接球范围，帮助你判断还要不要再迈一步。";
                case 10: return "来球预计会落在界外时，提前提示你可以让球落地。";
                case 11: return "击球后短暂显示本拍使用的技术和触球高度，方便你调整下一拍的时机。";
                case 12: return "返回上一页。刚才的设置已自动保存。";
                case 24: return "单打和自由训练使用这个名字。输入 1 至 10 个英文字母，按 Enter 保存。清空后按 Enter 可恢复工坊姓名。";
                case 25: return "选择单打和自由训练中的球衣颜色。工坊和生涯档案保持原来的配色。";
                case 26: return "好友会在比分牌和球衣背面看到这个名字。按 Enter 输入 1 至 10 个英文字母，再按 Enter 保存。清空可恢复默认名称。";
                case 27: return "双方看到的球衣和比分牌色条都使用你选的颜色。请在进入房间前设置。";
                case 13: return aimMode==1?"鼠标越过边线或底线时，准星会先停在线上。继续向外拖动，准星变红时表示瞄准了界外。":
                    aimMode==2?"用鼠标控制落点。准星到达边线或底线后，继续向屏幕边缘拖动才会瞄到界外。":
                    "系统自动选择空当。左右移动鼠标可以指定线路，击球键决定远近。";
                case DlssRow:return "即 Deep Learning Super Sampling。利用运动信息和历史画面还原细节。DLAA 只做原生抗锯齿。"+(dlssVersion!=""?"DLSS 库版本 "+dlssVersion+"。":"使用 Unity DLSS 4 接口。")+(dlssAvailable?"":"当前设备不支持。");
                case FsrRow:return "即 FidelityFX Super Resolution。利用前几帧的画面和运动矢量还原细节。"+(fsrGeneration==4?"当前可用 FSR "+fsrVersion+"，采用机器学习重建。":fsrGeneration==3?"当前设备不支持 FSR 4，使用 FSR "+fsrVersion+"。":"当前设备无法使用 FSR 4 或 FSR 3.1。");
                case MetalRow:return "即 Apple MetalFX Temporal Upscaling。结合颜色、深度和运动信息重建画面。使用 URP 17.7 时域接口，版本随 macOS 更新。"+(metalAvailable?SystemInfo.operatingSystem:"当前设备不支持。");
                case 16: return "关闭菜单的滑入和扫光动效，比分变化时直接显示新数字。比赛速度不受影响。";
                case 17: return Rebuilt?"图像重建会自动控制内部渲染分辨率。关闭超分或原生抗锯齿后即可调整。":"降低比例能减轻显卡负担，但远处的球网和场地线会变模糊。菜单文字保持清晰。";
                case 18: return Rebuilt?"当前图像重建已包含抗锯齿。关闭后即可使用多重采样。":"多重采样可以减轻球拍和球网边缘的锯齿。采样次数越多，显卡负担越大。";
                case 19: return "设置相机绘制实时阴影的最远距离。缩短距离可以减少远处看台的渲染开销。";
                case 20: return "让球员、球网和地面相接处的阴影更明显。关闭后可以减轻显卡负担。";
                case 21: return sync?"垂直同步已开启。关闭垂直同步后即可单独设置帧率上限。":"限制游戏每秒绘制的画面数量。降低上限可以减少耗电和发热。";
                case 22: return "让画面更新与显示器刷新保持同步，减少画面撕裂。开启后可能增加操作延迟。";
                case 23: return "为球员的躯干和双腿在地胶上补充阴影，方便判断起跳时离地的高度。";
                case 14: return "你连续得分或丢分达到三分后，电脑会调整难度。最多调整一档，世界级保持不变。";
                default: return "";
            }
        }
        void PanelUI(){
            if(page==Page.Settings){SettingsPanel();return;}
            Retarget();
            float y=canvasH*.5f;
            Theatre();
            if(paused)Fill(0,0,canvasW,canvasH,new Color(.015f,.02f,.05f,.48f));
            bool guide=page==Page.Help;
            if(guide){Fill(58,y-391,624,783,Solid);Glow(58,y-391,94,Wire,.56f);}
            else MenuRail(y);
            if(guide){
                Words(88,y-367,538,"第一场比赛",39,Color.white);
                string[] steps={"01   发球","左键 发短球，右键 发高远球。发球区自动切换。","02   接球","WASD 跑向蓝圈，Shift 加速，空格起跳。","03   选择球路","左键 击杀或平抽，Q 搓球或挡网，右键 打高远球或平高球。","04   选择落点","M 切换落点模式。按住左 Alt 直指，红色准星表示界外。","05   假动作与回放","提前按住 J 引拍，触球前改按 L。按 V 回看上一分。"};
                for(int i=0;i<5;i++){
                    Words(90,y-257+i*100,565,steps[i*2],23,Ivory);
                    KeyWords(90,y-218+i*100,565,steps[i*2+1],19,Color.white);
                }
            }
            for(int i=0;i<Rows;i++)DrawChoice(i,guide);
        }
    }
}
