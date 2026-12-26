using UnityEngine;
using UnityEngine.UI;

namespace FeatherLine {
    public sealed partial class CourtView {
        readonly string[] tabs={"通用","玩法","击球辅助","画质","球员"};
        readonly int[][] pages={
            new[]{0,1,21,22,4,16},new[]{30,3,31,14,13,32,33},new[]{5,6,7,8,9,10,11},new[]{2,15,28,29,17,18,19,20,23},new[]{24,25,26,27}
        };
        readonly string[] labels08={"分辨率","显示模式","画质预设","电脑难度","主音量",
            "来球落点","击球时机","回球目标","球路拖尾","击球范围","界外提示","击球质量","返回",
            "落点控制","动态难度","NVIDIA DLSS","简化动效","渲染比例","多重采样抗锯齿","阴影距离","环境光遮蔽","帧率上限","垂直同步","场地附加阴影","单打姓名","单打球衣","联机姓名","联机球衣","AMD FSR","Apple MetalFX","击球模式","单打对手打法","精彩回放","杀球测速"};
        bool autoReplay=true,speedReadout=true;
        bool professional;
        int rivalStyle;
        readonly string[] reconstruction={"关闭","DLAA","质量","均衡","性能","超高性能"};
        readonly int[] scales={70,85,100},frameCaps={60,90,120,144,165,240,-1},distances={12,18,24,27};
        int tab,scaleIndex=2,samples=1,shadows=2,cap=2;
        bool occlusion,extraShadow,sync;
        float changedAt=-10;
        int[] CurrentRows=>pages[tab];
        bool Locked(int id)=>IsScaler(id) && !Available(id) || (id==17||id==18)&&Rebuilt || id==21 && sync;
        int CountFor(int id){
            switch(id){
                case 24:case 26:return 1;
                case 25:case 27:return 5;
                case 0:return sizes.Length;
                case 2:return modes.Length;
                case 31:return WorldTour.Styles.Length;
                case 3:return levels.Length;
                case 4:return 11;
                case 13:return aimNames.Length;
                case DlssRow:return reconstruction.Length;
                case FsrRow:return fsrLabels.Length;
                case MetalRow:return metalLabels.Length;
                case 17:return scales.Length;
                case 18:return 3;
                case 19:return distances.Length;
                case 21:return frameCaps.Length;
                default:return 2;
            }
        }
        int Choice(int id){
            switch(id){
                case 24:case 26:return 0;
                case 25:case 27:return KitChoice(id);
                case 0:return sizeIndex;
                case 1:return full?1:0;
                case 2:return quality;
                case 32:return autoReplay?1:0;
                case 33:return speedReadout?1:0;
                case 30:return professional?1:0;
                case 31:return rivalStyle;
                case 3:return difficulty;
                case 4:return volume;
                case 13:return aimMode;
                case 14:return adaptive?1:0;
                case DlssRow:case FsrRow:case MetalRow:return Provider(activeMode)==id?activeMode-Offset(id):0;
                case 16:return quiet?1:0;
                case 17:return scaleIndex;
                case 18:return samples;
                case 19:return shadows;
                case 20:return occlusion?1:0;
                case 21:return cap;
                case 22:return sync?1:0;
                case 23:return extraShadow?1:0;
                default:return hints[id-5]?1:0;
            }
        }
        string OptionValue(int id){
            if(Locked(id))return IsScaler(id)?"不可用":id==21?"跟随刷新率":"由 "+ProviderName+" 控制";
            int n=Choice(id);
            switch(id){
                case 24:case 26:
                    if(editingName==id)return pendingName+"_";
                    string tag=NameChoice(id);
                    return tag!=""?tag:id==24?LoadCard(activeSlot).tag:"自动";
                case 25:case 27:return n==0?(id==25?"跟随工坊":"自动"):options[4][n-1];
                case 0:return sizes[n].x+" × "+sizes[n].y;
                case 1:return full?"无边框全屏":"窗口";
                case 2:return modes[n];
                case 30:return n==1?"专业":"标准";
                case 31:return WorldTour.Styles[n];
                case 3:return levels[n];
                case 4:return n*10+"%";
                case 13:return aimNames[n];
                case DlssRow:return reconstruction[n];
                case FsrRow:return fsrLabels[n];
                case MetalRow:return metalLabels[n];
                case 17:return scales[n]+"%";
                case 18:return n==0?"关闭":"MSAA "+(1<<n)+"×";
                case 19:return distances[n]+" 米";
                case 21:return frameCaps[n]<0?"不限":frameCaps[n]+" FPS";
                default:return n==1?"开启":"关闭";
            }
        }
        void Preset(int n){
            quality=n;
            if(n==3)return;
            scaleIndex=n==0?1:2;samples=n;shadows=n+1;
            occlusion=extraShadow=n==2;
        }
        void ReadGraphics(){
            Preset(Mathf.Clamp(PlayerPrefs.GetInt(pref+"quality",1),0,3));
            if(quality==3){
                scaleIndex=Mathf.Clamp(PlayerPrefs.GetInt(pref+"scale",2),0,2);
                samples=Mathf.Clamp(PlayerPrefs.GetInt(pref+"msaa",1),0,2);
                shadows=Mathf.Clamp(PlayerPrefs.GetInt(pref+"shadow",2),0,3);
                occlusion=PlayerPrefs.GetInt(pref+"ao",0)==1;
                extraShadow=PlayerPrefs.GetInt(pref+"floor",0)==1;
            }
            cap=Mathf.Clamp(PlayerPrefs.GetInt(pref+"cap",quality==0?3:2),0,frameCaps.Length-1);
            sync=PlayerPrefs.GetInt(pref+"sync",0)==1;
        }
        void WriteGraphics(){
            PlayerPrefs.SetInt(pref+"scale",scaleIndex);PlayerPrefs.SetInt(pref+"msaa",samples);
            PlayerPrefs.SetInt(pref+"shadow",shadows);PlayerPrefs.SetInt(pref+"ao",occlusion?1:0);
            PlayerPrefs.SetInt(pref+"floor",extraShadow?1:0);PlayerPrefs.SetInt(pref+"cap",cap);
            PlayerPrefs.SetInt(pref+"sync",sync?1:0);PlayerPrefs.SetInt(pref+"reducedMotion",quiet?1:0);
        }
        void Change(int id,int delta){
            if(id==12){Open(back);return;}
            if(id==24||id==26){BeginName(id);return;}
            if(Locked(id))return;
            int count=CountFor(id),n=(Choice(id)+delta+count)%count;
            switch(id){
                case 25:case 27:PlayerPrefs.SetInt(LookKey(id),n);PlayerPrefs.Save();DressForPlay();changedAt=NowUI;return;
                case 0:sizeIndex=n;if(sizes[n].y>=Display.main.systemHeight)full=true;break;
                case 1:full=n==1;break;
                case 2:Preset(n);break;
                case 32:autoReplay=n==1;break;
                case 33:speedReadout=n==1;break;
                case 30:professional=n==1;break;
                case 31:rivalStyle=n;break;
                case 3:difficulty=n;break;
                case 4:volume=n;break;
                case 13:aimMode=n;break;
                case 14:adaptive=n==1;break;
                case DlssRow:case FsrRow:case MetalRow:resolutionMode=n==0?0:Offset(id)+n;break;
                case 16:quiet=n==1;break;
                case 17:scaleIndex=n;quality=3;break;
                case 18:samples=n;quality=3;break;
                case 19:shadows=n;quality=3;break;
                case 20:occlusion=n==1;quality=3;break;
                case 21:cap=n;break;
                case 22:sync=n==1;break;
                case 23:extraShadow=n==1;quality=3;break;
                default:hints[id-5]=n==1;assists=true;break;
            }
            if(!verify)speaker.PlayOneShot(netTap,.075f);
            changedAt=NowUI;ApplyOptions(id<=1);SaveOptions();
        }
        float SettingsX=>canvasW*.5f-636;
        float SettingsY=>canvasH*.5f-391;
        Rect TabBox(int i)=>new Rect(SettingsX+i*215,SettingsY+87,208,50);
        Rect OptionBox(int i)=>tab==3?new Rect(SettingsX,SettingsY+166+i*59,833,54):new Rect(SettingsX,SettingsY+172+i*74,833,66);
        Rect ExitBox=>new Rect(SettingsX,SettingsY+727,184,48);
        void SwitchTab(int n){tab=(n+tabs.Length)%tabs.Length;selected=0;lastMouse=Input.mousePosition;}
        void SettingsInput(){
            Measure();if(!paused)Lobby();
            bool Key(KeyCode k)=>Input.GetKeyDown(k);
            if(editingName>=0){EditNameInput();return;}
            if(Key(KeyCode.Escape)){Open(back);return;}
            if(Key(KeyCode.Q)||Key(KeyCode.PageUp)){SwitchTab(tab-1);return;}
            if(Key(KeyCode.E)||Key(KeyCode.PageDown)||Key(KeyCode.Tab)){SwitchTab(tab+1);return;}
            int step=Key(KeyCode.UpArrow)?-1:Key(KeyCode.DownArrow)?1:0;
            if(step!=0)selected=(selected+step+CurrentRows.Length)%CurrentRows.Length;
            if(Key(KeyCode.F8)){Change(16,1);return;}
            int d=Key(KeyCode.LeftArrow)?-1:Key(KeyCode.RightArrow)||Key(KeyCode.Return)||Key(KeyCode.KeypadEnter)||Key(KeyCode.Space)?1:0;
            if(d!=0){Change(CurrentRows[selected],d);return;}
            Vector3 m=Input.mousePosition;
            bool click=Input.GetMouseButtonDown(0);
            if(!click && (m-lastMouse).sqrMagnitude<1)return;
            lastMouse=m;var p=new Vector2(m.x/unit,canvasH-m.y/unit);
            if(click && ExitBox.Contains(p)){Open(back);return;}
            for(int i=0;i<tabs.Length;i++)if(click && TabBox(i).Contains(p)){SwitchTab(i);return;}
            for(int i=0;i<CurrentRows.Length;i++){
                var box=OptionBox(i);
                if(!box.Contains(p))continue;
                selected=i;
                if(click){
                    int id=CurrentRows[i];float x=p.x-box.x;
                    if(id==24 || id==26){BeginName(id);return;}
                    if(x>=393 && x<774 && p.y-box.y>=box.height-24){
                        int index=Mathf.Clamp((int)((x-393)*CountFor(id)/381),0,CountFor(id)-1);
                        if(index!=Choice(id))Change(id,index-Choice(id));
                    }else Change(id,x>=340 && x<583?-1:1);
                }
                return;
            }
        }
    }
}
