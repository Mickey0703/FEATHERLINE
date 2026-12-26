using UnityEngine;
using UnityEngine.UI;

namespace FeatherLine {
    public sealed partial class CourtView {
        static readonly Color Wire=new Color32(245,243,44,255),Ice=new Color32(105,228,232,255),
            FocusSurface=new Color32(35,45,57,235),Night=new Color32(11,16,26,252);
        static readonly Color Ivory=new Color32(232,233,229,255);
        int lastFocus=-1;
        Page previousMenu;
        float focusStart,lastTick=-1;
        void MenuFocus(){
            int row=page==Page.Tour?tourRow:page==Page.Studio?studioRow:page==Page.Campus?campusRow:page==Page.Settings?tab*32+selected:selected;
            if(previousMenu==page && lastFocus==row)return;
            if(previousMenu==page && !verify && page!=Page.Play && Time.unscaledTime-lastTick>.075f){
                speaker.PlayOneShot(dropSound,.095f);lastTick=Time.unscaledTime;
            }
            focusStart=NowUI;previousMenu=page;lastFocus=row;
        }
        Texture2D vignette;
        void TheatreMask(){
            const int w=512,h=288;
            var colors=new Color32[w*h];var grain=new System.Random(81);
            for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                float u=i/(float)w,v=j/(float)h;
                float rim=Mathf.Clamp01((u-.65f)*(u-.65f)*2.7f+(v-.58f)*(v-.58f)*2.1f);
                float edge=1-Mathf.SmoothStep(0,1,Mathf.Min(1,v*5));
                float warm=Mathf.Exp(-9*u*u-10*(v-.48f)*(v-.48f));
                colors[j*w+i]=new Color(.015f+.107f*warm,.025f,.061f+.02f*warm,
                    Mathf.Clamp01(.035f+rim*.69f+edge*.51f+.31f*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01((u-.22f)/.25f)))+.02f*(float)grain.NextDouble()));
            }
            vignette=SurfaceMap(w,h,colors);
        }
        void Theatre(){
            Art(vignette,0,0,canvasW,canvasH,Color.white);
            Art(fade,0,0,Mathf.Max(860,canvasW*.67f),canvasH,new Color(.022f,.024f,.054f,.94f));
        }
        void Portrait(float t){
            float slide=quiet?0:Mathf.Sin(t*.63f);
            Vector3 center=player.position+Vector3.up*1.26f;
            var view=new Vector3(1.56f+.12f*slide,.09f,-2.13f);
            eye.transform.position=center+view;
            eye.transform.LookAt(center-Vector3.Cross(Vector3.up,-view).normalized*.325f*Mathf.Max(1,canvasW/Mathf.Max(1,canvasH)/1.6f));
            eye.fieldOfView=quiet?36:36f+.32f*slide;
        }
        void SettingSummary(float x,float y){
            string a,b,c;
            switch(tab){
                case 4:
                    a="当前工坊档案    0"+(activeSlot+1);b=LoadCard(activeSlot).tag;
                    c="生涯和巡回赛沿用开季时的姓名和球衣。";break;
                case 0:
                    a="输出分辨率";b=Screen.width+" × "+Screen.height;
                    c=sync?"垂直同步已开启":frameCaps[cap]<0?"帧率不限":"帧率上限    "+frameCaps[cap]+" FPS";break;
                case 1:
                    a="单打比赛";b=levels[difficulty];c=adaptive?"电脑会根据连续得分调整难度。":"电脑使用固定难度。";break;
                case 2:
                    int n=0;foreach(bool on in hints)if(on)n++;
                    a="击球辅助";b="已开启 "+n+" 项";c="比赛中按 H 可显示或隐藏辅助提示。";break;
                default:
                    a=Rebuilt?"图像重建":"场景渲染分辨率";
                    b=Rebuilt?(activeMode==1?"DLAA":ProviderName+"   "+OptionValue(Provider(activeMode))):Mathf.RoundToInt(Screen.width*scales[scaleIndex]*.01f)+" × "+Mathf.RoundToInt(Screen.height*scales[scaleIndex]*.01f);
                    c=Rebuilt?"界面使用屏幕分辨率。":"多重采样抗锯齿    "+OptionValue(18);break;
            }
            Type(x,y+520,380,38,a,17,ui,Frost);
            Type(x,y+562,384,58,b,Rebuilt && tab==3?23:30,ui,Ice);
            Keys(x,y+631,384,38,c,17,ui,Frost);
        }
        Texture2D bloom,meshGrid;
        void NeonArt(){
            TheatreMask();
            var pixels=new Color32[128*32];
            for(int j=0;j<32;j++)for(int i=0;i<128;i++){
                float dx=Mathf.Max(0,Mathf.Abs(i-63.5f)-49)/8f,dy=(j-15.5f)/7;
                pixels[j*128+i]=new Color(1,1,1,Mathf.Exp(-dx*dx-dy*dy));
            }
            bloom=SurfaceMap(128,32,pixels);
            var grid=new Color32[128*128];
            for(int j=0;j<128;j++)for(int i=0;i<128;i++)
                grid[j*128+i]=new Color(1,1,1,i==0||j==0?.22f:j%4==0?.07f:0);
            meshGrid=SurfaceMap(128,128,grid);meshGrid.wrapMode=TextureWrapMode.Repeat;
        }
        void Grid(float x,float y,float w,float h,float opacity){
            var g=Block<RawImage>(x,y,w,h,Alpha(Frost,opacity));
            g.texture=meshGrid;g.uvRect=new Rect(0,0,w/105,h/105);
        }
        void Glow(float x,float y,float w,Color c,float intensity=1){
            Art(bloom,x-w*.12f,y-7,w*1.24f,17,Alpha(c,.34f*intensity));
            Fill(x,y,w,3,c);
        }
        void Segments(float x,float y,float width,int count,int current,bool focus){
            float step=width/count,len=step-Mathf.Min(6,step*.18f);
            for(int j=0;j<count;j++){
                float left=x+step*j;
                if(j==current){
                    float peak=quiet||!focus?0:Mathf.Clamp01(1-(NowUI-Mathf.Max(focusStart,changedAt))*4);
                    Glow(left,y,len,focus?Ice:Alpha(Ice,.68f),(focus?1f:.12f)+.45f*peak);
                    if(focus)Fill(left,y+1,len,1,Color.white);
                }else Fill(left,y,len,3,focus?new Color32(82,101,116,255):new Color32(59,65,80,255));
            }
        }
        void Edge(float x,float y,float w,float h,bool focus){
            Fill(x,y,w,h,focus?FocusSurface:new Color32(16,23,35,116));
            if(focus)Fill(x,y,w,1,Alpha(Frost,.29f));
            Fill(x,y+h-1,w-13,1,focus?Alpha(Frost,.29f):Alpha(Frost,.17f));
            if(focus){
                Fill(x,y,4,h,Wire);Fill(x+w-1,y,1,h-13,Alpha(Frost,.29f));
                Fill(x+w-15,y+h-7,17,1,Wire,45);
            }
        }
        void SettingsPanel(){
            float x=SettingsX,y=SettingsY;
            Theatre();
            Fill(0,0,canvasW,canvasH,new Color(.027f,.04f,.076f,.956f));
            Grid(x+886,y+173,386,328,.11f);
            Type(x,y,310,61,"设置",43,ui,Ivory,TextAnchor.MiddleLeft,true);
            Type(x+112,y+10,380,42,"FeatherLine    /    "+Application.version,18,codeFont,Frost);
            Keys(x+820,y+8,451,42,"Q   /   E    切换分类",19,ui,Ice,TextAnchor.MiddleRight);
            Fill(x,y+67,1272,1,Alpha(Frost,.28f));Glow(x,y+66,46,Wire,.45f);
            for(int i=0;i<tabs.Length;i++){
                var r=TabBox(i);bool on=tab==i;
                if(on)Fill(r.x,r.y,r.width,r.height,Alpha(Frost,.07f));
                Type(r.x,r.y,r.width,r.height,tabs[i],22,ui,on?Wire:Frost,TextAnchor.MiddleCenter,true);
                if(on)Glow(r.center.x-37,r.y+r.height-2,74,Wire,.68f);
            }
            for(int i=0;i<CurrentRows.Length;i++){
                var r=OptionBox(i);int id=CurrentRows[i];bool hot=i==selected,locked=Locked(id);
                Edge(r.x,r.y,r.width,r.height,hot && !locked);
                if(locked && hot)Fill(r.x,r.y,4,r.height,Frost);
                Color muted=new Color32(134,143,156,255);
                Color text=locked?muted:hot?Ice:Ivory;
                string label=labels08[id]+(id==FsrRow && fsrGeneration>0?" "+fsrVersion:"");
                Type(x+26,r.y,306,r.height,label,tab==3?20:22,ui,locked?muted:hot?Ivory:Frost);
                if(id==24 || id==26){
                    Keys(x+724,r.y,92,66,"Enter",16,codeFont,Frost,TextAnchor.MiddleCenter);
                }else if(!locked){
                    Type(x+340,r.y,45,r.height-4,"‹",37,ui,hot?Ice:Frost,TextAnchor.MiddleCenter);
                    Type(x+777,r.y,45,r.height-4,"›",37,ui,hot?Ice:Frost,TextAnchor.MiddleCenter);
                    Segments(x+393,r.y+r.height-13,381,CountFor(id),Choice(id),hot);
                }
                if((id==25||id==27) && Choice(id)>0)Fill(x+426,r.y+17,15,15,KitColors[Choice(id)-1]);
                bool input=id==24 || id==26;
                Type(x+385,r.y+(locked||input?0:1),396,locked||input?r.height:r.height-18,OptionValue(id),21,ui,text,TextAnchor.MiddleCenter);
            }
            int key=CurrentRows[selected];
            float right=x+886;
            float reveal=quiet||instantKeys?0:12*(1-Response((NowUI-focusStart)/.19f,.19f,.75f,.25f,1));
            Fill(right,y+172,386,1,Alpha(Frost,.34f));
            Type(right+reveal,y+190,386,54,labels08[key],27,ui,Ivory,TextAnchor.MiddleLeft,true);
            if(key==24 || key==26 || key==32){
                string[] lines=key==32?new[]{"精彩回合结束后自动播放慢镜头。","好友对战由房主控制。关闭后仍可","在赛后按 G 回看。"}:
                    new[]{key==24?"单打和自由训练使用这个名字。":"好友会在比分牌和球衣上看到名字。","输入 1 至 10 个英文字母。","按 Enter 保存，清空后按 Enter 恢复默认。"};
                for(int i=0;i<lines.Length;i++)Keys(right+reveal,y+262+i*36,380,34,lines[i],19,ui,Frost);
            }else{
            var help=Block<Text>(right+reveal,y+262,380,229,Frost);
            help.font=ui;help.fontSize=Mathf.RoundToInt(20*unit);help.lineSpacing=1.38f;
            help.horizontalOverflow=HorizontalWrapMode.Wrap;help.verticalOverflow=VerticalWrapMode.Truncate;
            help.alignment=TextAnchor.UpperLeft;help.text=SettingHint(key);
            }
            Fill(right,y+512,386,1,Alpha(Frost,.28f));
            SettingSummary(right,y);
            Fill(x,y+704,1272,1,Alpha(Frost,.28f));
            var b=ExitBox;Edge(b.x,b.y,b.width,b.height,false);
            Keys(x,b.y,b.width,b.height,editingName>=0?"Esc    取消":"Esc    返回",20,ui,Ice,TextAnchor.MiddleCenter);
            Keys(x+223,b.y,810,b.height,editingName>=0?"输入英文字母    Enter 保存    Delete 清空":"↑ ↓   选择设置项        ← →   调整数值",18,ui,Frost);
            Type(x+965,b.y,307,b.height,editingName>=0?"姓名最多 10 个字母":"更改会自动保存",18,ui,Ice,TextAnchor.MiddleRight);
        }
    }
}
