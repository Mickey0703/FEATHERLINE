using System;
using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    [Serializable] sealed class PlayerCard {
        public int version=1,hand,build,kit,style,bat,line,tension=2,drill;
        public string tag="WU";
        public bool Valid(){
            if(version!=1 || !ValidName(tag))return false;
            return hand>=0&&hand<2&&build>=0&&build<3&&kit>=0&&kit<4&&style>=0&&style<3&&
                bat>=0&&bat<3&&line>=0&&line<3&&tension>=0&&tension<5&&drill>=0&&drill<3;
        }
        public double Power=>1+(style==1?.04:style==2?-.03:0)+(bat==1?.06:bat==2?-.04:0)
            +(line==1?.03:line==2?-.02:0)+.012*(tension-2);
        public double Cost=>1+(bat==1?.09:bat==2?-.06:0)+(line==1?.05:line==2?-.04:0)+.02*(tension-2);
        public double Pace=>1+(style==1?-.03:style==2?.035:0);
    }
    PlayerCard activeCard=new PlayerCard(),draft;
    string saveRoot="fl07.player.";
    int activeSlot,slot,studioRow;
    bool typing,replaceTag;
    string status="";
    string Key(int i)=>saveRoot+i;
    PlayerCard Decode(string json){
        if(string.IsNullOrEmpty(json))return null;
        try{var p=JsonUtility.FromJson<PlayerCard>(json);return p!=null&&p.Valid()?p:null;}
        catch(ArgumentException){return null;}
    }
    PlayerCard LoadCard(int i)=>Decode(PlayerPrefs.GetString(Key(i)))??Decode(PlayerPrefs.GetString(Key(i)+".bak"))??
        new PlayerCard{tag=new[]{"WU","YU","FAN"}[i]};
    void InitRoster(string[] args){
        bool check=Array.IndexOf(args,"--studio-check")>=0,restore=Array.IndexOf(args,"--studio-restore")>=0;
        if(check||restore){saveRoot="fl07.probe.";pref="fl09.studio.probe.";}
        else if(verify||profileTest)return;
        activeSlot=Mathf.Clamp(PlayerPrefs.GetInt(saveRoot+"active",0),0,2);
        activeCard=LoadCard(activeSlot);
        DressForPlay();Equip(practice);
        if(check||restore){verify=true;Application.runInBackground=true;StartCoroutine(StudioProbe(restore));}
    }
    void SaveCard(){
        var key=Key(slot);
        string json=JsonUtility.ToJson(draft),previous=PlayerPrefs.GetString(key);
        if(Decode(json)==null){status="请输入 1 至 10 个英文字母";return;}
        if(previous!=json && Decode(previous)!=null)PlayerPrefs.SetString(key+".bak",previous);
        else if(Decode(PlayerPrefs.GetString(key+".bak"))==null)PlayerPrefs.SetString(key+".bak",json);
        PlayerPrefs.SetString(key,json);PlayerPrefs.SetInt(saveRoot+"active",slot);PlayerPrefs.Save();
        activeSlot=slot;activeCard=LoadCard(slot);human.Dress(activeCard);
        status="已保存并启用";
    }
    void Equip(Practice p){
        if(p==null)return;
        bool normal=link!=null || (singles && duel!=null && duel.Friends);
        p.LeftHanded=Look?.hand==1;
        p.Professional=professional && !watching && (link==null || link.Host);
        p.PowerFactor=normal?1:activeCard.Power;p.CostFactor=normal?1:activeCard.Cost;p.MovementFactor=normal?1:activeCard.Pace;
        if(touring && !watching)p.PowerFactor*=1+tour.skill*.004;
        if(campusPlay){p.PowerFactor*=1+season.skill*.004;p.CostFactor*=1+season.fatigue*.003;}
    }
    void EnterStudio(){
        Open(Page.Studio);studioRow=0;slot=activeSlot;draft=LoadCard(slot);
        status="";typing=false;PreviewCard();
    }
    void PreviewCard(){
        human.Dress(draft);Lobby();
        float t=Time.unscaledTime;
        var center=player.position+Vector3.up*1.02f;
        Vector3 view=new Vector3(.85f+.27f*Mathf.Sin(t*.45f),.28f,-3.25f);
        eye.transform.position=center+view;
        eye.transform.LookAt(center-Vector3.Cross(Vector3.up,-view).normalized*1.02f);
        eye.fieldOfView=39;
    }
    readonly string[] fieldNames={"球员档案","球衣姓名","持拍手","体型","球衣","打法","球拍","球线","磅数","专项训练"};
    readonly string[][] options={
        new[]{"01","02","03"},null,new[]{"右手","左手"},new[]{"标准","健壮","宽肩"},
        new[]{"深海蓝","烈焰红","翡翠绿","暮光紫"},new[]{"均衡","强攻","跑动"},
        new[]{"平衡拍","重头拍","轻头拍"},new[]{"均衡线","高弹线","耐久线"},null,
        new[]{"后场压线","网前轻放","长短交替"}};
    readonly string[] fieldTips={
        "切换档案后，保存即可启用。各档案分别保存装备和训练成绩。",
        "按 Enter 或点击姓名，输入 1 至 10 个英文字母，再按 Enter 确认。",
        "持拍手决定挥拍方向。跑位和瞄准操作不变。",
        "调整肩宽和上身轮廓，不改变击球范围。",
        "球衣配色与背部姓名会同步到赛场。",
        "强攻提高杀球速度，跑动提升移动速度。两者各有取舍。",
        "重头拍增强杀球，轻头拍降低体力消耗。",
        "高弹线增加球速，耐久线节省体力。",
        "提高磅数增强杀球，同时增加消耗。好友对战统一属性。",
        "每轮十球。按指定顺序击中目标区，争取连续命中。"};
    int[] Fields()=>new[]{slot,0,draft.hand,draft.build,draft.kit,draft.style,draft.bat,draft.line,draft.tension,draft.drill};
    void ChangeField(int i,int d){
        status="";
        if(i==1){typing=true;replaceTag=true;return;}
        int count=i==8?5:options[i].Length;
        int n=(Fields()[i]+count+d)%count;
        switch(i){
            case 0:slot=n;draft=LoadCard(slot);break;
            case 2:draft.hand=n;break;
            case 3:draft.build=n;break;
            case 4:draft.kit=n;break;
            case 5:draft.style=n;break;
            case 6:draft.bat=n;break;
            case 7:draft.line=n;break;
            case 8:draft.tension=n;break;
            case 9:draft.drill=n;break;
        }
    }
    Rect StudioRect(int i){
        float y=canvasH*.5f-324;
        return i<10?new Rect(78,y+i*56,565,50):new Rect(78+(i-10)*194,y+636,177,56);
    }
    void StudioAction(int i,int d){
        if(i<10){ChangeField(i,d);return;}
        if(i==12){
            var backup=Decode(PlayerPrefs.GetString(Key(slot)+".bak"));
            if(backup!=null)draft=backup;
            status=backup==null?"还没有备份":"已载入上次备份，保存后生效";return;
        }
        SaveCard();
        if(i==11 && draft.Valid()){Begin(false);human.Dress(activeCard);displayCard=activeCard;SetDrill((Drill)(3+draft.drill));}
    }
    void StudioInput(){
        Measure();PreviewCard();
        bool enter=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter);
        bool esc=Input.GetKeyDown(KeyCode.Escape);
        if(typing && Input.GetMouseButtonDown(0))typing=false;
        if(typing){
            if(esc||enter){typing=false;return;}
            foreach(char c in Input.inputString.ToUpperInvariant()){
                if(c=='\b' && draft.tag.Length>1)draft.tag=draft.tag.Substring(0,draft.tag.Length-1);
                if(c>='A'&&c<='Z'){
                    if(replaceTag)draft.tag="";
                    replaceTag=false;if(draft.tag.Length<MaxLetters)draft.tag+=c;
                }
            }
            return;
        }
        if(esc){human.Dress(activeCard);Open(Page.Home);return;}
        if(Input.GetKeyDown(KeyCode.UpArrow))studioRow=(studioRow+12)%13;
        if(Input.GetKeyDown(KeyCode.DownArrow))studioRow=(studioRow+1)%13;
        int dir=Input.GetKeyDown(KeyCode.LeftArrow)?-1:Input.GetKeyDown(KeyCode.RightArrow)?1:0;
        if(dir!=0){
            if(studioRow>=10)studioRow=10+(studioRow-10+dir+3)%3;
            else ChangeField(studioRow,dir);
        }
        if(enter){StudioAction(studioRow,1);return;}
        Vector3 mouse=Input.mousePosition;
        bool click=Input.GetMouseButtonDown(0);
        if(click || (mouse-lastMouse).sqrMagnitude>1){
            lastMouse=mouse;var p=new Vector2(mouse.x/unit,canvasH-mouse.y/unit);
            for(int i=0;i<13;i++)if(StudioRect(i).Contains(p)){
                studioRow=i;if(click)StudioAction(i,p.x<400?-1:1);
            }
        }
    }
    void StudioPanel(){
        float top=canvasH*.5f-410;
        Fill(42,top,638,824,Solid);Glow(42,top,116,Wire,.73f);
        Words(78,top+12,300,"球员工坊",34,Color.white);
        Type(354,top+20,289,38,"ESC   /   返回主菜单",17,ui,Frost,TextAnchor.MiddleRight);
        var fields=Fields();
        for(int i=0;i<13;i++){
            Rect r=StudioRect(i);bool hot=studioRow==i;
            Color ink=hot?Ice:Color.white;
            Edge(r.x,r.y,r.width,r.height,hot);

            if(i>=10){
                Type(r.x,r.y,r.width,r.height,i==10?"保存并启用":i==11?"保存并训练":"载入备份",19,ui,ink,TextAnchor.MiddleCenter);continue;
            }
            Type(r.x+20,r.y,200,r.height,fieldNames[i],19,ui,ink);
            string value=i==1?draft.tag+(typing?"_":""):i==8?(20+2*draft.tension)+" lb":options[i][fields[i]];
            if(i==0)value+="   "+draft.tag;
            Type(r.x+244,r.y-(i==1?0:5),274,r.height,value,20,ui,ink,TextAnchor.MiddleCenter);
            if(i!=1)Segments(r.x+260,r.y+39,246,i==8?5:options[i].Length,fields[i],hot);
            if(i==4){
                var hues=KitColors;
                for(int j=0;j<hues.Length;j++)
                    Fill(r.x+124+j*19,r.y+(draft.kit==j?14:19),13,draft.kit==j?22:12,hues[j]);
            }
            if(i!=1){
                Type(r.x+237,r.y,28,r.height,"‹",25,ui,ink);
                Type(r.x+526,r.y,28,r.height,"›",25,ui,ink);
            }
        }
        Type(78,top+650,565,60,status!=""?status:studioRow<10?fieldTips[studioRow]:"Esc 返回，未保存的修改会丢弃。",15,ui,Cyan);
        float x=canvasW-466,y=28;
        Fill(x,y,424,166,Panel);Fill(x,y,424,2,Cyan);
        Type(x+20,y+9,245,42,draft.tag,26,brand,Ice);
        Type(x+240,y+12,164,36,"单机属性   /   "+options[5][draft.style],16,ui,Frost,TextAnchor.MiddleRight);
        MeterLine(0,"杀球速度",draft.Power);MeterLine(1,"跑动速度",draft.Pace);MeterLine(2,"体力消耗",draft.Cost);
        void MeterLine(int i,string name,double value){
            float ty=y+54+i*34;
            Type(x+20,ty,90,28,name,16,ui,Color.white);
            Fill(x+114,ty+11,220,6,CompletedCell);Fill(x+114,ty+11,(float)value*174,6,Cyan);
            Type(x+334,ty,70,28,Mathf.RoundToInt((float)value*100)+"%",16,ui,Color.white,TextAnchor.MiddleRight);
        }
    }
    string RecordKey=>Key(activeSlot)+".best."+(int)practice.Mode;
    void SaveRecord(){
        if(practice.Targets<=PlayerPrefs.GetInt(RecordKey,0))return;
        PlayerPrefs.SetInt(RecordKey,practice.Targets);PlayerPrefs.Save();
    }
    void ChallengeHud(Practice p){
        float w=canvasW,h=canvasH;
        Fill(26,22,320,86,Panel);Fill(26,22,4,86,Mint);
        Words(44,32,280,drills[(int)p.Mode]+"    "+Math.Max(1,p.Attempts)+" / 10",21,Mint);
        Words(44,69,290,"命中  "+p.Targets+"     连中  "+p.Chain+(campusPlay?"     校队测试":"     纪录  "+PlayerPrefs.GetInt(RecordKey,0)),16,Color.white);
        if(p.Complete){
            Fill(w/2-256,h/2-124,512,248,Solid);
            Type(w/2-256,h/2-112,512,52,drills[(int)p.Mode]+"   /   完成",24,ui,Color.white,TextAnchor.MiddleCenter);
            Type(w/2-256,h/2-62,512,84,p.Targets+" / 10",56,brand,Mint,TextAnchor.MiddleCenter);
            Type(w/2-256,h/2+23,512,38,"最长连中   "+p.BestChain+(campusPlay?"      校队测试":"      最佳成绩   "+PlayerPrefs.GetInt(RecordKey,0)),19,ui,Cyan,TextAnchor.MiddleCenter);
        }else if(p.Phase!=Stage.Rest){
            Vector2 Corner(int k){
                var v=eye.WorldToScreenPoint(new Vector3((float)p.Goal.X+(k==0||k==3?-1:1)*(float)p.GoalHalfWidth,.02f,(float)p.Goal.Z+(k<2?-.88f:.88f)));
                return new Vector2(v.x/unit,(Screen.height-v.y)/unit);
            }
            for(int i=0;i<4;i++){
                Vector2 a=Corner(i),b=Corner((i+1)%4),mid=(a+b)*.5f,d=b-a;
                Fill(mid.x-d.magnitude*.5f,mid.y-1.5f,d.magnitude,3,Cyan,-Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
            }
        }
        string label=p.Complete?"R 再来一轮":p.Phase==Stage.Rest?(p.OnTarget?"命中":"未命中"):"目标   "+(p.Goal.X<0?"左":"右")+(p.Mode==Drill.Sideline?"边线":p.Goal.Z>3?"后场":"前场");
        Fill(w/2-314,h-84,628,52,Panel);
        Type(w/2-314,h-84,628,52,campusPlay?(p.Complete?CampusPrompt:"校队测试    "+label):label+"       4 后场    5 网前    6 长短交替    7 边线    1 自由训练",18,ui,Color.white,TextAnchor.MiddleCenter);
    }
    System.Collections.IEnumerator StudioProbe(bool restore){
        yield return null;
        try{
            if(!restore){
                Open(Page.Home);selected=3;instantKeys=true;Capture("Home07");
                SelectItem(3);
                if(page!=Page.Studio)throw new Exception("menu route");
                ChangeField(0,1);
                slot=1;draft=new PlayerCard{tag="YU",kit=2};SaveCard();
                draft=new PlayerCard{hand=1,build=2,tag="ABCDEFGHIJ",kit=1,style=1,bat=1,line=2,tension=3,drill=2};
                SaveCard();studioRow=6;PreviewCard();Capture("Studio");
                if(Decode(PlayerPrefs.GetString(Key(1)+".bak"))?.tag!="YU")throw new Exception("backup");
            }
            if(activeSlot!=1 || activeCard.tag!="ABCDEFGHIJ" || activeCard.hand!=1 || activeCard.line!=2 || activeCard.tension!=3)
                throw new Exception("slot");
            Open(Page.Home);SelectItem(0);
            if(duel.Home.PowerFactor<1.08 || PlayerTag!="ABCDEFGHIJ")throw new Exception("loadout");
            Capture("PlayerServe");
            Open(Page.Home);SelectItem(3);StudioAction(11,1);
            if(practice.Mode!=Drill.Alternate || singles || page!=Page.Play)throw new Exception("drill route");
            Capture("Goal");
            for(int i=0;i<6000 && !practice.Complete;i++){
                if(practice.Phase==Stage.Incoming && practice.Reached){
                    var g=practice.Goal;
                    practice.Request(g.Z>3?Shot.Clear:Shot.Drop,g.X,g.Z);
                }
                practice.Step(0,0,false);
            }
            if(!practice.Complete || practice.Targets!=10 || practice.BestChain!=10)throw new Exception("goal "+practice.Targets+" of "+practice.Attempts);
            if(restore && PlayerPrefs.GetInt(RecordKey,0)!=10)throw new Exception("record");
            SaveRecord();Capture("DrillResult");
            if(restore){
                PlayerPrefs.SetString(Key(1),"{");
                if(LoadCard(1).tag!="YU")throw new Exception("recover");
                foreach(string k in new[]{Key(1),Key(1)+".bak",saveRoot+"active",RecordKey})PlayerPrefs.DeleteKey(k);
                PlayerPrefs.Save();
            }
            Debug.Log("STUDIO_PASS restore="+restore+" goals="+practice.Targets+" profile="+PlayerTag);
            Application.Quit();
        }catch(Exception e){Debug.LogException(e);Application.Quit(5);}
    }
 }
}
