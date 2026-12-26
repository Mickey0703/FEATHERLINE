using System;
using System.IO;
using UnityEngine;

namespace FeatherLine {
 public sealed partial class CourtView {
    WorldTour tour;
    bool touring,watching,tourBlocked;
    int tourRow,tourMatch,nearId,farId,watchSpeed=1,tourTab,historyYear;
    string nearRank,farRank;
    string tourNote="";
    string TourFile=>Path.Combine(checkFolder??Application.persistentDataPath,"tour-"+activeSlot+".json");
    WorldTour ReadTour(string path){
        try{
            if(!File.Exists(path))return null;
            string raw=File.ReadAllText(path);
            var t=JsonUtility.FromJson<WorldTour>(raw);
            return t!=null && t.Valid() && Decode(t.card)!=null && JsonUtility.ToJson(t)==raw?t:null;
        }catch(Exception e) when(e is ArgumentException || e is IOException || e is UnauthorizedAccessException){return null;}
    }
    bool WriteTour(WorldTour next){
        string file=TourFile,temp=file+".tmp";
        try{
            string raw=JsonUtility.ToJson(next);
            File.WriteAllText(temp,raw);
            if(ReadTour(temp)==null || File.ReadAllText(temp)!=raw)throw new IOException("Invalid tour");
            if(File.Exists(file)){
                var previous=ReadTour(file);
                if(previous!=null && JsonUtility.ToJson(previous)==raw)File.Delete(temp);
                else File.Replace(temp,file,previous!=null?file+".bak":null);
            }
            else File.Move(temp,file);
            tour=next;tourNote="进度已保存";return true;
        }catch(Exception e) when(e is IOException || e is UnauthorizedAccessException){
            tourNote="保存失败，请检查磁盘空间和写入权限。";Debug.LogWarning(e.Message);return false;
        }
    }
    void EnterTour(){
        tourNote="";tourTab=tourRow=0;tourBlocked=false;
        tour=ReadTour(TourFile);
        if(tour==null){
            tour=ReadTour(TourFile+".bak");
            if(tour!=null)tourNote="已从备份恢复巡回赛。";
            else if(File.Exists(TourFile)||File.Exists(TourFile+".bak")){
                tourBlocked=true;tourNote="存档无法读取，已保留文件。请切换工坊档案。";
            }else{
                var school=ReadSeason(SeasonPath)??ReadSeason(SeasonPath+".bak");
                bool pro=school!=null && school.Done && school.pro;
                string card=pro?school.card:JsonUtility.ToJson(activeCard);
                tour=WorldTour.Start(Decode(card).tag,card,UnityEngine.Random.Range(1,1000000),school);
                tourNote=pro?"已沿用校队球员的装备、技术和余额。":"本次以外卡球员身份参赛，沿用当前工坊配置。";
            }
        }
        if(tour!=null){historyYear=tour.leaders.Length;activeCard=Decode(tour.card);human.Dress(activeCard);}
        SetVenue(tour==null?-1:tour.Stop);
        Open(Page.Tour);
    }
    void ReturnTour(){
        touring=watching=false;saveFailed=false;
        activeCard=Decode(tour.card);human.Dress(activeCard);
        if(stands!=null)stands.Stop();
        tourRow=0;historyYear=tour.leaders.Length;SetVenue(tour.Stop);Open(Page.Tour);
    }
    void LeaveTour(){
        SetVenue(-1);touring=watching=false;tour=null;activeCard=LoadCard(activeSlot);human.Dress(activeCard);Open(Page.Home);
    }
    void StartTourMatch(){
        if(tour==null || !WriteTour(tour))return;
        BeginTourFixture();
    }
    void BeginTourFixture(){
        SetVenue(tour.Stop);
        tourMatch=tour.serial;nearId=tour.Near;farId=tour.Far;
        var ranking=tour.Order();
        nearRank="("+(Array.IndexOf(ranking,nearId)+1)+")";
        farRank="("+(Array.IndexOf(ranking,farId)+1)+")";
        watching=!tour.PlayerMatch;touring=true;watchSpeed=1;saveFailed=false;
        if(watching){
            activeCard=new PlayerCard{tag=tour.names[nearId],kit=nearId%4,style=nearId%3};
            human.Dress(activeCard);
        }
        Begin(true);
    }
    void SimTour(bool toPlayer){
        var next=JsonUtility.FromJson<WorldTour>(JsonUtility.ToJson(tour));
        int stop=next.serial/7;
        do{
            if(!next.Simulate(next.serial))return;
        }while(toPlayer && !next.PlayerMatch && next.serial/7==stop);
        if(WriteTour(next)){SetVenue(tour.Stop);tourRow=0;historyYear=tour.leaders.Length;}
    }
    bool FinishTour(){
        if(duel.State!=RallyState.Final)return false;
        bool enter=Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter);
        if(tour.serial==tourMatch && (!saveFailed||enter)){
            var next=JsonUtility.FromJson<WorldTour>(JsonUtility.ToJson(tour));
            saveFailed=!next.Settle(tourMatch,duel.Score.GamesA,duel.Score.GamesB)||!WriteTour(next);
        }
        if(duel.Timer<.82)UpdateRally(Math.Min(.05,Time.deltaTime),0,0,false);
        else if(!saveFailed && (enter||Input.GetKeyDown(KeyCode.Escape)))ReturnTour();
        return true;
    }
    int TourRows=>tourBlocked?1:tour.PlayerMatch?3:4;
    Rect TourButton(int i)=>new Rect(CampusX+36,CampusY+430+i*63,460,54);
    Rect TourTabBox(int i)=>new Rect(CampusX+552+i*178,CampusY+34,166,54);
    void TourAction(int row){
        if(row==TourRows-1){LeaveTour();return;}
        if(row==0)StartTourMatch();else SimTour(row==2);
    }
    void TourInput(){
        Lobby();Measure();
        bool Key(KeyCode k)=>Input.GetKeyDown(k);
        if(Key(KeyCode.Escape)){LeaveTour();return;}
        if(Key(KeyCode.LeftArrow)||Key(KeyCode.Q))tourTab=(tourTab+3)%4;
        if(Key(KeyCode.RightArrow)||Key(KeyCode.E)||Key(KeyCode.Tab))tourTab=(tourTab+1)%4;
        if(tourTab==3 && tour!=null){
            if(Key(KeyCode.PageUp))historyYear=Math.Max(0,historyYear-1);
            if(Key(KeyCode.PageDown))historyYear=Math.Min(tour.leaders.Length,historyYear+1);
        }
        int d=Key(KeyCode.UpArrow)?-1:Key(KeyCode.DownArrow)?1:0;
        tourRow=(tourRow+TourRows+d)%TourRows;
        if(Key(KeyCode.Return)||Key(KeyCode.KeypadEnter)){TourAction(tourRow);return;}
        bool click=Input.GetMouseButtonDown(0);var m=Input.mousePosition;
        if(!click && (m-lastMouse).sqrMagnitude<1)return;
        lastMouse=m;var pos=new Vector2(m.x/unit,canvasH-m.y/unit);
        for(int i=0;i<4;i++)if(click && TourTabBox(i).Contains(pos))tourTab=i;
        for(int i=0;i<TourRows;i++)if(TourButton(i).Contains(pos)){
            tourRow=i;if(click)TourAction(i);return;
        }
    }
    void TourPanel(){
        float x=CampusX,y=CampusY;
        Theatre();Fill(x,y,1304,800,Solid);Glow(x,y,146,Wire,.7f);
        void Line(float dx,float dy,string s,int size,Color color){
            if(dy==747 || dy==372)Keys(x+dx,y+dy,dx<500?490:690,39,s,size,ui,color);
            else Type(x+dx,y+dy,690,39,s,size,ui,color);
        }
        Line(36,37,"国际巡回赛",32,Ivory);
        Line(36,705,tourNote,17,Ice);
        Line(36,747,"↑ ↓  选择      Enter  确认      Esc  返回",16,Frost);
        for(int i=0;i<TourRows;i++){
            var r=TourButton(i);
            string label=i==TourRows-1?"返回主菜单":i==0?(tour.PlayerMatch?"开始比赛":"观战"):"模拟本场";
            if(i==2 && i<TourRows-1)label="模拟至本人出场或本站结束";
            Edge(r.x,r.y,r.width,r.height,tourRow==i);
            Type(r.x+22,r.y,410,r.height,label,20,ui,tourRow==i?Wire:Ivory);
        }
        if(tourBlocked)return;
        var t=tour;
        Fill(x+520,y+36,1,724,Hairline);
        Line(36,110,t.Year+"  赛季     第 "+(t.Stop+1)+" / 6 站",19,Frost);
        Line(36,158,WorldTour.Stops[t.Stop],31,Wire);
        Line(36,222,WorldTour.Round(t.MatchIndex)+"     "+t.names[t.Near]+"   vs   "+t.names[t.Far],23,Ivory);
        Line(36,277,"胜者积分 +"+t.Award+"      胜奖 "+(t.Award*5),18,Frost);
        Line(36,331,t.names[0]+"     世界第 "+(Array.IndexOf(t.Order(),0)+1)+" 名     余额 "+t.cash,19,Ice);
        Line(36,372,t.PlayerMatch?"模拟本场也会结算积分和奖金。":"观战时按 Tab 换机位，按 X 加速，按 V 回放。",16,Frost);
        for(int i=0;i<4;i++){
            var box=TourTabBox(i);
            Type(box.x,box.y,box.width,box.height,i==0?"本站签表":i==1?"世界排名":i==2?"赛事新闻":"历届冠军",22,ui,i==tourTab?Wire:Frost,TextAnchor.MiddleCenter);
            if(tourTab==i)Glow(box.x,box.yMax,box.width,Wire,.5f);
        }
        if(tourTab==0){
            for(int i=0;i<7;i++){
                int a=t.draw[2*i],b=t.draw[2*i+1];float top=139+i*69;
                if(i==t.MatchIndex)Edge(x+556,y+top-8,687,55,true);
                Line(577,top,WorldTour.Round(i),18,i==t.MatchIndex?Wire:Frost);
                Line(708,top,a<0?"待定":t.names[a],18,a==0?Ice:Ivory);
                Line(904,top,i<t.MatchIndex?t.scores[i]/10+" : "+t.scores[i]%10:"vs",19,Frost);
                Line(995,top,b<0?"待定":t.names[b],18,b==0?Ice:Ivory);
            }
            Line(572,657,t.champions.Length==0?"首站比赛尚未结束。":"上一站冠军    "+t.champions[t.champions.Length-1],18,Ice);
        }else if(tourTab==1){
            int[] columns={566,621,807,885,965,1043,1120};
            string[] headers={"排名","球员","协会","打法","积分","冠军","交手胜负"};
            for(int i=0;i<columns.Length;i++)Line(columns[i],114,headers[i],17,Frost);
            var order=t.Order();
            for(int j=0;j<8;j++){
                int i=order[j];float top=166+j*58;var ink=i==0?Wire:Ivory;
                Line(columns[0],top,(j+1).ToString("00"),18,ink);Line(columns[1],top,t.names[i],17,ink);
                Line(columns[2],top,WorldTour.Countries[i],18,ink);
                Line(columns[3],top,i==0?options[5][activeCard.style]:WorldTour.Styles[WorldTour.Style(i)],17,ink);
                Line(columns[4],top,t.points[i].ToString(),18,ink);Line(columns[5],top,t.titles[i].ToString(),18,ink);
                Line(columns[6],top,i==0?"-":t.wins[i]+" / "+t.losses[i],17,ink);
            }
            Line(572,657,t.leaders.Length==0?"赛季结束后保留一半积分。":"上赛季世界第一    "+t.leaders[t.leaders.Length-1],18,Ice);
        }else if(tourTab==2){
            if(t.serial==0)Line(576,142,"首场比赛结束后，这里会显示最新赛果。",19,Frost);
            for(int i=0;i<Math.Min(t.serial,t.news.Length);i++)Line(576,141+64*i,t.news[i],18,i==0?Wire:Ivory);
        }else{
            Line(574,132,(2028+historyYear)+" 赛季",24,Wire);
            for(int i=0;i<WorldTour.Stops.Length;i++){
                int k=historyYear*6+i;
                Line(574,203+i*64,WorldTour.Stops[i],19,Frost);
                Line(945,203+i*64,k<t.champions.Length?t.champions[k]:"尚未决出",19,Ivory);
            }
            if(historyYear<t.leaders.Length)Line(574,635,"年终世界第一    "+t.leaders[historyYear],20,Ice);
        }
        Line(572,747,tourTab==3?"← →  切换页面      Page Up / Page Down  切换赛季":"← →  切换页面",16,Frost);
    }
 }
}
